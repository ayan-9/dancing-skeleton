using UnityEngine;
using UnityEngine.EventSystems;

namespace DancingSkeleton
{
    /// <summary>Invisible area on the right side of the screen: drag to turn the camera.</summary>
    public class LookPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public float sensitivity = 0.18f;
        int pointer = -99;

        public void OnPointerDown(PointerEventData e) { if (pointer == -99) pointer = e.pointerId; }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            TouchInput.AddLook(e.delta * sensitivity);
        }

        public void OnPointerUp(PointerEventData e) { if (e.pointerId == pointer) pointer = -99; }

        void OnDisable() { pointer = -99; }
    }
}
