using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DancingSkeleton
{
    /// <summary>Small helpers to build uGUI from code (no prefabs needed).</summary>
    public static class UIKit
    {
        static Font font, symbolFont;
        /// <summary>Inter (bundled, OFL): has arrows, hearts and triangles. Web builds have no OS fonts to fall back on, so text with those symbols must use this.</summary>
        public static Font SymbolFont { get { if (symbolFont == null) symbolFont = Resources.Load<Font>("Fonts/Inter-SemiBold") ?? Font; return symbolFont; } }
        public static Text Sym(Text t) { t.font = SymbolFont; return t; }
        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static readonly Color Gold = new Color(1f, 0.82f, 0.3f);
        public static readonly Color Bone = new Color(0.95f, 0.92f, 0.82f);
        public static readonly Color PanelBg = new Color(0.06f, 0.04f, 0.1f, 0.82f);

        public static Canvas MakeCanvas(string name, int order = 0)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return c;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<InputSystemUIInputModule>();
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            var rt = Rect(parent, name, anchor, anchor, anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Image Stretch(Transform parent, string name, Color color)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text Label(Transform parent, string name, string text, int size, Vector2 anchor, Vector2 pos, Vector2 box,
            TextAnchor align = TextAnchor.MiddleCenter, Color? color = null, bool shadow = true)
        {
            var rt = Rect(parent, name, anchor, anchor, anchor, pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font; t.text = text; t.fontSize = size; t.alignment = align;
            t.color = color ?? Bone;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            if (shadow)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0, 0, 0, 0.85f);
                o.effectDistance = new Vector2(2, -2);
            }
            return t;
        }

        public static Button Button(Transform parent, string name, string text, Vector2 anchor, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var img = Panel(parent, name, anchor, pos, size, new Color(0.22f, 0.12f, 0.3f, 0.95f));
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.normalColor = new Color(0.22f, 0.12f, 0.3f, 0.95f);
            cb.highlightedColor = new Color(0.55f, 0.3f, 0.65f, 1f);
            cb.selectedColor = new Color(0.55f, 0.3f, 0.65f, 1f);
            cb.pressedColor = new Color(0.9f, 0.7f, 0.3f, 1f);
            b.colors = cb;
            img.color = Color.white;
            b.onClick.AddListener(onClick);
            var o = img.gameObject.AddComponent<Outline>();
            o.effectColor = Gold * 0.8f; o.effectDistance = new Vector2(2, -2);
            Label(img.transform, "Text", text, 34, new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAnchor.MiddleCenter, Bone);
            return b;
        }
    }
}
