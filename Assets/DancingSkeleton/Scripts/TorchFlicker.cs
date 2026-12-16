using System;
using System.Collections;
using UnityEngine;

namespace DancingSkeleton
{
    public class TorchFlicker : MonoBehaviour
    {
        Light l; float baseI; float seed;
        void Awake() { l = GetComponent<Light>(); baseI = l.intensity; seed = UnityEngine.Random.value * 100; }
        void Update() { l.intensity = baseI * (0.85f + 0.25f * Mathf.PerlinNoise(seed, Time.time * 6f)); }
    }
}
