using System.Collections.Generic;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// ぶつかった瞬間と、こぼれた飲み物の演出。
    /// 床に広がる輪、光のはじけ、飛び散る火花、弧を描いて飛ぶしずく、床に落ちて広がる跡をまとめて動かす。
    /// しずくは物理を使わず自分で放物線を計算し、床に着いたら転がらずに跡になる（液体に見せるため）。
    /// 時間はゲームの時間で進めるので、ぶつかった直後のスローの間はゆっくり見える。
    /// </summary>
    public class Impact : MonoBehaviour
    {
        enum Kind { Ring, Flash, Spark, Drop, Splat }

        class Piece
        {
            public Kind kind;
            public Transform body;
            public Renderer renderer;
            public Color color;
            public Vector3 speed;
            public float age, life, size, spin;
        }

        const float FloorY = 0.02f;
        static readonly int ColorId = Shader.PropertyToID("_Color");

        readonly List<Piece> pieces = new List<Piece>();
        MaterialPropertyBlock block;
        Material ringMaterial, flashMaterial, sparkMaterial, splatMaterial;
        Transform eye;
        int splatCount;

        /// <summary>いま動いている部品の数（自動テスト用）。</summary>
        public int Count => pieces.Count;
        /// <summary>これまでに床にできた跡の数（自動テスト用）。</summary>
        public int Splats => splatCount;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            ringMaterial = Look.Additive(Color.white, 1f);
            flashMaterial = Look.Additive(Color.white, 1f, 1.2f);
            sparkMaterial = Look.Glow(new Color(1f, 0.92f, 0.6f), 2.4f);
            splatMaterial = Look.Additive(Color.white, 1f);
        }

        /// <summary>ぶつかった瞬間の演出。at は当たった場所、normal ははじかれる向き、strength は 0〜1。</summary>
        public void Crash(Vector3 at, Vector3 normal, float strength)
        {
            strength = Mathf.Clamp01(strength);
            Vector3 hit = new Vector3(at.x, 0.9f, at.z) - normal * 0.3f;

            // 床を走る輪（2重）
            AddRing(at, Color.Lerp(Look.Cyan, Color.white, 0.5f), 3.2f + 2.2f * strength, 0.42f, 2.4f);
            AddRing(at, Look.Pink, 2f + 1.4f * strength, 0.3f, 1.6f);

            // 当たった場所で、光が一瞬ふくらむ
            Piece flash = Add(Kind.Flash, Look.Shape("Impact Flash", transform, Look.SoftDisc, flashMaterial, hit), Color.white, 0.2f);
            // 転ぶ姿を隠さない大きさにとどめる
            flash.size = 0.8f + 0.7f * strength;

            // 火花：はじかれる向きを中心に散る
            int sparks = 8 + Mathf.RoundToInt(10f * strength);
            for (int i = 0; i < sparks; i++)
            {
                Vector3 dir = (normal * 0.7f + Random.onUnitSphere).normalized;
                if (dir.y < -0.1f) dir.y = -dir.y;
                GameObject streak = Look.Shape("Impact Spark", transform, Look.PrimitiveMesh(PrimitiveType.Cube), sparkMaterial, hit);
                Piece spark = Add(Kind.Spark, streak, Color.white, Random.Range(0.25f, 0.45f));
                spark.speed = dir * Random.Range(5f, 11f);
                spark.size = Random.Range(0.03f, 0.05f);
            }
        }

        /// <summary>
        /// 飲み物が飛び散る。from はグラスのあった場所、travel は進んでいた向き、amount は 0〜1（こぼれた量）。
        /// </summary>
        public void Splash(Vector3 from, Vector3 travel, float amount, Color first, Color second)
        {
            amount = Mathf.Clamp01(amount);
            travel.y = 0f;
            travel = travel.sqrMagnitude > 0.001f ? travel.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, travel);

            // 大きなかたまり：前へ弧を描いて飛び、大きな跡になる
            int blobs = 3 + Mathf.RoundToInt(4f * amount);
            for (int i = 0; i < blobs; i++)
            {
                Vector3 speed = travel * Random.Range(2.5f, 5.5f) + side * Random.Range(-1.6f, 1.6f) + Vector3.up * Random.Range(2.5f, 4.8f);
                AddDrop(from + Random.insideUnitSphere * 0.06f, speed, Random.Range(0.13f, 0.2f), i % 2 == 0 ? first : second);
            }
            // 細かいしずく：全方向に、王冠のように広がる
            int drops = 14 + Mathf.RoundToInt(22f * amount);
            for (int i = 0; i < drops; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector3 around = (travel * Mathf.Cos(angle) + side * Mathf.Sin(angle)) * Random.Range(0.8f, 3.2f);
                Vector3 speed = around + travel * Random.Range(0.5f, 3f) + Vector3.up * Random.Range(2.2f, 6.2f);
                AddDrop(from + Random.insideUnitSphere * 0.05f, speed, Random.Range(0.04f, 0.085f), i % 2 == 0 ? second : first);
            }
            // 足元にも、すぐに跡を1つ
            AddSplat(new Vector3(from.x, 0f, from.z) + travel * 0.5f, 0.5f + 0.5f * amount, first);
        }

        void AddRing(Vector3 at, Color color, float radius, float life, float intensity)
        {
            GameObject ring = Look.Shape("Impact Ring", transform, Look.Ring(0.88f), ringMaterial, new Vector3(at.x, FloorY + 0.01f, at.z));
            Piece piece = Add(Kind.Ring, ring, color * intensity, life);
            piece.size = radius;
        }

        void AddDrop(Vector3 at, Vector3 speed, float size, Color color)
        {
            GameObject drop = Look.Shape("Splash Drop", transform, Look.PrimitiveMesh(PrimitiveType.Sphere), Look.Glow(color, 1.8f), at);
            Piece piece = Add(Kind.Drop, drop, color, 4f);
            piece.speed = speed;
            piece.size = size;
        }

        void AddSplat(Vector3 at, float radius, Color color)
        {
            splatCount++;
            // 重なってもちらつかないよう、1つずつ高さをわずかに変える
            float y = FloorY + (splatCount % 40) * 0.0004f;
            GameObject splat = Look.Shape("Splat", transform, Look.SoftDisc, splatMaterial, new Vector3(at.x, y, at.z));
            splat.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            Piece piece = Add(Kind.Splat, splat, color * 0.85f, Random.Range(8f, 11f));
            piece.size = radius;
            piece.spin = Random.Range(0.72f, 1f);
        }

        Piece Add(Kind kind, GameObject thing, Color color, float life)
        {
            Piece piece = new Piece { kind = kind, body = thing.transform, renderer = thing.GetComponent<Renderer>(), color = color, life = life };
            thing.transform.localScale = Vector3.zero;
            pieces.Add(piece);
            return piece;
        }

        void Tint(Piece piece, float alpha)
        {
            // 色を足す材質なので、暗くすると透けて見える
            block.SetColor(ColorId, piece.color * Mathf.Max(0f, alpha));
            piece.renderer.SetPropertyBlock(block);
        }

        static float EaseOut(float t)
        {
            t = 1f - Mathf.Clamp01(t);
            return 1f - t * t * t;
        }

        // 行きすぎてから戻る（ぷるんとした広がり方）
        static float Overshoot(float t)
        {
            t = Mathf.Clamp01(t) - 1f;
            return 1f + t * t * (2.7f * t + 1.7f);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (eye == null && Camera.main != null) eye = Camera.main.transform;

            for (int i = pieces.Count - 1; i >= 0; i--)
            {
                Piece piece = pieces[i];
                piece.age += dt;
                float t = piece.age / piece.life;
                if (t >= 1f || piece.body == null)
                {
                    if (piece.body != null) Destroy(piece.body.gameObject);
                    pieces.RemoveAt(i);
                    continue;
                }

                switch (piece.kind)
                {
                    case Kind.Ring:
                    {
                        float radius = Mathf.Lerp(0.3f, piece.size, EaseOut(t));
                        piece.body.localScale = new Vector3(radius, 1f, radius);
                        Tint(piece, (1f - t) * (1f - t));
                        break;
                    }
                    case Kind.Flash:
                    {
                        float radius = piece.size * EaseOut(t * 3f);
                        piece.body.localScale = new Vector3(radius, 1f, radius);
                        if (eye != null) piece.body.rotation = Quaternion.FromToRotation(Vector3.up, (eye.position - piece.body.position).normalized);
                        Tint(piece, 1.3f * (1f - t) * (1f - t));
                        break;
                    }
                    case Kind.Spark:
                    {
                        piece.speed += Physics.gravity * (0.6f * dt);
                        piece.body.position += piece.speed * dt;
                        float length = piece.speed.magnitude * 0.05f;
                        piece.body.rotation = Quaternion.LookRotation(piece.speed);
                        piece.body.localScale = new Vector3(piece.size, piece.size, length) * (1f - t);
                        break;
                    }
                    case Kind.Drop:
                    {
                        piece.speed += Physics.gravity * dt;
                        Vector3 p = piece.body.position + piece.speed * dt;
                        if (p.y <= FloorY + piece.size * 0.3f && piece.speed.y < 0f)
                        {
                            // 床に落ちた：転がらずに、跡になって広がる
                            AddSplat(p, piece.size * Random.Range(2.6f, 3.8f), piece.color);
                            Destroy(piece.body.gameObject);
                            pieces.RemoveAt(i);
                            continue;
                        }
                        piece.body.position = p;
                        // 進む向きに引きのばして、液体のしずくらしくする
                        float stretch = 1f + Mathf.Min(1.6f, piece.speed.magnitude * 0.09f);
                        piece.body.rotation = Quaternion.LookRotation(piece.speed);
                        piece.body.localScale = new Vector3(piece.size / Mathf.Sqrt(stretch), piece.size / Mathf.Sqrt(stretch), piece.size * stretch);
                        break;
                    }
                    case Kind.Splat:
                    {
                        float radius = piece.size * Overshoot(piece.age / 0.22f);
                        piece.body.localScale = new Vector3(radius, 1f, radius * piece.spin);
                        float fade = Mathf.Clamp01((piece.life - piece.age) / 2.5f);
                        Tint(piece, fade);
                        break;
                    }
                }
            }
        }

        /// <summary>残っている演出をすべて消す（回の始まり）。</summary>
        public void Clear()
        {
            foreach (Piece piece in pieces)
            {
                if (piece.body != null) Destroy(piece.body.gameObject);
            }
            pieces.Clear();
        }
    }
}
