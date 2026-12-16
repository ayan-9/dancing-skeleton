using System.Collections.Generic;
using UnityEngine;

namespace DancingSkeleton
{
    /// <summary>
    /// Drives the KayKit legacy animation clips by logical state, and adds a beat-synced procedural groove
    /// on top so every dancer bounces to the music. Works without clips too (pure procedural fallback).
    /// </summary>
    public class CharacterAnimator : MonoBehaviour
    {
        public Transform visual;          // the model root (child of this object)
        public float grooveAmount = 0f;    // 0 = no groove, 1 = full dance bounce
        Animation anim;
        readonly Dictionary<string, string> cache = new Dictionary<string, string>();
        string currentState, currentClip;
        float oneShotUntil = -1f;
        string afterOneShot = "idle";
        Vector3 baseLocalPos;
        Quaternion baseLocalRot;
        float targetGroove;

        static readonly Dictionary<string, string[]> Map = new Dictionary<string, string[]>
        {
            { "idle", new[] { "Idle", "Unarmed_Idle" } },
            { "idle_b", new[] { "Idle_B", "Idle" } },
            { "walk", new[] { "Walking_A", "Walking_B", "Walk" } },
            { "run", new[] { "Running_A", "Running_B", "Run" } },
            { "jump", new[] { "Jump_Start", "Jump_Full_Short", "Jump" } },
            { "fall", new[] { "Jump_Idle", "Jump" } },
            { "land", new[] { "Jump_Land" } },
            { "cheer", new[] { "Cheer" } },
            { "taunt", new[] { "Taunt_Longer", "Taunt", "Cheer" } },
            { "hit", new[] { "Hit_A", "Hit_B" } },
            { "interact", new[] { "Interact", "PickUp" } },
            { "pickup", new[] { "PickUp", "Interact" } },
            { "awaken", new[] { "Skeletons_Awaken_Floor_Long", "Skeletons_Awaken_Floor", "Spawn_Ground_Skeletons", "Spawn_Ground" } },
            { "collapse", new[] { "Death_C_Skeletons", "Death_A" } },
            { "resurrect", new[] { "Death_C_Skeletons_Resurrect", "Lie_StandUp" } },
            { "lie", new[] { "Death_C_Pose", "Lie_Idle", "Death_A_Pose" } },
            { "sit", new[] { "Sit_Floor_Idle" } },
            { "spin", new[] { "2H_Melee_Attack_Spinning", "2H_Melee_Attack_Spin", "Cheer" } },
            { "cast", new[] { "Spellcasting", "Spellcast_Long" } },
            // one clip per arrow: the "dance steps"
            { "step_up", new[] { "Cheer", "Jump_Full_Short" } },
            { "step_down", new[] { "PickUp", "Sit_Floor_Down", "Interact" } },
            { "step_left", new[] { "Dodge_Left" } },
            { "step_right", new[] { "Dodge_Right" } },
            { "dance_loop", new[] { "Taunt_Longer", "Cheer", "Spellcasting" } },
        };

        static readonly string[] LoopStates = { "idle", "idle_b", "walk", "run", "fall", "dance_loop", "lie", "sit", "cast" };

        void Awake()
        {
            if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
            anim = GetComponentInChildren<Animation>();
            if (visual != null) { baseLocalPos = visual.localPosition; baseLocalRot = visual.localRotation; }
            if (anim != null)
            {
                anim.playAutomatically = false;
                anim.cullingType = AnimationCullingType.AlwaysAnimate;
            }
        }

        void Start() { if (currentState == null) Play("idle"); }

        public string State => currentState;

        public bool HasClips => anim != null && anim.GetClipCount() > 0;

        string Resolve(string state)
        {
            if (cache.TryGetValue(state, out var c)) return c;
            string found = null;
            if (anim != null && Map.TryGetValue(state, out var candidates))
            {
                foreach (var cand in candidates)
                {
                    if (anim[cand] != null) { found = cand; break; }
                }
            }
            cache[state] = found;
            return found;
        }

        public void Play(string state, float fade = 0.15f, float speed = 1f)
        {
            if (state == currentState && oneShotUntil < 0) return;
            currentState = state;
            oneShotUntil = -1;
            var clip = Resolve(state);
            if (clip == null) return;
            var st = anim[clip];
            st.wrapMode = System.Array.IndexOf(LoopStates, state) >= 0 ? WrapMode.Loop : WrapMode.ClampForever;
            st.speed = speed;
            if (clip == currentClip && st.wrapMode != WrapMode.Loop) anim.Rewind(clip);
            anim.CrossFade(clip, fade);
            currentClip = clip;
        }

        /// <summary>Plays a non-looping clip, then returns to the given loop state.</summary>
        public float PlayOnce(string state, string then = "idle", float speed = 1f, float fade = 0.1f)
        {
            var clip = Resolve(state);
            currentState = state;
            if (clip == null) { oneShotUntil = Time.time + 0.5f; afterOneShot = then; return 0.5f; }
            var st = anim[clip];
            st.wrapMode = WrapMode.ClampForever;
            st.speed = speed;
            anim.Stop(clip);
            anim.CrossFade(clip, fade);
            currentClip = clip;
            float len = st.length / Mathf.Max(0.01f, speed);
            oneShotUntil = Time.time + len;
            afterOneShot = then;
            return len;
        }

        public void StepForArrow(Arrow a)
        {
            switch (a)
            {
                case Arrow.Up: PlayOnce("step_up", "dance_loop", 1.6f); break;
                case Arrow.Down: PlayOnce("step_down", "dance_loop", 1.8f); break;
                case Arrow.Left: PlayOnce("step_left", "dance_loop", 1.4f); break;
                case Arrow.Right: PlayOnce("step_right", "dance_loop", 1.4f); break;
            }
        }

        public bool Busy => oneShotUntil > 0 && Time.time < oneShotUntil;

        public void SetGroove(float amount) { targetGroove = amount; }

        void Update()
        {
            if (oneShotUntil > 0 && Time.time >= oneShotUntil)
            {
                oneShotUntil = -1;
                var next = afterOneShot;
                currentState = null;
                Play(next, 0.2f);
            }
            grooveAmount = Mathf.MoveTowards(grooveAmount, targetGroove, Time.deltaTime * 3f);
        }

        void LateUpdate()
        {
            if (visual == null) return;
            float beat = AudioSynth.I.BeatTime;
            float ph = beat % 1f;
            float bounce = Mathf.Pow(Mathf.Abs(Mathf.Sin(ph * Mathf.PI)), 2f) * 0.12f * grooveAmount;
            float sway = Mathf.Sin(beat * Mathf.PI) * 9f * grooveAmount;
            if (!HasClips && currentState == "walk") bounce += Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.08f;
            if (!HasClips && currentState == "run") bounce += Mathf.Abs(Mathf.Sin(Time.time * 13f)) * 0.12f;
            visual.localPosition = baseLocalPos + Vector3.up * bounce;
            visual.localRotation = baseLocalRot * Quaternion.Euler(0, sway, sway * 0.4f);
        }
    }
}
