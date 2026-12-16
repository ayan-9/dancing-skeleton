using System.Collections.Generic;
using UnityEngine;

namespace DancingSkeleton
{
    /// <summary>Draws simple anti-aliased UI sprites (circles, rings, a gear) in code, so no image assets are needed.</summary>
    public static class SpriteFactory
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Circle => Make("circle", 128, (x, y, r) => Edge(r, 0.98f));
        public static Sprite Ring => Make("ring", 128, (x, y, r) => Mathf.Min(Edge(r, 0.98f), 1f - Edge(r, 0.86f)));
        public static Sprite Gear => Make("gear", 128, GearShape);

        static float Edge(float r, float radius) => Mathf.Clamp01((radius - r) * 64f + 0.5f);

        static float GearShape(float x, float y, float r)
        {
            float ang = Mathf.Atan2(y, x);
            float teeth = 8f;
            float k = Mathf.Repeat(ang / (2 * Mathf.PI) * teeth, 1f);
            float outer = (k > 0.18f && k < 0.62f) ? 0.98f : 0.76f; // tooth or gap
            float body = Edge(r, outer);
            float hole = 1f - Edge(r, 0.32f);
            return Mathf.Min(body, hole);
        }

        static Sprite Make(string key, int size, System.Func<float, float, float, float> alpha)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int j = 0; j < size; j++)
                for (int i = 0; i < size; i++)
                {
                    float x = (i + 0.5f) / size * 2f - 1f, y = (j + 0.5f) / size * 2f - 1f;
                    float a = Mathf.Clamp01(alpha(x, y, Mathf.Sqrt(x * x + y * y)));
                    px[j * size + i] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            cache[key] = s;
            return s;
        }
    }
}
