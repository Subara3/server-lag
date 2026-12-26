using System.Collections.Generic;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// Unity標準の形（箱、カプセル、円柱、球）を置くための道具。素材ファイルは使わない。
    /// 色の定数は、画面の文字（Hud）と会場の印で同じ色を使うためにここへ置く。
    /// </summary>
    public static class GrayBox
    {
        public static readonly Color Light = new Color(0.9f, 0.9f, 0.9f);
        public static readonly Color Target = new Color(1f, 0.83f, 0.29f);
        public static readonly Color Drink = new Color(0.23f, 0.63f, 1f);
        public static readonly Color Crash = new Color(1f, 0.3f, 0.25f);
        public static readonly Color Lag = new Color(0.72f, 0.42f, 1f);

        static readonly Dictionary<Color, Material> Materials = new Dictionary<Color, Material>();
        static Material standard;

        /// <summary>プロジェクト標準のマテリアル（URPのLit）。複製して使う。</summary>
        public static Material Standard
        {
            get
            {
                // ビルドには、どこからも参照されていないシェーダーが入らない。
                // そのため、URPのLitを使ったマテリアルを Resources に置いて（BuildAssets が作る）そこから取る。
                if (standard == null) standard = Resources.Load<Material>("Materials/Lit");
                if (standard == null)
                {
                    // 無ければ、URPのLitを名前で探す（エディタの中ではこれで足りる）
                    Shader lit = Shader.Find("Universal Render Pipeline/Lit");
                    if (lit != null) standard = new Material(lit) { name = "Lit" };
                    else Debug.LogError("Lit material not found. Run PingGame > Create Build Assets.");
                }
                return standard;
            }
        }

        /// <summary>その色のマテリアル。同じ色は1つを使い回す。</summary>
        public static Material Material(Color color)
        {
            if (Materials.TryGetValue(color, out Material material) && material != null) return material;
            material = new Material(Standard) { name = "Plain " + ColorUtility.ToHtmlStringRGB(color), color = color };
            Materials[color] = material;
            return material;
        }

        public static GameObject Box(string name, Transform parent, Vector3 localPosition, Vector3 size, Color color, bool collider = true)
        {
            return Make(PrimitiveType.Cube, name, parent, localPosition, size, Material(color), collider);
        }

        public static GameObject Box(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material, bool collider = true)
        {
            return Make(PrimitiveType.Cube, name, parent, localPosition, size, material, collider);
        }

        /// <summary>size.x が直径、size.y が高さ。</summary>
        public static GameObject Capsule(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material, bool collider = true)
        {
            return Make(PrimitiveType.Capsule, name, parent, localPosition, new Vector3(size.x, size.y * 0.5f, size.z), material, collider);
        }

        /// <summary>size.x が直径、size.y が高さ。</summary>
        public static GameObject Cylinder(string name, Transform parent, Vector3 localPosition, Vector3 size, Color color, bool collider = true)
        {
            return Cylinder(name, parent, localPosition, size, Material(color), collider);
        }

        /// <summary>size.x が直径、size.y が高さ。</summary>
        public static GameObject Cylinder(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material, bool collider = true)
        {
            return Make(PrimitiveType.Cylinder, name, parent, localPosition, new Vector3(size.x, size.y * 0.5f, size.z), material, collider);
        }

        /// <summary>size は各軸の直径。</summary>
        public static GameObject Sphere(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material, bool collider = true)
        {
            return Make(PrimitiveType.Sphere, name, parent, localPosition, size, material, collider);
        }

        static GameObject Make(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material, bool collider)
        {
            // GameObject.CreatePrimitive は使わない。ブラウザ版では、コードから名指ししていない部品
            // （球の当たり判定など）がビルドから削られ、作った形に付いてこないことがある。
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = Look.PrimitiveMesh(type);
            go.AddComponent<MeshRenderer>().sharedMaterial = material;

            if (collider)
            {
                // 大きさは、Unity標準の形に付く当たり判定と同じ
                switch (type)
                {
                    case PrimitiveType.Cube:
                        go.AddComponent<BoxCollider>();
                        break;
                    case PrimitiveType.Sphere:
                        go.AddComponent<SphereCollider>().radius = 0.5f;
                        break;
                    case PrimitiveType.Capsule:
                    case PrimitiveType.Cylinder:
                        CapsuleCollider capsule = go.AddComponent<CapsuleCollider>();
                        capsule.radius = 0.5f;
                        capsule.height = 2f;
                        break;
                    default:
                        go.AddComponent<MeshCollider>().sharedMesh = Look.PrimitiveMesh(type);
                        break;
                }
            }
            return go;
        }
    }
}
