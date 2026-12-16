using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DancingSkeleton
{
    /// <summary>
    /// The disco floor: a giant 4-arrow dance pad. The DJ skeleton lights up a sequence; the player stomps the tiles
    /// in the same order. Standing tiles can be "re-stomped" by jumping.
    /// </summary>
    public class SimonPad : MonoBehaviour
    {
        public Renderer[] tiles = new Renderer[4];   // indexed by Arrow
        public Light[] lights = new Light[4];
        public float tileHalf = 1.4f;
        public int[] roundLengths = { 4, 5, 6 };
        public CharacterAnimator dj;
        public bool Running { get; private set; }
        public bool Completed { get; private set; }

        Color[] baseColors = new Color[4];
        float[] baseLight = new float[4];
        Action onComplete;
        public Action onAbort;
        public float leaveDistance = 13f;
        float autoT;

        void Start()
        {
            for (int i = 0; i < 4; i++)
            {
                if (tiles[i] != null) baseColors[i] = MoveLibrary.ArrowColor((Arrow)i);
                if (lights[i] != null) baseLight[i] = lights[i].intensity;
                Glow(i, 0.15f);
            }
        }

        void Glow(int i, float k)
        {
            if (tiles[i] != null)
            {
                var m = tiles[i].material;
                m.SetColor("_BaseColor", Color.Lerp(baseColors[i] * 0.35f, baseColors[i], k));
                m.SetColor("_EmissionColor", baseColors[i] * (k * 2.5f));
            }
            if (lights[i] != null) lights[i].intensity = Mathf.Lerp(baseLight[i] * 0.25f, baseLight[i] * 3f, k);
        }

        void GlowAll(Color c, float k)
        {
            for (int i = 0; i < 4; i++)
            {
                if (tiles[i] == null) continue;
                var m = tiles[i].material;
                m.SetColor("_BaseColor", c);
                m.SetColor("_EmissionColor", c * k);
            }
        }

        int TileUnderPlayer()
        {
            var p = PlayerController.I;
            if (p == null) return -1;
            var pos = p.transform.position;
            if (pos.y > transform.position.y + 0.6f) return -1; // in the air
            for (int i = 0; i < 4; i++)
            {
                if (tiles[i] == null) continue;
                var c = tiles[i].transform.position;
                if (Mathf.Abs(pos.x - c.x) < tileHalf && Mathf.Abs(pos.z - c.z) < tileHalf) return i;
            }
            return -1;
        }

        bool PlayerLeft()
        {
            var p = PlayerController.I;
            if (p == null) return false;
            var d = p.transform.position - transform.position; d.y = 0;
            return d.magnitude > leaveDistance;
        }

        void Abort()
        {
            Running = false;
            for (int i = 0; i < 4; i++) Glow(i, 0.15f);
            GameUI.I.Toast("DJ Skelly: \"Leaving my floor already? Talk to me when you're ready to boogie.\"", 3f);
            onAbort?.Invoke();
        }

        public void StartGame(Action done)
        {
            if (Running) return;
            onComplete = done;
            StartCoroutine(Game());
        }

        IEnumerator Game()
        {
            Running = true;
            var ui = GameUI.I;
            for (int r = 0; r < roundLengths.Length; r++)
            {
                var seq = new List<int>();
                for (int i = 0; i < roundLengths[r]; i++)
                {
                    int n; do n = UnityEngine.Random.Range(0, 4); while (seq.Count > 0 && seq[seq.Count - 1] == n);
                    seq.Add(n);
                }
                bool cleared = false;
                while (!cleared)
                {
                    ui.SetObjective($"<b>DISCO FLOOR</b> - Round {r + 1}/{roundLengths.Length}: watch the DJ...");
                    yield return new WaitForSeconds(1.0f);
                    for (int i = 0; i < seq.Count; i++)
                    {
                        Glow(seq[i], 1f);
                        if (dj) dj.StepForArrow((Arrow)seq[i]);
                        AudioSynth.I.Sfx("tile" + seq[i], 0.9f);
                        yield return new WaitForSeconds(0.55f);
                        Glow(seq[i], 0.15f);
                        yield return new WaitForSeconds(0.15f);
                        if (PlayerLeft()) { Abort(); yield break; }
                    }
                    ui.SetObjective($"<b>DISCO FLOOR</b> - Round {r + 1}: stomp the tiles in the same order! (jump to stomp the same tile again)");
                    int idx = 0; int last = TileUnderPlayer(); bool wrong = false;
                    float timeout = 6f + seq.Count * 2.5f;
                    while (idx < seq.Count && !wrong)
                    {
                        timeout -= Time.deltaTime;
                        if (PlayerLeft()) { Abort(); yield break; }
                        if (AutoTest.Active)
                        {
                            autoT += Time.deltaTime;
                            if (autoT > 0.5f)
                            {
                                autoT = 0;
                                // step off first if already standing on the tile we need (like a player would)
                                var tc = TileUnderPlayer() == seq[idx] ? transform.position : tiles[seq[idx]].transform.position;
                                PlayerController.I.Teleport(new Vector3(tc.x, 0.1f, tc.z), 0);
                            }
                        }
                        if (timeout <= 0) { wrong = true; break; }
                        int now = TileUnderPlayer();
                        if (now != last && now >= 0)
                        {
                            Glow(now, 1f);
                            StartCoroutine(Unglow(now, 0.35f));
                            if (now == seq[idx])
                            {
                                AudioSynth.I.Sfx("tile" + now, 0.9f);
                                idx++;
                            }
                            else wrong = true;
                        }
                        last = now;
                        yield return null;
                    }
                    if (wrong)
                    {
                        AudioSynth.I.Sfx("bad", 0.8f);
                        AudioSynth.I.Sfx("rattle", 0.6f);
                        GlowAll(new Color(1, 0.1f, 0.1f), 2f);
                        if (dj) dj.PlayOnce("taunt", "dance_loop");
                        ui.Toast(DjInsults[UnityEngine.Random.Range(0, DjInsults.Length)], 2.5f);
                        yield return new WaitForSeconds(1.2f);
                        for (int i = 0; i < 4; i++) Glow(i, 0.15f);
                        yield return new WaitForSeconds(0.8f);
                    }
                    else
                    {
                        cleared = true;
                        AudioSynth.I.Sfx("good", 1f);
                        if (dj) dj.PlayOnce("cheer", "dance_loop");
                        ui.Toast(r < roundLengths.Length - 1 ? $"Round {r + 1} cleared! The DJ drops a harder beat..." : "PERFECT! The crowd (of zero people) goes wild!", 2.5f);
                        for (int k = 0; k < 6; k++) { for (int i = 0; i < 4; i++) Glow(i, (k + i) % 2 == 0 ? 1 : 0.1f); yield return new WaitForSeconds(0.12f); }
                        for (int i = 0; i < 4; i++) Glow(i, 0.15f);
                        yield return new WaitForSeconds(1f);
                    }
                }
            }
            Running = false;
            Completed = true;
            StartCoroutine(Party());
            onComplete?.Invoke();
        }

        IEnumerator Unglow(int i, float t) { yield return new WaitForSeconds(t); if (Running) Glow(i, 0.15f); }

        IEnumerator Party()
        {
            while (true)
            {
                int b = Mathf.FloorToInt(AudioSynth.I.BeatTime);
                for (int i = 0; i < 4; i++) Glow(i, (b % 4) == i ? 0.9f : 0.2f);
                yield return null;
            }
        }

        static readonly string[] DjInsults =
        {
            "DJ Skelly: \"WRONG tile! Did you leave your rhythm in your other body?\"",
            "DJ Skelly: \"Boooo! My grandma has better moves, and she's dust.\"",
            "DJ Skelly: \"That's not the beat. That's not even A beat.\"",
            "DJ Skelly: \"Nope! From the top, fleshling!\"",
        };
    }
}
