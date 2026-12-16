using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DancingSkeleton
{
    /// <summary>
    /// Run the build with "-touchtest": plays through dialogue, movement, jumping, interacting, Settings and a
    /// dance battle using only the on-screen touch controls, saving screenshots and a log in TouchTest/.
    /// </summary>
    public class TouchTest : MonoBehaviour
    {
        static string outDir;
        static int fails;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-touchtest") < 0) return;
            outDir = Path.Combine(Application.dataPath, "..", "TouchTest");
            Directory.CreateDirectory(outDir);
            File.WriteAllText(Path.Combine(outDir, "log.txt"), "");
            Application.logMessageReceived += (m, st, ty) => { if (ty == LogType.Error || ty == LogType.Exception) Log($"[{ty}] {m}\n{st}"); };
            Application.runInBackground = true;
            TouchInput.ForceOn = true;
            var go = new GameObject("TouchTest"); DontDestroyOnLoad(go); go.AddComponent<TouchTest>();
        }

        static void Log(string s) => File.AppendAllText(Path.Combine(outDir, "log.txt"), $"[{Time.time:0.0}] {s}\n");
        static void Check(bool ok, string what) { if (!ok) fails++; Log((ok ? "PASS " : "BUG  ") + what); }

        IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(outDir, n + ".png")); yield return null; }

        IEnumerator TapThroughDialogue(float timeout)
        {
            float t = 0;
            while (t < timeout && (GameUI.I.DialogueActive || GameManager.I.InputLocked))
            {
                if (GameUI.I.DialogueActive) TouchInput.Press(TouchButtonId.Advance);
                yield return new WaitForSeconds(0.25f); t += 0.25f;
            }
        }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(2f);
            yield return Shot("t1_menu");
            SceneManager.LoadScene("Temple");
            yield return new WaitForSeconds(3f);
            var gm = GameManager.I; var p = PlayerController.I;

            // arrival dialogue, advanced by tapping the dialogue box
            yield return new WaitForSeconds(0.5f);
            yield return Shot("t2_dialogue_touch");
            yield return TapThroughDialogue(25f);
            yield return new WaitForSeconds(2f);
            yield return TapThroughDialogue(15f);
            Check(!GameUI.I.DialogueActive && gm.phase == Phase.Explore, "tapping the dialogue box advances the story");
            yield return Shot("t3_explore_controls");

            // joystick
            Vector3 start = p.transform.position;
            TouchInput.Move = new Vector2(0, 0.7f);
            yield return new WaitForSeconds(1.2f);
            TouchInput.Move = Vector2.zero;
            float walked = Vector3.Distance(start, p.transform.position);
            Check(walked > 2.5f, $"joystick moves the explorer ({walked:0.0} m)");

            // full tilt = run
            start = p.transform.position;
            TouchInput.Move = new Vector2(0, 1f);
            yield return new WaitForSeconds(0.6f);
            TouchInput.Move = Vector2.zero;
            float ran = Vector3.Distance(start, p.transform.position);
            Check(ran > 3.6f, $"full-tilt joystick runs ({ran:0.0} m in 0.6 s)");

            // jump
            yield return new WaitForSeconds(0.4f);
            float y0 = p.transform.position.y, peak = y0;
            TouchInput.Press(TouchButtonId.Jump);
            for (float t = 0; t < 0.8f; t += Time.deltaTime) { peak = Mathf.Max(peak, p.transform.position.y); yield return null; }
            Check(peak - y0 > 1.0f, $"JUMP button jumps ({peak - y0:0.0} m)");

            // look pad
            float yaw0 = ThirdPersonCamera.I.yaw;
            for (int i = 0; i < 20; i++) { TouchInput.AddLook(new Vector2(6, 0)); yield return null; }
            Check(Mathf.Abs(ThirdPersonCamera.I.yaw - yaw0) > 10f, "dragging the right side turns the camera");

            // USE: read the stone tablet
            var tablet = Array.Find(FindObjectsByType<Interactable>(FindObjectsSortMode.None), i => i.prompt.Contains("tablet"));
            p.Teleport(tablet.transform.position + new Vector3(-1.6f, 0.2f, 0), 90);
            yield return new WaitForSeconds(0.4f);
            yield return Shot("t4_use_prompt");
            TouchInput.Press(TouchButtonId.Use);
            yield return new WaitForSeconds(0.3f);
            Check(GameUI.I.DialogueActive, "USE button interacts (reads the tablet)");
            yield return TapThroughDialogue(20f);

            // Settings (gear)
            TouchInput.Press(TouchButtonId.Pause);
            yield return new WaitForSecondsRealtime(0.4f);
            Check(gm.Paused, "gear button opens Settings");
            yield return Shot("t5_settings");
            gm.Resume();
            yield return new WaitForSeconds(0.3f);
            Check(!gm.Paused, "Resume closes Settings");

            // BOOK toggle
            TouchInput.BookOn = true;
            yield return new WaitForSeconds(0.3f);
            yield return Shot("t6_movebook");
            TouchInput.BookOn = false;

            // dance battle with the arrow buttons
            p.Teleport(new Vector3(0, 0.2f, -6), 0);
            yield return new WaitForSeconds(1f);
            float wait = 0;
            while (!DanceBattle.I.Active && wait < 40) { if (GameUI.I.DialogueActive) TouchInput.Press(TouchButtonId.Advance); yield return new WaitForSeconds(0.25f); wait += 0.25f; }
            Check(DanceBattle.I.Active, "dance lesson starts after Sir Rattleton's intro");
            bool shot = false; float bt = 0;
            while (DanceBattle.I.Active && bt < 40)
            {
                var e = DanceBattle.I.Expected;
                if (e.HasValue)
                {
                    if (!shot) { shot = true; yield return Shot("t7_battle_arrows"); }
                    TouchInput.Press(e.Value == Arrow.Up ? TouchButtonId.ArrowUp : e.Value == Arrow.Down ? TouchButtonId.ArrowDown : e.Value == Arrow.Left ? TouchButtonId.ArrowLeft : TouchButtonId.ArrowRight);
                    yield return new WaitForSeconds(0.3f); bt += 0.3f;
                }
                else { yield return null; bt += Time.deltaTime; }
            }
            Check(gm.moves[0], "won the dance lesson with the arrow buttons (Femur Shuffle learned)");
            yield return TapThroughDialogue(30f);
            Check(gm.gateEast.open, "story continues: side doors open");
            yield return Shot("t8_after_lesson");

            Log($"touch checks failed: {fails}");
            Log("done");
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }
    }
}
