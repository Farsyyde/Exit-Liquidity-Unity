// Exit Liquidity v2 — Unity layer.
// Procedural UI art (Balatro-feel brief, item 2). Every texture here is
// generated at runtime from code: no image assets to author, import or
// license. Built once and cached.
//   RoundedCard : white rounded rectangle, 9-sliced, tinted per panel
//   FeltGrain   : soft tiling noise for the felt table background
//   Scanlines   : one dark line every few pixels, tiled for a faint CRT look
//   Vignette    : black at the corners fading to clear in the middle
//   Glow        : soft round dot for particles and highlights
using UnityEngine;

namespace ExitLiquidity.Unity
{
    public static class UiArt
    {
        public const int CardRadius = 12;

        private static Sprite _card, _glow;
        private static Texture2D _grain, _scan, _vignette;

        // Rounded card, 9-sliced so it stretches to any panel size with the
        // corners kept round. Border in canvas units = CardRadius.
        public static Sprite RoundedCard
        {
            get
            {
                if (_card == null)
                {
                    const int size = 32;
                    var tex = NewTex(size, size, TextureWrapMode.Clamp);
                    var px = new Color[size * size];
                    float r = CardRadius;
                    for (int y = 0; y < size; y++)
                        for (int x = 0; x < size; x++)
                        {
                            // distance outside the rounded corner, for 1px antialiasing
                            float cx = Mathf.Clamp(x + 0.5f, r, size - r);
                            float cy = Mathf.Clamp(y + 0.5f, r, size - r);
                            float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                            float d = Mathf.Sqrt(dx * dx + dy * dy) - r;
                            px[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(0.5f - d));
                        }
                    tex.SetPixels(px);
                    tex.Apply();
                    _card = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                        SpriteMeshType.FullRect, new Vector4(CardRadius, CardRadius, CardRadius, CardRadius));
                }
                return _card;
            }
        }

        // Soft round dot: particles for the LOCK IN burst, glows.
        public static Sprite Glow
        {
            get
            {
                if (_glow == null)
                {
                    const int size = 32;
                    var tex = NewTex(size, size, TextureWrapMode.Clamp);
                    var px = new Color[size * size];
                    for (int y = 0; y < size; y++)
                        for (int x = 0; x < size; x++)
                        {
                            float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                            float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                            px[y * size + x] = new Color(1, 1, 1, d * d);
                        }
                    tex.SetPixels(px);
                    tex.Apply();
                    _glow = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                        SpriteMeshType.FullRect, new Vector4(0, 0, 0, 0));
                }
                return _glow;
            }
        }

        // Felt grain: grey values just under white, so tinting the RawImage
        // with a felt green gives a soft woven texture. Tiles seamlessly.
        public static Texture2D FeltGrain
        {
            get
            {
                if (_grain == null)
                {
                    const int size = 128;
                    _grain = NewTex(size, size, TextureWrapMode.Repeat);
                    _grain.filterMode = FilterMode.Bilinear;
                    var px = new Color[size * size];
                    for (int y = 0; y < size; y++)
                        for (int x = 0; x < size; x++)
                        {
                            // two octaves of hashed noise: fine fibres plus a slower mottle
                            float fine = Hash(x, y);
                            float coarse = (Hash(x / 8, y / 8) + Hash((x / 8 + 1) % (size / 8), y / 8)) * 0.5f;
                            float v = 0.86f + 0.09f * fine + 0.05f * coarse;
                            px[y * size + x] = new Color(v, v, v, 1);
                        }
                    _grain.SetPixels(px);
                    _grain.Apply();
                }
                return _grain;
            }
        }

        // 1 x 3 texture: two clear rows and one dark row. Tile it vertically.
        public static Texture2D Scanlines
        {
            get
            {
                if (_scan == null)
                {
                    _scan = NewTex(1, 3, TextureWrapMode.Repeat);
                    _scan.filterMode = FilterMode.Point;
                    _scan.SetPixels(new[] { new Color(0, 0, 0, 1), new Color(0, 0, 0, 0), new Color(0, 0, 0, 0) });
                    _scan.Apply();
                }
                return _scan;
            }
        }

        // Radial vignette, stretched over the whole screen.
        public static Texture2D Vignette
        {
            get
            {
                if (_vignette == null)
                {
                    const int size = 64;
                    _vignette = NewTex(size, size, TextureWrapMode.Clamp);
                    _vignette.filterMode = FilterMode.Bilinear;
                    var px = new Color[size * size];
                    for (int y = 0; y < size; y++)
                        for (int x = 0; x < size; x++)
                        {
                            float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                            float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.4142f; // 0 centre, 1 corner
                            float a = Mathf.Clamp01((d - 0.35f) / 0.65f);
                            px[y * size + x] = new Color(0, 0, 0, a * a);
                        }
                    _vignette.SetPixels(px);
                    _vignette.Apply();
                }
                return _vignette;
            }
        }

        private static Texture2D NewTex(int w, int h, TextureWrapMode wrap)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.wrapMode = wrap;
            t.filterMode = FilterMode.Bilinear;
            return t;
        }

        // Cheap integer hash to 0..1, wrapped to 128 so the grain tiles.
        private static float Hash(int x, int y)
        {
            x &= 127; y &= 127;
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFF) / 65535f;
        }
    }
}
