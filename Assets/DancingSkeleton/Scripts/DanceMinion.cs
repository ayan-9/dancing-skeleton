using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DancingSkeleton
{
    /// <summary>A patrolling skeleton who doesn't attack - it challenges you to a dance-off instead.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class DanceMinion : MonoBehaviour
    {
        public string displayName = "Skeleton Minion";
        public Vector3[] waypoints;
        public Vector3 areaCenter, areaSize = new Vector3(18, 6, 18);
        public int teachMove = -1;
        public float walkSpeed = 1.8f, chaseSpeed = 3.6f, detectRadius = 6.5f, catchRadius = 1.5f;
        public bool Busy { get; set; }

        CharacterController cc; CharacterAnimator anim;
        int wp; float stunnedUntil = -1; bool stunned, chasing;
        TextMesh alert;
        float nextShout;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            anim = GetComponent<CharacterAnimator>();
            var a = new GameObject("Alert");
            a.transform.SetParent(transform, false);
            a.transform.localPosition = new Vector3(0, 3.2f, 0);
            alert = a.AddComponent<TextMesh>();
            alert.text = "!"; alert.fontSize = 64; alert.characterSize = 0.08f; alert.anchor = TextAnchor.MiddleCenter;
            alert.color = new Color(1f, 0.4f, 0.9f); alert.font = UIKit.Font;
            a.GetComponent<MeshRenderer>().sharedMaterial = UIKit.Font.material;
            alert.gameObject.SetActive(false);
        }

        public bool IsStunned => stunned;

        public void Stun(float seconds)
        {
            stunned = true; Busy = false; chasing = false;
            stunnedUntil = Time.time + seconds;
            anim.SetGroove(0);
            anim.PlayOnce("collapse", "lie", 1f);
            AudioSynth.I.Sfx("rattle", 0.7f, 0.9f);
            alert.gameObject.SetActive(false);
        }

        void Update()
        {
            if (Busy) return;
            var gm = GameManager.I; var p = PlayerController.I;
            if (gm == null || p == null) return;
            if (alert.gameObject.activeSelf && Camera.main != null) alert.transform.rotation = Camera.main.transform.rotation;
            if (stunned)
            {
                if (Time.time > stunnedUntil)
                {
                    stunned = false;
                    anim.PlayOnce("resurrect", "idle");
                    stunnedUntil = Time.time + 1.5f; // short grace while getting up
                }
                return;
            }
            if (gm.InputLocked) { if (!anim.Busy) anim.Play("idle"); alert.gameObject.SetActive(false); chasing = false; return; }
            if (anim.Busy) return;

            var area = new Bounds(areaCenter, areaSize);
            Vector3 pp = p.transform.position;
            float dist = Vector3.Distance(new Vector3(pp.x, 0, pp.z), new Vector3(transform.position.x, 0, transform.position.z));
            bool playerInArea = area.Contains(new Vector3(pp.x, areaCenter.y, pp.z));
            bool wantChase = playerInArea && dist < detectRadius && Time.time > stunnedUntil;

            if (wantChase && !chasing && Time.time > nextShout)
            {
                nextShout = Time.time + 8f;
                AudioSynth.I.Sfx("rattle", 0.5f, 1.2f);
                GameUI.I.Toast($"{displayName}: \"Hey! You! Dance with me!\"", 2f);
            }
            chasing = wantChase;
            alert.gameObject.SetActive(chasing);

            Vector3 target = chasing ? pp : (waypoints != null && waypoints.Length > 0 ? waypoints[wp] : transform.position);
            Vector3 to = target - transform.position; to.y = 0;
            if (chasing && dist < catchRadius)
            {
                Busy = true; chasing = false; alert.gameObject.SetActive(false);
                gm.MinionCaught(this);
                return;
            }
            if (!chasing && to.magnitude < 0.4f && waypoints != null && waypoints.Length > 0)
            {
                wp = (wp + 1) % waypoints.Length;
                return;
            }
            float speed = chasing ? chaseSpeed : walkSpeed;
            if (to.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 8f);
                cc.SimpleMove(to.normalized * speed);
                // stay inside the room
                var pos = transform.position;
                var min = area.min; var max = area.max;
                pos.x = Mathf.Clamp(pos.x, min.x + 0.6f, max.x - 0.6f);
                pos.z = Mathf.Clamp(pos.z, min.z + 0.6f, max.z - 0.6f);
                if ((pos - transform.position).sqrMagnitude > 0.0001f) { cc.enabled = false; transform.position = pos; cc.enabled = true; }
                anim.Play(chasing ? "run" : "walk");
            }
            else anim.Play("idle");
        }

        public void PlaceAt(Vector3 pos) { cc.enabled = false; transform.position = pos; cc.enabled = true; }
    }
}
