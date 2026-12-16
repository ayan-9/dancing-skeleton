using UnityEngine;
using UnityEngine.EventSystems;

namespace DancingSkeleton
{
    /// <summary>On-screen thumbstick. Pushing it all the way makes the explorer run.</summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob;
        public float radius = 120f;
        RectTransform rt;
        int pointer = -99;

        void Awake() { rt = (RectTransform)transform; }

        public void OnPointerDown(PointerEventData e) { pointer = e.pointerId; OnDrag(e); }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var local);
            var v = Vector2.ClampMagnitude(local, radius);
            knob.anchoredPosition = v;
            TouchInput.Move = v / radius;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            pointer = -99;
            Release();
        }

        public void Release()
        {
            knob.anchoredPosition = Vector2.zero;
            TouchInput.Move = Vector2.zero;
        }

        void OnDisable() => Release();
    }
}
