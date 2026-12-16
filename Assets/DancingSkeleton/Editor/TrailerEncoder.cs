using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

namespace DancingSkeleton.EditorTools
{
    /// <summary>
    /// Muxes the frames recorded by TrailerDirector with the trailer music into a video.
    /// Frames are fed a few per editor update so the encoder can drain its queue (feeding them all in one call
    /// makes memory grow until the encoder crashes). Batch use: -executeMethod ...TrailerEncoder.Encode (without -quit).
    /// </summary>
    public static class TrailerEncoder
    {
        const string Frames = "Builds/Windows/TrailerFrames";
        const string Music = "Assets/DancingSkeleton/Trailer/TrailerMusic.mp3";
        const string Output = "Trailer/DancingSkeleton_Trailer.mp4";
        const int PerUpdate = 4;

        static string[] files;
        static MediaEncoder enc;
        static NativeArray<float> buf;
        static float[] pcm, tmp;
        static Texture2D frame, src;
        static int w, h, ch, rate, perFrame, index;
        static string output;
        static bool exitWhenDone;

        [MenuItem("Dancing Skeleton/Encode Trailer")]
        public static void EncodeMenu() => Begin(false, false);

        public static void Encode() => Begin(System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-webm") >= 0, Application.isBatchMode);

        static void Begin(bool webm, bool exit)
        {
            exitWhenDone = exit;
            files = Directory.GetFiles(Frames, "frame_*.jpg").OrderBy(f => f).ToArray();
            if (files.Length == 0) { Debug.LogError("[Trailer] no frames in " + Frames); Finish(1); return; }
            src = new Texture2D(2, 2);
            src.LoadImage(File.ReadAllBytes(files[0]));
            w = src.width & ~1; h = src.height & ~1;

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Music);
            clip.LoadAudioData();
            pcm = new float[clip.samples * clip.channels];
            clip.GetData(pcm, 0);
            ch = clip.channels; rate = clip.frequency; perFrame = rate / 30;
            tmp = new float[perFrame * ch];
            buf = new NativeArray<float>(perFrame * ch, Allocator.Persistent);

            output = webm ? Path.ChangeExtension(Output, ".webm") : Output;
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            if (File.Exists(output)) File.Delete(output);
            var v = new VideoTrackAttributes { frameRate = new MediaRational(30), width = (uint)w, height = (uint)h, includeAlpha = false, bitRateMode = VideoBitrateMode.High };
            var a = new AudioTrackAttributes { sampleRate = new MediaRational(rate), channelCount = (ushort)ch, language = "en" };
            enc = new MediaEncoder(output, v, a);
            frame = new Texture2D(w, h, TextureFormat.RGBA32, false);
            index = 0;
            EditorApplication.update += Step;
        }

        static void Step()
        {
            try
            {
                for (int n = 0; n < PerUpdate && index < files.Length; n++, index++) AddOne(index);
                if (index % 100 < PerUpdate) Debug.Log($"[Trailer] encoded {index}/{files.Length}");
                if (index >= files.Length)
                {
                    EditorApplication.update -= Step;
                    enc.Dispose(); enc = null;
                    buf.Dispose();
                    Debug.Log($"[Trailer] wrote {output} ({w}x{h}, {files.Length} frames)");
                    Finish(0);
                }
            }
            catch (System.Exception e)
            {
                EditorApplication.update -= Step;
                Debug.LogError("[Trailer] failed: " + e);
                enc?.Dispose(); if (buf.IsCreated) buf.Dispose();
                Finish(1);
            }
        }

        static void AddOne(int i)
        {
            src.LoadImage(File.ReadAllBytes(files[i]));
            // RGB24 -> RGBA32 without allocating
            var sp = src.GetPixelData<byte>(0);
            var dp = frame.GetPixelData<byte>(0);
            int sw = src.width, bpp = sp.Length / (src.width * src.height);
            for (int y = 0; y < h; y++)
            {
                int so = y * sw * bpp, d0 = y * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int si = so + x * bpp, di = d0 + x * 4;
                    dp[di] = sp[si]; dp[di + 1] = sp[si + 1]; dp[di + 2] = sp[si + 2]; dp[di + 3] = 255;
                }
            }
            frame.Apply(false);
            enc.AddFrame(frame);

            float total = files.Length / 30f;
            for (int k = 0; k < tmp.Length; k++)
            {
                int idx = i * perFrame * ch + k;
                float s = idx < pcm.Length ? pcm[idx] : 0f;
                float tSec = (i * perFrame + k / ch) / (float)rate;
                if (tSec > total - 0.5f) s *= Mathf.Clamp01((total - tSec) / 0.5f); // gentle fade-out
                tmp[k] = s;
            }
            buf.CopyFrom(tmp);
            enc.AddSamples(buf);
        }

        static void Finish(int code)
        {
            if (exitWhenDone) EditorApplication.Exit(code);
        }
    }
}
