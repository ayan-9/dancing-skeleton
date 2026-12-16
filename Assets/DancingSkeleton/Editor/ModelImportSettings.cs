using UnityEditor;
using UnityEngine;

namespace DancingSkeleton.EditorTools
{
    /// <summary>Import rules for the KayKit models: legacy animation for characters, colliders for dungeon pieces.</summary>
    public class ModelImportSettings : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/DancingSkeleton/Models")) return;
            var mi = (ModelImporter)assetImporter;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            if (assetPath.Contains("/Characters/"))
            {
                mi.animationType = ModelImporterAnimationType.Legacy;
                mi.importAnimation = true;
                mi.generateAnimations = ModelImporterGenerateAnimations.GenerateAnimations;
                mi.addCollider = false;
            }
            else
            {
                mi.animationType = ModelImporterAnimationType.None;
                mi.importAnimation = false;
                mi.addCollider = true;
            }
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/DancingSkeleton/Models")) return;
            var ti = (TextureImporter)assetImporter;
            ti.filterMode = FilterMode.Bilinear;
            ti.mipmapEnabled = true;
        }
    }

    public static class ModelProbe
    {
        [MenuItem("Dancing Skeleton/Debug/Print Model Info")]
        public static void Print()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/DancingSkeleton/Models" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var inst = Object.Instantiate(go);
                var b = new Bounds(inst.transform.position, Vector3.zero);
                bool first = true;
                foreach (var r in inst.GetComponentsInChildren<Renderer>())
                {
                    if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
                }
                string clips = "";
                if (path.Contains("/Characters/"))
                {
                    foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                        if (o is AnimationClip c && !c.name.StartsWith("__preview")) clips += c.name + ",";
                    clips += " | hierarchy: " + inst.transform.childCount + " children: ";
                    foreach (Transform t in inst.transform) clips += t.name + ";";
                }
                Debug.Log($"PROBE {System.IO.Path.GetFileNameWithoutExtension(path)} center={b.center} size={b.size} anim={(inst.GetComponent<Animation>() != null)} {clips}");
                Object.DestroyImmediate(inst);
            }
        }
    }
}
