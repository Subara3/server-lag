using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PingGame.EditorTools
{
    /// <summary>ブラウザ版とWindows版を書き出す。出力先はプロジェクト直下の Builds フォルダ。</summary>
    public static class BuildScript
    {
        [MenuItem("PingGame/Build Browser Version (WebGL)")]
        public static void BuildWebGL()
        {
            // どのレンタルサーバーでも動くよう、サーバー側の設定が要らない形で圧縮する
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            Build(BuildTarget.WebGL, "Builds/WebGL", BuildOptions.None);
        }

        /// <summary>不具合を調べるためのブラウザ版。例外が起きた場所がブラウザのコンソールに出る。配るものではない。</summary>
        [MenuItem("PingGame/Build Browser Version for Debugging")]
        public static void BuildWebGLDebug()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithStacktrace;
            Build(BuildTarget.WebGL, "Builds/WebGLDebug", BuildOptions.Development);
        }

        [MenuItem("PingGame/Build Windows Version")]
        public static void BuildWindows()
        {
            Build(BuildTarget.StandaloneWindows64, "Builds/Windows/PingGame.exe", BuildOptions.None);
        }

        /// <summary>ウィンドウやブラウザのタブに出る名前。</summary>
        const string ProductName = "Server Lag";
        /// <summary>作者名（本人が 2026-12-26 に決めた）。Windows版のファイル情報と、記録を保存するフォルダの名前に出る。</summary>
        const string CompanyName = "Subara3";

        static void Build(BuildTarget target, string path, BuildOptions buildOptions)
        {
            BuildAssets.EnsureLitMaterial();
            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = CompanyName;
            // Unity の起動ロゴは出さない（本人が 2026-12-26 に決めた。Unity 6 では Personal でも消せる）
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            // ブラウザ版は、画面いっぱいに広がる独自のページ（Assets/WebGLTemplates/Booth）に載せる
            PlayerSettings.WebGL.template = "PROJECT:Booth";
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { GrayBoxSceneBuilder.ScenePath },
                locationPathName = path,
                target = target,
                options = buildOptions
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log("BUILD " + target + " " + summary.result + " size=" + summary.totalSize + " errors=" + summary.totalErrors + " path=" + path);
            if (Application.isBatchMode) EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
