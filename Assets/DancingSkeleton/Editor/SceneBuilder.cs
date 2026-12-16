using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DancingSkeleton.EditorTools
{
    /// <summary>
    /// Builds the MainMenu, Temple and Victory scenes from the KayKit models.
    /// Menu: Dancing Skeleton > Rebuild All Scenes. Runs automatically the first time the project opens.
    /// </summary>
    [InitializeOnLoad]
    public static class SceneBuilder
    {
        const string Root = "Assets/DancingSkeleton";
        const string ScenesDir = Root + "/Scenes";
        const string MatDir = Root + "/Materials";
        const float T = 4f;      // tile size of the KayKit dungeon kit
        const int N = 5;         // room size in tiles
        const float Spacing = 28f;

        static Material mDungeon, mSkeleton, mRogue, mGold, mNote, mIron, mGem, mStone, mPadBase, mDiscoBall, mDark;
        static readonly Material[] mTiles = new Material[4];
        static System.Random rng;

        static SceneBuilder()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode) return;
                if (!File.Exists(ScenesDir + "/Temple.unity")) { BuildAll(); return; }
                // open the game's menu instead of Unity's sample scene
                if (!EditorApplication.isPlayingOrWillChangePlaymode && SceneManager.GetActiveScene().path.EndsWith("SampleScene.unity"))
                    EditorSceneManager.OpenScene(ScenesDir + "/MainMenu.unity");
            };
        }

        [MenuItem("Dancing Skeleton/Rebuild All Scenes")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(ScenesDir);
            Directory.CreateDirectory(MatDir);
            AssetDatabase.Refresh();
            MakeMaterials();
            var profile = MakeVolumeProfile();

            BuildMenu(profile);
            BuildTemple(profile);
            BuildVictory(profile);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenesDir + "/MainMenu.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/Temple.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/Victory.unity", true),
            };
            AssetDatabase.SaveAssets();
            if (!Application.isBatchMode) EditorSceneManager.OpenScene(ScenesDir + "/MainMenu.unity");
            Debug.Log("[Dancing Skeleton] Scenes built. Open MainMenu and press Play!");
        }

        public static void BuildTestPlayer() { BuildAll(); BuildPlayerOnly(); }

        public static void BuildPlayerOnly()
        {
            GameIcon.Apply();

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenesDir + "/MainMenu.unity", ScenesDir + "/Temple.unity", ScenesDir + "/Victory.unity" },
                locationPathName = "Builds/Windows/SkeletonShuffle.exe",
                target = BuildTarget.StandaloneWindows64,
                options = System.Environment.GetCommandLineArgs().Length > 0 && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-devbuild") >= 0 ? BuildOptions.Development : BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[Dancing Skeleton] Build result: " + report.summary.result + " errors=" + report.summary.totalErrors);
        }

        // ================================================================== assets
        static Texture2D Tex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        static Material Mat(string name, Color c, Texture tex = null, Color? emission = null, float smooth = 0.15f, float metal = 0f)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", c);
            m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else m.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(m);
            return m;
        }

        static void MakeMaterials()
        {
            mDungeon = Mat("Dungeon", Color.white, Tex(Root + "/Models/Dungeon/dungeon_texture.png"));
            mSkeleton = Mat("Skeleton", Color.white, Tex(Root + "/Models/Characters/skeleton_texture.png"), null, 0.25f);
            mRogue = Mat("Explorer", Color.white, Tex(Root + "/Models/Characters/rogue_texture.png"));
            mGold = Mat("Gold", new Color(1f, 0.78f, 0.25f), null, new Color(0.6f, 0.4f, 0.05f), 0.85f, 1f);
            mNote = Mat("MusicNote", new Color(1f, 0.85f, 0.3f), null, new Color(2.2f, 1.5f, 0.3f), 0.6f, 0.3f);
            mIron = Mat("Iron", new Color(0.18f, 0.17f, 0.2f), null, null, 0.5f, 0.9f);
            mGem = Mat("Gem", new Color(1f, 0.1f, 0.3f), null, new Color(2f, 0.1f, 0.4f), 0.9f);
            mStone = Mat("Stone", new Color(0.45f, 0.42f, 0.48f), null, null, 0.1f);
            mDark = Mat("DarkStone", new Color(0.12f, 0.1f, 0.14f), null, null, 0.3f);
            mPadBase = Mat("PadBase", new Color(0.08f, 0.06f, 0.1f), null, new Color(0.15f, 0.05f, 0.2f), 0.8f);
            mDiscoBall = Mat("DiscoBall", new Color(0.9f, 0.9f, 1f), null, new Color(1.5f, 1.3f, 2f), 1f, 1f);
            for (int i = 0; i < 4; i++)
            {
                var c = MoveLibrary.ArrowColor((Arrow)i);
                mTiles[i] = Mat("PadTile_" + (Arrow)i, c * 0.4f, null, c * 0.4f, 0.85f);
            }
            AssetDatabase.SaveAssets();
        }

        static VolumeProfile MakeVolumeProfile()
        {
            string path = Root + "/Settings/TemplePost.asset";
            Directory.CreateDirectory(Root + "/Settings");
            AssetDatabase.DeleteAsset(path);
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);
            var bloom = p.Add<Bloom>(true); bloom.intensity.Override(0.9f); bloom.threshold.Override(0.95f); bloom.scatter.Override(0.65f);
            var vig = p.Add<Vignette>(true); vig.intensity.Override(0.32f); vig.smoothness.Override(0.45f);
            var tone = p.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.Neutral);
            var col = p.Add<ColorAdjustments>(true); col.postExposure.Override(0.35f); col.saturation.Override(12f); col.contrast.Override(8f);
            foreach (var c in p.components) { c.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector; AssetDatabase.AddObjectToAsset(c, p); }
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            return p;
        }

        static GameObject Model(string name)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/Dungeon/{name}.fbx");
            if (go == null) go = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/Characters/{name}.fbx");
            return go;
        }

        // ================================================================== placement helpers
        static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static void ApplyMat(GameObject go, Material m)
        {
            if (m == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var arr = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                for (int i = 0; i < arr.Length; i++) arr[i] = m;
                r.sharedMaterials = arr;
            }
        }

        static void StripColliders(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        }

        static GameObject Instance(string model, Transform parent)
        {
            var prefab = Model(model);
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            return go;
        }

        static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material m, bool collider = true, string name = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            if (name != null) go.name = name;
            ApplyMat(go, m);
            if (!collider) StripColliders(go);
            return go;
        }

        /// <summary>Places a model, auto-oriented along an axis and stretched to a length, with its bounds centred on pos.</summary>
        static GameObject Fit(string model, Transform parent, Vector3 pos, bool alongX, float length, bool topAtY, Material m, bool collide, Vector3 fallbackSize)
        {
            var go = Instance(model, parent);
            if (go == null)
            {
                var size = alongX ? fallbackSize : new Vector3(fallbackSize.z, fallbackSize.y, fallbackSize.x);
                var cpos = pos + Vector3.up * (topAtY ? -size.y / 2 : size.y / 2);
                return Prim(PrimitiveType.Cube, parent, cpos, size, mStone, collide, model);
            }
            go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; go.transform.localScale = Vector3.one;
            var b = WorldBounds(go);
            bool longX = b.size.x >= b.size.z;
            float len = Mathf.Max(b.size.x, b.size.z);
            float s = length > 0 ? length / len : 1f;
            go.transform.localScale = longX ? new Vector3(s, 1, 1) : new Vector3(1, 1, s);
            go.transform.rotation = Quaternion.Euler(0, alongX == longX ? 0 : 90, 0);
            b = WorldBounds(go);
            go.transform.position += new Vector3(pos.x - b.center.x, pos.y - (topAtY ? b.max.y : b.min.y), pos.z - b.center.z);
            ApplyMat(go, m);
            if (!collide) StripColliders(go);
            return go;
        }

        /// <summary>Places a model by its pivot (KayKit pivots are bottom-centre).</summary>
        static GameObject Prop(string model, Transform parent, Vector3 pos, float yaw, float scale = 1f, bool collide = true, Material m = null)
        {
            var go = Instance(model, parent);
            if (go == null) return Prim(PrimitiveType.Cube, parent, pos + Vector3.up * 0.5f * scale, Vector3.one * scale, mStone, collide, model);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * scale;
            ApplyMat(go, m ?? mDungeon);
            if (!collide) StripColliders(go);
            return go;
        }

        static GameObject Group(string name, Transform parent = null)
        {
            var g = new GameObject(name);
            if (parent) g.transform.SetParent(parent, false);
            return g;
        }

        static Light PointLight(Transform parent, Vector3 pos, Color c, float intensity, float range, bool flicker = false)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range;
            l.shadows = LightShadows.None;
            if (flicker) go.AddComponent<TorchFlicker>();
            return l;
        }

        static void FloorCollider(Transform parent, Vector3 center, Vector3 size)
        {
            var go = new GameObject("FloorCollider");
            go.transform.SetParent(parent, false);
            go.transform.position = center + Vector3.down * 0.25f;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(size.x, 0.5f, size.z);
        }

        static void InvisibleWall(Transform parent, Vector3 center, Vector3 size)
        {
            var go = new GameObject("InvisibleWall");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.AddComponent<BoxCollider>().size = size;
            go.layer = 2; // camera ignores it
        }

        static void SetLayer(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        /// <summary>Invisible slab sitting on top of a wall run, so nobody can jump onto the walls and out of the level.</summary>
        static void WallTopBlocker(Transform parent, Vector3 center, Vector3 size)
        {
            InvisibleWall(parent, new Vector3(center.x, 3.9f + 5f, center.z), new Vector3(size.x, 10f, size.z));
        }

        // ================================================================== characters
        static GameObject Character(string model, Material m, Transform parent, Vector3 pos, float yaw, float scale, string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var vis = Instance(model, root.transform);
            if (vis == null)
            {
                vis = new GameObject("Visual");
                vis.transform.SetParent(root.transform, false);
                Prim(PrimitiveType.Capsule, vis.transform, pos + Vector3.up * 1.1f, new Vector3(0.8f, 1.1f, 0.8f), m, false, "Body");
                Prim(PrimitiveType.Sphere, vis.transform, pos + Vector3.up * 2.4f, Vector3.one * 0.7f, m, false, "Head");
            }
            else
            {
                vis.name = "Visual";
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localRotation = Quaternion.identity;
                vis.transform.localScale = Vector3.one * scale;
                ApplyMat(vis, m);
                var anim = vis.GetComponent<Animation>();
                if (anim == null) anim = vis.AddComponent<Animation>();
                if (anim.GetClipCount() == 0)
                {
                    string path = AssetDatabase.GetAssetPath(Model(model));
                    foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                        if (o is AnimationClip c && !c.name.StartsWith("__preview")) anim.AddClip(c, c.name);
                }
                anim.playAutomatically = false;
                foreach (var smr in vis.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.updateWhenOffscreen = true;
            }
            var ca = root.AddComponent<CharacterAnimator>();
            ca.visual = vis.transform;
            SetLayer(root, 2); // characters don't push the camera around
            return root;
        }

        static CharacterController AddCC(GameObject go, float scale = 1f)
        {
            var cc = go.AddComponent<CharacterController>();
            cc.height = 2.2f * scale; cc.radius = 0.45f * scale; cc.center = new Vector3(0, 1.1f * scale + 0.05f, 0);
            cc.stepOffset = 0.45f; cc.slopeLimit = 50f; cc.skinWidth = 0.05f;
            return cc;
        }

        static GameObject Explorer(Transform parent, Vector3 pos, float yaw)
        {
            var p = Character("Rogue", mRogue, parent, pos, yaw, 1f, "Explorer");
            p.tag = "Player";
            AddCC(p);
            p.AddComponent<PlayerController>();
            return p;
        }

        static DanceMinion Minion(Transform parent, string name, Vector3 pos, Bounds area, Vector3[] wps, int teach, string model = "Skeleton_Minion")
        {
            var go = Character(model, mSkeleton, parent, pos, 0, 1f, name);
            AddCC(go);
            var m = go.AddComponent<DanceMinion>();
            m.displayName = name; m.areaCenter = area.center; m.areaSize = area.size; m.waypoints = wps; m.teachMove = teach;
            m.walkSpeed = 1.8f; m.chaseSpeed = 4.7f;
            return m;
        }

        static GameObject Dancer(Transform parent, string model, Vector3 pos, float yaw, float scale, float stepEvery, Material mat = null)
        {
            var go = Character(model, mat ?? mSkeleton, parent, pos, yaw, scale, model + "_Dancer");
            var d = go.AddComponent<IdleDancer>(); d.stepEvery = stepEvery;
            var cap = go.AddComponent<CapsuleCollider>(); cap.height = 2.2f * scale; cap.radius = 0.45f * scale; cap.center = Vector3.up * 1.1f * scale;
            return go;
        }

        // ================================================================== pickups
        static Pickup MusicNote(Transform parent, Vector3 pos)
        {
            var root = new GameObject("MusicNote");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var head = Prim(PrimitiveType.Sphere, root.transform, pos + new Vector3(-0.12f, -0.25f, 0), new Vector3(0.42f, 0.32f, 0.32f), mNote, false, "Head");
            head.transform.localRotation = Quaternion.Euler(0, 0, 25);
            Prim(PrimitiveType.Cylinder, root.transform, pos + new Vector3(0.08f, 0.15f, 0), new Vector3(0.07f, 0.42f, 0.07f), mNote, false, "Stem");
            var flag = Prim(PrimitiveType.Cube, root.transform, pos + new Vector3(0.22f, 0.45f, 0), new Vector3(0.3f, 0.09f, 0.06f), mNote, false, "Flag");
            flag.transform.localRotation = Quaternion.Euler(0, 0, -35);
            root.transform.localScale = Vector3.one * 1.3f;
            var p = root.AddComponent<Pickup>(); p.kind = PickupKind.Note; p.spin = 120f; p.bob = 0.18f;
            return p;
        }

        static Pickup KeyPickup(Transform parent, Vector3 pos, string keyName)
        {
            var root = new GameObject(keyName.Replace(" ", ""));
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var k = Instance("key", root.transform);
            if (k != null)
            {
                k.transform.localPosition = new Vector3(0.25f * 1.8f, 0, 0);
                k.transform.localRotation = Quaternion.Euler(0, 0, 90);
                k.transform.localScale = Vector3.one * 1.8f;
                ApplyMat(k, mGold); StripColliders(k);
            }
            else Prim(PrimitiveType.Cube, root.transform, pos, new Vector3(0.2f, 0.8f, 0.1f), mGold, false);
            PointLight(root.transform, pos, new Color(1f, 0.85f, 0.4f), 2.5f, 5f);
            var p = root.AddComponent<Pickup>(); p.kind = PickupKind.Key; p.keyName = keyName; p.spin = 90; p.bob = 0.15f;
            return p;
        }

        static GameObject CrownModel(Transform parent, Vector3 pos)
        {
            var root = new GameObject("GoldenCrown");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            Prim(PrimitiveType.Cylinder, root.transform, pos, new Vector3(0.7f, 0.09f, 0.7f), mGold, false, "Band");
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2 / 6;
                var off = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.32f;
                var spike = Prim(PrimitiveType.Cube, root.transform, pos + off + Vector3.up * 0.22f, new Vector3(0.11f, 0.32f, 0.11f), mGold, false, "Spike");
                spike.transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 45) * Quaternion.identity;
                spike.transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
                Prim(PrimitiveType.Sphere, root.transform, pos + off + Vector3.up * 0.42f, Vector3.one * 0.12f, i % 2 == 0 ? mGem : mGold, false, "Tip");
            }
            Prim(PrimitiveType.Sphere, root.transform, pos + new Vector3(0, 0.05f, -0.35f), Vector3.one * 0.16f, mGem, false, "FrontGem");
            return root;
        }

        // ================================================================== room building
        enum Side { N, E, S, W }

        static Vector3 SidePoint(Vector3 c, Side s, float along)
        {
            float h = N * T / 2f;
            switch (s)
            {
                case Side.N: return c + new Vector3(along, 0, h);
                case Side.S: return c + new Vector3(along, 0, -h);
                case Side.E: return c + new Vector3(h, 0, along);
                default: return c + new Vector3(-h, 0, along);
            }
        }

        static float InwardYaw(Side s) => s == Side.N ? 180 : s == Side.S ? 0 : s == Side.E ? -90 : 90;
        static Vector3 Inward(Side s) => Quaternion.Euler(0, InwardYaw(s), 0) * Vector3.forward;

        static void Room(Transform parent, string name, Vector3 c, params Side[] doors)
        {
            var g = Group(name, parent).transform;
            float h = N * T / 2f;
            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                {
                    var p = c + new Vector3((i - (N - 1) / 2f) * T, 0, (j - (N - 1) / 2f) * T);
                    Fit("floor_tile_large", g, p, true, T, true, mDungeon, false, new Vector3(T, 0.2f, T));
                }
            FloorCollider(g, c, new Vector3(N * T + 1, 0, N * T + 1));
            foreach (Side s in System.Enum.GetValues(typeof(Side)))
            {
                bool hasDoor = System.Array.IndexOf(doors, s) >= 0;
                for (int i = 0; i < N; i++)
                {
                    float along = (i - (N - 1) / 2f) * T;
                    var p = SidePoint(c, s, along);
                    bool alongX = s == Side.N || s == Side.S;
                    bool door = hasDoor && i == N / 2;
                    var piece = Fit(door ? "wall_doorway" : "wall", g, p, alongX, T, false, mDungeon, true, new Vector3(T, 4, 1));
                    if (door) RegisterDoor(piece, p);
                }
            }
            foreach (var sx in new[] { -1, 1 })
                foreach (var sz in new[] { -1, 1 })
                    Prop("pillar", g, c + new Vector3(sx * h, 0, sz * h), 0, 0.9f);
            float len = N * T + 2f;
            WallTopBlocker(g, c + new Vector3(0, 0, h), new Vector3(len, 0, 1.6f));
            WallTopBlocker(g, c + new Vector3(0, 0, -h), new Vector3(len, 0, 1.6f));
            WallTopBlocker(g, c + new Vector3(h, 0, 0), new Vector3(1.6f, 0, len));
            WallTopBlocker(g, c + new Vector3(-h, 0, 0), new Vector3(1.6f, 0, len));
        }

        static void Corridor(Transform parent, Vector3 from, Vector3 to)
        {
            var g = Group("Corridor", parent).transform;
            Vector3 dir = (to - from).normalized;
            bool alongX = Mathf.Abs(dir.x) > 0.5f;
            float h = N * T / 2f;
            Vector3 start = from + dir * h;
            int tiles = Mathf.RoundToInt((Spacing - N * T) / T);
            for (int i = 0; i < tiles; i++)
            {
                var p = start + dir * (T * (i + 0.5f));
                Fit("floor_tile_large", g, p, true, T, true, mDungeon, false, new Vector3(T, 0.2f, T));
                Vector3 side = alongX ? Vector3.forward : Vector3.right;
                Fit("wall", g, p + side * (T / 2), alongX, T, false, mDungeon, true, new Vector3(T, 4, 1));
                Fit("wall", g, p - side * (T / 2), alongX, T, false, mDungeon, true, new Vector3(T, 4, 1));
                if (i == 0) PointLight(g, p + Vector3.up * 3f, new Color(1f, 0.55f, 0.3f), 1.2f, 7f, true);
            }
            var center = start + dir * (tiles * T / 2f);
            Vector3 sideAxis = alongX ? Vector3.forward : Vector3.right;
            Vector3 runSize = alongX ? new Vector3(tiles * T, 0, 1.6f) : new Vector3(1.6f, 0, tiles * T);
            WallTopBlocker(g, center + sideAxis * (T / 2), runSize);
            WallTopBlocker(g, center - sideAxis * (T / 2), runSize);
            FloorCollider(g, center, alongX ? new Vector3(tiles * T + 1, 0, T + 1) : new Vector3(T + 1, 0, tiles * T + 1));
        }

        // ---- doors: every doorway's wooden door swings open; story gates keep theirs locked
        static readonly Dictionary<Vector3Int, Door> doorsByPoint = new Dictionary<Vector3Int, Door>();
        static Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x), 0, Mathf.RoundToInt(p.z));

        static Door AddDoor(GameObject doorway)
        {
            if (doorway == null) return null;
            foreach (var t in doorway.GetComponentsInChildren<Transform>())
                if (t.name.Contains("door") && t != doorway.transform)
                    return t.gameObject.GetComponent<Door>() ?? t.gameObject.AddComponent<Door>();
            return null;
        }

        static void RegisterDoor(GameObject doorway, Vector3 point)
        {
            var d = AddDoor(doorway);
            if (d != null) doorsByPoint[Key(point)] = d;
        }

        static Gate MakeGate(Transform parent, Vector3 doorPoint, bool alongX, string name, string lockedMessage)
        {
            if (doorsByPoint.TryGetValue(Key(doorPoint), out var door))
            {
                door.locked = true;
                door.lockedMessage = lockedMessage;
                var g = door.gameObject.AddComponent<Gate>();
                g.door = door;
                return g;
            }
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = doorPoint;
            root.transform.rotation = Quaternion.Euler(0, alongX ? 0 : 90, 0);
            for (int i = 0; i < 9; i++)
            {
                var bar = Prim(PrimitiveType.Cylinder, root.transform, Vector3.zero, new Vector3(0.12f, 1.9f, 0.12f), mIron, false, "Bar");
                bar.transform.localPosition = new Vector3(-1.6f + i * 0.4f, 1.9f, 0);
            }
            for (int k = 0; k < 3; k++)
            {
                var cross = Prim(PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(3.6f, 0.12f, 0.14f), mIron, false, "Cross");
                cross.transform.localPosition = new Vector3(0, 0.6f + k * 1.3f, 0);
                cross.transform.localRotation = Quaternion.identity;
            }
            var bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 2f, 0); bc.size = new Vector3(T, 4f, 0.5f);
            return root.AddComponent<Gate>();
        }

        static void Torch(Transform parent, Vector3 c, Side s, float along, float range = 10f, float intensity = 2.2f)
        {
            var wp = SidePoint(c, s, along);
            var inward = Inward(s);
            Prop("torch_mounted", parent, wp + inward * 0.5f + Vector3.up * 2.3f, InwardYaw(s), 1f, false);
            PointLight(parent, wp + inward * 1.3f + Vector3.up * 2.9f, new Color(1f, 0.58f, 0.28f), intensity, range, true);
        }

        static void Banner(Transform parent, Vector3 c, Side s, float along, string model = "banner_red")
        {
            Prop(model, parent, SidePoint(c, s, along), InwardYaw(s), 1f, false);
        }

        static ZoneTrigger Zone(Transform parent, string id, Vector3 pos, Vector3 size, bool once, float yaw = 0)
        {
            var go = new GameObject("Zone_" + id);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var z = go.AddComponent<ZoneTrigger>();
            z.zoneId = id; z.size = size; z.once = once;
            return z;
        }

        static Interactable Interact(GameObject go, string prompt, string id, float radius, string speaker = "", params string[] lines)
        {
            var it = go.AddComponent<Interactable>();
            it.prompt = prompt; it.interactionId = id; it.radius = radius; it.speaker = speaker; it.lines = lines;
            return it;
        }

        // ================================================================== scene setup
        static Camera SceneBasics(VolumeProfile profile, Color ambientSky, Color fogColor, float fogDensity, float moonIntensity)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientSky * 0.6f;
            RenderSettings.ambientGroundColor = ambientSky * 0.25f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.skybox = null;

            var moon = new GameObject("Moonlight");
            var l = moon.AddComponent<Light>();
            l.type = LightType.Directional; l.color = new Color(0.6f, 0.65f, 1f); l.intensity = moonIntensity;
            l.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(55, -35, 0);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = fogColor;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 200f; cam.fieldOfView = 55f;
            camGo.AddComponent<AudioListener>();
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            var vol = new GameObject("PostProcess").AddComponent<Volume>();
            vol.isGlobal = true; vol.sharedProfile = profile;
            return cam;
        }

        static void Save(Scene s, string name)
        {
            EditorSceneManager.SaveScene(s, $"{ScenesDir}/{name}.unity");
        }

        // ================================================================== MAIN MENU
        static void BuildMenu(VolumeProfile profile)
        {
            rng = new System.Random(1);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = SceneBasics(profile, new Color(0.25f, 0.2f, 0.35f), new Color(0.03f, 0.015f, 0.05f), 0.02f, 0.25f);
            var env = Group("Stage").transform;
            for (int i = -2; i <= 2; i++)
                for (int j = -2; j <= 2; j++)
                    Fit("floor_tile_large", env, new Vector3(i * T, 0, j * T), true, T, true, mDungeon, false, new Vector3(T, 0.2f, T));
            for (int i = -2; i <= 2; i++) Fit(i == 0 ? "wall_doorway" : "wall", env, new Vector3(i * T, 0, 10), true, T, false, mDungeon, false, new Vector3(T, 4, 1));
            foreach (var x in new[] { -6f, 6f }) Prop("pillar_decorated", env, new Vector3(x, 0, 5), 180, 1f, false);
            Prop("banner_red", env, new Vector3(-4, 0, 10), 180, 1f, false);
            Prop("banner_red", env, new Vector3(4, 0, 10), 180, 1f, false);
            Prop("chest_gold", env, new Vector3(0, 0, 7.5f), 180, 1f, false);
            Prop("coin_stack_large", env, new Vector3(-1.8f, 0, 7.8f), 30, 1f, false);
            Prop("coin_stack_large", env, new Vector3(1.9f, 0, 7.6f), -20, 1f, false);
            Prop("candle_triple", env, new Vector3(-3, 0, 6), 0, 1f, false);
            Prop("candle_triple", env, new Vector3(3, 0, 6), 0, 1f, false);
            CrownModel(env, new Vector3(0, 1.8f, 7.5f)).AddComponent<Spinner>().speed = new Vector3(0, 50, 0);

            var dancers = Group("Dancers").transform;
            Dancer(dancers, "Skeleton_Warrior", new Vector3(0, 0, 2), 180, 1.3f, 1.6f);
            Dancer(dancers, "Skeleton_Minion", new Vector3(-3.2f, 0, 3), 160, 1f, 2.1f);
            Dancer(dancers, "Skeleton_Mage", new Vector3(3.2f, 0, 3), 200, 1f, 1.8f);

            var lights = Group("Lights").transform;
            var pink = PointLight(lights, new Vector3(-4, 4, 0), new Color(1f, 0.3f, 0.8f), 4f, 14f); pink.gameObject.AddComponent<BeatPulse>();
            var blue = PointLight(lights, new Vector3(4, 4, 0), new Color(0.3f, 0.5f, 1f), 4f, 14f); blue.gameObject.AddComponent<BeatPulse>();
            PointLight(lights, new Vector3(0, 3, 7), new Color(1f, 0.8f, 0.4f), 3f, 8f, true);

            var orbit = cam.gameObject.AddComponent<OrbitCamera>();
            orbit.center = new Vector3(0, 0, 3); orbit.radius = 9; orbit.height = 2.6f; orbit.speed = 6; orbit.lookHeight = 1.8f;
            cam.transform.position = new Vector3(0, 2.6f, -6);
            cam.transform.LookAt(new Vector3(0, 1.8f, 3));

            new GameObject("MainMenu").AddComponent<MainMenuController>();
            Save(scene, "MainMenu");
        }

        // ================================================================== VICTORY
        static void BuildVictory(VolumeProfile profile)
        {
            rng = new System.Random(3);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = SceneBasics(profile, new Color(0.35f, 0.35f, 0.5f), new Color(0.06f, 0.06f, 0.14f), 0.015f, 0.8f);
            var env = Group("Ruins").transform;
            for (int i = -3; i <= 3; i++)
                for (int j = -3; j <= 3; j++)
                    Fit("floor_tile_large", env, new Vector3(i * T, 0, j * T), true, T, true, mDungeon, false, new Vector3(T, 0.2f, T));
            Prop("rubble_large", env, new Vector3(-6, 0, 10), 10, 1f, false);
            Prop("rubble_large", env, new Vector3(6, 0, 11), -15, 1f, false);
            var vdoor = AddDoor(Fit("wall_doorway", env, new Vector3(0, 0, 12), true, T, false, mDungeon, false, new Vector3(T, 4, 1)));
            if (vdoor != null) vdoor.startOpen = true;
            Prop("column", env, new Vector3(0, 0, 4), 0, 1f, false);
            CrownModel(env, new Vector3(0, 1.9f, 4)).AddComponent<Spinner>().speed = new Vector3(0, 70, 0);
            PointLight(env, new Vector3(0, 3.5f, 4), new Color(1f, 0.85f, 0.4f), 3f, 8f);
            Prop("chest_gold", env, new Vector3(-4, 0, 6), 160, 1f, false);
            Prop("coin_stack_large", env, new Vector3(4, 0, 6), 0, 1f, false);
            Prop("torch_lit", env, new Vector3(-5, 0, 0), 0, 1.5f, false);
            Prop("torch_lit", env, new Vector3(5, 0, 0), 0, 1.5f, false);
            PointLight(env, new Vector3(-5, 2.5f, 0), new Color(1f, 0.55f, 0.25f), 2.5f, 10f, true);
            PointLight(env, new Vector3(5, 2.5f, 0), new Color(1f, 0.55f, 0.25f), 2.5f, 10f, true);

            var dancers = Group("Party").transform;
            Dancer(dancers, "Rogue", new Vector3(-1.6f, 0, 1.5f), 180, 1f, 1.5f, mRogue);
            Dancer(dancers, "Skeleton_Warrior", new Vector3(1.6f, 0, 1.5f), 180, 1.3f, 1.5f);
            Dancer(dancers, "Skeleton_Minion", new Vector3(-4f, 0, 3f), 160, 1f, 2f);
            Dancer(dancers, "Skeleton_Mage", new Vector3(4f, 0, 3f), 200, 1f, 1.7f);
            var party = PointLight(dancers, new Vector3(0, 5, 0), new Color(1f, 0.4f, 0.9f), 3f, 14f);
            var bp = party.gameObject.AddComponent<BeatPulse>(); bp.hueShift = 1f;

            var orbit = cam.gameObject.AddComponent<OrbitCamera>();
            orbit.center = new Vector3(0, 0, 2.5f); orbit.radius = 8.5f; orbit.height = 2.4f; orbit.speed = 7; orbit.lookHeight = 1.4f;
            cam.transform.position = new Vector3(0, 2.4f, -6);

            new GameObject("Victory").AddComponent<VictoryController>();
            Save(scene, "Victory");
        }

        // ================================================================== TEMPLE
        static void BuildTemple(VolumeProfile profile)
        {
            rng = new System.Random(2);
            doorsByPoint.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = SceneBasics(profile, new Color(0.28f, 0.24f, 0.38f), new Color(0.025f, 0.015f, 0.04f), 0.011f, 0.35f);

            Vector3 F = new Vector3(0, 0, -Spacing), H = Vector3.zero, G = new Vector3(Spacing, 0, 0), D = new Vector3(-Spacing, 0, 0), X = new Vector3(0, 0, Spacing);
            float h = N * T / 2f;
            var world = Group("Temple").transform;

            Room(world, "Foyer", F, Side.N, Side.S);
            Room(world, "GreatHall", H, Side.N, Side.E, Side.S, Side.W);
            Room(world, "GalleryOfLostNotes", G, Side.W);
            Room(world, "DiscoCrypt", D, Side.E);
            Room(world, "TreasureChamber", X, Side.S);
            Corridor(world, F, H);
            Corridor(world, H, G);
            Corridor(world, H, D);
            Corridor(world, H, X);

            var gates = Group("Gates", world).transform;
            var gateEast = MakeGate(gates, H + new Vector3(h, 0, 0), false, "Gate_Gallery", "The door is sealed with rhythm magic. Maybe that skeleton can open it...");
            var gateWest = MakeGate(gates, H + new Vector3(-h, 0, 0), false, "Gate_Disco", "The door is sealed with rhythm magic. Maybe that skeleton can open it...");
            var gateNorth = MakeGate(gates, H + new Vector3(0, 0, h), true, "Gate_Treasure", "The treasure door won't budge. It has two keyholes... and Sir Rattleton is standing right in front of it.");
            var gateExit = MakeGate(gates, F + new Vector3(0, 0, -h), true, "Gate_Exit", "The entrance has sealed itself shut. The only way out is through the temple.");

            // ---------------------------------------------------- outside courtyard (the way out)
            var outside = Group("Courtyard", world).transform;
            for (int i = -1; i <= 1; i++)
                for (int j = 0; j < 3; j++)
                    Fit("floor_tile_large", outside, F + new Vector3(i * T, 0, -h - T * (j + 0.5f)), true, T, true, mDungeon, false, new Vector3(T, 0.2f, T));
            FloorCollider(outside, F + new Vector3(0, 0, -h - 1.5f * T), new Vector3(3 * T, 0, 3 * T));
            InvisibleWall(outside, F + new Vector3(-1.5f * T - 0.5f, 2, -h - 1.5f * T), new Vector3(1, 6, 3 * T));
            InvisibleWall(outside, F + new Vector3(1.5f * T + 0.5f, 2, -h - 1.5f * T), new Vector3(1, 6, 3 * T));
            InvisibleWall(outside, F + new Vector3(0, 2, -h - 3 * T - 0.5f), new Vector3(3 * T, 6, 1));
            Prop("torch_lit", outside, F + new Vector3(-3, 0, -h - 2), 0, 1.4f, false);
            Prop("torch_lit", outside, F + new Vector3(3, 0, -h - 2), 0, 1.4f, false);
            PointLight(outside, F + new Vector3(0, 3, -h - 4), new Color(0.6f, 0.7f, 1f), 2.5f, 12f);
            Zone(outside, "exit", F + new Vector3(0, 1, -h - 2f * T), new Vector3(3 * T, 4, 2 * T), false);

            // ---------------------------------------------------- FOYER
            var foyer = Group("FoyerProps", world).transform;
            Torch(foyer, F, Side.E, 2); Torch(foyer, F, Side.W, 2);
            Banner(foyer, F, Side.E, -6); Banner(foyer, F, Side.W, -6);
            Prop("rubble_large", foyer, F + new Vector3(-5.5f, 0, -7.2f), 0, 0.7f, true);
            Prop("barrel_large", foyer, F + new Vector3(7, 0, -7), 0, 0.9f);
            Prop("barrel_large", foyer, F + new Vector3(7.5f, 0, -4.8f), 30, 0.8f);
            Prop("crates_stacked", foyer, F + new Vector3(-7.2f, 0, 6.8f), 15, 1f);
            Prop("candle_triple", foyer, F + new Vector3(2.5f, 0, -1), 0, 1f, false);
            var tablet = Prop("column", foyer, F + new Vector3(3.5f, 0, -3), 0, 1.1f);
            Prim(PrimitiveType.Cube, tablet.transform, F + new Vector3(3.5f, 1.75f, -3), new Vector3(1.3f, 0.9f, 0.25f), mStone, false, "TabletFace");
            Interact(tablet, "Read the stone tablet", null, 2.8f, "Stone Tablet",
                "\"Here stands the Temple of KING MAMBO THE MAGNIFICENT, who conquered seven kingdoms using only interpretive dance.\"",
                "\"His Golden Crown rests within, guarded forever by his most loyal knight, Sir Rattleton.\"",
                "\"Whosoever seeketh the crown must first learn to BOOGIE. Thou hast been warned.\"",
                "(Someone has scratched underneath: 'the skeleton is actually kind of nice')");
            MusicNote(world, F + new Vector3(-6, 1.1f, 2)).name = "Note_Foyer";
            var spawn = new GameObject("Spawn_Start").transform; spawn.SetParent(world, false);
            spawn.SetPositionAndRotation(F + new Vector3(0, 0.1f, -5), Quaternion.identity);
            Zone(world, "cp_foyer", F + new Vector3(0, 1, -5), new Vector3(N * T, 4, 8), false);

            // ---------------------------------------------------- GREAT HALL
            var hall = Group("HallProps", world).transform;
            foreach (var sx in new[] { -6.5f, 6.5f })
                foreach (var sz in new[] { -6.5f, 6.5f })
                    Prop("pillar_decorated", hall, H + new Vector3(sx, 0, sz), sz > 0 ? 180 : 0, 1f);
            Banner(hall, H, Side.N, -5, "banner_patternA_yellow"); Banner(hall, H, Side.N, 5, "banner_patternA_yellow");
            Banner(hall, H, Side.S, -5); Banner(hall, H, Side.S, 5);
            Torch(hall, H, Side.E, -5); Torch(hall, H, Side.W, -5); Torch(hall, H, Side.E, 5); Torch(hall, H, Side.W, 5);
            Prop("candle_triple", hall, H + new Vector3(-2, 0, 7.5f), 0, 1f, false);
            Prop("candle_triple", hall, H + new Vector3(2, 0, 7.5f), 0, 1f, false);
            PointLight(hall, H + new Vector3(0, 4, 4), new Color(0.7f, 0.5f, 1f), 2f, 12f);
            var bonelord = Character("Skeleton_Warrior", mSkeleton, world, H + new Vector3(0, 0, 6.2f), 180, 1.35f, "SirRattleton");
            var cap = bonelord.AddComponent<CapsuleCollider>(); cap.height = 3f; cap.radius = 0.7f; cap.center = Vector3.up * 1.5f;
            Interact(bonelord, "Talk to Sir Rattleton", "bonelord", 3.6f);
            var aside = new GameObject("Rattleton_Aside").transform; aside.SetParent(world, false);
            aside.SetPositionAndRotation(H + new Vector3(-4f, 0, 7f), Quaternion.Euler(0, 140, 0));
            Zone(world, "hub_intro", H + new Vector3(0, 1, -3), new Vector3(N * T, 4, 8), true);
            Zone(world, "cp_hall", H + new Vector3(0, 1, -7), new Vector3(N * T, 4, 5), false, 0);

            var hallBounds = new Bounds(H + Vector3.up, new Vector3(N * T - 2, 6, N * T - 2));
            var escape = new List<GameObject>();
            escape.Add(Minion(world, "Panicking Minion", H + new Vector3(-5, 0, -2), hallBounds,
                new[] { H + new Vector3(-5, 0, -2), H + new Vector3(-5, 0, 3), H + new Vector3(-2, 0, 0) }, -1).gameObject);
            escape.Add(Minion(world, "Party Minion", H + new Vector3(5, 0, 2), hallBounds,
                new[] { H + new Vector3(5, 0, 2), H + new Vector3(5, 0, -3), H + new Vector3(2, 0, 0) }, -1).gameObject);
            var foyerBounds = new Bounds(F + Vector3.up, new Vector3(N * T - 2, 6, N * T - 2));
            escape.Add(Minion(world, "Last-Dance Minion", F + new Vector3(0, 0, 3), foyerBounds,
                new[] { F + new Vector3(-5, 0, 3), F + new Vector3(5, 0, 3) }, -1).gameObject);

            // ---------------------------------------------------- GALLERY OF LOST NOTES
            var gal = Group("GalleryProps", world).transform;
            Torch(gal, G, Side.N, -4); Torch(gal, G, Side.S, -4); Torch(gal, G, Side.N, 5); Torch(gal, G, Side.S, 5);
            Banner(gal, G, Side.E, -5, "banner_patternA_yellow"); Banner(gal, G, Side.E, 5, "banner_patternA_yellow");
            Prop("crates_stacked", gal, G + new Vector3(-3, 0, 5.5f), 10);
            Prop("barrel_large", gal, G + new Vector3(2, 0, 6), 0, 0.9f);
            Prop("box_stacked", gal, G + new Vector3(-1, 0, -5.5f), 0, 1f);
            Prop("crates_stacked", gal, G + new Vector3(2.5f, 0, -6), -20);
            Prop("barrel_large", gal, G + new Vector3(-8, 0, -6), 0, 0.8f);
            Prop("table_long_decorated_A", gal, G + new Vector3(7.5f, 0, 6.5f), 90, 1f);
            var box = Prop("chest_gold", gal, G + new Vector3(7.3f, 0, 0), -90, 1.2f);
            box.name = "MusicBox";
            Interact(box, "Use the music box", "musicbox", 3.0f);
            PointLight(gal, G + new Vector3(6, 3, 0), new Color(1f, 0.8f, 0.4f), 2.2f, 7f);
            var musicKey = KeyPickup(world, G + new Vector3(7.3f, 2.2f, 0), "Key of Melody");
            MusicNote(world, G + new Vector3(-6, 1.1f, 7.5f)).name = "Note_G1";
            MusicNote(world, G + new Vector3(6, 1.1f, -7.5f)).name = "Note_G2";
            MusicNote(world, G + new Vector3(0, 1.1f, 0)).name = "Note_G3";
            MusicNote(world, G + new Vector3(6.5f, 2.55f, 3.5f)).name = "Note_G4_Jump";
            MusicNote(world, G + new Vector3(-5, 2.55f, -6.5f)).name = "Note_G5_Jump";
            var galBounds = new Bounds(G + Vector3.up, new Vector3(N * T - 2, 6, N * T - 2));
            Minion(world, "Rumba Minion", G + new Vector3(-6, 0, 3), galBounds,
                new[] { G + new Vector3(-6, 0, 3), G + new Vector3(5, 0, 3), G + new Vector3(5, 0, 8), G + new Vector3(-6, 0, 8) }, 1);
            Minion(world, "Pelvis Minion", G + new Vector3(5, 0, -8), galBounds,
                new[] { G + new Vector3(5, 0, -8), G + new Vector3(-6, 0, -8), G + new Vector3(-6, 0, -3), G + new Vector3(5, 0, -3) }, 2, "Skeleton_Rogue");
            Zone(world, "gallery_hint", G + new Vector3(-7, 1, 0), new Vector3(4, 4, 6), true);
            Zone(world, "cp_gallery", G + new Vector3(-12.5f, 1, 0), new Vector3(3, 4, 4), false, 90);

            // ---------------------------------------------------- DISCO CRYPT
            var disco = Group("DiscoProps", world).transform;
            Banner(disco, D, Side.N, -5); Banner(disco, D, Side.S, -5);
            Torch(disco, D, Side.N, 6, 8, 1.2f); Torch(disco, D, Side.S, 6, 8, 1.2f);
            var padRoot = new GameObject("DancePad"); padRoot.transform.SetParent(world, false);
            Vector3 padC = D + new Vector3(1.5f, 0, 0);
            padRoot.transform.position = padC;
            Prim(PrimitiveType.Cube, padRoot.transform, padC + Vector3.up * 0.03f, new Vector3(9.6f, 0.06f, 9.6f), mPadBase, false, "PadFrame");
            Prim(PrimitiveType.Cube, padRoot.transform, padC + Vector3.up * 0.07f, new Vector3(2.8f, 0.06f, 2.8f), mDark, false, "Center");
            var simon = padRoot.AddComponent<SimonPad>();
            // Arrow layout seen from the doorway (facing west): Up = west, Down = east, Left = south, Right = north
            Vector3[] offs = { new Vector3(-3, 0, 0), new Vector3(3, 0, 0), new Vector3(0, 0, -3), new Vector3(0, 0, 3) };
            float[] arrowYaw = { -90, 90, 180, 0 };
            for (int i = 0; i < 4; i++)
            {
                var tile = Prim(PrimitiveType.Cube, padRoot.transform, padC + offs[i] + Vector3.up * 0.09f, new Vector3(2.8f, 0.1f, 2.8f), mTiles[i], false, "Tile_" + (Arrow)i);
                simon.tiles[i] = tile.GetComponent<Renderer>();
                simon.lights[i] = PointLight(padRoot.transform, padC + offs[i] * 1.2f + Vector3.up * 3f, MoveLibrary.ArrowColor((Arrow)i), 2.2f, 6f);
                // arrow drawn on the tile
                var shaft = Prim(PrimitiveType.Cube, tile.transform, Vector3.zero, Vector3.one, mDark, false, "ArrowShaft");
                shaft.transform.localPosition = new Vector3(0, 0.55f, 0); shaft.transform.localRotation = Quaternion.Euler(0, arrowYaw[i], 0);
                shaft.transform.localScale = new Vector3(0.12f, 0.2f, 0.55f);
                shaft.transform.position += shaft.transform.forward * -0.1f;
                var headA = Prim(PrimitiveType.Cube, tile.transform, Vector3.zero, Vector3.one, mDark, false, "ArrowHeadA");
                headA.transform.localRotation = Quaternion.Euler(0, arrowYaw[i] + 45, 0);
                headA.transform.localScale = new Vector3(0.1f, 0.2f, 0.35f);
                headA.transform.position = tile.transform.position + Vector3.up * 0.06f + Quaternion.Euler(0, arrowYaw[i], 0) * new Vector3(-0.22f, 0, 0.55f);
                var headB = Prim(PrimitiveType.Cube, tile.transform, Vector3.zero, Vector3.one, mDark, false, "ArrowHeadB");
                headB.transform.localRotation = Quaternion.Euler(0, arrowYaw[i] - 45, 0);
                headB.transform.localScale = new Vector3(0.1f, 0.2f, 0.35f);
                headB.transform.position = tile.transform.position + Vector3.up * 0.06f + Quaternion.Euler(0, arrowYaw[i], 0) * new Vector3(0.22f, 0, 0.55f);
            }
            var ball = Prim(PrimitiveType.Sphere, padRoot.transform, padC + Vector3.up * 3.6f, Vector3.one * 0.8f, mDiscoBall, false, "DiscoBall");
            ball.AddComponent<Spinner>().speed = new Vector3(0, 90, 0);
            var dl = PointLight(padRoot.transform, padC + Vector3.up * 3.2f, new Color(1f, 0.3f, 0.9f), 2.5f, 14f);
            dl.gameObject.AddComponent<BeatPulse>().hueShift = 1f;
            Prop("table_long_decorated_A", disco, D + new Vector3(-5.6f, 0, 0), 0, 1f);
            Prop("candle_triple", disco, D + new Vector3(-8, 0, 3), 0, 1f, false);
            Prop("candle_triple", disco, D + new Vector3(-8, 0, -3), 0, 1f, false);
            var dj = Character("Skeleton_Mage", mSkeleton, world, D + new Vector3(-7.4f, 0, 0), 90, 1.1f, "DJSkelly");
            var djCap = dj.AddComponent<CapsuleCollider>(); djCap.height = 2.4f; djCap.radius = 0.5f; djCap.center = Vector3.up * 1.2f;
            Interact(dj, "Talk to DJ Skelly", "dj", 4.2f);
            simon.dj = dj.GetComponent<CharacterAnimator>();
            var djKey = KeyPickup(world, D + new Vector3(-4, 1.4f, 0), "Key of Groove");
            Dancer(disco, "Skeleton_Minion", D + new Vector3(-3.5f, 0, 7.5f), 200, 1f, 1.7f);
            Dancer(disco, "Skeleton_Rogue", D + new Vector3(-3.5f, 0, -7.5f), -20, 1f, 2.3f);
            Dancer(disco, "Skeleton_Minion", D + new Vector3(6, 0, 7.8f), 210, 0.9f, 1.9f);
            MusicNote(world, D + new Vector3(7, 1.1f, -7.5f)).name = "Note_Disco";
            Zone(world, "disco_hint", D + new Vector3(7, 1, 0), new Vector3(4, 4, 6), true);
            Zone(world, "cp_disco", D + new Vector3(12.5f, 1, 0), new Vector3(3, 4, 4), false, -90);

            // ---------------------------------------------------- TREASURE CHAMBER
            var tre = Group("TreasureProps", world).transform;
            Banner(tre, X, Side.N, -5, "banner_patternA_yellow"); Banner(tre, X, Side.N, 5, "banner_patternA_yellow");
            Banner(tre, X, Side.E, 0, "banner_patternA_yellow"); Banner(tre, X, Side.W, 0, "banner_patternA_yellow");
            Torch(tre, X, Side.E, -5); Torch(tre, X, Side.W, -5);
            Prop("column", tre, X + new Vector3(0, 0, 4), 0, 1f);
            foreach (var sx in new[] { -1, 1 })
            {
                Prop("chest_gold", tre, X + new Vector3(sx * 5.5f, 0, 6.5f), 180 + sx * 20, 1f);
                Prop("coin_stack_large", tre, X + new Vector3(sx * 3.5f, 0, 7.5f), sx * 30, 1f, false);
                Prop("coin_stack_large", tre, X + new Vector3(sx * 7.5f, 0, 3f), sx * 60, 0.8f, false);
                Prop("sword_shield_gold", tre, X + new Vector3(sx * 8.8f, 1.2f, -2f), sx * -90, 1f, false);
                Prop("candle_triple", tre, X + new Vector3(sx * 1.6f, 0, 2.6f), 0, 1f, false);
                Prop("pillar_decorated", tre, X + new Vector3(sx * 6.5f, 0, -5f), 0, 1f);
            }
            var crownGo = CrownModel(world, X + new Vector3(0, 1.9f, 4));
            var crown = crownGo.AddComponent<Pickup>(); crown.kind = PickupKind.Crown; crown.radius = 1.7f; crown.spin = 45; crown.bob = 0.1f;
            PointLight(tre, X + new Vector3(0, 4f, 3f), new Color(1f, 0.8f, 0.35f), 4f, 12f);
            var spawnT = new GameObject("Spawn_Treasure").transform; spawnT.SetParent(world, false);
            spawnT.SetPositionAndRotation(X + new Vector3(0, 0.1f, 0), Quaternion.Euler(0, 180, 0));

            // falling rock template for the escape
            var rock = Prop("rubble_large", world, new Vector3(0, -50, 0), 0, 0.15f, false);
            rock.name = "RockTemplate";
            var rb = rock.AddComponent<Rigidbody>(); rb.mass = 5;
            var rc = rock.AddComponent<BoxCollider>(); rc.size = new Vector3(8, 3.5f, 3.2f); rc.center = new Vector3(0, 1.75f, 0);
            SetLayer(rock, 2);
            rock.SetActive(false);

            // ---------------------------------------------------- player, camera, game manager
            var player = Explorer(world, spawn.position, 0);
            var tpc = cam.gameObject.AddComponent<ThirdPersonCamera>();
            tpc.target = player.transform;
            cam.transform.position = spawn.position + new Vector3(0, 4, -7);
            cam.transform.LookAt(spawn.position + Vector3.up * 1.5f);

            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            gm.player = player.GetComponent<PlayerController>();
            gm.cam = tpc;
            gm.bonelord = bonelord.GetComponent<CharacterAnimator>();
            gm.bonelordAside = aside;
            gm.dj = dj.GetComponent<CharacterAnimator>();
            gm.simon = simon;
            gm.musicBox = box.transform;
            gm.musicBoxKey = musicKey;
            gm.djKey = djKey;
            gm.crown = crown;
            gm.gateEast = gateEast; gm.gateWest = gateWest; gm.gateNorth = gateNorth; gm.gateExit = gateExit;
            gm.escapeMinions = escape.ToArray();
            gm.spawnStart = spawn; gm.spawnTreasure = spawnT;
            gm.rockPrefab = rock;
            Save(scene, "Temple");
        }
    }
}
