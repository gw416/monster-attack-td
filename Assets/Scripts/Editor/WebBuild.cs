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

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
            if (report.summary.result == BuildResult.Succeeded) FitPageToWindow(path);
            Debug.Log($"[WebBuild] {report.summary.result}: {report.summary.totalSize / (1024f * 1024f):0.0} MB at {path}, {report.summary.totalErrors} errors");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>Makes the game canvas shrink to fit smaller windows, keeping 16:9.</summary>
        static void FitPageToWindow(string path)
        {
            string file = System.IO.Path.Combine(path, "index.html");
            if (!System.IO.File.Exists(file)) return;
            string html = System.IO.File.ReadAllText(file);
            html = html.Replace("canvas.style.width = \"1280px\";",
                "canvas.style.width = \"min(1280px, 96vw, calc((100vh - 80px) * 16 / 9))\";");
            html = html.Replace("canvas.style.height = \"720px\";",
                "canvas.style.height = \"auto\"; canvas.style.aspectRatio = \"16 / 9\";");
            System.IO.File.WriteAllText(file, html);
        }
    }
}
