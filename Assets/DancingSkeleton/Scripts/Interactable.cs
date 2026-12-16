using System;
using System.Collections;
using UnityEngine;

namespace DancingSkeleton
{
    /// <summary>Anything the player can press E on.</summary>
    public class Interactable : MonoBehaviour
    {
        public string prompt = "Inspect";
        public float radius = 2.6f;
        public string interactionId;
        public string speaker = "";
        [TextArea] public string[] lines;
        public Action onInteract;

        public bool InRange(Vector3 p) { var d = p - transform.position; d.y = 0; return d.magnitude < radius; }

        public void Use()
        {
            if (onInteract != null) { onInteract(); return; }
            if (!string.IsNullOrEmpty(interactionId)) { GameManager.I.OnInteract(interactionId, this); return; }
            if (lines != null && lines.Length > 0)
            {
                var script = new (string, string)[lines.Length];
                for (int i = 0; i < lines.Length; i++) script[i] = (speaker, lines[i]);
                GameUI.I.Say(null, script);
            }
        }
    }
}
