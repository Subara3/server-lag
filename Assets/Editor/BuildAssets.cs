using System.IO;
using UnityEditor;
using UnityEngine;

namespace PingGame.EditorTools
{
    /// <summary>ビルドに入れるために、ファイルとして置いておく必要があるものを作る。</summary>
    public static class BuildAssets
    {
        const string LitMaterialPath = "Assets/Resources/Materials/Lit.mat";

        /// <summary>
        /// URPのLitを使ったマテリアルを Resources に作る（すでにあれば何もしない）。
        /// 会場は実行時に組み立てるので、これが無いとLitシェーダーがビルドに入らず、床や壁がピンクになる。
        /// </summary>
        [MenuItem("PingGame/Create Build Assets")]
        public static void EnsureLitMaterial()
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath) != null) return;
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
            {
                Debug.LogError("URP Lit shader not found");
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(LitMaterialPath) ?? "Assets");
            AssetDatabase.Refresh();
            AssetDatabase.CreateAsset(new Material(lit) { name = "Lit" }, LitMaterialPath);
            AssetDatabase.SaveAssets();
            Debug.Log("Created " + LitMaterialPath);
        }
    }
}
