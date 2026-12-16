using UnityEngine;

namespace DancingSkeleton
{
    /// <summary>
    /// The wooden door inside a KayKit doorway. Its pivot is the hinge, so it swings open around Y.
    /// Unlocked doors open by themselves when the player comes close; locked ones show a hint instead.
    /// </summary>
    public class Door : MonoBehaviour
    {
        public bool locked;
        public bool startOpen;
        public string lockedMessage = "This door is locked.";
        public float openAngle = 95f, triggerRadius = 4.5f;

        bool open;
        float t, msgCooldown;
        Quaternion closedRot;

        public bool IsOpen => open;

        void Awake()
        {
            closedRot = transform.localRotation;
            if (startOpen) { open = true; t = 1; SetColliders(false); Apply(); }
        }

        public void Unlock(bool openNow = true)
        {
            locked = false;
            if (openNow) Open();
        }

        public void Open()
        {
            if (open) return;
            open = true;
            SetColliders(false);
            AudioSynth.I.Sfx("gate", 0.45f, 1.7f);
        }

        void SetColliders(bool on)
        {
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = on;
        }

        void Update()
        {
            var p = PlayerController.I;
            if (!open && p != null)
            {
                Vector3 a = p.transform.position, b = transform.position;
                a.y = b.y = 0;
                float d = Vector3.Distance(a, b);
                if (d < triggerRadius)
                {
                    if (!locked) Open();
                    else if (d < 3f && Time.time > msgCooldown && GameUI.I != null && GameManager.I != null && !GameManager.I.InputLocked)
                    {
                        GameUI.I.Toast(lockedMessage, 2.5f);
                        msgCooldown = Time.time + 4f;
                    }
                }
            }
            float target = open ? 1 : 0;
            if (!Mathf.Approximately(t, target))
            {
                t = Mathf.MoveTowards(t, target, Time.deltaTime * 1.6f);
                Apply();
            }
        }

        void Apply() => transform.localRotation = closedRot * Quaternion.Euler(0, openAngle * Mathf.SmoothStep(0, 1, t), 0);
    }
}
