using System;

namespace Tcherex.SepeSouls.Art
{
    /// <summary>
    /// Gera um normal map a partir da própria arte: as bordas do sprite viram chanfro
    /// e as cores escuras (rejunte, rachaduras) afundam. Basta para a luz 2D "pegar" relevo.
    /// </summary>
    public static class NormalMapper
    {
        public static PixelCanvas FromSprite(PixelCanvas src, float bevelPx = 4f, float strength = 2.2f, bool wrapX = false, bool wrapY = false)
        {
            int w = src.Width, h = src.Height;
            var height = new float[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float a = src.Alpha(x, y);
                    if (a < 0.5f) { height[y * w + x] = 0f; continue; }
                    float d = EdgeDistance(src, x, y, (int)bevelPx, wrapX, wrapY);
                    float bevel = Math.Min(1f, d / bevelPx);
                    float luma = src.Luma(x, y);
                    height[y * w + x] = 0.55f * bevel + 0.45f * luma;
                }

            var n = new PixelCanvas(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float hl = Sample(height, w, h, x - 1, y, wrapX, wrapY);
                    float hr = Sample(height, w, h, x + 1, y, wrapX, wrapY);
                    float hu = Sample(height, w, h, x, y - 1, wrapX, wrapY);
                    float hd = Sample(height, w, h, x, y + 1, wrapX, wrapY);
                    // y da tela cresce para baixo; no normal map o verde aponta para cima.
                    float nx = (hl - hr) * strength;
                    float ny = (hd - hu) * strength;
                    float nz = 1f;
                    float len = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                    int i = (y * w + x) * 4;
                    n.Data[i] = nx / len * 0.5f + 0.5f;
                    n.Data[i + 1] = ny / len * 0.5f + 0.5f;
                    n.Data[i + 2] = nz / len * 0.5f + 0.5f;
                    n.Data[i + 3] = 1f;
                }
            return n;
        }

        static float Sample(float[] hgt, int w, int h, int x, int y, bool wrapX, bool wrapY)
        {
            if (wrapX) x = ((x % w) + w) % w; else x = Math.Max(0, Math.Min(w - 1, x));
            if (wrapY) y = ((y % h) + h) % h; else y = Math.Max(0, Math.Min(h - 1, y));
            return hgt[y * w + x];
        }

        static float EdgeDistance(PixelCanvas src, int x, int y, int max, bool wrapX, bool wrapY)
        {
            for (int r = 1; r <= max; r++)
            {
                for (int k = -r; k <= r; k++)
                {
                    if (Transparent(src, x + k, y - r, wrapX, wrapY) || Transparent(src, x + k, y + r, wrapX, wrapY) ||
                        Transparent(src, x - r, y + k, wrapX, wrapY) || Transparent(src, x + r, y + k, wrapX, wrapY))
                        return r - 1;
                }
            }
            return max;
        }

        static bool Transparent(PixelCanvas src, int x, int y, bool wrapX, bool wrapY)
        {
            if (wrapX) x = ((x % src.Width) + src.Width) % src.Width;
            if (wrapY) y = ((y % src.Height) + src.Height) % src.Height;
            if (x < 0 || y < 0 || x >= src.Width || y >= src.Height) return true; // fora da textura num eixo sem repetição = borda
            return src.Alpha(x, y) < 0.5f;
        }
    }
}
