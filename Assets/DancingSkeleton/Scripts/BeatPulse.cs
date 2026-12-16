using System;
using System.Collections;
using UnityEngine;

namespace DancingSkeleton
{
    /// <summary>Pulses a light (and optional renderer emission) on the beat - disco!</summary>
    public class BeatPulse : MonoBehaviour
    {
        public float min = 0.4f, max = 1.4f;
        public float hueShift = 0f;
        Light l; float baseI; Color baseC;
        void Awake() { l = GetComponent<Light>(); if (l) { baseI = l.intensity; baseC = l.color; } }
        void Update()
        {
            if (!l) return;
            float ph = AudioSynth.I.BeatPhase;
            l.intensity = baseI * Mathf.Lerp(max, min, ph);
            if (hueShift > 0)
            {
                Color.RGBToHSV(baseC, out var h, out var s, out var v);
                l.color = Color.HSVToRGB((h + AudioSynth.I.BeatTime * hueShift * 0.05f) % 1f, s, v);
            }
        }
    }
}
