using System.Collections.Generic;
using UnityEngine;

namespace Riddler.Util
{
    /// <summary>Procedural textures (no external art needed): facades, asphalt, plaster, the daughter's photo.</summary>
    public static class TextureFactory
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        static Texture2D New(int w, int h, string name, bool mips = true)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, mips) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
            return t;
        }

        static float Hash(int x, int y, int s)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + s * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        public static Texture2D Noise(string name, Color a, Color b, int size = 128, float scale = 8f, int seed = 1)
        {
            if (cache.TryGetValue(name, out var c)) return c;
            var t = New(size, size, name);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x / (float)size * scale + seed * 13.1f, y / (float)size * scale + seed * 7.3f) * 0.7f
                              + Hash(x, y, seed) * 0.3f;
                    px[y * size + x] = Color.Lerp(a, b, n);
                }
            t.SetPixels32(px); t.Apply(true);
            return cache[name] = t;
        }

        /// <summary>A 4x4-bay facade tile. Returns albedo; emission (lit windows only) through out param.</summary>
        public static Texture2D Facade(string name, Color wall, Color frame, int seed, float litChance, out Texture2D emission)
        {
            if (cache.TryGetValue(name, out var cached) && cache.TryGetValue(name + "_e", out emission)) return cached;
            const int S = 256; const int bays = 4;
            var t = New(S, S, name); var e = New(S, S, name + "_e");
            var px = new Color32[S * S]; var ex = new Color32[S * S];
            int cell = S / bays;
            var rnd = new System.Random(seed);
            var lit = new bool[bays, bays]; var warm = new Color[bays, bays];
            for (int i = 0; i < bays; i++)
                for (int j = 0; j < bays; j++)
                {
                    lit[i, j] = rnd.NextDouble() < litChance;
                    double k = rnd.NextDouble();
                    warm[i, j] = k < 0.6 ? new Color(1f, 0.72f, 0.42f) : k < 0.85 ? new Color(0.75f, 0.9f, 1f) : new Color(0.6f, 1f, 0.75f);
                }
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int bx = x / cell, by = y / cell; int lx = x % cell, ly = y % cell;
                    float grime = Mathf.PerlinNoise(x * 0.05f + seed, y * 0.05f) * 0.25f + Hash(x, y, seed) * 0.08f;
                    // vertical rain streaks typical of Karachi concrete
                    grime += Mathf.PerlinNoise(x * 0.4f, seed) * 0.12f * (1f - ly / (float)cell);
                    Color c = wall * (1f - grime);
                    Color em = Color.black;
                    bool inWin = lx > cell * 0.22f && lx < cell * 0.78f && ly > cell * 0.28f && ly < cell * 0.86f;
                    bool inFrame = lx > cell * 0.18f && lx < cell * 0.82f && ly > cell * 0.24f && ly < cell * 0.9f;
                    bool slab = ly < cell * 0.08f;
                    if (slab) c = wall * 0.7f;
                    if (inFrame && !inWin) c = frame;
                    if (inWin)
                    {
                        bool bar = Mathf.Abs(lx - cell * 0.5f) < 1.5f; // window grille
                        if (lit[bx, by])
                        {
                            float curtain = Mathf.PerlinNoise(lx * 0.15f + bx * 3, ly * 0.05f) * 0.5f + 0.5f;
                            c = warm[bx, by] * 0.6f * curtain;
                            em = warm[bx, by] * curtain;
                        }
                        else c = new Color(0.05f, 0.06f, 0.08f) + new Color(0.04f, 0.05f, 0.07f) * (ly / (float)cell);
                        if (bar) { c = frame * 0.6f; em = Color.black; }
                    }
                    c.a = 1; em.a = 1;
                    px[y * S + x] = c; ex[y * S + x] = em;
                }
            t.SetPixels32(px); t.Apply(true); e.SetPixels32(ex); e.Apply(true);
            cache[name] = t; cache[name + "_e"] = e;
            emission = e;
            return t;
        }

        /// <summary>
        /// The daughter's photograph: a soft, warm, slightly faded print of a little girl in a park.
        /// Painted procedurally and blurred so it reads as an old photo at prop scale.
        /// </summary>
        public static Texture2D DaughterPhoto()
        {
            const string key = "DaughterPhoto";
            if (cache.TryGetValue(key, out var c)) return c;
            int W = 256, H = 320;
            var col = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float v = y / (float)H;
                    Color sky = Color.Lerp(new Color(0.95f, 0.82f, 0.62f), new Color(0.62f, 0.75f, 0.85f), v);
                    float trees = Mathf.PerlinNoise(x * 0.03f, y * 0.03f);
                    if (v < 0.62f && v > 0.25f) sky = Color.Lerp(sky, new Color(0.32f, 0.45f, 0.26f), Mathf.Clamp01((0.62f - v) * 4f) * (0.5f + trees * 0.5f));
                    if (v <= 0.25f) sky = Color.Lerp(new Color(0.45f, 0.55f, 0.3f), new Color(0.55f, 0.6f, 0.35f), trees);
                    col[y * W + x] = sky;
                }
            void Ellipse(float cx, float cy, float rx, float ry, Color cc, float soft = 1.5f)
            {
                for (int y = (int)(cy - ry - 3); y < cy + ry + 3; y++)
                    for (int x = (int)(cx - rx - 3); x < cx + rx + 3; x++)
                    {
                        if (x < 0 || y < 0 || x >= W || y >= H) continue;
                        float d = Mathf.Sqrt(Sq((x - cx) / rx) + Sq((y - cy) / ry));
                        float a = Mathf.Clamp01((1f - d) * Mathf.Max(rx, ry) / soft);
                        col[y * W + x] = Color.Lerp(col[y * W + x], cc, a);
                    }
            }
            Color skin = new Color(0.86f, 0.66f, 0.52f), hair = new Color(0.12f, 0.08f, 0.06f), dress = new Color(0.93f, 0.48f, 0.55f);
            // dress / shoulders
            for (int y = 0; y < 130; y++)
                for (int x = 0; x < W; x++)
                {
                    float half = 46 + (130 - y) * 0.35f;
                    if (Mathf.Abs(x - 128) < half) col[y * W + x] = Color.Lerp(dress, dress * 0.8f, Mathf.PerlinNoise(x * 0.1f, y * 0.1f));
                }
            Ellipse(128, 118, 22, 18, skin);                  // neck
            Ellipse(128, 182, 62, 70, hair);                  // hair mass
            Ellipse(70, 150, 18, 34, hair); Ellipse(186, 150, 18, 34, hair);   // pigtails
            Ellipse(128, 172, 50, 58, skin);                  // face
            Ellipse(128, 222, 54, 22, hair);                  // fringe
            Ellipse(108, 178, 7, 8, new Color(0.15f, 0.1f, 0.08f)); Ellipse(148, 178, 7, 8, new Color(0.15f, 0.1f, 0.08f));
            Ellipse(110, 180, 2.5f, 2.5f, Color.white); Ellipse(150, 180, 2.5f, 2.5f, Color.white);
            Ellipse(100, 160, 10, 6, new Color(0.95f, 0.6f, 0.55f), 6f); Ellipse(156, 160, 10, 6, new Color(0.95f, 0.6f, 0.55f), 6f);
            for (int x = 108; x < 148; x++) // smile
            {
                float t = (x - 128) / 20f; int y = (int)(150 - (1 - t * t) * 9);
                for (int k = -1; k <= 1; k++) col[(y + k) * W + x] = new Color(0.6f, 0.25f, 0.25f);
            }
            Ellipse(128, 166, 4, 5, skin * 0.9f, 4f);        // nose shading
            Ellipse(76, 214, 9, 9, new Color(0.9f, 0.85f, 0.3f)); Ellipse(180, 214, 9, 9, new Color(0.9f, 0.85f, 0.3f)); // hair ties
            // blur (box 2 passes), warm fade, vignette, grain, white print border
            col = Blur(col, W, H, 2); col = Blur(col, W, H, 1);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Color cc = col[y * W + x];
                    cc = Color.Lerp(cc, new Color(cc.r * 1.05f + 0.05f, cc.g * 0.95f + 0.04f, cc.b * 0.8f + 0.02f), 0.6f);
                    float dx = (x - W / 2f) / W, dy = (y - H / 2f) / H;
                    cc *= 1f - (dx * dx + dy * dy) * 1.4f;
                    cc += Color.white * (Hash(x, y, 9) - 0.5f) * 0.05f;
                    if (x < 12 || x > W - 13 || y < 12 || y > H - 40) cc = new Color(0.94f, 0.92f, 0.86f);
                    cc.a = 1;
                    px[y * W + x] = cc;
                }
            var tex = New(W, H, key);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(px); tex.Apply(true);
            return cache[key] = tex;
        }

        static float Sq(float v) => v * v;

        static Color[] Blur(Color[] src, int W, int H, int r)
        {
            var dst = new Color[src.Length];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Color s = Color.clear; int n = 0;
                    for (int j = -r; j <= r; j++)
                        for (int i = -r; i <= r; i++)
                        {
                            int xx = Mathf.Clamp(x + i, 0, W - 1), yy = Mathf.Clamp(y + j, 0, H - 1);
                            s += src[yy * W + xx]; n++;
                        }
                    dst[y * W + x] = s / n;
                }
            return dst;
        }

        /// <summary>Solid texture with centered text drawn by a camera-free method is not possible
        /// without a font rasterizer, so signboards use world-space UI Text instead (see WorldText).</summary>
        public static Texture2D Solid(Color c)
        {
            string key = "solid_" + ColorUtility.ToHtmlStringRGBA(c);
            if (cache.TryGetValue(key, out var t)) return t;
            t = New(4, 4, key, false);
            var px = new Color32[16]; for (int i = 0; i < 16; i++) px[i] = c;
            t.SetPixels32(px); t.Apply();
            return cache[key] = t;
        }

        public static Texture2D JokerCard()
        {
            var t = Resources.Load<Texture2D>("Textures/JokerCard");
            if (t == null) Debug.LogError("[Joker] Resources/Textures/JokerCard.png is missing.");
            return t;
        }
    }
}
