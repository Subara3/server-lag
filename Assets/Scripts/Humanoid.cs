using System.Collections.Generic;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// 骨つきの人物モデル1体。Resources/Characters のモデルを読み、歩く・走るなどの動きを再生する。
    /// 動きを再生したあと（LateUpdate）に、腕や脚の向きを上書きできる。
    /// モデルと動きは Quaternius 作（CC0）。出どころは CREDITS.md。
    /// </summary>
    public class Humanoid
    {
        public const string StaffModel = "Business";
        public static readonly string[] FanModels = { "Casual", "Hoodie", "Punk", "Beach", "Worker", "PunkGirl", "Dress", "CasualGirl" };
        public static readonly string[] AthleteModels = { "Hoodie", "Casual", "CasualGirl" };

        const string Folder = "Characters/";
        // モデルの正面を、置いた先の正面（+Z）に合わせる回転
        const float ModelYaw = 0f;

        // モデルごとの、上着の材質名（色を替える場所）と身長
        static readonly Dictionary<string, (string top, float height)> Info = new Dictionary<string, (string, float)>
        {
            { "Business", ("suit001", 1.9f) },
            { "Casual", ("lightbrown", 1.76f) },
            { "Hoodie", ("purple", 1.74f) },
            { "Punk", ("white", 1.78f) },
            { "Beach", ("lightbrown", 1.75f) },
            { "Worker", (null, 1.72f) },
            { "PunkGirl", (null, 1.66f) },
            { "Dress", ("limegreen", 1.64f) },
            { "CasualGirl", ("white", 1.67f) }
        };

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly string[] Looping = { "Idle", "Idle_Neutral", "Walk", "Run", "Wave" };
        static readonly Dictionary<string, GameObject> Models = new Dictionary<string, GameObject>();
        static AnimationClip[] clips;
        static bool? available;

        /// <summary>モデルと動きが読めるか。読めなければ、呼ぶ側は簡単な形の人物に切り替える。</summary>
        public static bool Available
        {
            get
            {
                available ??= Load(StaffModel) != null && Clips.Length > 0;
                return available.Value;
            }
        }

        static AnimationClip[] Clips
        {
            get
            {
                clips ??= Resources.LoadAll<AnimationClip>(Folder + "Anims");
                return clips;
            }
        }

        static GameObject Load(string modelName)
        {
            if (!Models.TryGetValue(modelName, out GameObject model) || model == null)
            {
                model = Resources.Load<GameObject>(Folder + modelName);
                Models[modelName] = model;
            }
            return model;
        }

        public Transform Root { get; private set; }
        public Transform Hips { get; private set; }
        public Transform Head { get; private set; }
        SkinnedMeshRenderer Skin { get; set; }

        readonly Transform[] upperArm = new Transform[2], lowerArm = new Transform[2], wrist = new Transform[2];
        readonly Transform[] upperLeg = new Transform[2], lowerLeg = new Transform[2], foot = new Transform[2];
        readonly Transform[] finger = new Transform[2], indexFinger = new Transform[2], pinkyFinger = new Transform[2];
        // 手首の骨から見た、指先の向きと手のひらの向き（手のひらを上に向ける、などの指定に使う）
        readonly Vector3[] fingerAxis = new Vector3[2], palmAxis = new Vector3[2];
        readonly bool[] handKnown = new bool[2];
        // このモデルの足の骨は、すねの骨の子ではない（歩きの動きが足を直接置いている）。
        // 脚を自分で曲げるときに足がついてくるよう、立ち姿でのすねの向きと、すねから見た足の位置を覚えておく。
        readonly Vector3[] shinAxis = new Vector3[2], footPlace = new Vector3[2];
        readonly Quaternion[] footTurn = new Quaternion[2];
        Animation animation;
        string playing;

        /// <summary>
        /// モデルを parent の下に置く。足の裏が parent から見て高さ footY に来るようにし、身長はモデルごとの値にそろえる。
        /// top を渡すと上着を、skinTone を渡すと肌を、その色にする。
        /// </summary>
        public static Humanoid Spawn(Transform parent, string modelName, Color? top, Color? skinTone, float footY)
        {
            GameObject source = Load(modelName);
            if (source == null) return null;

            GameObject instance = Object.Instantiate(source, parent, false);
            instance.name = "Model";
            Humanoid human = new Humanoid();
            human.Setup(instance, modelName, top, skinTone, footY);
            return human;
        }

        void Setup(GameObject instance, string modelName, Color? top, Color? skinTone, float footY)
        {
            Root = instance.transform;
            Root.localPosition = Vector3.zero;
            Root.localRotation = Quaternion.Euler(0f, ModelYaw, 0f);
            Root.localScale = Vector3.one;
            Skin = instance.GetComponentInChildren<SkinnedMeshRenderer>();
            (string topName, float height) = Info.TryGetValue(modelName, out (string, float) info) ? info : (null, 1.75f);

            // 形の上下の端を、モデルの根元から見た高さで測る。
            // SkinnedMeshRenderer.localBounds は、骨組みの拡大率が大きいこのモデルでは当てにならないので、メッシュそのものの大きさを使う。
            Transform space = Skin.transform;
            Bounds bounds = Skin.sharedMesh.bounds;
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = bounds.center + Vector3.Scale(bounds.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                float y = Root.InverseTransformPoint(space.TransformPoint(corner)).y;
                low = Mathf.Min(low, y);
                high = Mathf.Max(high, y);
            }
            float scale = height / Mathf.Max(0.0001f, high - low);
            Root.localScale = Vector3.one * scale;
            Root.localPosition = new Vector3(0f, footY - low * scale, 0f);

            Material[] materials = Skin.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null) continue;
                string key = Key(materials[i].name);
                // 取り込んだ色は暗く出るので、明るさを戻す
                Color color = materials[i].HasProperty(BaseColorId) ? materials[i].GetColor(BaseColorId).gamma : Color.gray;
                if (top.HasValue && topName != null && key == topName) color = top.Value;
                if (skinTone.HasValue && key == "skin") color = skinTone.Value;
                if (skinTone.HasValue && key == "skindarker") color = skinTone.Value * 0.82f;
                // 暗い会場で服がつぶれないよう、黒に近い色は少し持ち上げる
                float max = Mathf.Max(color.r, color.g, color.b);
                if (max < 0.16f) color = Color.Lerp(color, new Color(0.16f, 0.17f, 0.22f), 0.7f);
                bool skin = key.StartsWith("skin");
                materials[i] = Look.Lit(color, skin ? 0.3f : 0.2f);
            }
            Skin.sharedMaterials = materials;
            // 画面の外かどうかの判定に使う箱。手足を振り回しても収まる大きさを、根元の骨から見た座標で渡す
            // （毎フレーム測り直す updateWhenOffscreen は、人数が多いと重い）。
            if (Skin.rootBone != null)
            {
                float unit = Mathf.Max(1e-6f, Skin.rootBone.lossyScale.x);
                Vector3 center = Skin.rootBone.InverseTransformPoint(Root.parent.TransformPoint(new Vector3(0f, footY + height * 0.5f, 0f)));
                Skin.localBounds = new Bounds(center, Vector3.one * (height * 1.7f / unit));
            }
            else
            {
                Skin.updateWhenOffscreen = true;
            }

            foreach (Transform bone in instance.GetComponentsInChildren<Transform>())
            {
                switch (Key(bone.name))
                {
                    case "hips": Hips = bone; break;
                    case "head": Head = bone; break;
                    case "upperarml": upperArm[0] = bone; break;
                    case "upperarmr": upperArm[1] = bone; break;
                    case "lowerarml": lowerArm[0] = bone; break;
                    case "lowerarmr": lowerArm[1] = bone; break;
                    case "wristl": wrist[0] = bone; break;
                    case "wristr": wrist[1] = bone; break;
                    case "upperlegl": upperLeg[0] = bone; break;
                    case "upperlegr": upperLeg[1] = bone; break;
                    case "lowerlegl": lowerLeg[0] = bone; break;
                    case "lowerlegr": lowerLeg[1] = bone; break;
                    case "footl": foot[0] = bone; break;
                    case "footr": foot[1] = bone; break;
                    case "middle2l": finger[0] = bone; break;
                    case "middle2r": finger[1] = bone; break;
                    case "index2l": indexFinger[0] = bone; break;
                    case "index2r": indexFinger[1] = bone; break;
                    case "pinky2l": pinkyFinger[0] = bone; break;
                    case "pinky2r": pinkyFinger[1] = bone; break;
                }
            }

            for (int i = 0; i < 2; i++)
            {
                if (wrist[i] == null || finger[i] == null || indexFinger[i] == null || pinkyFinger[i] == null) continue;
                // 指先の向きと、人さし指から小指への向きから、手のひらの面を出す。左右で裏表が逆になる。
                Vector3 along = finger[i].position - wrist[i].position;
                Vector3 across = indexFinger[i].position - pinkyFinger[i].position;
                Vector3 palm = Vector3.Cross(along, across) * (i == 1 ? 1f : -1f);
                if (along.sqrMagnitude < 1e-12f || palm.sqrMagnitude < 1e-16f) continue;
                fingerAxis[i] = wrist[i].InverseTransformDirection(along.normalized);
                palmAxis[i] = wrist[i].InverseTransformDirection(palm.normalized);
                handKnown[i] = true;
            }

            for (int i = 0; i < 2; i++)
            {
                if (lowerLeg[i] == null || foot[i] == null) continue;
                shinAxis[i] = lowerLeg[i].InverseTransformDirection(foot[i].position - lowerLeg[i].position);
                footPlace[i] = lowerLeg[i].InverseTransformPoint(foot[i].position);
                footTurn[i] = Quaternion.Inverse(lowerLeg[i].rotation) * foot[i].rotation;
            }

            animation = instance.GetComponent<Animation>();
            if (animation == null) animation = instance.AddComponent<Animation>();
            animation.playAutomatically = false;
            animation.cullingType = AnimationCullingType.AlwaysAnimate;
            foreach (AnimationClip clip in Clips)
            {
                string name = ShortName(clip.name);
                animation.AddClip(clip, name);
                animation[name].wrapMode = System.Array.IndexOf(Looping, name) >= 0 ? WrapMode.Loop : WrapMode.ClampForever;
            }
            Play("Idle", 0f);
            // ほかの人と動きがそろわないよう、始まりをずらす
            if (animation["Idle"] != null) animation["Idle"].normalizedTime = Random.value;
        }

        // "CharacterArmature|Idle" → "Idle"
        static string ShortName(string clipName)
        {
            int bar = clipName.LastIndexOf('|');
            return bar >= 0 ? clipName.Substring(bar + 1) : clipName;
        }

        // 名前の比較用。記号を落として小文字にする（"UpperArm.L" と "UpperArm_L" を同じに扱う）
        static string Key(string name)
        {
            System.Text.StringBuilder builder = new System.Text.StringBuilder(name.Length);
            foreach (char c in name)
            {
                if (char.IsLetterOrDigit(c)) builder.Append(char.ToLowerInvariant(c));
            }
            return builder.ToString();
        }

        /// <summary>動きを切り替える。同じ動きを続けて頼まれたときは何もしない。</summary>
        public void Play(string clip, float fade, float speed = 1f)
        {
            AnimationState state = animation[clip];
            if (state == null) return;
            state.speed = speed;
            if (playing == clip) return;
            playing = clip;
            if (fade <= 0f) animation.Play(clip);
            else animation.CrossFade(clip, fade);
        }

        /// <summary>主役（係）は影を落とし、骨4本で滑らかに曲げる。ほかの人は軽くする。</summary>
        public void CastShadows(bool cast)
        {
            Skin.quality = cast ? SkinQuality.Bone4 : SkinQuality.Bone2;
            Skin.shadowCastingMode = cast ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>全身を1つの半透明の材質で塗り、影を消す（手元の位置に立つ分身）。</summary>
        public void UseGhost(Material material)
        {
            Material[] materials = new Material[Skin.sharedMaterials.Length];
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            Skin.sharedMaterials = materials;
            Skin.receiveShadows = false;
            CastShadows(false);
        }

        /// <summary>見た目だけを出し入れする。物ごと止めると、再生中の動きも止まってしまう。</summary>
        public void Show(bool visible)
        {
            Skin.enabled = visible;
        }

        /// <summary>骨 bone を、その先の骨 child が direction の向きに来るように回す。</summary>
        static void Aim(Transform bone, Transform child, Vector3 direction)
        {
            if (bone == null || child == null) return;
            Vector3 current = child.position - bone.position;
            if (current.sqrMagnitude < 1e-8f || direction.sqrMagnitude < 1e-8f) return;
            bone.rotation = Quaternion.FromToRotation(current, direction) * bone.rotation;
        }

        /// <summary>腕を、上腕・前腕の向きで指定する。side は 0 が左、1 が右。</summary>
        public void AimArm(int side, Vector3 upper, Vector3 lower)
        {
            Aim(upperArm[side], lowerArm[side], upper);
            Aim(lowerArm[side], wrist[side], lower);
        }

        /// <summary>脚を、もも・すねの向きで指定する。足はすねの先についてくる。side は 0 が左、1 が右。</summary>
        public void AimLeg(int side, Vector3 upper, Vector3 lower)
        {
            Transform shin = lowerLeg[side];
            if (shin == null || foot[side] == null) return;
            Aim(upperLeg[side], shin, upper);
            Vector3 current = shin.TransformDirection(shinAxis[side]);
            if (current.sqrMagnitude > 1e-12f && lower.sqrMagnitude > 1e-8f) shin.rotation = Quaternion.FromToRotation(current, lower) * shin.rotation;
            foot[side].SetPositionAndRotation(shin.TransformPoint(footPlace[side]), shin.rotation * footTurn[side]);
        }

        /// <summary>手を、指先が fingers、手のひらが palm を向くように回す。side は 0 が左、1 が右。</summary>
        public void PoseHand(int side, Vector3 fingers, Vector3 palm)
        {
            Transform hand = wrist[side];
            if (hand == null || !handKnown[side]) return;
            if (fingers.sqrMagnitude < 1e-8f || palm.sqrMagnitude < 1e-8f) return;
            Quaternion from = Quaternion.LookRotation(hand.TransformDirection(fingerAxis[side]), hand.TransformDirection(palmAxis[side]));
            Quaternion to = Quaternion.LookRotation(fingers, palm);
            hand.rotation = to * Quaternion.Inverse(from) * hand.rotation;
        }

        /// <summary>肩の関節の場所（ワールド座標）。side は 0 が左、1 が右。</summary>
        public Vector3 Shoulder(int side)
        {
            return upperArm[side] != null ? upperArm[side].position : Root.position;
        }

        /// <summary>肩から手首までの長さ。</summary>
        public float ArmLength(int side)
        {
            if (upperArm[side] == null || lowerArm[side] == null || wrist[side] == null) return 0.55f;
            return Vector3.Distance(upperArm[side].position, lowerArm[side].position) + Vector3.Distance(lowerArm[side].position, wrist[side].position);
        }

        /// <summary>手首が target に届くように腕を曲げる。ひじは pole の向きへ逃がす。</summary>
        public void Reach(int side, Vector3 target, Vector3 pole)
        {
            Transform upper = upperArm[side], lower = lowerArm[side], hand = wrist[side];
            if (upper == null || lower == null || hand == null) return;

            float a = Vector3.Distance(upper.position, lower.position);
            float b = Vector3.Distance(lower.position, hand.position);
            Vector3 toTarget = target - upper.position;
            float distance = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(a - b) + 0.001f, a + b - 0.001f);
            Vector3 direction = toTarget.sqrMagnitude > 1e-8f ? toTarget.normalized : Vector3.forward;

            // 肩・ひじ・手首の三角形から、ひじの場所を決める
            float along = (a * a - b * b + distance * distance) / (2f * distance);
            float side2 = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Vector3 bend = pole - Vector3.Dot(pole, direction) * direction;
            bend = bend.sqrMagnitude > 1e-8f ? bend.normalized : Vector3.down;
            Vector3 elbow = upper.position + direction * along + bend * side2;

            Aim(upper, lower, elbow - upper.position);
            Aim(lower, hand, upper.position + direction * distance - lower.position);
        }
    }
}
