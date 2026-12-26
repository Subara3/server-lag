using System;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// 係が運ぶお盆と、その上のグラス。
    /// お盆は手の位置をばねで追い、グラスはお盆の上で滑って傾き、中身は加速に合わせて波打つ。
    /// どれも見た目だけで、残りの量（Game.Drink）は変えない。
    /// </summary>
    public class DrinkTray : MonoBehaviour
    {
        /// <summary>飲み物の色。底がピンク、上が水色。</summary>
        public static readonly Color Bottom = Look.Pink;
        public static readonly Color Top = Look.Cyan;

        const float TrayRadius = 0.3f;
        const float TrayThickness = 0.018f;
        const float GlassHeight = 0.42f;
        const float GlassRadius = 0.1f;
        const float LiquidRadius = GlassRadius * 0.86f;
        const float Floor = 0.012f;
        const int Segments = 20;

        // お盆が手を追うばね
        const float Stiffness = 260f;
        const float Damping = 22f;
        // 手からこれ以上は離れない（急に動いても、腕が伸びきって見えないように）
        const float MaxLag = 0.16f;

        static Material liquidMaterial;

        static readonly int ColorAId = Shader.PropertyToID("_ColorA");

        static readonly int ColorBId = Shader.PropertyToID("_ColorB");

        /// <summary>手が支える場所（お盆の裏の中心）。</summary>
        public Transform Grip { get; private set; }

        Transform anchor;
        Func<float> fill;
        Transform glass;
        Mesh liquidMesh;
        MeshRenderer liquidRenderer;
        Transform[] ice;
        Vector2[] icePlace;
        Light glow;

        readonly Vector3[] vertices = new Vector3[(Segments + 1) * 3 + 1];
        readonly Vector2[] uvs = new Vector2[(Segments + 1) * 3 + 1];

        Vector3 position, velocity, felt, lastTarget;
        float yaw;
        Vector2 slosh, sloshVelocity, rock, rockVelocity, slide, slideVelocity;
        float dripWait;
        bool held = true;

        /// <summary>お盆が手の上にあるか（転んで飛んでいるあいだは false）。</summary>
        public bool Held => held;

        static Material LiquidMaterial
        {
            get
            {
                if (liquidMaterial == null)
                {
                    liquidMaterial = new Material(Look.FindShader("Drink")) { name = "Drink" };
                    liquidMaterial.SetColor(ColorAId, Bottom * 1.25f);
                    liquidMaterial.SetColor(ColorBId, Top * 1.3f);
                }
                return liquidMaterial;
            }
        }

        /// <param name="owner">持ち主。お盆はこの下に置く（位置は毎フレーム自分で決める）。</param>
        /// <param name="follow">お盆を構える場所。</param>
        /// <param name="amount">残りの量（0〜1）を返す関数。</param>
        public static DrinkTray Create(Transform owner, Transform follow, Func<float> amount)
        {
            GameObject root = new GameObject("Drink Tray");
            root.transform.SetParent(owner, false);
            DrinkTray tray = root.AddComponent<DrinkTray>();
            tray.anchor = follow;
            tray.fill = amount;
            tray.Build();
            tray.Snap();
            return tray;
        }

        void Build()
        {
            GrayBox.Cylinder("Tray", transform, new Vector3(0f, -TrayThickness * 0.5f, 0f), new Vector3(TrayRadius * 2f, TrayThickness, TrayRadius * 2f),
                Look.Lit(new Color(0.16f, 0.17f, 0.22f), 0.85f, 0.7f), false);
            Look.Shape("Tray Rim", transform, Look.Ring(0.9f), Look.Glow(Look.StaffOrange, 1.8f), new Vector3(0f, 0.002f, 0f))
                .transform.localScale = new Vector3(TrayRadius, 1f, TrayRadius);

            Grip = new GameObject("Grip").transform;
            Grip.SetParent(transform, false);
            // 手首が来る場所。手のひらの真ん中がお盆の中心の真下に来るよう、指先の向き（右うしろ）の逆へずらす
            Grip.localPosition = new Vector3(-0.068f, -TrayThickness - 0.035f, 0.051f);

            glass = BuildGlass(transform, true, out liquidMesh, out liquidRenderer);

            // 氷。水面に浮かべる
            Material iceMaterial = Look.Glow(new Color(0.85f, 0.97f, 1f), 1.1f);
            icePlace = new[] { new Vector2(0.034f, 0.018f), new Vector2(-0.03f, 0.028f), new Vector2(-0.006f, -0.04f) };
            ice = new Transform[icePlace.Length];
            for (int i = 0; i < ice.Length; i++)
            {
                ice[i] = GrayBox.Box("Ice", glass, Vector3.zero, Vector3.one * 0.042f, iceMaterial, false).transform;
                ice[i].localRotation = Quaternion.Euler(20f + i * 35f, i * 50f, 15f * i);
            }

            // 飲み物の色の明かり。係の体と足元を照らす
            glow = new GameObject("Drink Light").AddComponent<Light>();
            glow.transform.SetParent(glass, false);
            glow.transform.localPosition = new Vector3(0f, GlassHeight * 0.5f, 0f);
            glow.type = LightType.Point;
            glow.color = Color.Lerp(Bottom, Top, 0.55f);
            glow.range = 2.6f;
            glow.shadows = LightShadows.None;
        }

        /// <summary>グラス1つ（外側、縁、底、中身）を作る。garnish が true なら、飾りの果物とストローも付ける。</summary>
        static Transform BuildGlass(Transform parent, bool garnish, out Mesh mesh, out MeshRenderer renderer)
        {
            Transform root = new GameObject("Glass").transform;
            root.SetParent(parent, false);

            GameObject shell = Look.Shape("Shell", root, Look.PrimitiveMesh(PrimitiveType.Cylinder), Look.Additive(new Color(0.7f, 0.88f, 1f), 0.07f), new Vector3(0f, GlassHeight * 0.5f, 0f));
            shell.transform.localScale = new Vector3(GlassRadius * 2f, GlassHeight * 0.5f, GlassRadius * 2f);
            Look.Shape("Rim", root, Look.Ring(0.86f, 32), Look.Glow(Color.white, 1.5f), new Vector3(0f, GlassHeight, 0f))
                .transform.localScale = new Vector3(GlassRadius, 1f, GlassRadius);
            GrayBox.Cylinder("Base", root, new Vector3(0f, Floor * 0.5f, 0f), new Vector3(GlassRadius * 1.9f, Floor, GlassRadius * 1.9f), Look.Glow(new Color(0.75f, 0.9f, 1f), 0.45f), false);

            mesh = NewLiquidMesh();
            GameObject liquid = Look.Shape("Liquid", root, mesh, LiquidMaterial, Vector3.zero);
            renderer = liquid.GetComponent<MeshRenderer>();

            if (garnish)
            {
                // 縁に差した柑橘の輪切りと、ストロー
                Transform slice = GrayBox.Cylinder("Citrus", root, new Vector3(GlassRadius * 0.95f, GlassHeight + 0.012f, 0f), new Vector3(0.11f, 0.01f, 0.11f), Look.Glow(new Color(1f, 0.88f, 0.22f), 1.4f), false).transform;
                slice.localRotation = Quaternion.Euler(90f, 20f, 0f);
                Transform straw = GrayBox.Cylinder("Straw", root, new Vector3(-0.03f, GlassHeight * 0.62f, 0.016f), new Vector3(0.016f, GlassHeight * 1.15f, 0.016f), Look.Glow(Look.Paper, 1.2f), false).transform;
                straw.localRotation = Quaternion.Euler(0f, 0f, 9f);
            }
            return root;
        }

        /// <summary>机に置いたあとの、動かないグラス。scale で大きさを決める。</summary>
        public static GameObject BuildServed(Transform parent, Vector3 localPosition, float scale)
        {
            Transform served = BuildGlass(parent, false, out Mesh mesh, out MeshRenderer _);
            served.name = "Served Drink";
            served.localPosition = localPosition;
            served.localScale = Vector3.one * scale;
            Vector3[] v = new Vector3[(Segments + 1) * 3 + 1];
            Vector2[] uv = new Vector2[v.Length];
            ShapeLiquid(v, uv, 0.82f, Vector2.zero, out float _, out Vector3 _);
            mesh.vertices = v;
            mesh.uv = uv;
            return served.gameObject;
        }

        static Mesh NewLiquidMesh()
        {
            int ring = Segments + 1;
            int[] triangles = new int[Segments * 9];
            for (int i = 0; i < Segments; i++)
            {
                int t = i * 9;
                // 側面（底の輪 → 上の輪）
                triangles[t] = i;
                triangles[t + 1] = ring + i;
                triangles[t + 2] = i + 1;
                triangles[t + 3] = i + 1;
                triangles[t + 4] = ring + i;
                triangles[t + 5] = ring + i + 1;
                // 水面（外の輪 → 中心）
                triangles[t + 6] = ring * 2 + i;
                triangles[t + 7] = ring * 3;
                triangles[t + 8] = ring * 2 + i + 1;
            }
            Mesh mesh = new Mesh { name = "Liquid" };
            mesh.MarkDynamic();
            mesh.vertices = new Vector3[ring * 3 + 1];
            mesh.uv = new Vector2[ring * 3 + 1];
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(new Vector3(0f, GlassHeight * 0.5f, 0f), new Vector3(GlassRadius * 2f, GlassHeight, GlassRadius * 2f));
            return mesh;
        }

        /// <summary>
        /// 中身の形を決める。amount は残りの量（0〜1）、slope は水面の傾き（1m進むと何m上がるか）。
        /// level に水面の中心の高さ、spill に「縁を越えた場所」（越えていなければ zero）を返す。
        /// </summary>
        static void ShapeLiquid(Vector3[] v, Vector2[] uv, float amount, Vector2 slope, out float level, out Vector3 spill)
        {
            int ring = Segments + 1;
            float top = GlassHeight * 0.97f;
            level = Mathf.Lerp(Floor, GlassHeight * 0.9f, Mathf.Clamp01(amount));
            spill = Vector3.zero;
            float worst = top;
            for (int i = 0; i < ring; i++)
            {
                float angle = i / (float)Segments * Mathf.PI * 2f;
                float x = Mathf.Cos(angle) * LiquidRadius, z = Mathf.Sin(angle) * LiquidRadius;
                float raw = level + slope.x * x + slope.y * z;
                if (raw > worst)
                {
                    worst = raw;
                    spill = new Vector3(x, GlassHeight, z);
                }
                float h = Mathf.Clamp(raw, Floor, top);
                v[i] = new Vector3(x, Floor, z);
                v[ring + i] = v[ring * 2 + i] = new Vector3(x, h, z);
                uv[i] = new Vector2(0f, Floor / GlassHeight);
                uv[ring + i] = new Vector2(0f, h / GlassHeight);
                uv[ring * 2 + i] = new Vector2(1f, h / GlassHeight);
            }
            v[ring * 3] = new Vector3(0f, level, 0f);
            uv[ring * 3] = new Vector2(1f, level / GlassHeight);
        }

        /// <summary>お盆を持つ／手放す。手放している間は見えない。</summary>
        public void SetHeld(bool value)
        {
            held = value;
            gameObject.SetActive(value);
            if (value) Snap();
        }

        /// <summary>揺れを止めて、構える場所へ戻す。</summary>
        public void Snap()
        {
            position = lastTarget = anchor.position;
            velocity = felt = Vector3.zero;
            yaw = anchor.eulerAngles.y;
            slosh = sloshVelocity = rock = rockVelocity = slide = slideVelocity = Vector2.zero;
            Apply(Mathf.Clamp01(fill()), 0f);
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (!held || dt <= 0f) return;

            // 置き直しなどで離れすぎたら、追いかけずに戻す
            Vector3 target = anchor.position;
            if ((target - position).sqrMagnitude > 2.25f)
            {
                Snap();
                return;
            }

            // 手と同じ速さで動いている間は遅れない。速さや向きが変わったときだけ、遅れて揺れる
            Vector3 handVelocity = (target - lastTarget) / dt;
            lastTarget = target;
            Vector3 acceleration = (target - position) * Stiffness - (velocity - handVelocity) * Damping;
            velocity += acceleration * dt;
            position += velocity * dt;
            Vector3 lag = position - target;
            if (lag.sqrMagnitude > MaxLag * MaxLag) position = target + lag.normalized * MaxLag;
            felt = Vector3.Lerp(felt, acceleration, 1f - Mathf.Exp(-20f * dt));
            yaw = Mathf.LerpAngle(yaw, anchor.eulerAngles.y, 1f - Mathf.Exp(-14f * dt));

            // お盆から見た加速（x が右、y が前）。上の物は、その逆へ振られる
            Vector3 local = Quaternion.Euler(0f, -yaw, 0f) * felt;
            Vector2 push = -new Vector2(local.x, local.z);

            Spring(ref slosh, ref sloshVelocity, Vector2.ClampMagnitude(push / 26f, 0.9f), 15f, 0.14f, dt);
            Spring(ref rock, ref rockVelocity, Vector2.ClampMagnitude(push * 0.55f, 13f), 11f, 0.35f, dt);
            Spring(ref slide, ref slideVelocity, Vector2.ClampMagnitude(push * 0.0022f, 0.05f), 9f, 0.5f, dt);
            slosh = Vector2.ClampMagnitude(slosh, 1.1f);

            Apply(Mathf.Clamp01(fill()), dt);
        }

        // 目標へ向かって揺れながら近づく（frequency は揺れの速さ、damping は収まりやすさ）
        static void Spring(ref Vector2 value, ref Vector2 speed, Vector2 goal, float frequency, float damping, float dt)
        {
            speed += ((goal - value) * (frequency * frequency) - speed * (2f * damping * frequency)) * dt;
            value += speed * dt;
        }

        // v の向きへ、v の大きさ（度）だけ倒す回転
        static Quaternion Lean(Vector2 v)
        {
            float angle = v.magnitude;
            return angle < 0.0001f ? Quaternion.identity : Quaternion.AngleAxis(angle, new Vector3(v.y, 0f, -v.x) / angle);
        }

        void Apply(float amount, float dt)
        {
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f) * Lean(rock * 0.3f));
            glass.localPosition = new Vector3(slide.x, 0f, slide.y);
            glass.localRotation = Lean(rock);

            // グラスが傾いた分だけ、グラスから見た水面も傾く。止まっていても少しだけ揺らす
            float time = Time.time;
            Vector2 slope = slosh + rock * Mathf.Deg2Rad + new Vector2(Mathf.Sin(time * 2.3f), Mathf.Cos(time * 1.9f)) * 0.03f;
            ShapeLiquid(vertices, uvs, amount, slope, out float level, out Vector3 spill);
            liquidMesh.vertices = vertices;
            liquidMesh.uv = uvs;
            liquidRenderer.enabled = amount > 0.001f;

            for (int i = 0; i < ice.Length; i++)
            {
                Vector2 p = icePlace[i];
                float y = Mathf.Clamp(level + slope.x * p.x + slope.y * p.y, Floor + 0.015f, GlassHeight * 0.95f);
                ice[i].localPosition = new Vector3(p.x, y - 0.006f, p.y);
                ice[i].gameObject.SetActive(amount > 0.05f);
            }
            glow.intensity = 1.5f * Mathf.Lerp(0.25f, 1f, amount);

            // 縁を越えた分は、しずくになって飛ぶ（見た目だけ）
            dripWait -= dt;
            if (dt > 0f && amount > 0.02f && spill != Vector3.zero && dripWait <= 0f)
            {
                dripWait = 0.09f;
                Vector3 outward = glass.TransformDirection(new Vector3(spill.x, 0f, spill.z).normalized);
                Droplet.Spawn(glass.TransformPoint(spill), velocity * 0.6f + outward * 0.9f + Vector3.up * 0.7f, UnityEngine.Random.value < 0.5f ? Bottom : Top);
            }
        }

        /// <summary>
        /// ぶつかったとき：お盆・グラス・氷・中身を前へ放り出す。見た目だけで、数秒で消える。
        /// travel は進んでいた向き。spilled が true なら氷も飛ばす（中身のしずくと床の跡は Impact が出す）。
        /// </summary>
        public void Throw(Vector3 travel, bool spilled)
        {
            Vector3 origin = transform.position;

            GameObject tray = GrayBox.Cylinder("Flying Tray", null, origin, new Vector3(TrayRadius * 2f, TrayThickness, TrayRadius * 2f), Look.Lit(new Color(0.16f, 0.17f, 0.22f), 0.85f, 0.7f));
            Fling(tray, 0.4f, travel * 3f + Vector3.up * 4f, 9f, 3f);

            GameObject cup = GrayBox.Cylinder("Flying Glass", null, origin + Vector3.up * (GlassHeight * 0.5f), new Vector3(GlassRadius * 2f, GlassHeight, GlassRadius * 2f), Look.Additive(new Color(0.7f, 0.88f, 1f), 0.4f));
            Fling(cup, 0.2f, travel * 4f + Vector3.up * 5f, 12f, 3f);

            if (!spilled) return;

            Material iceMaterial = Look.Glow(new Color(0.85f, 0.97f, 1f), 1.1f);
            for (int i = 0; i < 3; i++)
            {
                GameObject cube = GrayBox.Box("Flying Ice", null, origin + Vector3.up * 0.2f + UnityEngine.Random.insideUnitSphere * 0.05f, Vector3.one * 0.035f, iceMaterial);
                Fling(cube, 0.02f, travel * UnityEngine.Random.Range(3f, 6f) + Vector3.up * UnityEngine.Random.Range(3f, 5f), 14f, 3f);
            }
        }

        static void Fling(GameObject thing, float mass, Vector3 speed, float spin, float life)
        {
            Rigidbody body = thing.AddComponent<Rigidbody>();
            body.mass = mass;
            body.linearVelocity = speed + UnityEngine.Random.insideUnitSphere;
            body.angularVelocity = UnityEngine.Random.insideUnitSphere * spin;
            Destroy(thing, life);
        }

        /// <summary>グラスの縁からこぼれた小さなしずく。床に落ちると、小さな跡になって消える。</summary>
        public class Droplet : MonoBehaviour
        {
            Vector3 speed;
            float life = -1f;

            public static void Spawn(Vector3 at, Vector3 initial, Color color)
            {
                GameObject drop = GrayBox.Sphere("Droplet", null, at, Vector3.one * 0.035f, Look.Glow(color, 1.8f), false);
                drop.AddComponent<Droplet>().speed = initial;
            }

            void Update()
            {
                float dt = Time.deltaTime;
                if (life < 0f)
                {
                    speed += Physics.gravity * dt;
                    Vector3 p = transform.position + speed * dt;
                    if (p.y <= 0.03f)
                    {
                        // 床に落ちた：平たい跡にする
                        p.y = 0.025f;
                        life = 1.4f;
                    }
                    transform.position = p;
                    return;
                }
                life -= dt;
                float size = 0.11f * Mathf.Clamp01(life / 0.6f);
                transform.localScale = new Vector3(size, 0.004f, size);
                if (life <= 0f) Destroy(gameObject);
            }
        }
    }
}
