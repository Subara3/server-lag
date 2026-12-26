using System.IO;
using UnityEditor;

namespace PingGame.EditorTools
{
    /// <summary>
    /// Assets/Resources/Characters の人物モデルを取り込むときの設定。
    /// 動きは Anims.fbx の1つだけから読み、ほかのモデルは骨と形だけにする（動きは全員で共有する）。
    /// コードから Animation コンポーネントで再生するので、動きの種類は Legacy にする。
    /// </summary>
    public class CharacterImport : AssetPostprocessor
    {
        public const string Folder = "Assets/Resources/Characters/";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder)) return;

            ModelImporter importer = (ModelImporter)assetImporter;
            bool motions = Path.GetFileNameWithoutExtension(assetPath) == "Anims";
            importer.animationType = ModelImporterAnimationType.Legacy;
            importer.importAnimation = motions;
            importer.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
            importer.materialImportMode = motions ? ModelImporterMaterialImportMode.None : ModelImporterMaterialImportMode.ImportStandard;
            // 骨までの道筋（CharacterArmature/Root/…）を、動きのファイルとモデルでそろえる
            importer.preserveHierarchy = true;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.isReadable = false;
        }
    }
}
