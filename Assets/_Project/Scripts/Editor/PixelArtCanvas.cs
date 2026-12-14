using System;
using UnityEngine;

namespace RoadforHead.EditorTools
{
    /// <summary>
    /// High-craft procedural pixel-art rendering canvas for 32 PPU chiaroscuro gothic art.
    /// Replaces blocky rectangles with SDF tapered capsules, Bayer 4x4 ordered dithering,
    /// fBm weathered stone noise, branching fissures, flowing wave cloth, and curved weapon smears.
    /// </summary>
    public class OrganicCanvas
    {
        public readonly int Width;
        public readonly int Height;
        private readonly Color32[] _pixels;

        private static readonly float[,] Bayer4 =
        {
            {  0f / 16f,  8f / 16f,  2f / 16f, 10f / 16f },
            { 12f / 16f,  4f / 16f, 14f / 16f,  6f / 16f },
            {  3f / 16f, 11f / 16f,  1f / 16f,  9f / 16f },
            { 15f / 16f,  7f / 16f, 13f / 16f,  5f / 16f }
        };

        public OrganicCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            _pixels = new Color32[width * height];
        }

        public static Color32 Hex(string hex, byte alpha = 255)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return new Color32(
                (byte)Mathf.RoundToInt(c.r * 255f),
                (byte)Mathf.RoundToInt(c.g * 255f),
                (byte)Mathf.RoundToInt(c.b * 255f),
                alpha
            );
        }

        public static float BayerThreshold(int x, int y) => Bayer4[y & 3, x & 3];

        public static float Hash2D(int x, int y, int seed = 0)
        {
            unchecked
            {
                int n = x * 374761393 + y * 668265263 + seed * 1442695041;
                n = (n ^ (n >> 13)) * 1274126177;
                return ((n ^ (n >> 16)) & 0x7FFFFFFF) / (float)0x7FFFFFFF;
            }
        }

        public static float ValueNoise(float x, float y, int seed = 0)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);

            float a = Hash2D(ix, iy, seed);
            float b = Hash2D(ix + 1, iy, seed);
            float c = Hash2D(ix, iy + 1, seed);
            float d = Hash2D(ix + 1, iy + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        public static float Fbm(float x, float y, int seed = 0, int octaves = 3)
        {
            float sum = 0f, amp = 0.5f, freq = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += ValueNoise(x * freq, y * freq, seed + i * 31) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2.05f;
            }
            return sum / norm;
        }

        public static Color32 SampleRampDithered(Color32[] ramp, float t, int x, int y)
        {
            t = Mathf.Clamp01(t);
            if (ramp.Length == 1) return ramp[0];
            float scaled = t * (ramp.Length - 1);
            int idx = Mathf.Clamp(Mathf.FloorToInt(scaled), 0, ramp.Length - 2);
            float frac = scaled - idx;
            return frac > BayerThreshold(x, y) ? ramp[idx + 1] : ramp[idx];
        }

        public void Set(int x, int y, Color32 col)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height || col.a == 0) return;
            int idx = y * Width + x;
            if (col.a == 255 || _pixels[idx].a == 0)
            {
                _pixels[idx] = col;
                return;
            }
            float a = col.a / 255f;
            Color32 dst = _pixels[idx];
            byte r = (byte)Mathf.RoundToInt(dst.r * (1f - a) + col.r * a);
            byte g = (byte)Mathf.RoundToInt(dst.g * (1f - a) + col.g * a);
            byte b = (byte)Mathf.RoundToInt(dst.b * (1f - a) + col.b * a);
            byte outA = (byte)Mathf.Min(255, dst.a + col.a);
            _pixels[idx] = new Color32(r, g, b, outA);
        }

        public Color32 Get(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return new Color32(0, 0, 0, 0);
            return _pixels[y * Width + x];
        }

        public void ClearPixel(int x, int y)
        {
            if (x >= 0 && x < Width && y >= 0 && y < Height) _pixels[y * Width + x] = new Color32(0, 0, 0, 0);
        }

        public void DrawLine(int x0, int y0, int x1, int y1, Color32 col, int thickness = 1)
        {
            int dx = Mathf.Abs(x1 - x0), dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx - dy;
            int r = thickness / 2;
            while (true)
            {
                if (thickness <= 1) Set(x0, y0, col);
                else
                {
                    for (int oy = -r; oy <= r; oy++)
                        for (int ox = -r; ox <= r; ox++)
                            if (ox * ox + oy * oy <= r * r + 1) Set(x0 + ox, y0 + oy, col);
                }
                if (x0 == x1 && y0 == y1) break;
                int e2 = err * 2;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }

        /// <summary>
        /// Draws an anatomically tapered SDF capsule with directional 3D chiaroscuro shading and Bayer dithering.
        /// </summary>
        public void DrawShadedCapsule(float x0, float y0, float x1, float y1, float r0, float r1, Color32[] ramp, Vector2 lightDir, float noiseAmt = 0.08f, int seed = 0)
        {
            lightDir = lightDir.normalized;
            float maxR = Mathf.Max(r0, r1) + 1.5f;
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(x0, x1) - maxR));
            int maxX = Mathf.Min(Width - 1, Mathf.CeilToInt(Mathf.Max(x0, x1) + maxR));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(y0, y1) - maxR));
            int maxY = Mathf.Min(Height - 1, Mathf.CeilToInt(Mathf.Max(y0, y1) + maxR));

            float vx = x1 - x0;
            float vy = y1 - y0;
            float lenSq = vx * vx + vy * vy;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float t = lenSq > 0.0001f ? Mathf.Clamp01(((x - x0) * vx + (y - y0) * vy) / lenSq) : 0f;
                    float cx = x0 + vx * t;
                    float cy = y0 + vy * t;
                    float rad = Mathf.Lerp(r0, r1, t);
                    float dx = x - cx;
                    float dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > rad) continue;

                    float nx = rad > 0.01f ? dx / rad : 0f;
                    float ny = rad > 0.01f ? dy / rad : 0f;
                    float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - nx * nx - ny * ny));
                    float ndl = nx * lightDir.x + ny * lightDir.y + nz * 0.45f;
                    float shade = Mathf.Clamp01(0.42f + ndl * 0.56f + (Fbm(x * 0.25f, y * 0.25f, seed, 2) - 0.5f) * noiseAmt);
                    Set(x, y, SampleRampDithered(ramp, shade, x, y));
                }
            }
        }

        /// <summary>
        /// Draws a smoothly shaded organic ellipse with chiaroscuro normal lighting and optional surface grain.
        /// </summary>
        public void DrawShadedEllipse(float cx, float cy, float rx, float ry, Color32[] ramp, Vector2 lightDir, float noiseAmt = 0.12f, int seed = 0)
        {
            lightDir = lightDir.normalized;
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - rx - 1));
            int maxX = Mathf.Min(Width - 1, Mathf.CeilToInt(cx + rx + 1));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - ry - 1));
            int maxY = Mathf.Min(Height - 1, Mathf.CeilToInt(cy + ry + 1));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float nx = (x - cx) / Mathf.Max(0.1f, rx);
                    float ny = (y - cy) / Mathf.Max(0.1f, ry);
                    float d2 = nx * nx + ny * ny;
                    if (d2 > 1f) continue;

                    float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - d2));
                    float ndl = nx * lightDir.x + ny * lightDir.y + nz * 0.42f;
                    float grain = (Fbm(x * 0.22f, y * 0.22f, seed, 3) - 0.5f) * noiseAmt;
                    float shade = Mathf.Clamp01(0.40f + ndl * 0.58f + grain);
                    Set(x, y, SampleRampDithered(ramp, shade, x, y));
                }
            }
        }

        /// <summary>
        /// Draws an organically undulating, layered cloth ribbon (bandana tails, tattered cloaks, liturgical banners)
        /// with sinusoidal drape folds and frayed edge cuts.
        /// </summary>
        public void DrawFlowingCloth(float ax, float ay, float length, float startWidth, float endWidth, float dirX, float dirY,
            float waveAmp, float waveFreq, float phase, Color32[] ramp, Vector2 lightDir, int tatterSeed = 0)
        {
            Vector2 dir = new Vector2(dirX, dirY).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            int steps = Mathf.Max(12, Mathf.CeilToInt(length * 2.5f));

            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps;
                float wave = Mathf.Sin(u * waveFreq + phase) * waveAmp * (0.25f + u * 0.95f);
                float cx = ax + dir.x * (u * length) + perp.x * wave;
                float cy = ay + dir.y * (u * length) + perp.y * wave;

                float halfW = Mathf.Lerp(startWidth, endWidth, u) * 0.5f;
                int span = Mathf.CeilToInt(halfW + 1f);

                for (int s = -span; s <= span; s++)
                {
                    float frac = s / Mathf.Max(0.5f, halfW);
                    if (Mathf.Abs(frac) > 1f) continue;

                    // Organic tattered swallowtail / frayed tips near the end of cloth
                    if (tatterSeed != 0 && u > 0.72f)
                    {
                        float fray = Hash2D(Mathf.RoundToInt(frac * 6f), tatterSeed, 77);
                        if (u > 0.72f + fray * 0.28f) continue;
                    }

                    int px = Mathf.RoundToInt(cx + perp.x * s);
                    int py = Mathf.RoundToInt(cy + perp.y * s);

                    // Cloth fold lighting: cosine ridge along wave derivative + top-edge highlight
                    float foldShade = 0.5f + 0.35f * Mathf.Cos(u * waveFreq + phase) + 0.30f * (frac * (perp.y >= 0 ? 1f : -1f));
                    float tipDarken = u * 0.22f;
                    float t = Mathf.Clamp01(foldShade - tipDarken);
                    Set(px, py, SampleRampDithered(ramp, t, px, py));
                }
            }
        }

        /// <summary>
        /// Draws a draped gothic garment / cape / statue robe between top edge and flared bottom edge
        /// with vertical chiaroscuro cloth folds and tattered hem.
        /// </summary>
        public void DrawDrapedCloak(float topCenterX, float topY, float topHalfW, float botCenterX, float botY, float botHalfW,
            int foldCount, float windPhase, Color32[] ramp, bool tatterBottom, int seed = 0)
        {
            int yMin = Mathf.Max(0, Mathf.FloorToInt(botY));
            int yMax = Mathf.Min(Height - 1, Mathf.CeilToInt(topY));
            float height = Mathf.Max(1f, topY - botY);

            for (int y = yMin; y <= yMax; y++)
            {
                float v = (topY - y) / height; // 0 at top, 1 at bottom
                float sway = Mathf.Sin(v * 3.2f + windPhase) * v * 2.2f;
                float cx = Mathf.Lerp(topCenterX, botCenterX, v) + sway;
                float hw = Mathf.Lerp(topHalfW, botHalfW, v);

                int xMin = Mathf.Max(0, Mathf.FloorToInt(cx - hw));
                int xMax = Mathf.Min(Width - 1, Mathf.CeilToInt(cx + hw));
                for (int x = xMin; x <= xMax; x++)
                {
                    float u = (x - cx) / Mathf.Max(0.5f, hw); // -1 left .. +1 right
                    if (tatterBottom && v > 0.80f)
                    {
                        float notch = Mathf.Sin(u * 11f + seed) * 0.5f + 0.5f;
                        if (v > 0.80f + notch * 0.20f) continue;
                    }

                    // Chiaroscuro vertical drapery folds + directional warm rim on right (+u)
                    float fold = Mathf.Sin((u * foldCount + v * 0.6f) * Mathf.PI) * 0.26f;
                    float dirLight = u * 0.34f + (1f - v) * 0.14f;
                    float clothGrain = (Fbm(x * 0.3f, y * 0.3f, seed, 2) - 0.5f) * 0.10f;
                    float shade = Mathf.Clamp01(0.45f + fold + dirLight + clothGrain);
                    Set(x, y, SampleRampDithered(ramp, shade, x, y));
                }
            }
        }

        /// <summary>
        /// Draws a weathered gothic carved stone ashlar block with chipped bevels, fBm rock grain,
        /// deep crevices, optional branching crack, and optional organic moss clusters.
        /// </summary>
        public void DrawChiseledStoneBlock(int ox, int oy, int w, int h, Color32[] stoneRamp, Color32 inkCol, int seed, bool cracked = false)
        {
            for (int ly = 0; ly < h; ly++)
            {
                for (int lx = 0; lx < w; lx++)
                {
                    int px = ox + lx;
                    int py = oy + ly;
                    // Chipped antique stone corners
                    bool corner = (lx == 0 || lx == w - 1) && (ly == 0 || ly == h - 1);
                    if (corner && Hash2D(px, py, seed) > 0.35f) { Set(px, py, inkCol); continue; }

                    // Deep dark mortar seam along bottom & left edges
                    if (ly == 0 || lx == 0) { Set(px, py, inkCol); continue; }

                    float grain = Fbm(px * 0.22f, py * 0.22f, seed, 3);
                    float bevel = 0f;
                    if (ly >= h - 2) bevel += 0.34f; // Sunlit top chisel bevel
                    if (lx <= 2 && ly > 1) bevel += 0.16f;
                    if (ly == 1) bevel -= 0.26f; // Deep under-lip shadow
                    if (lx == w - 1) bevel -= 0.24f;

                    float shade = Mathf.Clamp01(0.32f + grain * 0.42f + bevel);
                    Set(px, py, SampleRampDithered(stoneRamp, shade, px, py));
                }
            }

            if (cracked && w >= 8 && h >= 6)
            {
                int cx = ox + 3 + Mathf.RoundToInt(Hash2D(ox, oy, seed + 5) * (w - 6));
                int cy = oy + h - 2;
                int steps = Mathf.Min(h - 2, 7);
                for (int s = 0; s < steps; s++)
                {
                    Set(cx, cy, inkCol);
                    if (Hash2D(cx, cy, seed + 19) > 0.62f) Set(cx + 1, cy, stoneRamp[stoneRamp.Length - 1]); // cracked glint
                    cy--;
                    cx += Hash2D(cx, cy, seed + 11) > 0.5f ? 1 : -1;
                    cx = Mathf.Clamp(cx, ox + 1, ox + w - 2);
                }
            }
        }

        /// <summary>
        /// Draws a curved Katana ZERO / Blasphemous weapon motion-smear arc with glowing core and dithered trail.
        /// </summary>
        public void DrawSmearArc(float cx, float cy, float rInner, float rOuter, float startDeg, float endDeg, Color32 coreCol, Color32 midCol, Color32 edgeCol)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - rOuter - 2));
            int maxX = Mathf.Min(Width - 1, Mathf.CeilToInt(cx + rOuter + 2));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - rOuter - 2));
            int maxY = Mathf.Min(Height - 1, Mathf.CeilToInt(cy + rOuter + 2));

            float span = endDeg - startDeg;
            if (Mathf.Abs(span) < 1f) return;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r < rInner || r > rOuter) continue;

                    float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    // Normalize angle relative to startDeg
                    float rel = ang - startDeg;
                    while (rel < -180f) rel += 360f;
                    while (rel > 180f) rel -= 360f;
                    float u = rel / span;
                    if (u < 0f || u > 1f) continue;

                    // Taper thickness sharply at trailing edge and smoothly at leading tip
                    float radialFrac = (r - rInner) / Mathf.Max(0.1f, rOuter - rInner);
                    float arcEnvelope = Mathf.Sin(u * Mathf.PI);
                    float localThick = 0.25f + arcEnvelope * 0.75f;
                    if (radialFrac < 1f - localThick) continue;

                    if (radialFrac > 0.76f && u > 0.28f) Set(x, y, coreCol);
                    else if (radialFrac > 0.42f && u > 0.14f) Set(x, y, midCol);
                    else if (BayerThreshold(x, y) < u * 0.9f) Set(x, y, edgeCol);
                }
            }
        }

        /// <summary>
        /// Draws organic clustered moss along a top edge with hanging mossy tendrils.
        /// </summary>
        public void DrawMossCrest(int ox, int oyTop, int width, Color32[] mossRamp, Color32 inkCol, int seed, int maxHang = 7)
        {
            for (int lx = 0; lx < width; lx++)
            {
                int px = ox + lx;
                float n = Fbm(px * 0.18f, oyTop * 0.18f, seed, 3);
                int depth = Mathf.RoundToInt(2 + n * maxHang);
                for (int d = 0; d < depth; d++)
                {
                    int py = oyTop - d;
                    float t = Mathf.Clamp01(1f - (d / (float)Mathf.Max(1, depth)) * 0.85f + (Hash2D(px, py, seed) - 0.5f) * 0.25f);
                    Set(px, py, SampleRampDithered(mossRamp, t, px, py));
                }
                Set(px, oyTop - depth, inkCol);
            }
        }

        public void ApplyOrganicOutline(Color32 outlineColor)
        {
            Color32[] copy = (Color32[])_pixels.Clone();
            int[] dx = { -1, 1, 0, 0 };
            int[] dy = { 0, 0, -1, 1 };

            for (int y = 0; y < Height; y++)
            {
                int row = y * Width;
                for (int x = 0; x < Width; x++)
                {
                    if (copy[row + x].a > 24) continue;
                    for (int k = 0; k < 4; k++)
                    {
                        int nx = x + dx[k];
                        int ny = y + dy[k];
                        if (nx >= 0 && nx < Width && ny >= 0 && ny < Height && copy[ny * Width + nx].a > 120)
                        {
                            _pixels[row + x] = outlineColor;
                            break;
                        }
                    }
                }
            }
        }

        public void ApplyDirectionalRim(Color32 rimCol, int dirX, int dirY, float chance = 0.72f)
        {
            Color32[] copy = (Color32[])_pixels.Clone();
            for (int y = 1; y < Height - 1; y++)
            {
                for (int x = 1; x < Width - 1; x++)
                {
                    Color32 cur = copy[y * Width + x];
                    if (cur.a < 200) continue;
                    Color32 ahead = copy[(y + dirY) * Width + (x + dirX)];
                    if (ahead.a < 40 && Hash2D(x, y, 409) < chance)
                    {
                        Set(x, y, Color32.Lerp(cur, rimCol, 0.55f));
                    }
                }
            }
        }

        public void Blit(OrganicCanvas src, int destX, int destY)
        {
            for (int y = 0; y < src.Height; y++)
            {
                int dy = destY + y;
                if (dy < 0 || dy >= Height) continue;
                for (int x = 0; x < src.Width; x++)
                {
                    int dx = destX + x;
                    if (dx < 0 || dx >= Width) continue;
                    Color32 p = src._pixels[y * src.Width + x];
                    if (p.a > 0) Set(dx, dy, p);
                }
            }
        }

        public Texture2D ToTexture()
        {
            Texture2D tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.SetPixels32(_pixels);
            tex.Apply();
            return tex;
        }
    }
}
