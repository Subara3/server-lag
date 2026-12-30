using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PingGame.EditorTools
{
    /// <summary>
    /// 灰色の箱版のシーン（Assets/Scenes/GrayBox.unity）を作り直す。
    /// 会場やプレイヤーは実行時にGameが組み立てるので、シーンに置くのはカメラ、ライト、Gameだけ。
    /// </summary>
    public static class GrayBoxSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/GrayBox.unity";

        /// <summary>GrayBoxシーンを開いて再生する。</summary>
        [MenuItem("PingGame/Play GrayBox")]
        public static void Play()
        {
            if (EditorApplication.isPlaying) return;
            if (SceneManager.GetActiveScene().path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            // 起動直後に呼ばれたときは、エディタの準備が終わってから再生に入る
            EditorApplication.delayCall += EditorApplication.EnterPlaymode;
        }

        [MenuItem("PingGame/Rebuild GrayBox Scene")]
        public static void Build()
        {
            BuildAssets.EnsureLitMaterial();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.80f, 0.87f, 1f);
            light.intensity = 1.05f;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(64f, -28f, 0f);

            // 霧と環境光はシーンに保存する（実行時にも同じ値を入れるが、ビルドで霧が省かれないように）
            Look.ApplyEnvironment();

            GameObject cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Look.Night;
            camera.farClipPlane = 200f;
            camera.fieldOfView = 65f;
            cameraObject.AddComponent<AudioListener>();
            OrbitCamera orbit = cameraObject.AddComponent<OrbitCamera>();
            orbit.distance = 4.6f;
            orbit.height = 1.1f;
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 3.04f, -4.48f), Quaternion.Euler(13f, 0f, 0f));

            GameObject gameObject = new GameObject("Game");
            gameObject.AddComponent<Game>();
            gameObject.AddComponent<Hud>();

            EditorSceneManager.SaveScene(scene, ScenePath);

            // ビルドの先頭シーンにする（すでに入っていれば先頭へ移す）
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == ScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            AssetDatabase.SaveAssets();
            Debug.Log("GrayBox scene saved: " + ScenePath);
        }
    }
}
