using System;

namespace Tcherex.SepeSouls.Art
{
    /// <summary>
    /// Tela RGBA simples, com y crescendo para baixo (igual ao canvas da versão web).
    /// O exportador inverte as linhas ao gravar o PNG para a Unity.
    /// </summary>
    public sealed class PixelCanvas
    {
        public readonly int Width;
        public readonly int Height;
        /// <summary>RGBA em float 0..1, linha 0 = topo.</summary>
        public readonly float[] Data;

        public PixelCanvas(int width, int height)
        {
            Width = width; Height = height;
            Data = new float[width * height * 4];
        }

        public void Blend(int x, int y, uint rgb, float a)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height || a <= 0f) return;
            int i = (y * Width + x) * 4;
            float sr = Pal.R(rgb), sg = Pal.G(rgb), sb = Pal.B(rgb);
            float da = Data[i + 3];
            float oa = a + da * (1f - a);
            if (oa <= 0f) return;
            Data[i] = (sr * a + Data[i] * da * (1f - a)) / oa;
            Data[i + 1] = (sg * a + Data[i + 1] * da * (1f - a)) / oa;
            Data[i + 2] = (sb * a + Data[i + 2] * da * (1f - a)) / oa;
            Data[i + 3] = oa;
        }

        public void FillRect(float x, float y, float w, float h, uint rgb, float a = 1f)
        {
            int x0 = (int)Math.Round(x), y0 = (int)Math.Round(y);
            int x1 = (int)Math.Round(x + w), y1 = (int)Math.Round(y + h);
            for (int yy = Math.Max(0, y0); yy < Math.Min(Height, y1); yy++)
                for (int xx = Math.Max(0, x0); xx < Math.Min(Width, x1); xx++)
                    Blend(xx, yy, rgb, a);
        }

        /// <summary>Círculo cheio, borda dura (cada pixel cujo centro cai dentro).</summary>
        public void FillCircle(float cx, float cy, float r, uint rgb, float a = 1f)
        {
            FillEllipse(cx, cy, r * 2f, r * 2f, rgb, a);
        }

        public void FillEllipse(float cx, float cy, float w, float h, uint rgb, float a = 1f)
        {
            float rx = w / 2f, ry = h / 2f;
            if (rx <= 0 || ry <= 0) return;
            int x0 = (int)Math.Floor(cx - rx), x1 = (int)Math.Ceiling(cx + rx);
            int y0 = (int)Math.Floor(cy - ry), y1 = (int)Math.Ceiling(cy + ry);
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Blend(x, y, rgb, a);
                }
        }

        public void FillTriangle(float ax, float ay, float bx, float by, float cx, float cy, uint rgb, float a = 1f)
        {
            int x0 = (int)Math.Floor(Math.Min(ax, Math.Min(bx, cx)));
            int x1 = (int)Math.Ceiling(Math.Max(ax, Math.Max(bx, cx)));
            int y0 = (int)Math.Floor(Math.Min(ay, Math.Min(by, cy)));
            int y1 = (int)Math.Ceiling(Math.Max(ay, Math.Max(by, cy)));
            float Edge(float px, float py, float qx, float qy, float rx, float ry) =>
                (qx - px) * (ry - py) - (qy - py) * (rx - px);
            float area = Edge(ax, ay, bx, by, cx, cy);
            if (Math.Abs(area) < 1e-5f) return;
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float w0 = Edge(bx, by, cx, cy, px, py) / area;
                    float w1 = Edge(cx, cy, ax, ay, px, py) / area;
                    float w2 = Edge(ax, ay, bx, by, px, py) / area;
                    if (w0 >= 0 && w1 >= 0 && w2 >= 0) Blend(x, y, rgb, a);
                }
        }

        /// <summary>Polígono por scanline (par-ímpar), usado nas colinas.</summary>
        public void FillPolygon(float[] xs, float[] ys, uint rgb, float a = 1f)
        {
            int n = xs.Length;
            for (int y = 0; y < Height; y++)
            {
                float py = y + 0.5f;
                for (int x = 0; x < Width; x++)
                {
                    float px = x + 0.5f;
                    bool inside = false;
                    for (int i = 0, j = n - 1; i < n; j = i++)
                    {
                        if ((ys[i] > py) != (ys[j] > py) &&
                            px < (xs[j] - xs[i]) * (py - ys[i]) / (ys[j] - ys[i]) + xs[i])
                            inside = !inside;
                    }
                    if (inside) Blend(x, y, rgb, a);
                }
            }
        }

        /// <summary>Gradiente vertical opaco de cima (top) para baixo (bottom).</summary>
        public void VerticalGradient(uint top, uint bottom)
        {
            for (int y = 0; y < Height; y++)
            {
                float t = Height <= 1 ? 0 : y / (float)(Height - 1);
                for (int x = 0; x < Width; x++)
                {
                    int i = (y * Width + x) * 4;
                    Data[i] = Pal.R(top) + (Pal.R(bottom) - Pal.R(top)) * t;
                    Data[i + 1] = Pal.G(top) + (Pal.G(bottom) - Pal.G(top)) * t;
                    Data[i + 2] = Pal.B(top) + (Pal.B(bottom) - Pal.B(top)) * t;
                    Data[i + 3] = 1f;
                }
            }
        }

        public float Alpha(int x, int y) =>
            x < 0 || y < 0 || x >= Width || y >= Height ? 0f : Data[(y * Width + x) * 4 + 3];

        public float Luma(int x, int y)
        {
            int i = (y * Width + x) * 4;
            return Data[i] * 0.3f + Data[i + 1] * 0.59f + Data[i + 2] * 0.11f;
        }

        /// <summary>RGBA 8 bits com a linha 0 embaixo (ordem que a Unity espera em Texture2D.SetPixels32).</summary>
        public byte[] ToRgba32BottomUp()
        {
            var bytes = new byte[Width * Height * 4];
            for (int y = 0; y < Height; y++)
            {
                int src = (Height - 1 - y) * Width * 4, dst = y * Width * 4;
                for (int k = 0; k < Width * 4; k++)
                    bytes[dst + k] = (byte)Math.Round(Math.Max(0f, Math.Min(1f, Data[src + k])) * 255f);
            }
            return bytes;
        }
    }

    /// <summary>
    /// Acumula retângulos alinhados à grade de 2 px e desenha com contorno externo opcional,
    /// como o Painter da versão web ("pixel limpo").
    /// </summary>
    public sealed class Painter
    {
        struct Box { public float X, Y, W, H; public uint C; public float A; }
        readonly System.Collections.Generic.List<Box> _rects = new System.Collections.Generic.List<Box>();

        public static float Snap(float v) => (float)Math.Round(v / 2f, MidpointRounding.AwayFromZero) * 2f;

        public Painter Rect(float x, float y, float w, float h, uint c, float a = 1f)
        {
            var r = new Box { X = Snap(x), Y = Snap(y), W = Snap(w), H = Snap(h), C = c, A = a };
            if (r.W > 0 && r.H > 0) _rects.Add(r);
            return this;
        }

        public Painter Circle(float cx, float cy, float r, uint c, float a = 1f)
        {
            for (float y = -r; y < r; y += 2)
            {
                float yy = y + 1;
                float hw = Snap((float)Math.Sqrt(Math.Max(0, r * r - yy * yy)));
                if (hw > 0) Rect(cx - hw, cy + y, hw * 2, 2, c, a);
            }
            return this;
        }

        public Painter Mask(float x0, float y0, int w, int h, uint c, Func<float, float, bool> fn, float a = 1f)
        {
            for (int y = 0; y < h; y += 2)
            {
                int start = -1;
                for (int x = 0; x <= w; x += 2)
                {
                    bool on = x < w && fn(x + 1, y + 1);
                    if (on && start < 0) start = x;
                    if (!on && start >= 0)
                    {
                        Rect(x0 + start, y0 + y, x - start, 2, c, a);
                        start = -1;
                    }
                }
            }
            return this;
        }

        public void Draw(PixelCanvas g, uint? outline = null)
        {
            if (outline.HasValue)
                foreach (var r in _rects)
                    if (r.A >= 1f) g.FillRect(r.X - 2, r.Y - 2, r.W + 4, r.H + 4, outline.Value);
            foreach (var r in _rects) g.FillRect(r.X, r.Y, r.W, r.H, r.C, r.A);
        }
    }

    /// <summary>PRNG determinístico (mulberry32), igual ao da versão web, para a arte sair sempre igual.</summary>
    public sealed class Rng
    {
        uint _s;
        public Rng(uint seed) { _s = seed; }

        public float Next()
        {
            unchecked
            {
                _s += 0x6d2b79f5;
                uint t = _s;
                t = (t ^ (t >> 15)) * (t | 1);
                t ^= t + (t ^ (t >> 7)) * (t | 61);
                return ((t ^ (t >> 14))) / 4294967296f;
            }
        }
    }
}
