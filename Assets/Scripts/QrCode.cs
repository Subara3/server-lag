using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// QRコードを作る（外部のライブラリは使わない）。
    /// 8ビットバイトモード、誤り訂正レベルM、型番1〜6（106バイトまで）。挑戦用のリンクを載せるのに足りる範囲だけ作ってある。
    /// </summary>
    public static class QrCode
    {
        // 添字は型番。誤り訂正レベルMのときの、データの語数・ブロックごとの訂正語数・ブロック数。
        static readonly int[] DataCodewords = { 0, 16, 28, 44, 64, 86, 108 };
        static readonly int[] EcPerBlock = { 0, 10, 16, 26, 18, 24, 16 };
        static readonly int[] BlockCount = { 0, 1, 1, 1, 2, 2, 4 };

        /// <summary>入れられる最大のバイト数。</summary>
        public const int MaxBytes = 106;

        /// <summary>
        /// 文字列をQRコードにする。返り値は [行, 列] で、true が黒。長すぎて入らなければ null。
        /// </summary>
        public static bool[,] Encode(string text)
        {
            byte[] data = Encoding.UTF8.GetBytes(text);
            int version = 0;
            for (int v = 1; v < DataCodewords.Length; v++)
            {
                if (data.Length <= DataCodewords[v] - 2)
                {
                    version = v;
                    break;
                }
            }
            if (version == 0) return null;

            byte[] stream = Interleave(BuildDataCodewords(data, version), version);
            int size = 17 + 4 * version;
            bool[,] modules = new bool[size, size];
            bool[,] reserved = new bool[size, size];
            DrawFunctionPatterns(modules, reserved, size, version);
            PlaceData(modules, reserved, size, stream);

            // 8通りのマスクを試し、読み取りにくい模様（同じ色の連続やかたまり）が最も少ないものを選ぶ
            bool[,] best = null;
            int bestPenalty = int.MaxValue;
            for (int mask = 0; mask < 8; mask++)
            {
                bool[,] candidate = (bool[,])modules.Clone();
                ApplyMask(candidate, reserved, size, mask);
                DrawFormat(candidate, size, mask);
                int penalty = Penalty(candidate, size);
                if (penalty < bestPenalty)
                {
                    bestPenalty = penalty;
                    best = candidate;
                }
            }
            return best;
        }

        /// <summary>画像にする。1マスが1ピクセルで、まわりに白い余白（quiet マス）がつく。拡大してもぼけない設定。</summary>
        public static Texture2D ToTexture(bool[,] modules, int quiet = 4)
        {
            int size = modules.GetLength(0);
            int full = size + quiet * 2;
            Texture2D texture = new Texture2D(full, full, TextureFormat.RGB24, false)
            {
                name = "QR Code",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            Color32[] pixels = new Color32[full * full];
            Color32 white = new Color32(255, 255, 255, 255), black = new Color32(0, 0, 0, 255);
            for (int y = 0; y < full; y++)
            {
                for (int x = 0; x < full; x++)
                {
                    // テクスチャは下の行から並ぶので、上下を入れ替える
                    int row = size - 1 - (y - quiet), col = x - quiet;
                    bool dark = row >= 0 && row < size && col >= 0 && col < size && modules[row, col];
                    pixels[y * full + x] = dark ? black : white;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        static byte[] BuildDataCodewords(byte[] data, int version)
        {
            int capacity = DataCodewords[version];
            List<bool> bits = new List<bool>(capacity * 8);
            Append(bits, 0b0100, 4);      // 8ビットバイトモード
            Append(bits, data.Length, 8); // 型番1〜9では、文字数は8ビット
            foreach (byte b in data) Append(bits, b, 8);
            for (int i = 0; i < 4 && bits.Count < capacity * 8; i++) bits.Add(false);
            while (bits.Count % 8 != 0) bits.Add(false);

            byte[] codewords = new byte[capacity];
            for (int i = 0; i < bits.Count; i++)
            {
                if (bits[i]) codewords[i >> 3] |= (byte)(0x80 >> (i & 7));
            }
            // 余った分は、決まった2つの値を交互に詰める
            for (int i = bits.Count / 8, pad = 0; i < capacity; i++, pad++)
            {
                codewords[i] = (byte)(pad % 2 == 0 ? 0xEC : 0x11);
            }
            return codewords;
        }

        static void Append(List<bool> bits, int value, int length)
        {
            for (int i = length - 1; i >= 0; i--) bits.Add(((value >> i) & 1) != 0);
        }

        // ブロックに分けて誤り訂正の語をつけ、ブロックをまたいで1語ずつ交互に並べる
        static byte[] Interleave(byte[] data, int version)
        {
            int blocks = BlockCount[version];
            int perBlock = data.Length / blocks;
            int ecLength = EcPerBlock[version];
            byte[][] dataBlocks = new byte[blocks][];
            byte[][] ecBlocks = new byte[blocks][];
            for (int b = 0; b < blocks; b++)
            {
                dataBlocks[b] = new byte[perBlock];
                System.Array.Copy(data, b * perBlock, dataBlocks[b], 0, perBlock);
                ecBlocks[b] = ReedSolomon(dataBlocks[b], ecLength);
            }

            byte[] result = new byte[data.Length + blocks * ecLength];
            int at = 0;
            for (int i = 0; i < perBlock; i++)
            {
                for (int b = 0; b < blocks; b++) result[at++] = dataBlocks[b][i];
            }
            for (int i = 0; i < ecLength; i++)
            {
                for (int b = 0; b < blocks; b++) result[at++] = ecBlocks[b][i];
            }
            return result;
        }

        static byte[] ReedSolomon(byte[] data, int ecLength)
        {
            // 生成多項式の係数（最高次の1は省く）
            byte[] generator = new byte[ecLength];
            generator[ecLength - 1] = 1;
            int root = 1;
            for (int i = 0; i < ecLength; i++)
            {
                for (int j = 0; j < ecLength; j++)
                {
                    generator[j] = (byte)Multiply(generator[j], root);
                    if (j + 1 < ecLength) generator[j] ^= generator[j + 1];
                }
                root = Multiply(root, 2);
            }

            byte[] result = new byte[ecLength];
            foreach (byte b in data)
            {
                int factor = b ^ result[0];
                System.Array.Copy(result, 1, result, 0, ecLength - 1);
                result[ecLength - 1] = 0;
                for (int i = 0; i < ecLength; i++) result[i] ^= (byte)Multiply(generator[i], factor);
            }
            return result;
        }

        // GF(256) の掛け算（原始多項式 0x11D）
        static int Multiply(int x, int y)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--)
            {
                z = (z << 1) ^ ((z >> 7) * 0x11D);
                z ^= ((y >> i) & 1) * x;
            }
            return z;
        }

        static void DrawFunctionPatterns(bool[,] modules, bool[,] reserved, int size, int version)
        {
            // 位置合わせの線（行6と列6）
            for (int i = 0; i < size; i++)
            {
                Set(modules, reserved, 6, i, i % 2 == 0);
                Set(modules, reserved, i, 6, i % 2 == 0);
            }

            DrawFinder(modules, reserved, size, 3, 3);
            DrawFinder(modules, reserved, size, 3, size - 4);
            DrawFinder(modules, reserved, size, size - 4, 3);

            // 型番2〜6は、右下に小さい目印が1つ
            if (version >= 2)
            {
                int center = size - 7;
                for (int dr = -2; dr <= 2; dr++)
                {
                    for (int dc = -2; dc <= 2; dc++)
                    {
                        Set(modules, reserved, center + dr, center + dc, Mathf.Max(Mathf.Abs(dr), Mathf.Abs(dc)) != 1);
                    }
                }
            }

            // 形式情報を書く場所を空けておく（中身はマスクを決めてから書く）
            for (int i = 0; i < 9; i++)
            {
                reserved[8, i] = true;
                reserved[i, 8] = true;
            }
            for (int i = 0; i < 8; i++)
            {
                reserved[8, size - 1 - i] = true;
                reserved[size - 1 - i, 8] = true;
            }
            Set(modules, reserved, size - 8, 8, true);
        }

        // 隅の大きな目印（7×7）と、そのまわりの白い1マス
        static void DrawFinder(bool[,] modules, bool[,] reserved, int size, int centerRow, int centerCol)
        {
            for (int dr = -4; dr <= 4; dr++)
            {
                for (int dc = -4; dc <= 4; dc++)
                {
                    int row = centerRow + dr, col = centerCol + dc;
                    if (row < 0 || row >= size || col < 0 || col >= size) continue;
                    int distance = Mathf.Max(Mathf.Abs(dr), Mathf.Abs(dc));
                    Set(modules, reserved, row, col, distance != 2 && distance != 4);
                }
            }
        }

        static void Set(bool[,] modules, bool[,] reserved, int row, int col, bool dark)
        {
            modules[row, col] = dark;
            reserved[row, col] = true;
        }

        // 右下から2列ずつ、上へ下へと折り返しながらデータを置く
        static void PlaceData(bool[,] modules, bool[,] reserved, int size, byte[] stream)
        {
            int bit = 0, total = stream.Length * 8;
            bool upward = true;
            for (int right = size - 1; right > 0; right -= 2)
            {
                if (right == 6) right = 5;
                for (int i = 0; i < size; i++)
                {
                    int row = upward ? size - 1 - i : i;
                    for (int k = 0; k < 2; k++)
                    {
                        int col = right - k;
                        if (reserved[row, col]) continue;
                        modules[row, col] = bit < total && ((stream[bit >> 3] >> (7 - (bit & 7))) & 1) != 0;
                        bit++;
                    }
                }
                upward = !upward;
            }
        }

        static void ApplyMask(bool[,] modules, bool[,] reserved, int size, int mask)
        {
            for (int row = 0; row < size; row++)
            {
                for (int col = 0; col < size; col++)
                {
                    if (reserved[row, col]) continue;
                    bool flip;
                    switch (mask)
                    {
                        case 0: flip = (row + col) % 2 == 0; break;
                        case 1: flip = row % 2 == 0; break;
                        case 2: flip = col % 3 == 0; break;
                        case 3: flip = (row + col) % 3 == 0; break;
                        case 4: flip = (row / 2 + col / 3) % 2 == 0; break;
                        case 5: flip = row * col % 2 + row * col % 3 == 0; break;
                        case 6: flip = (row * col % 2 + row * col % 3) % 2 == 0; break;
                        default: flip = ((row + col) % 2 + row * col % 3) % 2 == 0; break;
                    }
                    if (flip) modules[row, col] = !modules[row, col];
                }
            }
        }

        // 形式情報（誤り訂正レベルとマスクの番号）を、決まった2か所に書く
        static void DrawFormat(bool[,] modules, int size, int mask)
        {
            int data = mask; // 誤り訂正レベルMは上位2ビットが00
            int remainder = data;
            for (int i = 0; i < 10; i++) remainder = (remainder << 1) ^ ((remainder >> 9) * 0x537);
            int bits = ((data << 10) | remainder) ^ 0x5412;

            for (int i = 0; i <= 5; i++) modules[i, 8] = Bit(bits, i);
            modules[7, 8] = Bit(bits, 6);
            modules[8, 8] = Bit(bits, 7);
            modules[8, 7] = Bit(bits, 8);
            for (int i = 9; i < 15; i++) modules[8, 14 - i] = Bit(bits, i);

            for (int i = 0; i < 8; i++) modules[8, size - 1 - i] = Bit(bits, i);
            for (int i = 8; i < 15; i++) modules[size - 15 + i, 8] = Bit(bits, i);
        }

        static bool Bit(int value, int index)
        {
            return ((value >> index) & 1) != 0;
        }

        // 読み取りにくさの点数：同じ色が5つ以上続く並び、2×2の同じ色のかたまり、隅の目印に似た並び、黒白の偏り
        static int Penalty(bool[,] modules, int size)
        {
            int penalty = 0, dark = 0;
            for (int a = 0; a < size; a++)
            {
                int runRow = 1, runCol = 1;
                for (int b = 0; b < size; b++)
                {
                    if (modules[a, b]) dark++;
                    if (b == 0) continue;
                    if (modules[a, b] == modules[a, b - 1]) runRow++;
                    else
                    {
                        penalty += RunPenalty(runRow);
                        runRow = 1;
                    }
                    if (modules[b, a] == modules[b - 1, a]) runCol++;
                    else
                    {
                        penalty += RunPenalty(runCol);
                        runCol = 1;
                    }
                }
                penalty += RunPenalty(runRow) + RunPenalty(runCol);
            }
            for (int row = 0; row < size - 1; row++)
            {
                for (int col = 0; col < size - 1; col++)
                {
                    bool color = modules[row, col];
                    if (color == modules[row, col + 1] && color == modules[row + 1, col] && color == modules[row + 1, col + 1]) penalty += 3;
                }
            }
            // 隅の目印と同じ並び（黒1・白1・黒3・白1・黒1の横か縦に白4）は、読み取り機が目印と見間違える
            for (int a = 0; a < size; a++)
            {
                for (int b = 0; b + 11 <= size; b++)
                {
                    if (LooksLikeFinder(modules, a, b, true)) penalty += 40;
                    if (LooksLikeFinder(modules, a, b, false)) penalty += 40;
                }
            }
            int percent = dark * 100 / (size * size);
            penalty += Mathf.Abs(percent - 50) / 5 * 10;
            return penalty;
        }

        static readonly bool[] FinderLike = { true, false, true, true, true, false, true, false, false, false, false };

        // line 番目の行（horizontal）または列の、start から11マスが、目印に似た並び（またはその逆順）か
        static bool LooksLikeFinder(bool[,] modules, int line, int start, bool horizontal)
        {
            bool forward = true, backward = true;
            for (int i = 0; i < 11; i++)
            {
                bool value = horizontal ? modules[line, start + i] : modules[start + i, line];
                if (value != FinderLike[i]) forward = false;
                if (value != FinderLike[10 - i]) backward = false;
                if (!forward && !backward) return false;
            }
            return true;
        }

        static int RunPenalty(int run)
        {
            return run >= 5 ? run - 2 : 0;
        }
    }
}
