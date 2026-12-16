using UnityEngine;

namespace DancingSkeleton
{
    public class ThirdPersonCamera : MonoBehaviour
    {
        public Transform target;
        public float distance = 7f, height = 1.6f, sensitivity = 2.2f;
        public float yaw, pitch = 25f;
        public LayerMask collisionMask = ~(1 << 2); // skip "Ignore Raycast": characters, rocks, invisible walls
        public static ThirdPersonCamera I { get; private set; }

        Transform focusA, focusB;
        float shake;
        Vector3 smoothPos;
        bool hasSmooth;

        void Awake() { I = this; }

        public void FrameDuo(Transform a, Transform b) { focusA = a; focusB = b; }
        public void ClearFrame() { focusA = focusB = null; }
        public void Shake(float amount) { shake = Mathf.Max(shake, amount); }

        void LateUpdate()
        {
            if (target == null) return;
            bool locked = GameManager.I != null && GameManager.I.InputLocked;
            Vector3 desired; Vector3 lookAt;

            if (focusA != null && focusB != null)
            {
                Vector3 mid = (focusA.position + focusB.position) * 0.5f + Vector3.up * 1.4f;
                Vector3 axis = focusB.position - focusA.position; axis.y = 0;
                float sep = Mathf.Max(2f, axis.magnitude);
                Vector3 side = Vector3.Cross(Vector3.up, axis.normalized);
                // choose the side that is closer to the current camera so we don't swing through walls
                if (Vector3.Dot(side, transform.position - mid) < 0) side = -side;
                desired = mid + side * (sep * 1.2f + 3.5f) + Vector3.up * 1.8f;
                lookAt = mid;
            }
            else
            {
                Vector2 look = GameInput.Look * sensitivity; // read every frame so touch drags never pile up
                if (!locked && (Cursor.lockState == CursorLockMode.Locked || TouchInput.Enabled))
                {
                    yaw += look.x;
                    pitch = Mathf.Clamp(pitch - look.y, 5f, 65f);
                }
                lookAt = target.position + Vector3.up * height;
                Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
                desired = lookAt - rot * Vector3.forward * distance;
            }

            // keep the camera out of walls
            Vector3 dir = desired - lookAt;
            float len = dir.magnitude;
            if (len > 0.01f && Physics.SphereCast(lookAt, 0.3f, dir / len, out var hit, len, collisionMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<PlayerController>() == null)
                    desired = lookAt + dir / len * Mathf.Max(0.8f, hit.distance - 0.1f);
            }

            if (!hasSmooth) { smoothPos = desired; hasSmooth = true; }
            smoothPos = Vector3.Lerp(smoothPos, desired, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 12f));
            Vector3 shakeOffset = Random.insideUnitSphere * shake * 0.25f;
            shake = Mathf.MoveTowards(shake, 0, Time.unscaledDeltaTime * 1.5f);
            transform.position = smoothPos + shakeOffset;
            transform.rotation = Quaternion.LookRotation(lookAt - smoothPos);
        }

        public void SnapBehind()
        {
            if (target == null) return;
            yaw = target.eulerAngles.y;
            hasSmooth = false;
        }
    }
}
