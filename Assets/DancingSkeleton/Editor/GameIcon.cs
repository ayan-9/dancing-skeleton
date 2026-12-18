using System.IO;
using UnityEditor;
using UnityEngine;

namespace DancingSkeleton.EditorTools
{
    /// <summary>Uses Resources/Logo.png as the game's icon (exe, taskbar, web favicon) and sets the studio name.</summary>
    public static class GameIcon
    {
        public const string LogoPath = "Assets/DancingSkeleton/Resources/Logo.png";

        [MenuItem("Dancing Skeleton/Apply Game Icon")]
        public static void Apply()
        {
            var imp = AssetImporter.GetAtPath(LogoPath) as TextureImporter;
            if (imp != null && (imp.alphaIsTransparency == false || imp.mipmapEnabled == false || imp.textureCompression != TextureImporterCompression.Uncompressed))
            {
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = true;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(LogoPath);
            if (tex == null) { Debug.LogError("[Icon] Logo not found at " + LogoPath); return; }

            // Default icon (all platforms/sizes) + explicit Standalone icons.
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { tex });
            var sizes = PlayerSettings.GetIconSizesForTargetGroup(BuildTargetGroup.Standalone);
            var arr = new Texture2D[sizes.Length];
            for (int i = 0; i < arr.Length; i++) arr[i] = tex;
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Standalone, arr);

            PlayerSettings.companyName = "Ayvex Interactive";
            PlayerSettings.productName = "Dancing Skeleton";
            AssetDatabase.SaveAssets();
            Debug.Log("[Icon] Game icon applied.");
        }

        /// <summary>Replaces Unity's default web favicon with the logo in a finished WebGL build.</summary>
        public static void ApplyWebFavicon(string webBuildDir)
        {
            var td = Path.Combine(webBuildDir, "TemplateData");
            Directory.CreateDirectory(td);
            File.Copy(LogoPath, Path.Combine(td, "logo.png"), true);
            var index = Path.Combine(webBuildDir, "index.html");
            if (!File.Exists(index)) return;
            var html = File.ReadAllText(index).Replace("TemplateData/favicon.ico", "TemplateData/logo.png");
            if (!html.Contains("TemplateData/logo.png"))
                html = html.Replace("</head>", "  <link rel=\"icon\" type=\"image/png\" href=\"TemplateData/logo.png\">\n</head>");
            // Fill the whole browser window instead of Unity's default 960x600 box on a white page.
            const string fill = "<style id=\"ds-fill\">html,body{margin:0;width:100%;height:100%;overflow:hidden;background:#000}" +
                "#unity-container,#unity-container.unity-desktop{position:fixed;left:0;top:0;width:100%;height:100%;transform:none}" +
                "#unity-canvas{width:100% !important;height:100% !important;background:#000;display:block}#unity-footer{display:none}</style>";
            if (!html.Contains("ds-fill")) html = html.Replace("</head>", "  " + fill + "\n</head>");
            File.WriteAllText(index, html);
        }
    }
}
