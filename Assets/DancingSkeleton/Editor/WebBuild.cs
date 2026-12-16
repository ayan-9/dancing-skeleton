using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DancingSkeleton.EditorTools
{
    /// <summary>
    /// Builds the game for the web (WebGL) into Builds/WebGL, ready to deploy to Vercel (or any static host).
    /// Needs the "WebGL Build Support" module (Unity Hub > Installs > Add modules).
    /// </summary>
    public static class WebBuild
    {
        const string Out = "Builds/WebGL";

        [MenuItem("Dancing Skeleton/Build for Web (Vercel)")]
        public static void Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                const string msg = "WebGL Build Support is not installed.\n\nOpen Unity Hub > Installs > (this Unity version) > Add modules > tick 'WebGL Build Support', install it, then run this menu again.";
                if (Application.isBatchMode) Debug.LogError("[Web] " + msg); else EditorUtility.DisplayDialog("Build for Web", msg, "OK");
                return;
            }

            // Brotli + decompression fallback: small files, and it works on any static host without special headers.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.runInBackground = true;
            GameIcon.Apply();

            var opts = new BuildPlayerOptions
            {
                scenes = new[]
                {
                    "Assets/DancingSkeleton/Scenes/MainMenu.unity",
                    "Assets/DancingSkeleton/Scenes/Temple.unity",
                    "Assets/DancingSkeleton/Scenes/Victory.unity",
                },
                locationPathName = Out,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[Web] Build result: " + report.summary.result);
            if (report.summary.result != BuildResult.Succeeded) return;

            GameIcon.ApplyWebFavicon(Out);
            // Vercel config: correct content types + caching for Unity's compressed files.
            File.WriteAllText(Path.Combine(Out, "vercel.json"), VercelJson);
            Debug.Log("[Web] Ready to deploy: " + Path.GetFullPath(Out) + "  (run: npx vercel --prod  inside that folder)");
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(Path.Combine(Out, "index.html"));
        }

        const string VercelJson = @"{
  ""headers"": [
    { ""source"": ""/(.*)\\.data\\.br"",      ""headers"": [ { ""key"": ""Content-Type"", ""value"": ""application/octet-stream"" }, { ""key"": ""Content-Encoding"", ""value"": ""br"" } ] },
    { ""source"": ""/(.*)\\.wasm\\.br"",      ""headers"": [ { ""key"": ""Content-Type"", ""value"": ""application/wasm"" },         { ""key"": ""Content-Encoding"", ""value"": ""br"" } ] },
    { ""source"": ""/(.*)\\.js\\.br"",        ""headers"": [ { ""key"": ""Content-Type"", ""value"": ""application/javascript"" },   { ""key"": ""Content-Encoding"", ""value"": ""br"" } ] },
    { ""source"": ""/(.*)\\.symbols\\.json\\.br"", ""headers"": [ { ""key"": ""Content-Type"", ""value"": ""application/octet-stream"" }, { ""key"": ""Content-Encoding"", ""value"": ""br"" } ] },
    { ""source"": ""/Build/(.*)"",            ""headers"": [ { ""key"": ""Cache-Control"", ""value"": ""public, max-age=31536000, immutable"" } ] }
  ]
}
";
    }
}
