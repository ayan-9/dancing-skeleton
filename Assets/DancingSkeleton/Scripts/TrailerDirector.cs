using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DancingSkeleton
{
    /// <summary>
    /// Run the build with "-trailer" to film the cinematic trailer from the real game: it stages every shot in the
    /// Temple scene, overlays the story captions and records 30 fps JPG frames next to the executable (TrailerFrames/).
    /// The editor tool "Dancing Skeleton > Encode Trailer" then muxes the frames with the trailer music into an MP4.
    /// </summary>
    public class TrailerDirector : MonoBehaviour
    {
        const int FPS = 30;
        const float Length = 39.97f;

        static string outDir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-trailer") < 0) return;
            outDir = Path.Combine(Application.dataPath, "..", "TrailerFrames");
            if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
            Directory.CreateDirectory(outDir);
            GameManager.CinematicMode = true;
            Application.runInBackground = true;
            AudioListener.volume = 0f;
            var go = new GameObject("TrailerDirector");
            DontDestroyOnLoad(go);
            go.AddComponent<TrailerDirector>();
        }

        // ---------------------------------------------------------------- cast & set
        GameManager gm;
        Camera cam;
        Transform explorer;
        CharacterAnimator exAnim, boss, dj;
        CharacterAnimator rumba, pelvis, run1, run2;
        Volume fx; DepthOfField dof;
        float t;            // trailer time (seconds)
        int frame;
        int shot = -1;
        float shake;
        float nextRock;
        int stepIndex;
        float nextStep;

        // ---------------------------------------------------------------- overlay
        Canvas overlay;
        Font serif;
        Text captionTop, captionBottom, title, subtitle, small;
        Image flash, black, dim;

        struct Caption { public float a, b; public string text; public bool top; public bool big; }
        readonly List<Caption> captions = new List<Caption>();

        class Shot
        {
            public float t0, t1;
            public Vector3 pa, la, pb, lb;
            public float fov = 50f;
            public Vector3 focus;
            public Action setup;
            public Action<float> update; // u = 0..1 through the shot
        }
        readonly List<Shot> shots = new List<Shot>();

        IEnumerator Start()
        {
            Time.captureFramerate = FPS;
            SceneManager.LoadScene("Temple");
            yield return null; yield return null; yield return null;
            Setup();
            AudioSynth.TrailerClock = true;
            AudioSynth.TrailerStart = Time.time;
            AudioSynth.I.Play(Track.None);
            float start = Time.time;
            while (frame < Mathf.CeilToInt(Length * FPS))
            {
                t = frame / (float)FPS;
                Direct();
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(outDir, $"frame_{frame:00000}.jpg"), tex.EncodeToJPG(93));
                Destroy(tex);
                frame++;
            }
            File.WriteAllText(Path.Combine(outDir, "done.txt"), $"{frame} frames {Screen.width}x{Screen.height}");
            Application.Quit();
        }

        // ================================================================ setup
        void Setup()
        {
            gm = GameManager.I;
            cam = Camera.main;
            gm.cam.enabled = false;
            cam.fieldOfView = 50f;

            explorer = gm.player.transform;
            exAnim = explorer.GetComponent<CharacterAnimator>();
            gm.player.enabled = false;
            explorer.GetComponent<CharacterController>().enabled = false;
            boss = gm.bonelord;
            dj = gm.dj;
            for (int i = 0; i < gm.moves.Length; i++) gm.moves[i] = true;   // for the Move Book shot
            gm.notes = 7; gm.keys = 2;

            foreach (var m in FindObjectsByType<DanceMinion>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                m.enabled = false;
                var cc = m.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
                if (m.name.StartsWith("Rumba")) rumba = m.GetComponent<CharacterAnimator>();
                if (m.name.StartsWith("Pelvis")) pelvis = m.GetComponent<CharacterAnimator>();
            }
            run1 = Activate(gm.escapeMinions[0]);
            run2 = Activate(gm.escapeMinions[1]);
            run1.gameObject.SetActive(false); run2.gameObject.SetActive(false);

            gm.gateEast.Open(); gm.gateWest.Open(); gm.gateNorth.Open();
            gm.simon.leaveDistance = 9999f;
            foreach (var z in FindObjectsByType<ZoneTrigger>(FindObjectsSortMode.None)) z.enabled = false;
            foreach (var d in FindObjectsByType<Door>(FindObjectsSortMode.None)) if (!d.locked) d.Open();

            // cinematic grade on top of the game's own post-processing
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            dof = profile.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.focusDistance.Override(6f); dof.focalLength.Override(55f); dof.aperture.Override(3.2f);
            var grain = profile.Add<FilmGrain>(true); grain.type.Override(FilmGrainLookup.Medium2); grain.intensity.Override(0.32f); grain.response.Override(0.75f);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.42f); vig.smoothness.Override(0.5f);
            var col = profile.Add<ColorAdjustments>(true); col.contrast.Override(16f); col.saturation.Override(14f); col.postExposure.Override(0.45f);
            var go = new GameObject("TrailerGrade");
            fx = go.AddComponent<Volume>(); fx.isGlobal = true; fx.priority = 10; fx.sharedProfile = profile;

            BuildOverlay();
            BuildTimeline();
        }

        CharacterAnimator Activate(GameObject g)
        {
            g.SetActive(true);
            var m = g.GetComponent<DanceMinion>(); if (m) m.enabled = false;
            var cc = g.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
            return g.GetComponent<CharacterAnimator>();
        }

        // ================================================================ overlay
        Text MakeText(Transform parent, string name, int size, FontStyle style, Vector2 anchor, Vector2 pos, Color color)
        {
            var t = UIKit.Label(parent, name, "", size, anchor, pos, new Vector2(1800, 300), TextAnchor.MiddleCenter, color, false);
            t.font = serif; t.fontStyle = style;
            var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.9f); sh.effectDistance = new Vector2(3, -3);
            var ol = t.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0, 0, 0, 0.55f); ol.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        void BuildOverlay()
        {
            serif = Font.CreateDynamicFontFromOSFont(new[] { "Palatino Linotype", "Book Antiqua", "Georgia", "Times New Roman" }, 64);
            overlay = UIKit.MakeCanvas("TrailerOverlay", 100);
            var r = overlay.transform;
            dim = UIKit.Stretch(r, "Dim", new Color(0, 0, 0, 0)); dim.raycastTarget = false;
            // 2.39:1 letterbox
            var top = UIKit.Rect(r, "BarTop", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 138));
            top.gameObject.AddComponent<Image>().color = Color.black;
            var bot = UIKit.Rect(r, "BarBottom", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 138));
            bot.gameObject.AddComponent<Image>().color = Color.black;

            captionTop = MakeText(r, "CaptionTop", 54, FontStyle.Bold, new Vector2(0.5f, 1), new Vector2(0, -250), new Color(1f, 0.86f, 0.5f));
            captionBottom = MakeText(r, "CaptionBottom", 46, FontStyle.Italic, new Vector2(0.5f, 0), new Vector2(0, 250), new Color(0.97f, 0.94f, 0.88f));
            title = MakeText(r, "Title", 168, FontStyle.Bold, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Color(1f, 0.8f, 0.3f));
            subtitle = MakeText(r, "Subtitle", 34, FontStyle.Normal, new Vector2(0.5f, 0.5f), new Vector2(0, -95), new Color(0.97f, 0.94f, 0.88f));
            small = MakeText(r, "Small", 44, FontStyle.Italic, new Vector2(0.5f, 0.5f), Vector2.zero, new Color(0.97f, 0.94f, 0.88f));
            title.text = Spaced("DANCING SKELETON");
            title.fontSize = 112;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            subtitle.text = "LEARN THE MOVES   •   CLAIM THE CROWN   •   ESCAPE THE TEMPLE";
            small.text = "Are you ready to dance?";
            foreach (var x in new[] { title, subtitle, small }) x.color = new Color(x.color.r, x.color.g, x.color.b, 0);

            black = UIKit.Stretch(r, "Black", Color.black); black.raycastTarget = false;
            flash = UIKit.Stretch(r, "Flash", new Color(1, 1, 1, 0)); flash.raycastTarget = false;
            // keep the title above the black fade so it can fade out last
            title.transform.SetAsLastSibling(); subtitle.transform.SetAsLastSibling(); small.transform.SetAsLastSibling();
            flash.transform.SetAsLastSibling();
        }

        static string Spaced(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var ch in s) { sb.Append(ch); sb.Append(ch == ' ' ? "  " : " "); }
            return sb.ToString().TrimEnd();
        }

        void Cap(float a, float b, string text, bool top = false, bool big = false) => captions.Add(new Caption { a = a, b = b, text = text, top = top, big = big });

        // ================================================================ the cut
        void BuildTimeline()
        {
            Vector3 X = new Vector3(0, 0, 28);

            // ---- STORY
            Cap(0.7f, 3.55f, "Long ago, an ancient king built a mysterious temple...");
            Cap(3.9f, 7.3f, "...to protect his magical treasure — the Golden Crown.");
            Cap(7.7f, 11.0f, "A skeleton guard was appointed to protect it... forever.");
            Cap(11.4f, 13.35f, "But there's a twist...");
            Cap(13.55f, 14.3f, Spaced("HE DOESN'T ATTACK."), true);
            Cap(14.3f, 15.15f, Spaced("HE DANCES!"), true, true);
            // ---- FEATURES (cut on every bar)
            Cap(15.3f, 17.1f, Spaced("EXPLORE THE ANCIENT TEMPLE"), true);
            Cap(17.3f, 18.9f, Spaced("COLLECT THE MUSICAL NOTES"), true);
            Cap(19.1f, 20.9f, Spaced("FIND THE ANCIENT KEYS"), true);
            Cap(21.1f, 22.7f, Spaced("SURVIVE SURPRISE DANCE-OFFS"), true);
            Cap(22.9f, 24.4f, Spaced("SOLVE THE DISCO PUZZLE"), true);
            Cap(24.6f, 26.1f, Spaced("LEARN HIS LEGENDARY MOVES"), true);
            Cap(26.3f, 28.1f, Spaced("WIN THE GRAND DANCE-OFF"), true);
            Cap(28.3f, 29.9f, Spaced("CLAIM THE GOLDEN CROWN"), true);
            Cap(30.1f, 31.75f, Spaced("THEN... ESCAPE!"), true, true);
            Cap(31.95f, 33.6f, Spaced("BEFORE THE TEMPLE COLLAPSES"), true);

            // S1 courtyard, the explorer arrives at the sealed temple
            shots.Add(new Shot
            {
                t0 = 0f, t1 = 3.7f, pa = new Vector3(1.1f, 0.9f, -49.6f), la = new Vector3(0, 2.3f, -38), pb = new Vector3(0.35f, 1.55f, -45.2f), lb = new Vector3(0, 2.5f, -38),
                fov = 48, focus = new Vector3(0, 1.2f, -41.5f),
                setup = () => { Put(explorer, new Vector3(0, 0, -41.6f), 0); exAnim.Play("idle"); },
            });
            // S2 the Golden Crown
            shots.Add(new Shot
            {
                t0 = 3.7f, t1 = 7.5f, pa = new Vector3(-3.4f, 2.9f, 27.2f), la = X + new Vector3(0, 1.8f, 4), pb = new Vector3(2.8f, 2.55f, 27.0f), lb = X + new Vector3(0, 1.9f, 4),
                fov = 42, focus = X + new Vector3(0, 1.95f, 4),
                setup = () => Put(explorer, new Vector3(0, 0, -80), 0),
            });
            // S3 the guardian awakens
            shots.Add(new Shot
            {
                t0 = 7.5f, t1 = 11.2f, pa = new Vector3(-0.4f, 0.55f, -1.2f), la = new Vector3(0, 0.9f, 6.2f), pb = new Vector3(-0.2f, 1.05f, 2.4f), lb = new Vector3(0, 1.5f, 6.2f),
                fov = 44, focus = new Vector3(0, 1f, 6.2f),
                setup = () =>
                {
                    Put(explorer, new Vector3(-1.1f, 0, 1.4f), 5); exAnim.Play("idle");
                    Put(boss.transform, new Vector3(0, 0, 6.2f), 180); boss.Play("lie");
                },
                update = u => { if (Once(ref sAwake, t > 7.75f)) boss.PlayOnce("awaken", "idle"); },
            });
            // S4 close-up: but there's a twist
            shots.Add(new Shot
            {
                t0 = 11.2f, t1 = 13.5f, pa = new Vector3(1.3f, 1.45f, 2.6f), la = new Vector3(0, 2.45f, 6.2f), pb = new Vector3(0.5f, 1.6f, 3.2f), lb = new Vector3(0, 2.55f, 6.2f),
                fov = 40, focus = new Vector3(0, 2.5f, 5.9f),
                setup = () => { boss.Play("idle"); },
                update = u => { if (Once(ref sTaunt, t > 11.6f)) boss.PlayOnce("taunt", "idle"); },
            });
            // S5 HE DANCES
            shots.Add(new Shot
            {
                t0 = 13.5f, t1 = 15.2f, pa = new Vector3(-3.2f, 1.3f, 2.4f), la = new Vector3(0, 1.9f, 6.2f), pb = new Vector3(-1.6f, 1.15f, 3.4f), lb = new Vector3(0, 2.0f, 6.2f),
                fov = 46, focus = new Vector3(0, 1.8f, 6.2f),
                setup = () => { Dance(boss, 0.94f); Put(explorer, new Vector3(-80, 0, 0), 0); PartyLights(new Vector3(0, 0, 4)); },
            });
            // F1 explore
            shots.Add(new Shot
            {
                t0 = 15.2f, t1 = 17.2f, pa = new Vector3(20.6f, 5.6f, -8.2f), la = new Vector3(28, 0.6f, 0), pb = new Vector3(22.8f, 4.6f, -6.6f), lb = new Vector3(28.5f, 0.8f, 0.6f),
                fov = 50, focus = new Vector3(24, 1, 0),
                setup = () =>
                {
                    Undance(boss);
                    Put(explorer, new Vector3(21f, 0, -0.4f), 90); exAnim.Play("walk");
                    Put(rumba.transform, new Vector3(22.5f, 0, 3), 90); rumba.Play("walk");
                    Put(pelvis.transform, new Vector3(33f, 0, -3), -90); pelvis.Play("walk");
                },
                update = u =>
                {
                    Move(explorer, Vector3.right * 2.3f);
                    Move(rumba.transform, Vector3.right * 1.8f);
                    Move(pelvis.transform, Vector3.left * 1.8f);
                },
            });
            // F2 musical note close-up
            shots.Add(new Shot
            {
                t0 = 17.2f, t1 = 19.0f, pa = new Vector3(26.5f, 1.05f, -1.35f), la = new Vector3(28, 1.15f, 0), pb = new Vector3(26.95f, 1.25f, -0.85f), lb = new Vector3(28, 1.2f, 0),
                fov = 34, focus = new Vector3(28, 1.15f, 0),
                setup = () => { Put(explorer, new Vector3(31.6f, 0, 1.6f), -120); exAnim.Play("walk"); },
                update = u => Move(explorer, (new Vector3(28, 0, 0) - new Vector3(31.6f, 0, 1.6f)).normalized * 1.4f),
            });
            // F3 ancient key
            shots.Add(new Shot
            {
                t0 = 19.0f, t1 = 21.0f, pa = new Vector3(31.4f, 1.55f, -1.5f), la = new Vector3(33.4f, 1.3f, 0), pb = new Vector3(31.5f, 1.6f, 1.5f), lb = new Vector3(33.4f, 1.3f, 0),
                fov = 36, focus = new Vector3(33.4f, 1.3f, 0),
                setup = () =>
                {
                    gm.musicBoxKey.transform.position = new Vector3(33.4f, 1.3f, 0);
                    gm.musicBoxKey.ResetHome();
                    gm.musicBoxKey.gameObject.SetActive(true);
                    Put(explorer, new Vector3(-80, 0, 0), 0);
                },
            });
            // F4 surprise dance-off (the real battle UI)
            shots.Add(new Shot
            {
                t0 = 21.0f, t1 = 22.8f, pa = new Vector3(30.45f, 1.5f, 3.0f), la = new Vector3(30.45f, 1.3f, -2), pb = new Vector3(30.45f, 1.4f, 2.1f), lb = new Vector3(30.45f, 1.35f, -2),
                fov = 46, focus = new Vector3(30.45f, 1.2f, -2),
                setup = () =>
                {
                    gm.musicBoxKey.gameObject.SetActive(false);
                    Put(explorer, new Vector3(29.2f, 0, -2), 90);
                    Put(pelvis.transform, new Vector3(31.7f, 0, -2), -90);
                    DanceBattle.I.Begin(BattleMode.Challenge, pelvis, "Pelvis Minion", new[] { 2 }, 2, 99f, null);
                },
                update = u => { if (Once(ref sSimon, t > 21.75f)) gm.simon.StartGame(null); },
            });
            // F5 the disco puzzle
            shots.Add(new Shot
            {
                t0 = 22.8f, t1 = 24.5f, pa = new Vector3(-22.2f, 6.6f, -6.8f), la = new Vector3(-27f, 0, 0), pb = new Vector3(-23.4f, 5.6f, -4.2f), lb = new Vector3(-27.6f, 0.4f, 0),
                fov = 50, focus = new Vector3(-26.5f, 0.5f, 0),
                setup = () =>
                {
                    DanceBattle.I.Cancel();
                    Put(explorer, new Vector3(-26.5f, 0, 0), -90); Dance(exAnim, 0.94f);
                },
            });
            // F6 learn his moves (Move Book)
            shots.Add(new Shot
            {
                t0 = 24.5f, t1 = 26.2f, pa = new Vector3(-2.3f, 1.5f, -1.4f), la = new Vector3(0.6f, 1.25f, 1), pb = new Vector3(1.0f, 1.4f, -2.3f), lb = new Vector3(0.7f, 1.25f, 1),
                fov = 46, focus = new Vector3(0, 1.2f, 1),
                setup = () =>
                {
                    Undance(exAnim);
                    Put(explorer, new Vector3(0, 0, 1), 200); exAnim.Play("dance_loop"); exAnim.SetGroove(0.8f);
                    Dance(boss, 0.94f);
                    GameUI.I.ShowBook(true);
                    nextStep = t;
                },
                update = u =>
                {
                    if (t >= nextStep)
                    {
                        nextStep += 0.47f;
                        exAnim.StepForArrow(MoveLibrary.Moves[3].combo[stepIndex++ % 4]);
                    }
                },
            });
            // F7 the Grand Dance-Off (real battle UI)
            shots.Add(new Shot
            {
                t0 = 26.2f, t1 = 28.2f, pa = new Vector3(4.8f, 0.9f, 2.0f), la = new Vector3(0, 1.8f, 4.8f), pb = new Vector3(4.0f, 1.05f, 2.9f), lb = new Vector3(0, 1.95f, 4.9f),
                fov = 42, focus = new Vector3(0, 1.6f, 4.8f),
                setup = () =>
                {
                    GameUI.I.ShowBook(false);
                    Undance(boss); Undance(exAnim);
                    Put(boss.transform, new Vector3(0, 0, 6.2f), 180);
                    Put(explorer, new Vector3(0, 0, 3.3f), 0);
                    DanceBattle.I.Begin(BattleMode.Final, boss, "Sir Rattleton", new[] { 3, 1, 0, 2 }, 3, 99f, null);
                },
            });
            // F8 claim the crown
            shots.Add(new Shot
            {
                t0 = 28.2f, t1 = 30.0f, pa = new Vector3(0.95f, 1.0f, 23.4f), la = X + new Vector3(0, 1.9f, 4), pb = new Vector3(0.7f, 1.25f, 25.1f), lb = X + new Vector3(0, 1.95f, 4),
                fov = 42, focus = X + new Vector3(0, 1.6f, 2.5f),
                setup = () =>
                {
                    DanceBattle.I.Cancel();
                    Put(explorer, X + new Vector3(0, 0, -2.2f), 0); exAnim.Play("walk");
                },
                update = u =>
                {
                    if (t < 29.35f) Move(explorer, Vector3.forward * 2.4f);
                    else if (Once(ref sGrab, true)) exAnim.PlayOnce("pickup", "idle");
                },
            });
            // F9 escape through the Great Hall
            shots.Add(new Shot
            {
                t0 = 30.0f, t1 = 31.85f, fov = 50,
                setup = () =>
                {
                    gm.crown.gameObject.SetActive(false);
                    gm.gateExit.Open();
                    Put(explorer, new Vector3(0, 0, 8.6f), 180); exAnim.Play("run");
                    run1.gameObject.SetActive(true); run2.gameObject.SetActive(true);
                    Put(run1.transform, new Vector3(-0.9f, 0, 12.2f), 180); run1.Play("run");
                    Put(run2.transform, new Vector3(1.1f, 0, 13.4f), 180); run2.Play("run");
                    Put(boss.transform, new Vector3(-4, 0, 7), 140); boss.Play("idle");
                    GameUI.I.SetTimer("ESCAPE!  9");
                },
                update = u =>
                {
                    Move(explorer, Vector3.back * 6.4f);
                    Move(run1.transform, Vector3.back * 6.0f);
                    Move(run2.transform, Vector3.back * 5.8f);
                    GameUI.I.SetTimer($"ESCAPE!  {9 - Mathf.FloorToInt((t - 30f))}");
                    Rocks(explorer.position, 0.22f);
                    shake = 0.55f;
                },
            });
            // F10 out of the temple doors
            shots.Add(new Shot
            {
                t0 = 31.85f, t1 = 33.75f, pa = new Vector3(2.6f, 0.75f, -49.2f), la = new Vector3(0, 1.6f, -40), pb = new Vector3(2.0f, 0.9f, -48.6f), lb = new Vector3(0, 1.6f, -40.5f),
                fov = 46, focus = new Vector3(0, 1.2f, -42),
                setup = () =>
                {
                    Put(explorer, new Vector3(0, 0, -35.2f), 180); exAnim.Play("run");
                    Put(run1.transform, new Vector3(-0.8f, 0, -31.6f), 180); run1.Play("run");
                    Put(run2.transform, new Vector3(0.9f, 0, -30.4f), 180); run2.Play("run");
                    GameUI.I.SetTimer("ESCAPE!  7");
                },
                update = u =>
                {
                    Move(explorer, Vector3.back * 5.2f);
                    Move(run1.transform, Vector3.back * 5.0f);
                    Move(run2.transform, Vector3.back * 4.9f);
                    GameUI.I.SetTimer($"ESCAPE!  {7 - Mathf.FloorToInt((t - 31.85f))}");
                    Rocks(new Vector3(0, 0, -36), 0.3f);
                    shake = 0.35f;
                },
            });
            // TITLE: the dance party (shown after the silent break)
            shots.Add(new Shot
            {
                t0 = 33.75f, t1 = Length + 1f, pa = new Vector3(0, 1.55f, -0.8f), la = new Vector3(0, 2.1f, 6.2f), pb = new Vector3(0, 1.75f, 1.6f), lb = new Vector3(0, 2.25f, 6.2f),
                fov = 46, focus = new Vector3(0, 1.6f, 5.6f),
                setup = () =>
                {
                    GameUI.I.SetTimer("");
                    run1.gameObject.SetActive(false); run2.gameObject.SetActive(false);
                    Put(boss.transform, new Vector3(0, 0, 6.4f), 180); Dance(boss, 0.94f);
                    Put(explorer, new Vector3(-2.3f, 0, 5.2f), 165); Dance(exAnim, 0.94f);
                    Put(rumba.transform, new Vector3(2.3f, 0, 5.2f), 195); Dance(rumba, 0.94f);
                    Put(pelvis.transform, new Vector3(-4.4f, 0, 7.2f), 150); Dance(pelvis, 1.41f);
                    Put(dj.transform, new Vector3(4.4f, 0, 7.2f), 210); Dance(dj, 1.41f);
                },
            });
        }

        bool sAwake, sTaunt, sGrab, sSimon;
        static bool Once(ref bool flag, bool cond) { if (flag || !cond) return false; flag = true; return true; }

        // ================================================================ per frame
        void Direct()
        {
            // which shot?
            int idx = shots.FindIndex(s => t >= s.t0 && t < s.t1);
            if (idx < 0) idx = shots.Count - 1;
            if (idx != shot) { shot = idx; shots[idx].setup?.Invoke(); }
            var sh = shots[idx];
            float u = Mathf.Clamp01((t - sh.t0) / (sh.t1 - sh.t0));
            if (idx == shots.Count - 1) u = Mathf.Clamp01((t - 35.45f) / (Length - 35.45f));
            sh.update?.Invoke(u);

            // camera
            Vector3 pos, look;
            if (idx == 13) // F9: tracking ahead of the runner
            {
                pos = explorer.position + new Vector3(0.7f, 1.7f, -5.2f);
                look = explorer.position + new Vector3(0, 1.3f, 1.5f);
                sh.focus = explorer.position + Vector3.up;
            }
            else
            {
                float e = u * u * u * (u * (u * 6 - 15) + 10);
                pos = Vector3.Lerp(sh.pa, sh.pb, e);
                look = Vector3.Lerp(sh.la, sh.lb, e);
            }
            shake = Mathf.MoveTowards(shake, 0, Time.deltaTime);
            Vector3 jitter = new Vector3(Mathf.PerlinNoise(t * 9f, 1) - 0.5f, Mathf.PerlinNoise(t * 9f, 2) - 0.5f, 0) * shake * 0.35f;
            cam.transform.position = pos + jitter;
            cam.transform.rotation = Quaternion.LookRotation(look - pos);
            cam.fieldOfView = sh.fov;
            dof.focusDistance.Override(Vector3.Distance(pos, sh.focus));

            Overlay();
        }

        void Overlay()
        {
            // fade in from black, hard cut to black for the silent break, title on the hit
            float blackA = 0;
            if (t < 1.0f) blackA = 1f - t / 1.0f;
            if (t >= 33.75f && t < 35.45f) blackA = 1;
            if (t >= 35.45f) blackA = 0;
            if (t > Length - 0.9f) blackA = Mathf.Clamp01((t - (Length - 0.9f)) / 0.8f);
            black.color = new Color(0, 0, 0, blackA);

            // captions
            captionTop.text = ""; captionBottom.text = "";
            foreach (var c in captions)
            {
                if (t < c.a || t > c.b) continue;
                float a = Mathf.Min(Mathf.Clamp01((t - c.a) / 0.3f), Mathf.Clamp01((c.b - t) / 0.25f));
                var txt = c.top ? captionTop : captionBottom;
                txt.text = c.text;
                txt.fontSize = c.big ? 92 : (c.top ? 54 : 46);
                var col = txt.color; col.a = a; txt.color = col;
                float s = c.big ? Mathf.Lerp(1.35f, 1f, Mathf.Clamp01((t - c.a) / 0.18f)) : Mathf.Lerp(1.06f, 1f, Mathf.Clamp01((t - c.a) / 0.5f));
                txt.rectTransform.localScale = Vector3.one * s;
            }

            // "are you ready to dance?" on black
            SetAlpha(small, Mathf.Min(Mathf.Clamp01((t - 34.0f) / 0.4f), Mathf.Clamp01((35.3f - t) / 0.2f)));

            // title slam
            float tt = t - 35.45f;
            SetAlpha(title, tt < 0 ? 0 : Mathf.Clamp01(tt / 0.12f) * (1f - Mathf.Clamp01((t - (Length - 0.5f)) / 0.45f)));
            title.rectTransform.localScale = Vector3.one * (tt < 0 ? 1 : Mathf.Lerp(1.3f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(tt / 0.45f), 3)));
            SetAlpha(subtitle, Mathf.Clamp01((t - 36.7f) / 0.6f) * (1f - Mathf.Clamp01((t - (Length - 0.6f)) / 0.5f)));
            flash.color = new Color(1, 1, 1, tt < 0 ? 0 : Mathf.Clamp01(1f - tt / 0.45f) * 0.85f);
            dim.color = new Color(0, 0, 0, tt < 0 ? 0 : Mathf.Clamp01(tt / 0.5f) * 0.32f);
        }

        static void SetAlpha(Text t, float a) { var c = t.color; c.a = a; t.color = c; }

        // ================================================================ helpers
        static void Put(Transform tr, Vector3 pos, float yaw) { tr.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); }
        void Move(Transform tr, Vector3 velocity) { tr.position += velocity * Time.deltaTime; }

        void Dance(CharacterAnimator a, float every)
        {
            var d = a.GetComponent<IdleDancer>() ?? a.gameObject.AddComponent<IdleDancer>();
            d.stepEvery = every; d.enabled = true;
            a.Play("dance_loop"); a.SetGroove(1f);
        }

        void Undance(CharacterAnimator a)
        {
            var d = a.GetComponent<IdleDancer>();
            if (d) Destroy(d);
            a.SetGroove(0); a.Play("idle");
        }

        void Rocks(Vector3 around, float every)
        {
            if (t < nextRock || gm.rockPrefab == null) return;
            nextRock = t + every;
            var p = around + new Vector3(UnityEngine.Random.Range(-3.5f, 3.5f), 7f, UnityEngine.Random.Range(-4f, 2f));
            var r = Instantiate(gm.rockPrefab, p, UnityEngine.Random.rotation);
            r.SetActive(true);
            r.transform.localScale *= UnityEngine.Random.Range(0.6f, 1.2f);
            Destroy(r, 3f);
        }

        bool partyLit;
        void PartyLights(Vector3 c)
        {
            if (partyLit) return;
            partyLit = true;
            Color[] cols = { new Color(1f, 0.3f, 0.8f), new Color(0.3f, 0.55f, 1f) };
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("PartyLight");
                go.transform.position = c + new Vector3(i == 0 ? -4 : 4, 4, 0);
                var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = cols[i]; l.intensity = 3.5f; l.range = 13;
                go.AddComponent<BeatPulse>();
            }
        }
    }
}
