using UnityEngine;
using UnityEngine.InputSystem;

namespace DancingSkeleton
{
    public enum Arrow { Up, Down, Left, Right }

    public struct DanceMove
    {
        public string name;
        public Arrow[] combo;
        public string flavor;
        public DanceMove(string n, string f, params Arrow[] c) { name = n; flavor = f; combo = c; }
    }

    public static class MoveLibrary
    {
        public static readonly DanceMove[] Moves =
        {
            new DanceMove("Femur Shuffle", "Side to side, like a nervous coat rack.", Arrow.Left, Arrow.Right, Arrow.Left, Arrow.Right),
            new DanceMove("Rattle Rumba", "Up, up, down, down. Shake every bone you own.", Arrow.Up, Arrow.Up, Arrow.Down, Arrow.Down),
            new DanceMove("Pelvis Pop", "Drop it low, pop it left, drop it low, pop it right.", Arrow.Down, Arrow.Left, Arrow.Down, Arrow.Right),
            new DanceMove("Skull Spin", "Go round in a circle until your head falls off.", Arrow.Up, Arrow.Right, Arrow.Down, Arrow.Left),
        };

        public static string Glyph(Arrow a)
        {
            switch (a)
            {
                case Arrow.Up: return "↑";
                case Arrow.Down: return "↓";
                case Arrow.Left: return "←";
                default: return "→";
            }
        }

        public static string ComboText(Arrow[] combo)
        {
            var s = "";
            for (int i = 0; i < combo.Length; i++) s += (i > 0 ? " " : "") + Glyph(combo[i]);
            return s;
        }

        public static Color ArrowColor(Arrow a)
        {
            switch (a)
            {
                case Arrow.Up: return new Color(0.3f, 1f, 0.4f);
                case Arrow.Down: return new Color(0.3f, 0.6f, 1f);
                case Arrow.Left: return new Color(0.85f, 0.4f, 1f);
                default: return new Color(1f, 0.35f, 0.35f);
            }
        }
    }

    /// <summary>Carries results from the temple to the victory scene.</summary>
    public static class GameStats
    {
        public static float runTime;
        public static int battlesWon, battlesLost, collapses;
        public static void Reset() { runTime = 0; battlesWon = battlesLost = collapses = 0; }
    }

    /// <summary>Thin wrapper over the new Input System (keyboard, mouse and gamepad).</summary>
    public static class GameInput
    {
        static Keyboard K => Keyboard.current;
        static Gamepad G => Gamepad.current;
        static Mouse M => Mouse.current;

        public static Vector2 Move
        {
            get
            {
                Vector2 v = Vector2.zero;
                if (K != null)
                {
                    if (K.wKey.isPressed || K.upArrowKey.isPressed) v.y += 1;
                    if (K.sKey.isPressed || K.downArrowKey.isPressed) v.y -= 1;
                    if (K.dKey.isPressed || K.rightArrowKey.isPressed) v.x += 1;
                    if (K.aKey.isPressed || K.leftArrowKey.isPressed) v.x -= 1;
                }
                if (G != null) v += G.leftStick.ReadValue();
                v += TouchInput.Move;
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        public static Vector2 Look
        {
            get
            {
                Vector2 v = Vector2.zero;
                if (M != null && !TouchInput.Enabled) v += M.delta.ReadValue() * 0.1f;
                if (G != null) v += G.rightStick.ReadValue() * 4f;
                v += TouchInput.TakeLook();
                return v;
            }
        }

        public static bool Run => (K != null && K.leftShiftKey.isPressed) || (G != null && G.leftTrigger.isPressed) || TouchInput.RunOn || TouchInput.Move.magnitude > 0.92f;
        public static bool Jump => (K != null && K.spaceKey.wasPressedThisFrame) || (G != null && G.buttonSouth.wasPressedThisFrame) || TouchInput.Take(TouchButtonId.Jump);
        public static bool Interact => (K != null && (K.eKey.wasPressedThisFrame || K.enterKey.wasPressedThisFrame)) || (G != null && G.buttonWest.wasPressedThisFrame) || TouchInput.Take(TouchButtonId.Use);
        public static bool Advance => TouchInput.Take(TouchButtonId.Advance) || TouchInput.Take(TouchButtonId.Use) || (K != null && (K.eKey.wasPressedThisFrame || K.spaceKey.wasPressedThisFrame || K.enterKey.wasPressedThisFrame))
                                      || (M != null && M.leftButton.wasPressedThisFrame)
                                      || (G != null && (G.buttonSouth.wasPressedThisFrame || G.buttonWest.wasPressedThisFrame));
        public static bool Pause => (K != null && K.escapeKey.wasPressedThisFrame) || (G != null && G.startButton.wasPressedThisFrame) || TouchInput.Take(TouchButtonId.Pause);
        public static bool MoveBook => (K != null && K.tabKey.isPressed) || (G != null && G.buttonNorth.isPressed) || (TouchInput.Enabled && TouchInput.BookOn);
        /// <summary>"Hold Tab" on keyboard, "Tap BOOK" with touch controls.</summary>
        public static string BookHint => TouchInput.Enabled ? "Tap BOOK" : "Hold Tab";

        public static bool KeyDown(Key k) => K != null && K[k].wasPressedThisFrame;

        public static bool ArrowPressed(out Arrow a)
        {
            a = Arrow.Up;
            if (TouchInput.Take(TouchButtonId.ArrowUp)) { a = Arrow.Up; return true; }
            if (TouchInput.Take(TouchButtonId.ArrowDown)) { a = Arrow.Down; return true; }
            if (TouchInput.Take(TouchButtonId.ArrowLeft)) { a = Arrow.Left; return true; }
            if (TouchInput.Take(TouchButtonId.ArrowRight)) { a = Arrow.Right; return true; }
            if (K != null)
            {
                if (K.upArrowKey.wasPressedThisFrame || K.wKey.wasPressedThisFrame) { a = Arrow.Up; return true; }
                if (K.downArrowKey.wasPressedThisFrame || K.sKey.wasPressedThisFrame) { a = Arrow.Down; return true; }
                if (K.leftArrowKey.wasPressedThisFrame || K.aKey.wasPressedThisFrame) { a = Arrow.Left; return true; }
                if (K.rightArrowKey.wasPressedThisFrame || K.dKey.wasPressedThisFrame) { a = Arrow.Right; return true; }
            }
            if (G != null)
            {
                if (G.dpad.up.wasPressedThisFrame || G.buttonNorth.wasPressedThisFrame) { a = Arrow.Up; return true; }
                if (G.dpad.down.wasPressedThisFrame || G.buttonSouth.wasPressedThisFrame) { a = Arrow.Down; return true; }
                if (G.dpad.left.wasPressedThisFrame || G.buttonWest.wasPressedThisFrame) { a = Arrow.Left; return true; }
                if (G.dpad.right.wasPressedThisFrame || G.buttonEast.wasPressedThisFrame) { a = Arrow.Right; return true; }
            }
            return false;
        }
    }
}
