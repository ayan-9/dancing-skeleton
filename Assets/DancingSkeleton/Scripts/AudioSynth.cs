using System.Collections.Generic;
using UnityEngine;

namespace DancingSkeleton
{
    public enum Track { None, Menu, Temple, Battle, Escape, Victory }

    /// <summary>Generates all music and sound effects procedurally - a spooky "bone xylophone" band.</summary>
    public class AudioSynth : MonoBehaviour
    {
        const int SR = 44100;
        static AudioSynth instance;
        public static AudioSynth I
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("AudioSynth");
                    instance = go.AddComponent<AudioSynth>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

        AudioSource musicA;
        readonly AudioSource[] sfxPool = new AudioSource[10];
        int sfxNext;
        readonly Dictionary<Track, AudioClip> tracks = new Dictionary<Track, AudioClip>();
        readonly Dictionary<Track, float> bpms = new Dictionary<Track, float>();
        readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();
        Track current = Track.None;
        double trackStart;
        float currentBpm = 112;
        public float masterMusic = 0.55f;

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            musicA = gameObject.AddComponent<AudioSource>();
            musicA.loop = true; musicA.playOnAwake = false; musicA.volume = masterMusic;
            for (int i = 0; i < sfxPool.Length; i++)
            {
                sfxPool[i] = gameObject.AddComponent<AudioSource>();
                sfxPool[i].playOnAwake = false;
            }
            BuildSounds();
        }

        /// <summary>0..1 position inside the current beat - used to sync dancing.</summary>
        // Trailer mode: beats follow the game clock (frames are recorded slower than real time) at the trailer music's tempo.
        public static bool TrailerClock;
        public static float TrailerStart, TrailerBpm = 128f, TrailerFirstBeat = 0.55f;
        public float BeatPhase => TrailerClock ? Mathf.Repeat(BeatTime, 1f) : (float)(((AudioSettings.dspTime - trackStart) * currentBpm / 60.0) % 1.0);
        public float Bpm => currentBpm;
        public float BeatTime => TrailerClock ? Mathf.Max(0f, (Time.time - TrailerStart - TrailerFirstBeat) * TrailerBpm / 60f) : (float)((AudioSettings.dspTime - trackStart) * currentBpm / 60.0);

        public void Play(Track t)
        {
            if (t == current) return;
            current = t;
            if (t == Track.None) { musicA.Stop(); return; }
            if (!tracks.TryGetValue(t, out var clip))
            {
                clip = BuildTrack(t, out float bpm);
                tracks[t] = clip; bpms[t] = bpm;
            }
            currentBpm = bpms[t];
            musicA.clip = clip;
            musicA.volume = masterMusic;
            musicA.Play();
            trackStart = AudioSettings.dspTime;
        }

        public void Sfx(string name, float volume = 1f, float pitch = 1f)
        {
            if (!sounds.TryGetValue(name, out var c)) return;
            // pick a free voice (or the oldest one) so each sound keeps its own pitch
            AudioSource src = null;
            for (int i = 0; i < sfxPool.Length; i++)
            {
                var s = sfxPool[(sfxNext + i) % sfxPool.Length];
                if (!s.isPlaying) { src = s; sfxNext = (sfxNext + i + 1) % sfxPool.Length; break; }
            }
            if (src == null) { src = sfxPool[sfxNext]; sfxNext = (sfxNext + 1) % sfxPool.Length; }
            src.pitch = pitch;
            src.clip = c;
            src.volume = volume;
            src.Play();
        }

