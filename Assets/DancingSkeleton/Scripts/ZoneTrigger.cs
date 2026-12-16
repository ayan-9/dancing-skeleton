using System;
using System.Collections;
using UnityEngine;

namespace DancingSkeleton
{
    /// <summary>Fires once when the player enters an axis-aligned box.</summary>
    public class ZoneTrigger : MonoBehaviour
    {
        public string zoneId;
        public Vector3 size = new Vector3(4, 4, 4);
        public bool once = true;
        bool inside, fired;

        void Update()
        {
            var p = PlayerController.I;
            if (p == null || GameManager.I == null) return;
            var b = new Bounds(transform.position, size);
            bool now = b.Contains(p.transform.position + Vector3.up * 0.5f);
            if (now && !inside && !(once && fired))
            {
                fired = true;
                GameManager.I.OnZone(zoneId, this);
            }
            inside = now;
        }

        void OnDrawGizmos() { Gizmos.color = new Color(0, 1, 0, 0.25f); Gizmos.DrawCube(transform.position, size); }
    }
}
