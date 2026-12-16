using System;
using System.Collections;
using UnityEngine;

namespace DancingSkeleton
{
    public class Spinner : MonoBehaviour
    {
        public Vector3 speed = new Vector3(0, 60, 0);
        void Update() { transform.Rotate(speed * Time.deltaTime, Space.Self); }
    }
}
