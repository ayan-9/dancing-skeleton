using UnityEngine;

namespace DancingSkeleton
{
    /// <summary>
    /// A story lock on a doorway. It holds the doorway's wooden door locked until the story opens it
    /// (Sir Rattleton's lesson, the Grand Dance-Off, taking the crown).
    /// </summary>
    public class Gate : MonoBehaviour
    {
        public bool open;
        public Door door;

        void Start()
        {
            if (door == null) door = GetComponentInChildren<Door>();
            if (door != null && !open) door.locked = true;
        }

        public void Open(bool instant = false)
        {
            if (open && !instant) return;
            open = true;
            if (door != null) door.Unlock(true);
            AudioSynth.I.Sfx("gate", 0.9f);
            if (ThirdPersonCamera.I != null) ThirdPersonCamera.I.Shake(0.5f);
        }
    }
}
