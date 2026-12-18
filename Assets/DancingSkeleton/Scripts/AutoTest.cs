using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DancingSkeleton
{
    /// <summary>
    /// Smoke test: run the build with "-autotest" and it plays the whole game automatically,
    /// saving screenshots and a log next to the executable. Does nothing in normal play.
    /// </summary>
    public class AutoTest : MonoBehaviour
    {
        public static bool Active;
        public static bool ForceLose;   // autoplay presses wrong arrows (to test losing)
        static string outDir;
        static bool Web;
        static void Write(string line) { if (Web) Debug.Log("[AT] " + line); else File.AppendAllText(Path.Combine(outDir, "log.txt"), line + "\n"); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            bool web = Application.platform == RuntimePlatform.WebGLPlayer;
            bool on = web ? (Application.absoluteURL ?? "").Contains("autotest") : Array.IndexOf(Environment.GetCommandLineArgs(), "-autotest") >= 0;
            if (!on) return;
            Active = true;
            // Web: no file system access, so the log goes to the browser console (prefixed "[AT]").
            Web = web;
            if (!Web)
            {
                outDir = Path.Combine(Application.dataPath, "..", "AutoTest");
                Directory.CreateDirectory(outDir);
                File.WriteAllText(Path.Combine(outDir, "log.txt"), "");
            }
            Application.logMessageReceived += (msg, stack, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    Write($"[{type}] {msg}\n{stack}");
            };
            if (!Web)
            {
                Application.quitting += () => Write("QUITTING\n" + Environment.StackTrace);
                Application.wantsToQuit += () => { Write("WANTS TO QUIT\n" + Environment.StackTrace); return true; };
            }
            var go = new GameObject("AutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<AutoTest>();
        }

        static void Log(string s) { Write($"[{Time.time:0.0}] {s}"); }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            if (!Web) ScreenCapture.CaptureScreenshot(Path.Combine(outDir, name + ".png"));
            Log("shot " + name);
            yield return null;
        }

        IEnumerator Wait(Func<bool> cond, float timeout, string what)
        {
            float t = 0, beat = 0;
            while (!cond() && t < timeout)
            {
                t += Time.deltaTime; beat += Time.deltaTime;
                if (beat > 2f && GameManager.I != null)
                {
                    beat = 0;
                    var gm = GameManager.I;
                    Log($"  .. {what}: locked={gm.InputLocked} battle={DanceBattle.I.Active} pos={PlayerController.I.transform.position} ts={Time.timeScale}");
                }
                yield return null;
            }
            Log((cond() ? "OK   " : "FAIL ") + what + $" ({t:0.0}s)");
        }

        /// <summary>Walks the player through waypoints with real movement (doors and walls apply).</summary>
        IEnumerator Walk(string what, float timeout, params Vector3[] points)
        {
            float t = 0;
            foreach (var pt in points)
            {
                PlayerController.AutoTarget = pt;
                while (t < timeout)
                {
                    if (PlayerController.I == null) { Log("OK   walked " + what + " (left the scene)"); PlayerController.AutoTarget = null; yield break; }
                    var d = PlayerController.I.transform.position - pt; d.y = 0;
                    if (d.magnitude < 0.8f) break;
                    t += Time.deltaTime;
                    yield return null;
                }
            }
            PlayerController.AutoTarget = null;
            var last = points[points.Length - 1];
            var e = PlayerController.I.transform.position - last; e.y = 0;
            Log((e.magnitude < 0.8f ? "OK   walked " : "FAIL walk ") + what + $" ({t:0.0}s) pos={PlayerController.I.transform.position}");
        }

        static int fails;
        static void Check(bool ok, string what) { if (!ok) fails++; Log((ok ? "PASS " : "BUG  ") + what); }

        static void Go(Vector3 p, float yaw) { PlayerController.I.Teleport(p, yaw); ThirdPersonCamera.I.SnapBehind(); }

        IEnumerator Shoot10() { yield return new WaitForSeconds(6f); yield return Shot("10_escape"); }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(2.5f);
            yield return Shot("01_menu");
            SceneManager.LoadScene("Temple");
            yield return new WaitForSeconds(3.5f);
            var gm = GameManager.I;
            yield return Wait(() => gm.phase == Phase.Explore && !gm.InputLocked, 30, "arrival dialogue");
            yield return Shot("02_foyer");

            // QA: the entrance must stay sealed at the start
            yield return Walk("into sealed exit door (expect FAIL)", 6, new Vector3(0, 0, -41));
            Check(PlayerController.I.transform.position.z > -38.2f, "exit door blocks the way out at the start");

            // QA: pause freezes dialogue
            var tablet = Array.Find(FindObjectsByType<Interactable>(FindObjectsSortMode.None), i => i.prompt.Contains("tablet"));
            Go(tablet.transform.position + new Vector3(-1.5f, 0.2f, 0), 90);
            yield return null;
            tablet.Use();
            yield return new WaitForSeconds(0.2f);
            gm.SetPausedForTest(true);
            yield return new WaitForSecondsRealtime(3f);
            Check(GameUI.I.DialogueActive, "dialogue stays open while paused (no auto-advance)");
            gm.SetPausedForTest(false);
            yield return Wait(() => !GameUI.I.DialogueActive, 20, "tablet dialogue finishes");

            // QA: try to climb out of the level from the rubble in the foyer
            Go(new Vector3(-5.5f, 3.2f, -28 - 7.2f), 180);
            for (int k = 0; k < 6; k++)
            {
                PlayerController.AutoTarget = new Vector3(-5.5f, 0, -45f);
                yield return new WaitForSeconds(0.25f);
                PlayerController.I.SendMessage("ForceJump", SendMessageOptions.DontRequireReceiver);
                yield return new WaitForSeconds(0.4f);
            }
            PlayerController.AutoTarget = null;
            yield return new WaitForSeconds(1f);
            Check(PlayerController.I.transform.position.y < 3.5f && PlayerController.I.transform.position.z > -38.5f, $"can't climb onto the walls (pos {PlayerController.I.transform.position})");

            // collect the foyer note so there's something to lose later
            Go(new Vector3(0, 0.2f, -33), 0);
            yield return Walk("to foyer note", 15, new Vector3(-6, 0, -26));
            Check(gm.notes == 1, "foyer note collected by walking into it");

            // Great Hall: Sir Rattleton wakes up and teaches the Femur Shuffle
            yield return Walk("foyer -> great hall (2 doors)", 25, new Vector3(0, 0, -23), new Vector3(0, 0, -6));
            yield return new WaitForSeconds(3f);
            yield return Shot("03_rattleton_intro");
            yield return Wait(() => DanceBattle.I.Active, 30, "intro battle starts");
            yield return new WaitForSeconds(2.5f);
            yield return Shot("04_dance_lesson");
            yield return Wait(() => gm.gateEast.open && !gm.InputLocked, 60, "side gates open after lesson");

            // the treasure door must stay shut for now
            yield return Walk("treasure door is locked (expect FAIL)", 6, new Vector3(0, 0, 13));
            Log(PlayerController.I.transform.position.z < 10.5f ? "OK   treasure door blocked while locked" : "FAIL treasure door let the player through");

            // Gallery: get caught by both minions and learn their moves
            yield return Walk("hall -> gallery (2 doors)", 25, new Vector3(0, 0, 0), new Vector3(22, 0, 0));

            // QA: lose the first minion battle -> note flies home, player respawns at the gallery entrance
            ForceLose = true;
            int notesBefore = gm.notes;
            yield return Wait(() => DanceBattle.I.Active, 30, "minion catches player");
            yield return Wait(() => !DanceBattle.I.Active, 40, "battle ends");
            ForceLose = false;
            yield return new WaitForSeconds(2f);
            Check(gm.notes == notesBefore - 1, $"losing costs a note ({notesBefore} -> {gm.notes})");
            var foyerNote = GameObject.Find("Note_Foyer");
            Check(foyerNote != null && foyerNote.activeInHierarchy, "lost note returned to where it was found");
            Check(PlayerController.I.transform.position.x < 18.5f, $"respawned at the gallery entrance (pos {PlayerController.I.transform.position})");
            Check(!gm.moves[1] && !gm.moves[2], "no move learned from a lost battle");
            Go(new Vector3(22, 0.2f, 0), 90);
            yield return new WaitForSeconds(2f);
            yield return Shot("05_gallery");
            yield return Wait(() => gm.moves[1] || gm.moves[2], 40, "first minion move");
            // open floor next to each patrol route (clear of crates and boxes)
            Go(new Vector3(28 + 4, 0.2f, gm.moves[1] ? -2 : 2), 90);
            yield return Wait(() => gm.moves[1] && gm.moves[2], 60, "both minion moves");
            yield return Wait(() => !gm.InputLocked, 20, "unlock");

            // notes + music box
            foreach (var p in FindObjectsByType<Pickup>(FindObjectsSortMode.None))
                if (p.kind == PickupKind.Note && p.gameObject.activeInHierarchy) gm.Collect(p);
            Log("notes=" + gm.notes);
            Go(new Vector3(28 + 4.5f, 0.2f, 0), 90);
            yield return new WaitForSeconds(0.5f);
            gm.OnInteract("musicbox", null);
            yield return Wait(() => gm.musicBoxKey.gameObject.activeSelf, 10, "music box key appears");
            yield return new WaitForSeconds(0.5f);
            yield return Shot("06_music_box_key");
            Go(gm.musicBoxKey.transform.position - Vector3.up * 1f, 90);
            yield return Wait(() => gm.keys == 1, 5, "collect music box key");

            // Disco: Simon pad (autoplayed), then the Skull Spin lesson
            Go(new Vector3(24, 0.2f, 0), -90);
            yield return Walk("gallery -> disco (4 doors)", 40, new Vector3(-22, 0, 0));
            yield return new WaitForSeconds(1f);
            // QA: walking out of the disco stops DJ Skelly's game
            gm.OnInteract("dj", null);
            yield return Wait(() => gm.simon.Running, 40, "simon starts (first try)");
            Go(new Vector3(-12, 0.2f, 0), 90);
            yield return new WaitForSeconds(3f);
            Check(!gm.simon.Running, "disco game stops when the player leaves");
            Go(new Vector3(-28 + 6, 0.2f, 0), -90);
            yield return new WaitForSeconds(1f);
            gm.OnInteract("dj", null);
            yield return Wait(() => gm.simon.Running, 40, "simon starts");
            yield return new WaitForSeconds(4f);
            yield return Shot("07_disco_pad");
            yield return Wait(() => DanceBattle.I.Active, 120, "skull spin lesson");
            yield return Wait(() => gm.djKey.gameObject.activeSelf, 40, "dj key appears");
            yield return Wait(() => !gm.InputLocked, 20, "unlock");
            Go(gm.djKey.transform.position - Vector3.up * 1f, -90);
            yield return Wait(() => gm.keys == 2, 5, "collect dj key");
            Log($"moves={string.Join(",", gm.moves)} keys={gm.keys}");

            // Grand Dance-Off
            Go(new Vector3(0, 0.2f, 3), 0);
            yield return new WaitForSeconds(0.5f);
            gm.OnInteract("bonelord", null);
            yield return Wait(() => DanceBattle.I.Active, 30, "final dance-off starts");
            yield return new WaitForSeconds(3f);
            yield return Shot("08_grand_dance_off");
            yield return Wait(() => gm.gateNorth.open && !gm.InputLocked, 90, "treasure gate open");

            // Crown + escape
            Go(new Vector3(0, 0.2f, 28 - 2), 0);
            yield return new WaitForSeconds(1.5f);
            yield return Shot("09_treasure");
            gm.escapeSeconds = 4f;   // QA: let the timer run out once
            Go(new Vector3(0, 0.2f, 28 + 3), 0);
            yield return Wait(() => gm.phase == Phase.Escape, 40, "escape phase");
            float before = gm.EscapeLeft;
            gm.SetPausedForTest(true);
            yield return new WaitForSecondsRealtime(1.5f);
            Check(Mathf.Approximately(before, gm.EscapeLeft), "escape timer frozen while paused");
            gm.SetPausedForTest(false);
            yield return Wait(() => GameStats.collapses == 1, 20, "temple collapses when time runs out");
            gm.escapeSeconds = 75f;
            yield return Wait(() => gm.phase == Phase.Escape && !gm.InputLocked, 20, "back in escape after collapse");
            Check(PlayerController.I.transform.position.z > 24f && gm.EscapeLeft > 60f, $"collapse resets to the treasure room with a fresh timer ({gm.EscapeLeft:0})");
            yield return new WaitForSeconds(1f);
            StartCoroutine(Shoot10());
            yield return Walk("treasure -> exit (4 doors + exit door)", 90, new Vector3(0, 0, 18), new Vector3(0, 0, -45));
            yield return Wait(() => SceneManager.GetActiveScene().name == "Victory", 20, "victory scene");
            yield return new WaitForSeconds(3f);
            yield return Shot("11_victory");
            Log($"QA checks failed: {fails}");
            Log("done");
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }
    }
}
