using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PingGame
{
    /// <summary>
    /// 画面の上に重ねる帯・図形・文字・画像を描く層。
    /// 毎フレーム Begin から End の間に「これを描く」と呼ぶ（呼ばなかった物は消える）。呼んだ順に手前へ重なる。
    /// 座標は、画面の高さを720とした長さで、左上が原点・下が正（横幅は Width）。
    /// 専用のカメラで描くので、画面効果（にじみなど）はかからず、テストで画像に書き出して確かめられる。
    /// </summary>
    public class Ui : MonoBehaviour
    {
        public const float Height = 720f;
        /// <summary>画面表示用のレイヤー（Unityに最初からある「UI」）。会場を写すカメラからは外す。</summary>
        public const int Layer = 5;
        /// <summary>見出しの文字や帯の、標準の傾き（高さ1に対して横へずれる量）。</summary>
        public const float Slant = 0.2f;

        public enum Pattern { Solid = 0, Halftone = 1, Stripes = 2, FadeRight = 3, FadeDown = 4, Scanlines = 5, Disc = 6, Ring = 7 }
        public enum FontKind { Display, Label }

        /// <summary>画面の横幅（高さを720としたとき）。</summary>
        public float Width { get; private set; } = 1280f;
        /// <summary>720を基準にした長さ1が、画面の何ピクセルか。</summary>
        public float Scale { get; private set; } = 1f;
        public Camera Eye { get; private set; }
        Camera baseEye;

        static readonly int SkewId = Shader.PropertyToID("_Skew");
        static readonly int UiScaleId = Shader.PropertyToID("_PingUiScale");

        Transform root;
        Material shapeMaterial;
        readonly Material[] textMaterials = new Material[2];
        readonly Font[] fonts = new Font[2];
        MaterialPropertyBlock block;
        int order;

        // 図形：続けて描いた分を1つのメッシュにまとめる
        class Batch
        {
            public MeshRenderer renderer;
            public Mesh mesh;
        }
        readonly List<Batch> batches = new List<Batch>();
        int batchCount;
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Vector2> patterns = new List<Vector2>();
        readonly List<int> triangles = new List<int>();

        class Label
        {
            public TextMesh text;
            public MeshRenderer renderer;
            public float skew = float.NaN;
        }
        readonly List<Label> labels = new List<Label>();
        int labelCount;

        class Picture
        {
            public MeshRenderer renderer;
            public Material material;
        }
        readonly List<Picture> pictures = new List<Picture>();
        int pictureCount;
        Mesh unitQuad;

        // 回転・拡大の重ねがけ
        readonly List<Matrix4x4> stack = new List<Matrix4x4>();
        Matrix4x4 current = Matrix4x4.identity;

        /// <summary>会場を写すカメラの上に重ねる形で、表示用のカメラを作る。</summary>
        public static Ui Create(Transform parent, Camera baseCamera)
        {
            GameObject go = new GameObject("UI");
            go.transform.SetParent(parent, false);
            Ui ui = go.AddComponent<Ui>();
            ui.Setup(baseCamera, new Vector3(0f, -1000f, 0f), null);
            return ui;
        }

        /// <summary>画面には出さず、画像（target）に描くための層を作る。描いたあと Eye.Render() を呼ぶ。</summary>
        public static Ui CreateOffscreen(Transform parent, RenderTexture target)
        {
            GameObject go = new GameObject("UI (offscreen)");
            go.transform.SetParent(parent, false);
            Ui ui = go.AddComponent<Ui>();
            // 画面用の層と写り込み合わないよう、離れた別の場所に置く
            ui.Setup(null, new Vector3(6000f, -1000f, 0f), target);
            return ui;
        }

        void Setup(Camera baseCamera, Vector3 position, RenderTexture target)
        {
            // 会場から離れた場所に置く（会場とはレイヤーでも分けてある）
            transform.position = position;
            root = transform;
            block = new MaterialPropertyBlock();

            shapeMaterial = new Material(Look.FindShader("UiShape")) { name = "UI Shape" };
            fonts[(int)FontKind.Display] = LoadFont("BarlowCondensed-ExtraBold");
            fonts[(int)FontKind.Label] = LoadFont("BarlowCondensed-SemiBold");
            for (int i = 0; i < fonts.Length; i++)
            {
                textMaterials[i] = new Material(Look.FindShader("UiText")) { name = "UI Text " + (FontKind)i };
                textMaterials[i].mainTexture = fonts[i].material.mainTexture;
            }

            unitQuad = new Mesh { name = "UI Picture" };
            unitQuad.SetVertices(new[] { new Vector3(0f, 0f), new Vector3(1f, 0f), new Vector3(1f, -1f), new Vector3(0f, -1f) });
            unitQuad.SetUVs(0, new[] { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 0f) });
            unitQuad.SetUVs(1, new[] { Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero });   // 模様なし
            unitQuad.SetColors(new[] { Color.white, Color.white, Color.white, Color.white });
            unitQuad.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);

            GameObject cameraObject = new GameObject("UI Camera");
            cameraObject.transform.SetParent(transform, false);
            Eye = cameraObject.AddComponent<Camera>();
            Eye.orthographic = true;
            Eye.orthographicSize = Height * 0.5f;
            Eye.nearClipPlane = 0.1f;
            Eye.farClipPlane = 100f;
            Eye.cullingMask = 1 << Layer;
            Eye.clearFlags = CameraClearFlags.Depth;
            Eye.allowHDR = true;
            UniversalAdditionalCameraData data = Eye.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            if (target != null)
            {
                // 画像に描くとき：自分で Render() を呼ぶ
                Eye.clearFlags = CameraClearFlags.SolidColor;
                Eye.backgroundColor = Color.black;
                Eye.allowHDR = false;
                Eye.targetTexture = target;
                Eye.enabled = false;
            }
            else data.renderType = CameraRenderType.Overlay;

            baseEye = baseCamera;
            if (baseCamera != null)
            {
                baseCamera.cullingMask &= ~(1 << Layer);
                baseCamera.GetUniversalAdditionalCameraData().cameraStack.Add(Eye);
            }
        }

        static Font LoadFont(string fontName)
        {
            Font font = Resources.Load<Font>("Fonts/" + fontName);
            if (font == null)
            {
                Debug.LogWarning("Font not found: " + fontName + " (using the built-in font)");
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return font;
        }

        // ---- 1フレームの始めと終わり ----

        public void Begin()
        {
            // 描く先の大きさから横幅を決める（テストでは画像に描くので、画面の大きさと違うことがある）
            Camera source = baseEye != null ? baseEye : Eye;
            float pixelWidth = source.pixelWidth, pixelHeight = Mathf.Max(1, source.pixelHeight);
            Scale = pixelHeight / Height;
            Width = pixelWidth / Scale;
            // 重ねるカメラの縦横比は自動では合わないので、会場のカメラに合わせる
            Eye.aspect = pixelWidth / pixelHeight;
            Eye.transform.localPosition = new Vector3(Width * 0.5f, -Height * 0.5f, -10f);
            Shader.SetGlobalFloat(UiScaleId, Scale);

            order = 0;
            batchCount = 0;
            labelCount = 0;
            pictureCount = 0;
            stack.Clear();
            current = Matrix4x4.identity;
            vertices.Clear();
            colors.Clear();
            uvs.Clear();
            patterns.Clear();
            triangles.Clear();
        }

        public void End()
        {
            Flush();
            for (int i = batchCount; i < batches.Count; i++) batches[i].renderer.enabled = false;
            for (int i = labelCount; i < labels.Count; i++) labels[i].renderer.enabled = false;
            for (int i = pictureCount; i < pictures.Count; i++) pictures[i].renderer.enabled = false;
        }

        // ---- 回転・拡大 ----

        /// <summary>これ以降に描く物を、pivot を中心に回して拡大する。Pop で戻す。</summary>
        public void Push(Vector2 pivot, float degrees, float scale = 1f)
        {
            Push(pivot, degrees, new Vector2(scale, scale));
        }

        public void Push(Vector2 pivot, float degrees, Vector2 scale)
        {
            stack.Add(current);
            // 画面は下が正なので、時計回りを正にするため角度の符号はそのまま使う
            Matrix4x4 local = Matrix4x4.Translate(pivot) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, degrees)) *
                              Matrix4x4.Scale(new Vector3(scale.x, scale.y, 1f)) * Matrix4x4.Translate(-pivot);
            current = current * local;
        }

        /// <summary>これ以降に描く物を、ずらす。Pop で戻す。</summary>
        public void PushOffset(Vector2 offset)
        {
            stack.Add(current);
            current = current * Matrix4x4.Translate(offset);
        }

        public void Pop()
        {
            current = stack[stack.Count - 1];
            stack.RemoveAt(stack.Count - 1);
        }

        // 画面の座標（下が正）を、置く場所（上が正）に直す
        Vector3 Place(Vector2 p)
        {
            Vector3 q = current.MultiplyPoint3x4(new Vector3(p.x, p.y, 0f));
            return new Vector3(q.x, -q.y, 0f);
        }

        // ---- 図形 ----

        /// <summary>四角形。頂点は左上・右上・右下・左下の順。</summary>
        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color, Pattern pattern = Pattern.Solid, float size = 0f)
        {
            Quad(a, b, c, d, color, color, color, color, pattern, size);
        }

        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd,
            Pattern pattern = Pattern.Solid, float size = 0f)
        {
            int start = vertices.Count;
            vertices.Add(Place(a));
            vertices.Add(Place(b));
            vertices.Add(Place(c));
            vertices.Add(Place(d));
            colors.Add(Fix(ca));
            colors.Add(Fix(cb));
            colors.Add(Fix(cc));
            colors.Add(Fix(cd));
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(1f, 1f));
            uvs.Add(new Vector2(0f, 1f));
            Vector2 p = new Vector2((float)pattern, size);
            for (int i = 0; i < 4; i++) patterns.Add(p);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }

        public void Box(Rect rect, Color color, Pattern pattern = Pattern.Solid, float size = 0f)
        {
            Quad(new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMax, rect.yMin),
                new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMin, rect.yMax), color, pattern, size);
        }

        /// <summary>斜めの帯（平行四辺形）。rect は下の辺の位置で、上の辺が右へずれる。</summary>
        public void Slab(Rect rect, Color color, Pattern pattern = Pattern.Solid, float size = 0f, float slant = Slant)
        {
            float shift = rect.height * slant;
            Quad(new Vector2(rect.xMin + shift, rect.yMin), new Vector2(rect.xMax + shift, rect.yMin),
                new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMin, rect.yMax), color, pattern, size);
        }

        /// <summary>左右で色の違う斜めの帯。</summary>
        public void Slab(Rect rect, Color left, Color right, float slant = Slant)
        {
            float shift = rect.height * slant;
            Quad(new Vector2(rect.xMin + shift, rect.yMin), new Vector2(rect.xMax + shift, rect.yMin),
                new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMin, rect.yMax), left, right, right, left);
        }

        public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            Quad(a, b, c, c, color);
        }

        public void Line(Vector2 from, Vector2 to, float thickness, Color color)
        {
            Vector2 along = to - from;
            if (along.sqrMagnitude < 0.0001f) return;
            Vector2 side = new Vector2(-along.y, along.x).normalized * (thickness * 0.5f);
            Quad(from - side, to - side, to + side, from + side, color);
        }

        public void Disc(Vector2 center, float radius, Color color)
        {
            Box(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f), color, Pattern.Disc);
        }

        /// <summary>輪。thickness は半径に対する太さの割合（0〜1）。</summary>
        public void Ring(Vector2 center, float radius, float thickness, Color color)
        {
            Box(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f), color, Pattern.Ring, thickness * 100f);
        }

        // メッシュの頂点に入れた色は、そのままの数値でシェーダーに届く。
        // プロジェクトの色の扱い（リニア）に合わせて直しておかないと、黒が灰色に、黄色が薄く見える。
        static Color Fix(Color color)
        {
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
        }

        void Flush()
        {
            if (vertices.Count == 0) return;
            if (batchCount == batches.Count)
            {
                GameObject go = new GameObject("Shapes") { layer = Layer };
                go.transform.SetParent(root, false);
                Mesh mesh = new Mesh { name = "UI Shapes" };
                mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = shapeMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                batches.Add(new Batch { renderer = renderer, mesh = mesh });
            }
            Batch batch = batches[batchCount++];
            batch.mesh.Clear();
            batch.mesh.SetVertices(vertices);
            batch.mesh.SetColors(colors);
            batch.mesh.SetUVs(0, uvs);
            batch.mesh.SetUVs(1, patterns);
            batch.mesh.SetTriangles(triangles, 0);
            // 画面の外へ出たと誤って判定されないよう、十分に大きい範囲にしておく
            batch.mesh.bounds = new Bounds(new Vector3(Width * 0.5f, -Height * 0.5f, 0f), new Vector3(8000f, 8000f, 10f));
            batch.renderer.sortingOrder = order++;
            batch.renderer.enabled = true;

            vertices.Clear();
            colors.Clear();
            uvs.Clear();
            patterns.Clear();
            triangles.Clear();
        }

        // ---- 文字 ----

        /// <summary>
        /// 文字を置く。size は文字の大きさ（720基準）。anchor は (x, y) が文字のどこに当たるか。
        /// skew は傾き（既定は見出しの傾き）。
        /// </summary>
        public void Text(string content, float x, float y, float size, Color color, TextAnchor anchor = TextAnchor.UpperLeft,
            FontKind kind = FontKind.Display, float skew = Slant)
        {
            if (string.IsNullOrEmpty(content) || color.a <= 0.001f) return;
            Flush();
            if (labelCount == labels.Count)
            {
                GameObject go = new GameObject("Text") { layer = Layer };
                go.transform.SetParent(root, false);
                TextMesh mesh = go.AddComponent<TextMesh>();
                MeshRenderer created = go.GetComponent<MeshRenderer>();
                if (created == null) created = go.AddComponent<MeshRenderer>();
                created.shadowCastingMode = ShadowCastingMode.Off;
                created.receiveShadows = false;
                labels.Add(new Label { text = mesh, renderer = created });
            }
            Label label = labels[labelCount++];
            TextMesh text = label.text;

            // 重ねがけの回転と拡大を、文字の向きと大きさに移す
            Vector3 position = Place(new Vector2(x, y));
            Vector3 right = current.MultiplyVector(Vector3.right);
            float scale = right.magnitude;
            float degrees = Mathf.Atan2(right.y, right.x) * Mathf.Rad2Deg;

            // にじまないよう、画面上の大きさに合わせたピクセル数で文字を作る
            float drawn = size * scale;
            int pixels = Mathf.Clamp(Mathf.RoundToInt(drawn * Scale * 0.5f) * 2, 10, 280);
            Font font = fonts[(int)kind];
            if (text.font != font) text.font = font;
            if (text.fontSize != pixels) text.fontSize = pixels;
            float characterSize = drawn / (pixels * 0.1f);
            if (!Mathf.Approximately(text.characterSize, characterSize)) text.characterSize = characterSize;
            if (text.anchor != anchor) text.anchor = anchor;
            TextAlignment alignment = AlignmentOf(anchor);
            if (text.alignment != alignment) text.alignment = alignment;
            Color fixedColor = Fix(color);
            if (text.color != fixedColor) text.color = fixedColor;
            if (text.text != content) text.text = content;

            text.transform.localPosition = position;
            text.transform.localRotation = Quaternion.Euler(0f, 0f, -degrees);

            MeshRenderer renderer = label.renderer;
            Material material = textMaterials[(int)kind];
            if (renderer.sharedMaterial != material) renderer.sharedMaterial = material;
            if (label.skew != skew)
            {
                label.skew = skew;
                block.SetFloat(SkewId, skew);
                renderer.SetPropertyBlock(block);
            }
            renderer.sortingOrder = order++;
            renderer.enabled = true;
        }

        /// <summary>ずらした濃い色の影をつけた文字。</summary>
        public void TextShadow(string content, float x, float y, float size, Color color, Color shadow, TextAnchor anchor = TextAnchor.UpperLeft,
            FontKind kind = FontKind.Display, float skew = Slant, float offset = -1f)
        {
            if (offset < 0f) offset = Mathf.Max(1.5f, size * 0.06f);
            shadow.a *= color.a;
            Text(content, x + offset, y + offset, size, shadow, anchor, kind, skew);
            Text(content, x, y, size, color, anchor, kind, skew);
        }

        /// <summary>文字の横幅（720基準）。</summary>
        public float Measure(string content, float size, FontKind kind = FontKind.Display)
        {
            if (string.IsNullOrEmpty(content)) return 0f;
            const int Reference = 64;
            Font font = fonts[(int)kind];
            font.RequestCharactersInTexture(content, Reference);
            float width = 0f;
            foreach (char c in content)
            {
                if (font.GetCharacterInfo(c, out CharacterInfo info, Reference)) width += info.advance;
            }
            return width * size / Reference;
        }

        static TextAlignment AlignmentOf(TextAnchor anchor)
        {
            switch (anchor)
            {
                case TextAnchor.UpperCenter:
                case TextAnchor.MiddleCenter:
                case TextAnchor.LowerCenter:
                    return TextAlignment.Center;
                case TextAnchor.UpperRight:
                case TextAnchor.MiddleRight:
                case TextAnchor.LowerRight:
                    return TextAlignment.Right;
                default:
                    return TextAlignment.Left;
            }
        }

        // ---- 画像 ----

        public void Image(Rect rect, Texture texture)
        {
            if (texture == null) return;
            Flush();
            if (pictureCount == pictures.Count)
            {
                GameObject go = new GameObject("Picture") { layer = Layer };
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = unitQuad;
                MeshRenderer created = go.AddComponent<MeshRenderer>();
                Material material = new Material(shapeMaterial) { name = "UI Picture" };
                created.sharedMaterial = material;
                created.shadowCastingMode = ShadowCastingMode.Off;
                created.receiveShadows = false;
                pictures.Add(new Picture { renderer = created, material = material });
            }
            Picture picture = pictures[pictureCount++];
            if (picture.material.mainTexture != texture) picture.material.mainTexture = texture;
            Vector3 position = Place(new Vector2(rect.xMin, rect.yMin));
            Vector3 right = current.MultiplyVector(Vector3.right);
            float scale = right.magnitude;
            float degrees = Mathf.Atan2(right.y, right.x) * Mathf.Rad2Deg;
            Transform t = picture.renderer.transform;
            t.localPosition = position;
            t.localRotation = Quaternion.Euler(0f, 0f, -degrees);
            t.localScale = new Vector3(rect.width * scale, rect.height * scale, 1f);
            picture.renderer.sortingOrder = order++;
            picture.renderer.enabled = true;
        }

        void OnDestroy()
        {
            foreach (Batch batch in batches) Destroy(batch.mesh);
            foreach (Picture picture in pictures) Destroy(picture.material);
            if (unitQuad != null) Destroy(unitQuad);
            if (shapeMaterial != null) Destroy(shapeMaterial);
            foreach (Material material in textMaterials)
            {
                if (material != null) Destroy(material);
            }
        }
    }
}
