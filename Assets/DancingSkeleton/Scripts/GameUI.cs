using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DancingSkeleton
{
    /// <summary>All in-game UI: HUD, dialogue, toasts, dance battle panel, move book, pause, fades.</summary>
    public class GameUI : MonoBehaviour
    {
        public static GameUI I { get; private set; }
        Canvas canvas;
        Text notesText, keysText, movesText, objectiveText, toastText, promptText, timerText;
        Image fade;
        // dialogue
        GameObject dialogueRoot; Text speakerText, lineText, continueText;
        readonly Queue<(string speaker, string line)> lines = new Queue<(string, string)>();
        Action onDialogueDone;
        string fullLine; float typeT; bool typing;
        public bool DialogueActive => dialogueRoot != null && dialogueRoot.activeSelf;
        // battle
        GameObject battleRoot; Text battleTitle, battleMove, battleStatus, battleLives, battleHint;
        Text[] arrowSlots; Image timerFill; RectTransform timerRect;
        // move book / pause
        GameObject bookRoot; Text bookText;
        GameObject pauseRoot;
        float toastUntil, autoAdvanceT;
        Image hudPanel;
        Text touchModeLabel;
        RectTransform bookRect;

        /// <summary>Trailer mode: hide the HUD and help text, keep only what a shot asks for.</summary>
        public void SetCinematic(bool on)
        {
            hudPanel.gameObject.SetActive(!on);
            objectiveText.gameObject.SetActive(!on);
            promptText.gameObject.SetActive(!on);
            toastText.gameObject.SetActive(!on);
            dialogueRoot.SetActive(false);
            fade.color = new Color(0, 0, 0, 0);
            ((RectTransform)battleRoot.transform).anchoredPosition = new Vector2(0, on ? 150 : 30);
            // the countdown sits above the bottom letterbox bar in trailer shots
            var tr = timerText.rectTransform;
            tr.anchorMin = tr.anchorMax = tr.pivot = on ? new Vector2(0.5f, 0) : new Vector2(0.5f, 1);
            tr.anchoredPosition = on ? new Vector2(0, 160) : new Vector2(0, -110);
        }
        public int LastClosedFrame { get; private set; } = -10;

        void Awake()
        {
            I = this;
            canvas = UIKit.MakeCanvas("GameCanvas", 10);
            canvas.transform.SetParent(transform, false);
            var root = canvas.transform;

            // HUD (top-left)
            var hud = hudPanel = UIKit.Panel(root, "HUD", new Vector2(0, 1), new Vector2(170, -95), new Vector2(320, 150), UIKit.PanelBg);
            notesText = UIKit.Label(hud.transform, "Notes", "", 30, new Vector2(0, 1), new Vector2(22, -14), new Vector2(300, 40), TextAnchor.MiddleLeft, UIKit.Gold);
            keysText = UIKit.Label(hud.transform, "Keys", "", 30, new Vector2(0, 1), new Vector2(22, -56), new Vector2(300, 40), TextAnchor.MiddleLeft, new Color(0.7f, 0.9f, 1f));
            movesText = UIKit.Label(hud.transform, "Moves", "", 26, new Vector2(0, 1), new Vector2(22, -98), new Vector2(300, 40), TextAnchor.MiddleLeft, new Color(1f, 0.7f, 0.95f));

            objectiveText = UIKit.Label(root, "Objective", "", 30, new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(1100, 60), TextAnchor.MiddleCenter, UIKit.Bone);
            timerText = UIKit.Label(root, "Timer", "", 64, new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(600, 80), TextAnchor.MiddleCenter, new Color(1f, 0.35f, 0.3f));
            toastText = UIKit.Label(root, "Toast", "", 40, new Vector2(0.5f, 0.5f), new Vector2(0, 180), new Vector2(1400, 120), TextAnchor.MiddleCenter, UIKit.Gold);
            promptText = UIKit.Label(root, "Prompt", "", 32, new Vector2(0.5f, 0), new Vector2(0, 260), new Vector2(1000, 50), TextAnchor.MiddleCenter, Color.white);

            // Dialogue box
            var dlg = UIKit.Panel(root, "Dialogue", new Vector2(0.5f, 0), new Vector2(0, 130), new Vector2(1300, 210), UIKit.PanelBg);
            dlg.gameObject.AddComponent<Outline>().effectColor = UIKit.Gold * 0.6f;
            dialogueRoot = dlg.gameObject;
            dlg.gameObject.AddComponent<TouchButton>().onPress = () => TouchInput.Press(TouchButtonId.Advance);
            dlg.GetComponent<TouchButton>().baseColor = dlg.GetComponent<TouchButton>().litColor = UIKit.PanelBg;
            speakerText = UIKit.Label(dlg.transform, "Speaker", "", 34, new Vector2(0, 1), new Vector2(30, -14), new Vector2(600, 44), TextAnchor.MiddleLeft, UIKit.Gold);
            lineText = UIKit.Label(dlg.transform, "Line", "", 32, new Vector2(0.5f, 0.5f), new Vector2(0, -22), new Vector2(1220, 120), TextAnchor.UpperLeft, UIKit.Bone);
            continueText = UIKit.Sym(UIKit.Label(dlg.transform, "Continue", "[E / Space] ►", 22, new Vector2(1, 0), new Vector2(-110, 22), new Vector2(220, 30), TextAnchor.MiddleRight, new Color(1, 1, 1, 0.7f)));
            dialogueRoot.SetActive(false);

            // Battle panel
            var bp = UIKit.Panel(root, "Battle", new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(1000, 330), new Color(0.08f, 0.02f, 0.12f, 0.85f));
            bp.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.4f, 0.9f, 0.8f);
            battleRoot = bp.gameObject;
            battleTitle = UIKit.Label(bp.transform, "Title", "DANCE BATTLE!", 40, new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(1000, 60), TextAnchor.MiddleCenter, new Color(1f, 0.5f, 0.95f));
            battleMove = UIKit.Label(bp.transform, "Move", "", 34, new Vector2(0.5f, 1), new Vector2(0, -62), new Vector2(1000, 50), TextAnchor.MiddleCenter, UIKit.Gold);
            arrowSlots = new Text[6];
            for (int i = 0; i < arrowSlots.Length; i++)
                arrowSlots[i] = UIKit.Sym(UIKit.Label(bp.transform, "Arrow" + i, "", 96, new Vector2(0.5f, 0.5f), new Vector2((i - 2.5f) * 130, 0), new Vector2(120, 120), TextAnchor.MiddleCenter, Color.white));
            battleStatus = UIKit.Label(bp.transform, "Status", "", 30, new Vector2(0.5f, 0), new Vector2(0, 62), new Vector2(1000, 44), TextAnchor.MiddleCenter, Color.white);
            battleLives = UIKit.Sym(UIKit.Label(bp.transform, "Lives", "", 30, new Vector2(1, 1), new Vector2(-24, -18), new Vector2(200, 40), TextAnchor.MiddleRight, new Color(1f, 0.4f, 0.4f)));
            battleHint = UIKit.Label(bp.transform, "Hint", "Use ARROW KEYS (or WASD)", 20, new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(800, 30), TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f));
            var tb = UIKit.Panel(bp.transform, "TimerBg", new Vector2(0.5f, 0), new Vector2(0, 46), new Vector2(900, 12), new Color(0, 0, 0, 0.6f));
            timerFill = UIKit.Panel(tb.transform, "TimerFill", new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(900, 14), new Color(1f, 0.8f, 0.3f));
            timerRect = timerFill.rectTransform; timerRect.pivot = new Vector2(0, 0.5f);
            battleRoot.SetActive(false);

            // Move book
            var book = UIKit.Panel(root, "MoveBook", new Vector2(1, 0.5f), new Vector2(-260, 60), new Vector2(480, 520), new Color(0.15f, 0.1f, 0.05f, 0.92f));
            book.gameObject.AddComponent<Outline>().effectColor = UIKit.Gold;
            bookRoot = book.gameObject;
            bookRect = book.rectTransform;
            UIKit.Label(book.transform, "Title", "~ MOVE BOOK ~", 34, new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(460, 50), TextAnchor.MiddleCenter, UIKit.Gold);
            bookText = UIKit.Sym(UIKit.Label(book.transform, "Body", "", 26, new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(430, 420), TextAnchor.UpperLeft, UIKit.Bone));
            bookRoot.SetActive(false);

            // Pause
            BuildSettings(root);

            fade = UIKit.Stretch(root, "Fade", Color.black);
            fade.raycastTarget = false;
            toastText.text = ""; timerText.text = "";
        }

        // ------------------------------------------------------------------ Settings (gear button / Esc)
        void BuildSettings(Transform root)
        {
            var dimBg = UIKit.Stretch(root, "Settings", new Color(0, 0, 0, 0.72f));
            pauseRoot = dimBg.gameObject;
            var p = UIKit.Panel(dimBg.transform, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180, 860), new Color(0.07f, 0.04f, 0.11f, 0.97f));
            p.gameObject.AddComponent<Outline>().effectColor = UIKit.Gold * 0.7f;
            var t = p.transform;
            UIKit.Label(t, "Title", "SETTINGS", 64, new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(1100, 80), TextAnchor.MiddleCenter, UIKit.Gold);

            UIKit.Label(t, "HowTitle", "HOW TO PLAY", 32, new Vector2(0, 1), new Vector2(70, -118), new Vector2(500, 44), TextAnchor.MiddleLeft, new Color(1f, 0.7f, 0.95f));
            UIKit.Label(t, "Keys",
                "<color=#ffd24d>WASD</color>   move\n" +
                "<color=#ffd24d>Shift</color>   run\n" +
                "<color=#ffd24d>Space</color>   jump\n" +
                "<color=#ffd24d>E</color>   interact\n" +
                "<color=#ffd24d>Hold Tab</color>   Move Book\n" +
                "<color=#ffd24d>Esc</color>   pause",
                30, new Vector2(0, 1), new Vector2(70, -170), new Vector2(500, 300), TextAnchor.UpperLeft, UIKit.Bone);

            UIKit.Label(t, "TouchTitle", "ON A PHONE", 32, new Vector2(0, 1), new Vector2(620, -118), new Vector2(500, 44), TextAnchor.MiddleLeft, new Color(1f, 0.7f, 0.95f));
            UIKit.Label(t, "Touch",
                "<color=#ffd24d>Joystick</color>   move (push fully to run)\n" +
                "<color=#ffd24d>Drag right side</color>   look around\n" +
                "<color=#ffd24d>JUMP</color>   jump\n" +
                "<color=#ffd24d>USE</color>   pick up / talk\n" +
                "<color=#ffd24d>RUN</color>   run on / off\n" +
                "<color=#ffd24d>BOOK</color>   Move Book\n" +
                "<color=#ffd24d>Arrows</color>   dance battles",
                28, new Vector2(0, 1), new Vector2(620, -170), new Vector2(520, 320), TextAnchor.UpperLeft, UIKit.Bone);

            var tm = UIKit.Button(t, "TouchMode", "", new Vector2(0.5f, 0), new Vector2(0, 230), new Vector2(560, 74), () =>
            {
                TouchInput.CurrentMode = (TouchInput.Mode)(((int)TouchInput.CurrentMode + 1) % 3);
                RefreshTouchLabel();
                AudioSynth.I.Sfx("blip", 0.5f);
            });
            touchModeLabel = tm.GetComponentInChildren<Text>();
            touchModeLabel.fontSize = 28;
            RefreshTouchLabel();

            UIKit.Button(t, "Resume", "Resume", new Vector2(0.5f, 0), new Vector2(-405, 90), new Vector2(250, 80), () => GameManager.I.Resume());
            UIKit.Button(t, "Restart", "Restart", new Vector2(0.5f, 0), new Vector2(-135, 90), new Vector2(250, 80), () => GameManager.I.RestartTemple());
            UIKit.Button(t, "Menu", "Main Menu", new Vector2(0.5f, 0), new Vector2(135, 90), new Vector2(250, 80), () => GameManager.I.ToMainMenu());
            UIKit.Button(t, "Quit", "Quit", new Vector2(0.5f, 0), new Vector2(405, 90), new Vector2(250, 80), Application.Quit);
            pauseRoot.SetActive(false);
        }

        void RefreshTouchLabel()
        {
            var m = TouchInput.CurrentMode;
            string desc = m == TouchInput.Mode.Auto ? "AUTO (on for phones)" : m == TouchInput.Mode.On ? "ON" : "OFF";
            touchModeLabel.text = "Touch controls:  " + desc;
        }

        // ------------------------------------------------------------------ HUD
        public void SetHud(int notes, int totalNotes, int keys, int totalKeys, bool[] moves)
        {
            notesText.text = $"Notes  {notes}/{totalNotes}";
            keysText.text = $"Ancient Keys  {keys}/{totalKeys}";
            int m = 0; foreach (var b in moves) if (b) m++;
            movesText.text = $"Dance Moves  {m}/{moves.Length}";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < moves.Length; i++)
            {
                var mv = MoveLibrary.Moves[i];
                if (moves[i]) sb.Append($"<color=#ffd24d><b>{mv.name}</b></color>\n<size=40>{MoveLibrary.ComboText(mv.combo)}</size>\n<i><size=20>{mv.flavor}</size></i>\n\n");
                else sb.Append("<color=#777777><b>???</b>\n<size=20>Not learned yet - find a skeleton who knows it.</size></color>\n\n");
            }
            bookText.text = sb.ToString();
        }

        public void SetObjective(string s) => objectiveText.text = s;
        public void SetPrompt(string s) => promptText.text = s ?? "";
        public void SetTimer(string s) => timerText.text = s ?? "";
        public void ShowBook(bool show)
        {
            if (show && !bookRoot.activeSelf)
            {
                bool touch = TouchInput.Enabled;
                bookRect.anchorMin = bookRect.anchorMax = bookRect.pivot = touch ? new Vector2(0.5f, 0.5f) : new Vector2(1, 0.5f);
                bookRect.anchoredPosition = touch ? new Vector2(0, 40) : new Vector2(-20, 60);
            }
            bookRoot.SetActive(show);
        }
        public void ShowPause(bool show) => pauseRoot.SetActive(show);

        public void Toast(string s, float seconds = 3f)
        {
            toastText.text = s;
            toastUntil = Time.unscaledTime + seconds;
        }

        // ------------------------------------------------------------------ fades
        public IEnumerator FadeTo(float alpha, float seconds)
        {
            float start = fade.color.a, t = 0;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                fade.color = new Color(0, 0, 0, Mathf.Lerp(start, alpha, t / seconds));
                yield return null;
            }
            fade.color = new Color(0, 0, 0, alpha);
        }

        // ------------------------------------------------------------------ dialogue
        public void Say(Action done, params (string speaker, string line)[] script)
        {
            foreach (var l in script) lines.Enqueue(l);
            onDialogueDone = done;
            dialogueRoot.SetActive(true);
            NextLine();
        }

        void NextLine()
        {
            if (lines.Count == 0)
            {
                dialogueRoot.SetActive(false);
                LastClosedFrame = Time.frameCount;
                var cb = onDialogueDone; onDialogueDone = null;
                cb?.Invoke();
                return;
            }
            var (speaker, line) = lines.Dequeue();
            speakerText.text = speaker;
            speakerText.color = speaker == "You" ? new Color(0.6f, 0.9f, 1f) : UIKit.Gold;
            fullLine = line; typeT = 0; typing = true; lineText.text = "";
            AudioSynth.I.Sfx("blip", 0.3f, speaker == "You" ? 1.3f : 0.8f);
        }

        void Update()
        {
            if (toastUntil > 0 && Time.unscaledTime > toastUntil) { toastText.text = ""; toastUntil = 0; }

            bool gamePaused = GameManager.I != null && GameManager.I.Paused;
            if (DialogueActive && !gamePaused)
            {
                if (typing)
                {
                    typeT += Time.unscaledDeltaTime * 55f;
                    int n = Mathf.Min(fullLine.Length, (int)typeT);
                    lineText.text = fullLine.Substring(0, n);
                    if (n >= fullLine.Length) typing = false;
                }
                continueText.text = TouchInput.Enabled ? "tap to continue ►" : "[E / Space] ►";
                continueText.enabled = !typing && (Time.unscaledTime % 1f) < 0.7f;
                if (!typing) autoAdvanceT += Time.unscaledDeltaTime; else autoAdvanceT = 0;
                if (GameInput.Advance || (AutoTest.Active && autoAdvanceT > 0.5f))
                {
                    if (typing) { typing = false; lineText.text = fullLine; }
                    else NextLine();
                }
            }
        }

        // ------------------------------------------------------------------ battle view
        public void BattleShow(bool show)
        {
            battleHint.text = TouchInput.Enabled ? "Tap the ARROW buttons" : "Use ARROW KEYS (or WASD)";
            battleRoot.SetActive(show);
        }

        public void BattleSet(string title, string move, string status, int lives)
        {
            battleTitle.text = title;
            battleMove.text = move;
            battleStatus.text = status;
            battleLives.text = lives > 0 ? new string('♥', lives) : "";
        }

        public void BattleStatus(string status) => battleStatus.text = status;

        /// <summary>state per slot: 0 = pending (shown), 1 = done, 2 = active highlight, 3 = hidden "?", 4 = wrong</summary>
        public void BattleArrows(Arrow[] combo, int[] state)
        {
            for (int i = 0; i < arrowSlots.Length; i++)
            {
                var s = arrowSlots[i];
                if (combo == null || i >= combo.Length) { s.text = ""; continue; }
                float x = (i - (combo.Length - 1) * 0.5f) * 140f;
                s.rectTransform.anchoredPosition = new Vector2(x, 12);
                var col = MoveLibrary.ArrowColor(combo[i]);
                switch (state[i])
                {
                    case 0: s.text = MoveLibrary.Glyph(combo[i]); s.color = col * 0.55f; s.fontSize = 96; break;
                    case 1: s.text = MoveLibrary.Glyph(combo[i]); s.color = Color.white; s.fontSize = 84; break;
                    case 2: s.text = MoveLibrary.Glyph(combo[i]); s.color = col; s.fontSize = 120; break;
                    case 3: s.text = "?"; s.color = new Color(1, 1, 1, 0.5f); s.fontSize = 90; break;
                    case 4: s.text = "X"; s.color = new Color(1, 0.2f, 0.2f); s.fontSize = 96; break;
                }
            }
        }

        public void BattleTimer(float t01)
        {
            timerRect.sizeDelta = new Vector2(900 * Mathf.Clamp01(t01), 14);
            timerFill.color = Color.Lerp(new Color(1, 0.25f, 0.2f), new Color(1f, 0.8f, 0.3f), t01);
        }
    }
}
