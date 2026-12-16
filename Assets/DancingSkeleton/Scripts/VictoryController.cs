using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DancingSkeleton
{
    public class VictoryController : MonoBehaviour
    {
        Image fade; bool leaving;

        void Start()
        {
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            AudioSynth.I.Play(Track.Victory);
            var c = UIKit.MakeCanvas("VictoryCanvas");
            var root = c.transform;
            UIKit.Label(root, "Title", "YOU ESCAPED!", 120, new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(1600, 150), TextAnchor.MiddleCenter, UIKit.Gold);
            UIKit.Label(root, "Sub",
                "The temple crumbles behind you. You hold the Golden Crown high...\n" +
                "...and Sir Rattleton, finally free, has found his first real dance party.", 36,
                new Vector2(0.5f, 1), new Vector2(0, -270), new Vector2(1500, 120), TextAnchor.MiddleCenter, UIKit.Bone);
            int m = (int)(GameStats.runTime / 60), s = (int)(GameStats.runTime % 60);
            UIKit.Label(root, "Stats",
                $"Time: {m}:{s:00}     Dance-offs won: {GameStats.battlesWon}     Lost: {GameStats.battlesLost}     Collapses: {GameStats.collapses}", 32,
                new Vector2(0.5f, 0), new Vector2(0, 190), new Vector2(1600, 50), TextAnchor.MiddleCenter, new Color(1f, 0.7f, 0.95f));
            string rank = GameStats.battlesLost == 0 ? "RANK: LORD OF THE DANCE" : GameStats.battlesLost < 3 ? "RANK: BONE-AFIDE BOOGIER" : "RANK: ENTHUSIASTIC FLAILER";
            UIKit.Label(root, "Rank", rank, 44, new Vector2(0.5f, 0), new Vector2(0, 130), new Vector2(1600, 60), TextAnchor.MiddleCenter, UIKit.Gold);
            var b = UIKit.Button(root, "Menu", "Main Menu", new Vector2(0.5f, 0), new Vector2(0, 55), new Vector2(380, 80), Leave);
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(b.gameObject);
            fade = UIKit.Stretch(root, "Fade", Color.black); fade.raycastTarget = false;
            StartCoroutine(FadeTo(0, 1.5f));
        }

        void Update()
        {
            if (!leaving && (GameInput.KeyDown(UnityEngine.InputSystem.Key.Enter) || GameInput.KeyDown(UnityEngine.InputSystem.Key.Escape))) Leave();
        }

        void Leave() { if (leaving) return; leaving = true; StartCoroutine(Go()); }

        IEnumerator Go() { yield return FadeTo(1, 1f); SceneManager.LoadScene("MainMenu"); }

        IEnumerator FadeTo(float a, float s)
        {
            float st = fade.color.a, t = 0;
            while (t < s) { t += Time.deltaTime; fade.color = new Color(0, 0, 0, Mathf.Lerp(st, a, t / s)); yield return null; }
            fade.color = new Color(0, 0, 0, a);
        }
    }
}
