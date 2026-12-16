using System;
using System.Collections;
using UnityEngine;

namespace DancingSkeleton
{
    /// <summary>Makes an NPC dance forever (menu, victory, background dancers).</summary>
    public class IdleDancer : MonoBehaviour
    {
        public float stepEvery = 2f;
        public float groove = 1f;
        CharacterAnimator anim; float next; int i;
        static readonly Arrow[] Pattern = { Arrow.Left, Arrow.Right, Arrow.Up, Arrow.Down, Arrow.Up, Arrow.Up };
        void Start() { anim = GetComponent<CharacterAnimator>(); anim.Play("dance_loop"); anim.SetGroove(groove); next = Time.time + UnityEngine.Random.value * stepEvery; }
        void Update()
        {
            if (Time.time > next && !anim.Busy)
            {
                next = Time.time + stepEvery;
                if (i % 5 == 4) anim.PlayOnce("spin", "dance_loop", 1.2f);
                else anim.StepForArrow(Pattern[i % Pattern.Length]);
                i++;
            }
        }
    }
}
