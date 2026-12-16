using System;
using System.Collections;
using UnityEngine;

namespace DancingSkeleton
{
    public enum PickupKind { Note, Key, Crown }

    public class Pickup : MonoBehaviour
    {
        public PickupKind kind;
        public float radius = 1.4f;
        public float spin = 90f, bob = 0.2f;
        public string keyName = "Ancient Key";
        Vector3 basePos;
        public Vector3 HomePosition => basePos;

        void Awake() { basePos = transform.position; }

        public void ResetHome() { basePos = transform.position; }

        void Update()
        {
            transform.Rotate(0, spin * Time.deltaTime, 0, Space.World);
            float beat = AudioSynth.I.BeatTime;
            transform.position = basePos + Vector3.up * (Mathf.Sin(beat * Mathf.PI) * bob);
            var p = PlayerController.I;
            if (p == null || GameManager.I == null || GameManager.I.InputLocked) return;
            if (Vector3.Distance(p.Center, transform.position) < radius)
                GameManager.I.Collect(this);
        }
    }
}