        // ------------------------------------------------------------------ instruments
        static float Noise(ref uint s) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s / (float)uint.MaxValue) * 2f - 1f; }
        static float Freq(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        static void Kick(float[] buf, int at, float vol)
        {
            int len = (int)(0.35f * SR); float ph = 0;
            for (int i = 0; i < len && at + i < buf.Length; i++)
            {
                float t = i / (float)SR;
                float f = 45f + 110f * Mathf.Exp(-t * 30f);
                ph += f / SR;
                buf[at + i] += Mathf.Sin(ph * Mathf.PI * 2f) * Mathf.Exp(-t * 9f) * vol;
            }
        }

        static void Snare(float[] buf, int at, float vol, ref uint seed)
        {
            int len = (int)(0.22f * SR);
            for (int i = 0; i < len && at + i < buf.Length; i++)
            {
                float t = i / (float)SR;
                float n = Noise(ref seed) * Mathf.Exp(-t * 18f);
                float tone = Mathf.Sin(t * 190f * Mathf.PI * 2f) * Mathf.Exp(-t * 30f);
                buf[at + i] += (n * 0.7f + tone * 0.5f) * vol;
            }
        }

        static void Hat(float[] buf, int at, float vol, float decay, ref uint seed)
        {
            int len = (int)(0.08f * SR); float lp = 0;
            for (int i = 0; i < len && at + i < buf.Length; i++)
            {
                float t = i / (float)SR;
                float n = Noise(ref seed);
                lp += (n - lp) * 0.3f;
                buf[at + i] += (n - lp) * Mathf.Exp(-t * decay) * vol;
            }
        }

        /// <summary>Bone xylophone: bright sine with a woody overtone and fast decay.</summary>
        static void Xylo(float[] buf, int at, int midi, float vol, float dur = 0.5f)
        {
            float f = Freq(midi); int len = (int)(dur * SR);
            for (int i = 0; i < len && at + i < buf.Length; i++)
            {
                float t = i / (float)SR;
                float env = Mathf.Exp(-t * 9f) * Mathf.Min(1f, t * 800f);
                float s = Mathf.Sin(t * f * Mathf.PI * 2f) + 0.35f * Mathf.Sin(t * f * 3.98f * Mathf.PI * 2f) * Mathf.Exp(-t * 25f)
                          + 0.15f * Mathf.Sin(t * f * 10.6f * Mathf.PI * 2f) * Mathf.Exp(-t * 60f);
                buf[at + i] += s * env * vol;
            }
        }

        static void Bass(float[] buf, int at, int midi, float vol, float dur)
        {
            float f = Freq(midi); int len = (int)(dur * SR); float lp = 0;
            for (int i = 0; i < len && at + i < buf.Length; i++)
            {
                float t = i / (float)SR;
                float saw = 2f * ((t * f) % 1f) - 1f;
                lp += (saw - lp) * 0.08f;
                float env = Mathf.Min(1f, t * 300f) * Mathf.Clamp01((dur - t) * 30f);
                buf[at + i] += (lp + 0.6f * Mathf.Sin(t * f * Mathf.PI * 2f)) * env * vol;
            }
        }

        static void Organ(float[] buf, int at, int midi, float vol, float dur)
        {
            float f = Freq(midi); int len = (int)(dur * SR);
            for (int i = 0; i < len && at + i < buf.Length; i++)
            {
                float t = i / (float)SR;
                float env = Mathf.Clamp01(t * 3f) * Mathf.Clamp01((dur - t) * 3f);
                float trem = 1f + 0.15f * Mathf.Sin(t * 5.5f * Mathf.PI * 2f);
                float s = Mathf.Sin(t * f * Mathf.PI * 2f) + 0.5f * Mathf.Sin(t * f * 2f * Mathf.PI * 2f) + 0.25f * Mathf.Sin(t * f * 4f * Mathf.PI * 2f);
                buf[at + i] += s * env * trem * vol;
            }
        }

        static AudioClip ToClip(string name, float[] data)
        {
            float peak = 0.0001f;
            foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            float g = 0.9f / peak;
            for (int i = 0; i < data.Length; i++) data[i] = (float)System.Math.Tanh(data[i] * g * 1.1f) * 0.9f;
            var c = AudioClip.Create(name, data.Length, 1, SR, false);
            c.SetData(data, 0);
            return c;
        }

        // ------------------------------------------------------------------ tracks
        AudioClip BuildTrack(Track t, out float bpm)
        {
            bpm = t == Track.Menu ? 92 : t == Track.Escape ? 144 : t == Track.Victory ? 124 : t == Track.Battle ? 120 : 112;
            int bars = 4, steps = bars * 16;
            float stepDur = 60f / bpm / 4f;
            int total = Mathf.RoundToInt(steps * stepDur * SR);
            var buf = new float[total + SR];
            uint seed = 12345;
            // chord roots (D minor: Dm Bb C A) or (D major for victory)
            int[] roots = t == Track.Victory ? new[] { 50, 55, 57, 50 } : new[] { 50, 46, 48, 45 };
            int[] scale = t == Track.Victory ? new[] { 0, 2, 4, 7, 9, 12, 14, 16 } : new[] { 0, 3, 5, 7, 10, 12, 15, 17 };
            var rng = new System.Random(t.GetHashCode() * 31 + 7);

            for (int s = 0; s < steps; s++)
            {
                int at = Mathf.RoundToInt(s * stepDur * SR);
                int bar = s / 16, inBar = s % 16;
                int root = roots[bar];
                switch (t)
                {
                    case Track.Menu:
                        if (inBar == 0) Organ(buf, at, root + 12, 0.18f, stepDur * 16);
                        if (inBar == 0) Organ(buf, at, root + 15, 0.12f, stepDur * 16);
                        if (inBar % 4 == 0) Bass(buf, at, root - 12, 0.25f, stepDur * 3);
                        if (inBar % 2 == 0 && rng.NextDouble() < 0.55) Xylo(buf, at, root + 24 + scale[rng.Next(scale.Length)], 0.3f);
                        if (inBar == 4 || inBar == 12) Hat(buf, at, 0.15f, 40f, ref seed);
                        break;
                    case Track.Temple:
                    case Track.Battle:
                        bool battle = t == Track.Battle;
                        if (battle ? inBar % 4 == 0 : (inBar == 0 || inBar == 8 || inBar == 10)) Kick(buf, at, 0.9f);
                        if (inBar == 4 || inBar == 12) Snare(buf, at, 0.5f, ref seed);
                        if (battle ? true : inBar % 2 == 0) Hat(buf, at, inBar % 4 == 2 ? 0.3f : 0.15f, 60f, ref seed);
                        if (inBar % 2 == 0) Bass(buf, at, root - 12 + ((inBar % 8 == 6) ? 7 : 0), 0.35f, stepDur * 1.7f);
                        if (battle)
                        {
                            Xylo(buf, at, root + 24 + scale[(s * 3) % 5], 0.22f, 0.25f);
                        }
                        else if (inBar % 2 == 0 && rng.NextDouble() < 0.6)
                        {
                            Xylo(buf, at, root + 24 + scale[rng.Next(scale.Length)], 0.32f);
                        }
                        break;
                    case Track.Escape:
                        if (inBar % 4 == 0) Kick(buf, at, 1f);
                        if (inBar % 8 == 4) Snare(buf, at, 0.6f, ref seed);
                        Hat(buf, at, 0.2f, 70f, ref seed);
                        Bass(buf, at, root - 12 + (s % 2 == 0 ? 0 : 12), 0.3f, stepDur * 0.9f);
                        if (inBar % 2 == 0) Xylo(buf, at, root + 24 + scale[(s / 2) % 4 * 2 % scale.Length], 0.25f, 0.3f);
                        break;
                    case Track.Victory:
                        if (inBar % 4 == 0) Kick(buf, at, 0.8f);
                        if (inBar == 4 || inBar == 12) Snare(buf, at, 0.45f, ref seed);
                        if (inBar % 2 == 0) Hat(buf, at, 0.18f, 60f, ref seed);
                        if (inBar % 4 == 0) Bass(buf, at, root - 12, 0.35f, stepDur * 3);
                        Xylo(buf, at, root + 12 + scale[(s % 8)], 0.25f, 0.3f);
                        if (inBar == 0) Organ(buf, at, root + 12, 0.1f, stepDur * 16);
                        break;
                }
            }
            // wrap the tail around so the loop is seamless
            var data = new float[total];
            for (int i = 0; i < buf.Length; i++) data[i % total] += buf[i];
            return ToClip("track_" + t, data);
        }

        // ------------------------------------------------------------------ sfx
        void BuildSounds()
        {
            uint seed = 999;
            float[] B(float sec) => new float[(int)(sec * SR)];

            var note = B(0.6f); Xylo(note, 0, 74, 0.5f); Xylo(note, (int)(0.07f * SR), 79, 0.5f); Xylo(note, (int)(0.14f * SR), 86, 0.5f);
            sounds["note"] = ToClip("note", note);

            var key = B(1.4f); foreach (var m in new[] { 69, 73, 76, 81 }) Xylo(key, (int)((m - 69) * 0.02f * SR), m, 0.4f, 1.3f); Organ(key, 0, 57, 0.2f, 1.2f);
            sounds["key"] = ToClip("key", key);

            var good = B(0.3f); Xylo(good, 0, 84, 0.6f, 0.3f);
            sounds["good"] = ToClip("good", good);

            var bad = B(0.4f);
            for (int i = 0; i < bad.Length; i++) { float t = i / (float)SR; bad[i] = (((t * 92f) % 1f) * 2f - 1f) * Mathf.Exp(-t * 6f) * 0.6f; }
            sounds["bad"] = ToClip("bad", bad);

            var gate = B(1.8f); float lp = 0;
            for (int i = 0; i < gate.Length; i++) { float t = i / (float)SR; lp += (Noise(ref seed) - lp) * 0.02f; gate[i] = lp * 4f * Mathf.Clamp01(t * 4f) * Mathf.Clamp01((1.8f - t) * 2f); }
            for (int k = 0; k < 6; k++) Kick(gate, (int)(k * 0.27f * SR), 0.3f);
            sounds["gate"] = ToClip("gate", gate);

            var rattle = B(0.8f);
            for (int k = 0; k < 22; k++) Hat(rattle, (int)(k * 0.034f * SR + (k % 3) * 40), 0.9f * (1f - k / 24f), 120f, ref seed);
            for (int k = 0; k < 22; k += 2) Xylo(rattle, (int)(k * 0.034f * SR), 88 + (k % 5), 0.15f, 0.08f);
            sounds["rattle"] = ToClip("rattle", rattle);

            int[] tileNotes = { 72, 67, 64, 76 };
            for (int a = 0; a < 4; a++) { var tb = B(0.6f); Xylo(tb, 0, tileNotes[a], 0.6f); Xylo(tb, 0, tileNotes[a] + 12, 0.2f); sounds["tile" + a] = ToClip("tile" + a, tb); }

            var win = B(1.6f); int[] w = { 62, 66, 69, 74, 78, 81 };
            for (int i = 0; i < w.Length; i++) Xylo(win, (int)(i * 0.1f * SR), w[i], 0.5f, 0.9f);
            Organ(win, (int)(0.5f * SR), 62, 0.2f, 1.0f);
            sounds["win"] = ToClip("win", win);

            var lose = B(1.2f); int[] l = { 67, 66, 65, 61 };
            for (int i = 0; i < l.Length; i++) Xylo(lose, (int)(i * 0.22f * SR), l[i], 0.5f, i == 3 ? 0.8f : 0.4f);
            sounds["lose"] = ToClip("lose", lose);

            var whoosh = B(0.5f); lp = 0;
            for (int i = 0; i < whoosh.Length; i++) { float t = i / (float)SR; lp += (Noise(ref seed) - lp) * (0.05f + t * 0.4f); whoosh[i] = lp * Mathf.Sin(t / 0.5f * Mathf.PI) * 1.5f; }
            sounds["whoosh"] = ToClip("whoosh", whoosh);

            var blip = B(0.12f); Xylo(blip, 0, 81, 0.4f, 0.12f);
            sounds["blip"] = ToClip("blip", blip);

            var step = B(0.1f); Hat(step, 0, 0.3f, 90f, ref seed); Kick(step, 0, 0.15f);
            sounds["step"] = ToClip("step", step);
        }
    }
}
