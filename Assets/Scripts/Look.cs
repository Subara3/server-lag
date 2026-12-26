using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PingGame
{
    /// <summary>
    /// 会場の見た目をそろえる道具：色、マテリアル、光る形のメッシュ、会場内の文字、照明と画面効果。
    /// 絵や3Dモデルのファイルは使わず、すべて実行時に作る。
    /// </summary>
    public static class Look
    {
        public static readonly Color Night = new Color(0.010f, 0.016f, 0.040f);
        public static readonly Color FloorColor = new Color(0.035f, 0.042f, 0.070f);
        public static readonly Color GroundColor = new Color(0.020f, 0.024f, 0.040f);
        public static readonly Color WallColor = new Color(0.050f, 0.058f, 0.095f);
        public static readonly Color StandColor = new Color(0.040f, 0.046f, 0.078f);
        public static readonly Color Metal = new Color(0.10f, 0.11f, 0.14f);
        public static readonly Color Ink = new Color(0.05f, 0.05f, 0.07f);
        public static readonly Color Paper = new Color(0.94f, 0.95f, 0.98f);
        public static readonly Color Cyan = new Color(0.16f, 0.78f, 1f);
        public static readonly Color DeepBlue = new Color(0.22f, 0.45f, 1f);
        public static readonly Color Pink = new Color(1f, 0.25f, 0.62f);
        public static readonly Color Alert = new Color(1f, 0.17f, 0.2f);
        public static readonly Color WarpPurple = new Color(0.58f, 0.26f, 1f);
        public static readonly Color StaffOrange = new Color(1f, 0.48f, 0.14f);
        public static readonly Color TeamNorth = new Color(0.2f, 0.62f, 1f);
        public static readonly Color TeamSouth = new Color(1f, 0.3f, 0.58f);

        /// <summary>会場の基調色。pingが低いうちは青で、終盤の段階で赤へ寄る。</summary>
        public static Color Accent { get; private set; } = Cyan;

        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        static Material accentGlow, accentDim, accentBeam, accentText, plainText, flatText;
        static Font font;

        // ---- マテリアル ----

        /// <summary>照明を受ける面。smoothness を上げるとつやが出る。</summary>
        public static Material Lit(Color color, float smoothness = 0.35f, float metallic = 0f)
        {
            string key = "L" + color.ToString("F3") + smoothness.ToString("F2") + metallic.ToString("F2");
            if (Cache.TryGetValue(key, out Material material) && material != null) return material;
            material = new Material(GrayBox.Standard) { name = "Lit " + ColorUtility.ToHtmlStringRGB(color), color = color };
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            Cache[key] = material;
            return material;
        }

        /// <summary>自分で光る面。intensity が1を超えると、にじんで見える。</summary>
        public static Material Glow(Color color, float intensity = 1.5f)
        {
            string key = "G" + color.ToString("F3") + intensity.ToString("F2");
            if (Cache.TryGetValue(key, out Material material) && material != null) return material;
            material = new Material(FindShader("Glow")) { name = "Glow " + ColorUtility.ToHtmlStringRGB(color) };
            material.color = Bright(color, intensity);
            Cache[key] = material;
            return material;
        }

        /// <summary>色を足すだけの半透明（光の筋、床の光だまり）。</summary>
        public static Material Additive(Color color, float intensity, float soft = 0f)
        {
            string key = "A" + color.ToString("F3") + intensity.ToString("F2") + soft.ToString("F2");
            if (Cache.TryGetValue(key, out Material material) && material != null) return material;
            material = new Material(FindShader("Additive")) { name = "Additive " + ColorUtility.ToHtmlStringRGB(color) };
            material.color = Bright(color, intensity);
            material.SetFloat("_Soft", soft);
            Cache[key] = material;
            return material;
        }

        /// <summary>大型スクリーンの面。</summary>
        public static Material Screen(Texture feed)
        {
            return new Material(FindShader("Screen")) { name = "Big Screen", mainTexture = feed };
        }

        public static Material AccentGlow { get { EnsureAccent(); return accentGlow; } }
        public static Material AccentDim { get { EnsureAccent(); return accentDim; } }
        public static Material AccentBeam { get { EnsureAccent(); return accentBeam; } }
        public static Material AccentText { get { EnsureAccent(); return accentText; } }

        /// <summary>会場の基調色を変える。t は 0（ping最小）〜 1（ping最大）。</summary>
        public static void SetMood(float t)
        {
            EnsureAccent();
            // 紫はワープの予告に使うので、青のまま進み、終盤だけ赤へ寄せる
            Color blue = Color.Lerp(Cyan, DeepBlue, Mathf.Clamp01(t / 0.6f));
            Accent = Color.Lerp(blue, Alert, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, t)));
            accentGlow.color = Bright(Accent, 1.7f);
            accentDim.color = Bright(Accent, 0.4f);
            accentBeam.color = Bright(Accent, 0.13f);
            accentText.color = Bright(Accent, 2f);
        }

        static void EnsureAccent()
        {
            if (accentGlow != null) return;
            accentGlow = new Material(FindShader("Glow")) { name = "Accent Glow" };
            accentDim = new Material(FindShader("Glow")) { name = "Accent Dim" };
            accentBeam = new Material(FindShader("Additive")) { name = "Accent Beam" };
            accentBeam.SetFloat("_Soft", 1.5f);
            accentText = NewTextMaterial("Accent Text");
            SetMood(0f);
        }

        static Color Bright(Color color, float intensity)
        {
            return new Color(color.r * intensity, color.g * intensity, color.b * intensity, 1f);
        }

        public static Shader FindShader(string shaderName)
        {
            // Resources に置いてあるので、ビルドにも必ず入る
            Shader shader = Resources.Load<Shader>("Shaders/" + shaderName);
            if (shader == null) shader = Shader.Find("PingGame/" + shaderName);
            if (shader == null) Debug.LogError("Shader not found: PingGame/" + shaderName);
            return shader;
        }

        // ---- 会場内の文字 ----

        static Font BuiltinFont
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        static Material NewTextMaterial(string materialName)
        {
            Material material = new Material(FindShader("WorldText")) { name = materialName };
            material.mainTexture = BuiltinFont.material.mainTexture;
            return material;
        }

        /// <summary>光らせない文字用（成績カードなど、色をそのまま出したいとき）。</summary>
        public static Material FlatText
        {
            get
            {
                if (flatText == null) flatText = NewTextMaterial("Flat Text");
                return flatText;
            }
        }

        /// <summary>
        /// 会場の中に文字を置く。文字は -Z 側から読める向き（+Z へ向かって見ると正しく読める）。
        /// lineHeight は1行の高さ（メートル）。material を省くと、白く少し光る文字になる。
        /// </summary>
        /// <summary>
        /// 会場内の文字が maxWidth（メートル）に収まるよう、必要なら小さくする。収まるなら lineHeight の大きさに戻す。
        /// </summary>
        public static void FitText(TextMesh text, float lineHeight, float maxWidth)
        {
            const int FontSize = 96;
            float size = lineHeight / (FontSize * 0.1f);
            float widest = 0f;
            string content = text.text ?? "";
            text.font.RequestCharactersInTexture(content, FontSize, FontStyle.Bold);
            foreach (string line in content.Split('\n'))
            {
                float width = 0f;
                foreach (char c in line)
                {
                    if (text.font.GetCharacterInfo(c, out CharacterInfo info, FontSize, FontStyle.Bold)) width += info.advance;
                }
                widest = Mathf.Max(widest, width * size * 0.1f);
            }
            text.characterSize = widest > maxWidth ? size * maxWidth / widest : size;
        }

        public static TextMesh Text(string name, Transform parent, Vector3 localPosition, string content, float lineHeight,
            Color color, Material material = null, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            const int FontSize = 96;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;

            TextMesh text = go.AddComponent<TextMesh>();
            text.font = BuiltinFont;
            text.fontSize = FontSize;
            text.fontStyle = FontStyle.Bold;
            // TextMeshの1行の高さは、およそ fontSize × characterSize × 0.1 メートル
            text.characterSize = lineHeight / (FontSize * 0.1f);
            text.anchor = anchor;
            text.alignment = TextAlignment.Center;
            text.color = color;
            text.text = content;

            if (material == null)
            {
                if (plainText == null)
                {
                    plainText = NewTextMaterial("World Text");
                    plainText.color = Bright(Color.white, 1.6f);
                }
                material = plainText;
            }
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer == null) renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return text;
        }

        // ---- メッシュ ----

        /// <summary>メッシュとマテリアルだけの物を置く（当たり判定なし、既定では影を落とさない）。</summary>
        public static GameObject Shape(string name, Transform parent, Mesh mesh, Material material, Vector3 localPosition, bool castShadows = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = castShadows;
            return go;
        }

        public static Mesh PrimitiveMesh(PrimitiveType type)
        {
            string key = "P" + type;
            if (Meshes.TryGetValue(key, out Mesh mesh) && mesh != null) return mesh;
            // Unityに内蔵されている形を名前で取る。球・カプセル・円柱・板は「New-」のつくほうが、
            // GameObject.CreatePrimitive と同じ大きさの形（つかないほうは古い別の形）。
            bool renewed = type == PrimitiveType.Sphere || type == PrimitiveType.Capsule || type == PrimitiveType.Cylinder || type == PrimitiveType.Plane;
            mesh = Resources.GetBuiltinResource<Mesh>((renewed ? "New-" : "") + type + ".fbx");
            if (mesh == null) Debug.LogError("Built-in mesh not found: " + type);
            Meshes[key] = mesh;
            return mesh;
        }

        /// <summary>床に置く輪。外側の半径が1で、inner が内側の半径。</summary>
        public static Mesh Ring(float inner, int segments = 64)
        {
            string key = "R" + inner.ToString("F3") + "/" + segments;
            if (Meshes.TryGetValue(key, out Mesh mesh) && mesh != null) return mesh;

            Vector3[] vertices = new Vector3[(segments + 1) * 2];
            Vector3[] normals = new Vector3[vertices.Length];
            int[] triangles = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices[i * 2] = dir * inner;
                vertices[i * 2 + 1] = dir;
                normals[i * 2] = normals[i * 2 + 1] = Vector3.up;
            }
            for (int i = 0; i < segments; i++)
            {
                int v = i * 2, t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            mesh = new Mesh { name = "Ring", vertices = vertices, normals = normals, triangles = triangles };
            Meshes[key] = mesh;
            return mesh;
        }

        /// <summary>床に置く半径1の円。中心が濃く、縁へ向かって消える（Additive用）。</summary>
        public static Mesh SoftDisc
        {
            get
            {
                const string Key = "SoftDisc";
                const int Segments = 40;
                if (Meshes.TryGetValue(Key, out Mesh mesh) && mesh != null) return mesh;

                Vector3[] vertices = new Vector3[Segments + 2];
                Vector3[] normals = new Vector3[vertices.Length];
                Color[] colors = new Color[vertices.Length];
                int[] triangles = new int[Segments * 3];
                vertices[0] = Vector3.zero;
                normals[0] = Vector3.up;
                colors[0] = Color.white;
                for (int i = 0; i <= Segments; i++)
                {
                    float angle = i / (float)Segments * Mathf.PI * 2f;
                    vertices[i + 1] = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    normals[i + 1] = Vector3.up;
                    colors[i + 1] = new Color(1f, 1f, 1f, 0f);
                }
                for (int i = 0; i < Segments; i++)
                {
                    triangles[i * 3] = 0; triangles[i * 3 + 1] = i + 2; triangles[i * 3 + 2] = i + 1;
                }
                mesh = new Mesh { name = "Soft Disc", vertices = vertices, normals = normals, colors = colors, triangles = triangles };
                Meshes[Key] = mesh;
                return mesh;
            }
        }

        /// <summary>
        /// 光の筒。from 側の端（濃い）から to 側の端（消える）へ、軸に沿って長さ1。
        /// alongZ が true なら +Z へ伸びる筒（照明の光の筋）、false なら +Y へ伸びる柱（届け先の目印）。
        /// </summary>
        public static Mesh Tube(float radiusFrom, float radiusTo, bool alongZ)
        {
            string key = "T" + radiusFrom.ToString("F3") + "/" + radiusTo.ToString("F3") + alongZ;
            const int Segments = 24;
            if (Meshes.TryGetValue(key, out Mesh mesh) && mesh != null) return mesh;

            Vector3[] vertices = new Vector3[(Segments + 1) * 2];
            Vector3[] normals = new Vector3[vertices.Length];
            Color[] colors = new Color[vertices.Length];
            int[] triangles = new int[Segments * 6];
            for (int i = 0; i <= Segments; i++)
            {
                float angle = i / (float)Segments * Mathf.PI * 2f;
                float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
                Vector3 dir = alongZ ? new Vector3(c, s, 0f) : new Vector3(c, 0f, s);
                Vector3 axis = alongZ ? Vector3.forward : Vector3.up;
                vertices[i * 2] = dir * radiusFrom;
                vertices[i * 2 + 1] = dir * radiusTo + axis;
                normals[i * 2] = normals[i * 2 + 1] = dir;
                colors[i * 2] = Color.white;
                colors[i * 2 + 1] = new Color(1f, 1f, 1f, 0f);
            }
            for (int i = 0; i < Segments; i++)
            {
                int v = i * 2, t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v + 2; triangles[t + 4] = v + 1; triangles[t + 5] = v + 3;
            }
            mesh = new Mesh { name = "Tube", vertices = vertices, normals = normals, colors = colors, triangles = triangles };
            mesh.RecalculateBounds();
            Meshes[key] = mesh;
            return mesh;
        }

        /// <summary>面の少ない球（直径1）。客席の観客のように、大量に並べる物に使う。</summary>
        public static Mesh LowSphere
        {
            get
            {
                const string Key = "LowSphere";
                const int Lon = 10, Lat = 6;
                if (Meshes.TryGetValue(Key, out Mesh mesh) && mesh != null) return mesh;

                Vector3[] vertices = new Vector3[(Lon + 1) * (Lat + 1)];
                Vector3[] normals = new Vector3[vertices.Length];
                int[] triangles = new int[Lon * Lat * 6];
                for (int y = 0; y <= Lat; y++)
                {
                    float polar = y / (float)Lat * Mathf.PI;
                    for (int x = 0; x <= Lon; x++)
                    {
                        float around = x / (float)Lon * Mathf.PI * 2f;
                        Vector3 n = new Vector3(Mathf.Sin(polar) * Mathf.Cos(around), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(around));
                        int index = y * (Lon + 1) + x;
                        vertices[index] = n * 0.5f;
                        normals[index] = n;
                    }
                }
                int t = 0;
                for (int y = 0; y < Lat; y++)
                {
                    for (int x = 0; x < Lon; x++)
                    {
                        int a = y * (Lon + 1) + x, b = a + Lon + 1;
                        triangles[t++] = a; triangles[t++] = a + 1; triangles[t++] = b;
                        triangles[t++] = a + 1; triangles[t++] = b + 1; triangles[t++] = b;
                    }
                }
                mesh = new Mesh { name = "Low Sphere", vertices = vertices, normals = normals, triangles = triangles };
                Meshes[Key] = mesh;
                return mesh;
            }
        }

        // ---- 照明と画面効果 ----

        /// <summary>
        /// 暗い会場の空気（霧と環境光）。シーンにも保存しておく（ビルドで霧が省かれないように、エディタからも呼ぶ）。
        /// </summary>
        public static void ApplyEnvironment()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Night;
            RenderSettings.fogDensity = 0.011f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.20f, 0.24f, 0.38f);
        }

        /// <summary>カメラを会場向けにする（暗い背景、にじみなどの画面効果を有効に）。</summary>
        public static void ApplyCamera(Camera camera)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Night;
            camera.allowHDR = true;
            camera.farClipPlane = 200f;
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        }

        /// <summary>照明、映り込み、画面効果を用意する。作った物は root の下に置く。</summary>
        public static void SetupRendering(Camera camera, Transform root)
        {
            ApplyEnvironment();

            // つやのある床に、空ではなく暗い青が映るようにする
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = ReflectionCube();
            RenderSettings.reflectionIntensity = 1f;

            Light key = null;
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type == LightType.Directional) key = light;
            }
            if (key == null)
            {
                GameObject lightObject = new GameObject("Key Light");
                lightObject.transform.SetParent(root, false);
                key = lightObject.AddComponent<Light>();
                key.type = LightType.Directional;
            }
            // 人の足元に影が落ちるよう、ほぼ真上から白っぽい光を当てる
            key.color = new Color(0.80f, 0.87f, 1f);
            key.intensity = 1.05f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.75f;
            key.transform.rotation = Quaternion.Euler(64f, -28f, 0f);

            ApplyCamera(camera);

            GameObject fx = new GameObject("Post FX");
            fx.transform.SetParent(root, false);
            Volume volume = fx.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Arena Post FX";

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 0.95f;
            bloom.intensity.value = 0.85f;
            bloom.scatter.value = 0.65f;
            Tonemapping tone = profile.Add<Tonemapping>(true);
            tone.mode.value = TonemappingMode.Neutral;
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.value = 0.26f;
            vignette.smoothness.value = 0.4f;
            ColorAdjustments grade = profile.Add<ColorAdjustments>(true);
            grade.contrast.value = 8f;
            grade.saturation.value = 10f;
            volume.sharedProfile = profile;
        }

        static Cubemap ReflectionCube()
        {
            Cubemap cube = new Cubemap(16, TextureFormat.RGBA32, false) { name = "Arena Reflection" };
            Color[] pixels = new Color[16 * 16];
            CubemapFace[] faces =
            {
                CubemapFace.PositiveX, CubemapFace.NegativeX, CubemapFace.PositiveY,
                CubemapFace.NegativeY, CubemapFace.PositiveZ, CubemapFace.NegativeZ
            };
            foreach (CubemapFace face in faces)
            {
                Color color = new Color(0.05f, 0.08f, 0.16f);
                if (face == CubemapFace.PositiveY) color = new Color(0.10f, 0.16f, 0.30f);
                if (face == CubemapFace.NegativeY) color = new Color(0.01f, 0.01f, 0.02f);
                for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
                cube.SetPixels(pixels, face);
            }
            cube.Apply();
            return cube;
        }
    }
}
