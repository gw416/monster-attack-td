using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MonsterAttackTD.EditorTools
{
    /// <summary>
    /// Builds the browser (WebGL) version for GitHub Pages or itch.io.
    /// GitHub Pages can't send "Content-Encoding: gzip" headers, so the build is gzipped with
    /// Decompression Fallback on: the page unzips the files itself if the server doesn't.
    /// Menu: Monster Attack TD > Build Web Version. Command line:
    ///   Unity -batchmode -quit -projectPath . -executeMethod MonsterAttackTD.EditorTools.WebBuild.Build -buildPath Builds/Web
    /// </summary>
    public static class WebBuild
    {
        const string DefaultPath = "Builds/Web";

        [MenuItem("Monster Attack TD/Build Web Version")]
        public static void Build()
        {
            string path = DefaultPath;
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-buildPath");
            if (i >= 0 && i + 1 < args.Length) path = args[i + 1];

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.runInBackground = true;
            // The game is laid out for 16:9; the default page canvas is 960x600.
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            // Assets/WebGLTemplates/MonsterAttack: fits the canvas to the window on desktop, and on
            // phones fills the screen, asks for landscape, and stops the page scrolling or zooming.
            PlayerSettings.WebGL.template = "PROJECT:MonsterAttack";

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
            Debug.Log($"[WebBuild] {report.summary.result}: {report.summary.totalSize / (1024f * 1024f):0.0} MB at {path}, {report.summary.totalErrors} errors");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
