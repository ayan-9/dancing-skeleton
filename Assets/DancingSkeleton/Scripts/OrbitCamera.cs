using System;
using System.Collections;
using UnityEngine;

namespace DancingSkeleton
{
    /// <summary>Slowly orbits the camera around a point (menu / victory scenes).</summary>
    public class OrbitCamera : MonoBehaviour
    {
        public Vector3 center; public float radius = 7, height = 3, speed = 8, lookHeight = 1.3f;
        float a;
        void Update()
        {
            a += speed * Time.deltaTime;
            var off = Quaternion.Euler(0, a, 0) * new Vector3(0, 0, -radius);
            transform.position = center + off + Vector3.up * height;
            transform.LookAt(center + Vector3.up * lookHeight);
        }
    }
}
