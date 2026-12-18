using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DancingSkeleton
{
    public class MainMenuController : MonoBehaviour
    {
        GameObject mainPanel, howPanel, storyPanel;
        Image fade;
        RectTransform logoRect, brand, btns;
        bool? portrait;
        bool starting;

        void Start()
        {
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            AudioSynth.I.Play(Track.Menu);
            var c = UIKit.MakeCanvas("MenuCanvas");
            var root = c.transform;

            mainPanel = new GameObject("Main", typeof(RectTransform)); mainPanel.transform.SetParent(root, false);
            var mp = (RectTransform)mainPanel.transform; mp.anchorMin = Vector2.zero; mp.anchorMax = Vector2.one; mp.sizeDelta = Vector2.zero;
            var logoTex = Resources.Load<Texture2D>("Logo");
            if (logoTex != null)
            {
                brand = UIKit.Rect(mp, "Brand", new Vector2(0.62f, 0.5f), new Vector2(0.62f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 900));
                var logoRt = UIKit.Rect(brand, "Logo", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(760, 760));
                var raw = logoRt.gameObject.AddComponent<RawImage>(); raw.texture = logoTex; raw.raycastTarget = false;
                logoRect = logoRt;
                UIKit.Label(brand, "Sub", "Temple of the Golden Crown", 44, new Vector2(0.5f, 0.5f), new Vector2(0, -360), new Vector2(1000, 64), TextAnchor.MiddleCenter, UIKit.Bone);
            }
            else
            {
                UIKit.Label(mp, "Title", "DANCING SKELETON", 120, new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(1600, 150), TextAnchor.MiddleCenter, UIKit.Gold);
                UIKit.Label(mp, "Sub", "Temple of the Golden Crown", 48, new Vector2(0.5f, 1), new Vector2(0, -250), new Vector2(1400, 70), TextAnchor.MiddleCenter, UIKit.Bone);
            }
            btns = UIKit.Rect(mp, "Buttons", new Vector2(0.18f, 0.5f), new Vector2(0.18f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460, 500));
            var b1 = UIKit.Button(btns, "Start", "Enter the Temple", new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(460, 90), StartGame);
            UIKit.Button(btns, "Story", "The Legend", new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(460, 90), () => Show(storyPanel));
            UIKit.Button(btns, "How", "How to Play", new Vector2(0.5f, 0.5f), new Vector2(0, -180), new Vector2(460, 90), () => Show(howPanel));
            UIKit.Button(btns, "Quit", "Quit", new Vector2(0.5f, 0.5f), new Vector2(0, -290), new Vector2(460, 90), Application.Quit);
            UIKit.Label(mp, "Hint", "Press ENTER to start", 26, new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(800, 40), TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f));
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(b1.gameObject);

            storyPanel = MakeInfo(root, "THE LEGEND",
                "Long ago, King Mambo the Magnificent built a mysterious temple to protect his magical treasure: the <color=#ffd24d>Golden Crown</color>.\n\n" +
                "He appointed a skeleton guard, <color=#ffd24d>Sir Rattleton</color>, to protect it forever.\n\n" +
                "But there's a twist: Sir Rattleton doesn't attack intruders. He is <i>obsessed</i> with dancing.\n\n" +
                "You are an explorer seeking the legendary crown. To claim it, you must collect musical notes and ancient keys, " +
                "survive surprise dance challenges, solve the Disco Crypt... and learn every one of the skeleton's royal dance moves.\n\n" +
                "Then, of course, you'll have to escape.");
            howPanel = MakeInfo(root, "HOW TO PLAY",
                "<color=#ffd24d>WASD</color> move   <color=#ffd24d>Mouse</color> camera   <color=#ffd24d>Shift</color> run   <color=#ffd24d>Space</color> jump\n" +
                "<color=#ffd24d>E</color> interact / talk   <color=#ffd24d>Hold Tab</color> Move Book   <color=#ffd24d>Esc</color> pause\n" +
                "On a phone: on-screen joystick, drag to look, and JUMP / USE / RUN / BOOK buttons. Settings: gear icon, top right.\n\n" +
                "<color=#ff88ee>DANCE BATTLES</color>: when a skeleton catches you, a dance-off begins. Press the <color=#ffd24d>ARROW KEYS</color> (or WASD) " +
                "in the order shown before time runs out. Win against a new skeleton to <b>learn its move</b>.\n\n" +
                "<color=#ff88ee>GOAL</color>: collect 7 notes, 2 ancient keys and all 4 dance moves. Beat Sir Rattleton in the Grand Dance-Off " +
                "(from memory!), take the crown, and escape before the temple collapses.\n\n" +
                "Gamepad supported too.");
            storyPanel.SetActive(false); howPanel.SetActive(false);

            fade = UIKit.Stretch(root, "Fade", Color.black);
            fade.raycastTarget = false;
            StartCoroutine(FadeTo(0, 1.2f));
        }

        GameObject MakeInfo(Transform root, string title, string body)
        {
            var p = UIKit.Panel(root, title, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300, 820), new Color(0.05f, 0.03f, 0.08f, 0.94f));
            p.gameObject.AddComponent<Outline>().effectColor = UIKit.Gold * 0.7f;
            UIKit.Label(p.transform, "T", title, 64, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(1200, 90), TextAnchor.MiddleCenter, UIKit.Gold);
            UIKit.Label(p.transform, "B", body, 32, new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(1160, 560), TextAnchor.UpperLeft, UIKit.Bone);
            UIKit.Button(p.transform, "Back", "Back", new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(300, 80), () => Show(null));
            return p.gameObject;
        }

        void Show(GameObject panel)
        {
            AudioSynth.I.Sfx("blip", 0.5f);
            storyPanel.SetActive(panel == storyPanel);
            howPanel.SetActive(panel == howPanel);
            mainPanel.SetActive(panel == null);
        }

        /// <summary>Landscape: buttons left, logo right. Portrait (phone held upright): logo on top, larger buttons below.</summary>
        void Layout()
        {
            bool p = Screen.height > Screen.width;
            if (portrait == p) return;
            portrait = p;
            Vector2 bA = p ? new Vector2(0.5f, 0.33f) : new Vector2(0.18f, 0.5f);
            btns.anchorMin = btns.anchorMax = bA; btns.localScale = Vector3.one * (p ? 1.5f : 1f);
            if (brand != null) { Vector2 lA = p ? new Vector2(0.5f, 0.70f) : new Vector2(0.62f, 0.5f); brand.anchorMin = brand.anchorMax = lA; brand.localScale = Vector3.one * (p ? 1.1f : 1f); }
        }

        void Update()
        {
            Layout();
            if (logoRect != null) { float k = 1f + 0.015f * Mathf.Sin(Time.time * 2.2f); logoRect.localScale = new Vector3(k, k, 1); logoRect.anchoredPosition = new Vector2(0, 50 + 8f * Mathf.Sin(Time.time * 1.1f)); }
            if (starting) return;
            if (GameInput.KeyDown(UnityEngine.InputSystem.Key.Escape) && !mainPanel.activeSelf) Show(null);
            if (mainPanel.activeSelf && (GameInput.KeyDown(UnityEngine.InputSystem.Key.Enter) || GameInput.KeyDown(UnityEngine.InputSystem.Key.NumpadEnter))) StartGame();
        }

        void StartGame()
        {
            if (starting) return;
            starting = true;
            AudioSynth.I.Sfx("win", 0.7f);
            StartCoroutine(Go());
        }

        IEnumerator Go()
        {
            yield return FadeTo(1, 1f);
            SceneManager.LoadScene("Temple");
        }

        IEnumerator FadeTo(float a, float s)
        {
            float st = fade.color.a, t = 0;
            while (t < s) { t += Time.deltaTime; fade.color = new Color(0, 0, 0, Mathf.Lerp(st, a, t / s)); yield return null; }
            fade.color = new Color(0, 0, 0, a);
        }
    }
}
