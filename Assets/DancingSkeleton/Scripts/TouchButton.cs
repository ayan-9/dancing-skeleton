using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DancingSkeleton
{
    /// <summary>A round on-screen button. Fires on touch-down (feels instant on phones) and lights up while held.</summary>
    public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action onPress;
        public Func<bool> isOn;          // for toggles: shows the lit state
        public Color baseColor = new Color(0.16f, 0.08f, 0.24f, 0.72f);
        public Color litColor = new Color(0.95f, 0.72f, 0.28f, 0.9f);
        Image img;
        bool held;

        void Awake() { img = GetComponent<Image>(); }

        public void OnPointerDown(PointerEventData e)
        {
            held = true;
            onPress?.Invoke();
        }

        public void OnPointerUp(PointerEventData e) { held = false; }
        public void OnPointerExit(PointerEventData e) { held = false; }
        void OnDisable() { held = false; }

        void Update()
        {
            if (img == null) return;
            bool lit = held || (isOn != null && isOn());
            img.color = Color.Lerp(img.color, lit ? litColor : baseColor, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 20f));
        }
    }
}
