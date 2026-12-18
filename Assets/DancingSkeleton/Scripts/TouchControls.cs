using UnityEngine;
using UnityEngine.UI;

namespace DancingSkeleton
{
    /// <summary>
    /// On-screen controls for phones and tablets, plus the Settings (gear) button for everyone.
    /// Exploring: joystick (left), drag-to-look (right), JUMP / USE / RUN / BOOK buttons.
    /// Dance battles: four big arrow buttons. Dialogue: tap the dialogue box.
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        Canvas canvas;
        GameObject touchRoot, moveGroup, arrowGroup, gearRoot;
        Text gearHint;
        VirtualJoystick stick;

        void Awake()
        {
            canvas = UIKit.MakeCanvas("TouchCanvas", 12);
            canvas.transform.SetParent(transform, false);
            var root = canvas.transform;

            // ---------------- touch controls
            touchRoot = new GameObject("Touch", typeof(RectTransform));
            Stretch(touchRoot.transform, root);

            moveGroup = new GameObject("Explore", typeof(RectTransform));
            Stretch(moveGroup.transform, touchRoot.transform);

            // drag anywhere on the right 60% of the screen to look around (behind the buttons)
            var look = UIKit.Rect(moveGroup.transform, "LookPad", new Vector2(0.4f, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var lookImg = look.gameObject.AddComponent<Image>(); lookImg.color = new Color(0, 0, 0, 0);
            look.gameObject.AddComponent<LookPad>();

            // joystick
            var baseImg = Circle(moveGroup.transform, "Joystick", new Vector2(0, 0), new Vector2(250, 250), 300, new Color(0.1f, 0.05f, 0.16f, 0.45f));
            var ring = Circle(baseImg.transform, "Ring", new Vector2(0.5f, 0.5f), Vector2.zero, 300, new Color(1f, 0.82f, 0.4f, 0.55f), SpriteFactory.Ring);
            ring.raycastTarget = false;
            var knob = Circle(baseImg.transform, "Knob", new Vector2(0.5f, 0.5f), Vector2.zero, 130, new Color(0.95f, 0.85f, 0.6f, 0.85f));
            knob.raycastTarget = false;
            stick = baseImg.gameObject.AddComponent<VirtualJoystick>();
            stick.knob = knob.rectTransform; stick.radius = 115f;

            // action buttons (bottom right)
            Button(moveGroup.transform, "JUMP", "", new Vector2(1, 0), new Vector2(-190, 200), 190, () => TouchInput.Press(TouchButtonId.Jump));
            Button(moveGroup.transform, "USE", "pick / talk", new Vector2(1, 0), new Vector2(-410, 150), 160, () => TouchInput.Press(TouchButtonId.Use));
            var run = Button(moveGroup.transform, "RUN", "", new Vector2(1, 0), new Vector2(-200, 430), 130, () => TouchInput.RunOn = !TouchInput.RunOn);
            run.isOn = () => TouchInput.RunOn;
            var book = Button(moveGroup.transform, "BOOK", "moves", new Vector2(1, 0), new Vector2(-400, 370), 120, () => TouchInput.BookOn = !TouchInput.BookOn);
            book.isOn = () => TouchInput.BookOn;

            // dance-battle arrows (bottom right, a cross)
            arrowGroup = new GameObject("Battle", typeof(RectTransform));
            Stretch(arrowGroup.transform, touchRoot.transform);
            Vector2 c = new Vector2(-235, 330);
            ArrowButton(arrowGroup.transform, Arrow.Up, c + new Vector2(0, 125), TouchButtonId.ArrowUp);
            ArrowButton(arrowGroup.transform, Arrow.Down, c + new Vector2(0, -125), TouchButtonId.ArrowDown);
            ArrowButton(arrowGroup.transform, Arrow.Left, c + new Vector2(-125, 0), TouchButtonId.ArrowLeft);
            ArrowButton(arrowGroup.transform, Arrow.Right, c + new Vector2(125, 0), TouchButtonId.ArrowRight);

            // ---------------- Settings gear (top right, for everyone)
            var gear = UIKit.Rect(root, "Settings", new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -24), new Vector2(104, 104));
            gearRoot = gear.gameObject;
            var gbg = gear.gameObject.AddComponent<Image>(); gbg.sprite = SpriteFactory.Circle; gbg.color = new Color(0.1f, 0.05f, 0.16f, 0.75f);
            var gb = gear.gameObject.AddComponent<TouchButton>();
            gb.baseColor = gbg.color; gb.litColor = new Color(0.5f, 0.3f, 0.6f, 0.95f);
            gb.onPress = () => TouchInput.Press(TouchButtonId.Pause);
            var icon = UIKit.Rect(gear, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70, 70));
            var gi = icon.gameObject.AddComponent<Image>(); gi.sprite = SpriteFactory.Gear; gi.color = UIKit.Gold; gi.raycastTarget = false;
            gearHint = UIKit.Label(gear, "Hint", "Esc", 20, new Vector2(0.5f, 0), new Vector2(0, -26), new Vector2(120, 26), TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.65f));
        }

        static void Stretch(Transform t, Transform parent)
        {
            var rt = (RectTransform)t;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero; rt.anchoredPosition = Vector2.zero;
        }

        static Image Circle(Transform parent, string name, Vector2 anchor, Vector2 pos, float size, Color color, Sprite sprite = null)
        {
            var rt = UIKit.Rect(parent, name, anchor, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite ?? SpriteFactory.Circle;
            img.color = color;
            return img;
        }

        static TouchButton Button(Transform parent, string label, string sub, Vector2 anchor, Vector2 pos, float size, System.Action onPress)
        {
            var img = Circle(parent, label, anchor, pos, size, new Color(0.16f, 0.08f, 0.24f, 0.72f));
            var ring = Circle(img.transform, "Ring", new Vector2(0.5f, 0.5f), Vector2.zero, size, new Color(1f, 0.82f, 0.4f, 0.7f), SpriteFactory.Ring);
            ring.raycastTarget = false;
            UIKit.Label(img.transform, "Label", label, Mathf.RoundToInt(size * 0.2f), new Vector2(0.5f, 0.5f), new Vector2(0, string.IsNullOrEmpty(sub) ? 0 : 8), new Vector2(size, size * 0.4f), TextAnchor.MiddleCenter, UIKit.Bone);
            if (!string.IsNullOrEmpty(sub))
                UIKit.Label(img.transform, "Sub", sub, Mathf.RoundToInt(size * 0.11f), new Vector2(0.5f, 0.5f), new Vector2(0, -size * 0.2f), new Vector2(size, size * 0.3f), TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.7f));
            var b = img.gameObject.AddComponent<TouchButton>();
            b.onPress = onPress;
            return b;
        }

        static void ArrowButton(Transform parent, Arrow a, Vector2 pos, TouchButtonId id)
        {
            var col = MoveLibrary.ArrowColor(a);
            var img = Circle(parent, "Arrow" + a, new Vector2(1, 0), pos, 150, new Color(col.r * 0.35f, col.g * 0.35f, col.b * 0.35f, 0.8f));
            var ring = Circle(img.transform, "Ring", new Vector2(0.5f, 0.5f), Vector2.zero, 150, new Color(col.r, col.g, col.b, 0.9f), SpriteFactory.Ring);
            ring.raycastTarget = false;
            UIKit.Sym(UIKit.Label(img.transform, "Glyph", MoveLibrary.Glyph(a), 72, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(150, 150), TextAnchor.MiddleCenter, Color.white));
            var b = img.gameObject.AddComponent<TouchButton>();
            b.baseColor = img.color; b.litColor = new Color(col.r, col.g, col.b, 0.95f);
            b.onPress = () => TouchInput.Press(id);
        }

        void Update()
        {
            var gm = GameManager.I;
            bool cinematic = GameManager.CinematicMode;
            bool paused = gm != null && gm.Paused;
            canvas.enabled = !cinematic;
            gearRoot.SetActive(!paused);
            gearHint.gameObject.SetActive(!TouchInput.Enabled);

            bool touch = TouchInput.Enabled && !paused && !cinematic;
            touchRoot.SetActive(touch);
            if (!touch) return;
            bool battle = DanceBattle.I != null && DanceBattle.I.Active;
            bool explore = gm != null && !gm.InputLocked;
            arrowGroup.SetActive(battle);
            moveGroup.SetActive(explore && !battle);
        }
    }
}
