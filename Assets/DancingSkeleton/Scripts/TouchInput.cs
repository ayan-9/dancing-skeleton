using UnityEngine;
using UnityEngine.InputSystem;

namespace DancingSkeleton
{
    public enum TouchButtonId { Jump, Use, Advance, Pause, ArrowUp, ArrowDown, ArrowLeft, ArrowRight }

    /// <summary>
    /// State written by the on-screen touch controls and read through GameInput,
    /// so every game system works the same with keyboard, gamepad or touch.
    /// </summary>
    public static class TouchInput
    {
        public enum Mode { Auto, On, Off }
        const string PrefKey = "touchControls";

        public static Mode CurrentMode
        {
            get { try { return (Mode)PlayerPrefs.GetInt(PrefKey, 0); } catch { return Mode.Auto; } }
            set { try { PlayerPrefs.SetInt(PrefKey, (int)value); PlayerPrefs.Save(); } catch { } }
        }

        /// <summary>True on phones/tablets in Auto mode, or when switched On in Settings.</summary>
        public static bool Enabled
        {
            get
            {
                if (ForceOn) return true;
                var m = CurrentMode;
                if (m == Mode.On) return true;
                if (m == Mode.Off) return false;
                return Application.isMobilePlatform; // phones & tablets (also Unity's Device Simulator)
            }
        }

        public static bool ForceOn;          // tests only: show touch controls without changing the saved setting
        public static Vector2 Move;          // virtual joystick, -1..1
        public static bool RunOn;            // RUN toggle button
        public static bool BookOn;           // BOOK toggle button
        static Vector2 lookAccum;

        static readonly int[] pressedFrame = new int[8];
        static readonly bool[] pending = new bool[8];

        public static void AddLook(Vector2 delta) => lookAccum += delta;

        public static Vector2 TakeLook()
        {
            var d = lookAccum;
            lookAccum = Vector2.zero;
            return d;
        }

        public static void Press(TouchButtonId id)
        {
            pending[(int)id] = true;
            pressedFrame[(int)id] = Time.frameCount;
        }

        /// <summary>Consumes a tap. A tap stays valid for a couple of frames so update order never drops it.</summary>
        public static bool Take(TouchButtonId id)
        {
            int i = (int)id;
            if (!pending[i]) return false;
            pending[i] = false;
            return Time.frameCount - pressedFrame[i] <= 2;
        }

        public static void Clear()
        {
            Move = Vector2.zero; lookAccum = Vector2.zero; RunOn = false; BookOn = false;
            for (int i = 0; i < pending.Length; i++) pending[i] = false;
        }
    }
}
