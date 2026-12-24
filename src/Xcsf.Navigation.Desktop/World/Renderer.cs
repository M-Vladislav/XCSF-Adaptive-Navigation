using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using V = System.Numerics.Vector3;
using static System.MathF;

namespace Xcsf.Navigation.Desktop.World;

// Ортографический растеризатор с буфером глубины. Город пересчитывается
// при изменении камеры, движущиеся модели рисуются поверх с тем же Z-тестом.
internal sealed class Renderer
{
    internal const int Lit = 1 << 24;
    static readonly Lens Sun = new(3072, 3072, 14.6f, -.89f, .91f, new V(0, 0, 1));
    readonly float[] shadow = new float[Sun.Width * Sun.Height];
    readonly Mesh blocks;
    Lens lens;
    int w, h;
    int[] backdrop = [], pixels = [];
    float[] heights = [], z = [];
    public int[] Pixels => pixels;
    public Lens Camera => lens;
    public Renderer(Mesh city)
    {
        blocks = city;
        Array.Fill(shadow, -1000);
        foreach (ref readonly var f in CollectionsMarshal.AsSpan(city.Faces))
            if (V.Dot(f.N, Sun.Eye) > 0) Triangle(Sun.Screen(f.A), Sun.Screen(f.B), Sun.Screen(f.C), shadow, null, 0, Sun.Width, Sun.Height);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static int RGB(float r, float g, float b) => unchecked((int)0xff000000) |
        ((int)Math.Clamp(r, 0, 255) << 16) | ((int)Math.Clamp(g, 0, 255) << 8) | (int)Math.Clamp(b, 0, 255);
    static int Paint(int c, float k, float cool = 0) =>
        RGB((c >> 16 & 255) * k, (c >> 8 & 255) * k + cool, (c & 255) * k + cool * 2.35f);
    static void Triangle(V a, V b, V c, float[] depth, int[]? canvas, int color, int width, int height)
    {
        float ux = b.X - a.X, uy = b.Y - a.Y, vx = c.X - a.X, vy = c.Y - a.Y;
        float area = ux * vy - uy * vx;
        if (area < .0001f) return;
        int left = Math.Max(0, (int)Ceiling(Min(a.X, Min(b.X, c.X))));
        int right = Math.Min(width - 1, (int)Max(a.X, Max(b.X, c.X)));
        int top = Math.Max(0, (int)Ceiling(Min(a.Y, Min(b.Y, c.Y))));
        int bottom = Math.Min(height - 1, (int)Max(a.Y, Max(b.Y, c.Y)));
        if (left > right || top > bottom) return;
        float du = (b.Z - a.Z) / area, dv = (c.Z - a.Z) / area;
        for (int y = top; y <= bottom; y++)
        {
            float p = (left - a.X) * vy - (y - a.Y) * vx, q = ux * (y - a.Y) - uy * (left - a.X);
            int i = y * width + left;
            for (int x = left; x <= right; x++, i++, p += vy, q -= uy)
            {
                if (p < -.002f || q < -.002f || p + q > area + .002f) continue;
                float d = a.Z + p * du + q * dv;
                if (d < depth[i]) continue;
                depth[i] = d;
                if (canvas != null) canvas[i] = color;
            }
        }
    }
    void Draw(Mesh geometry, bool fixedPart)
    {
        foreach (ref readonly var f in CollectionsMarshal.AsSpan(geometry.Faces))
        {
            float view = V.Dot(f.N, lens.Eye);
            if (view <= 0) continue;
            var a = lens.Screen(f.A); var b = lens.Screen(f.B); var c = lens.Screen(f.C);
            if ((a.X < 0 && b.X < 0 && c.X < 0) || (a.Y < 0 && b.Y < 0 && c.Y < 0) ||
               (a.X > w && b.X > w && c.X > w) || (a.Y > h && b.Y > h && c.Y > h)) continue;
            int color = f.Color;
            if ((color & Lit) == 0)
            {
                float sun = Max(0, V.Dot(Sun.Eye, f.N));
                float light = .715f + .31f * sun + .13f * f.N.Z + .024f * view;
                if (!fixedPart) light *= .8f + .2f * Visibility(Sun.Screen((f.A + f.B + f.C) / 3));
                color = Paint(color, light, 4.6f * (1 - sun)) & 0xffffff;
            }
            Triangle(a, b, c, z, pixels, fixedPart ? color : color | unchecked((int)0xff000000), w, h);
        }
    }
    float Visibility(V s)
    {
        int x = (int)s.X, y = (int)s.Y;
        if (x < 2 || y < 2 || x >= Sun.Width - 2 || y >= Sun.Height - 2) return 1;
        float v = 0;
        for (int dy = -1; dy <= 1; dy++)
        {
            int index = (y + dy) * Sun.Width + x;
            for (int dx = -1; dx <= 1; dx++)
                v += shadow[index + dx] < s.Z + .17f ? 1 : 0;
        }
        return v / 9;
    }
    void Shade()
    {
        int step = Math.Max(2, (int)(lens.Scale * .31f));
        V sx = lens.Right / lens.Scale, sy = lens.Down / lens.Scale;
        var basis = lens.Target - sx * (w * .5f) - sy * (h * .5f);
        Parallel.For(0, h, y =>
        {
            V start = basis + sy * y;
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x, c = pixels[i];
                float d = z[i];
                if (d < -900) { pixels[i] = unchecked((int)0xffbfcee5); continue; }
                if ((c & Lit) != 0) { pixels[i] = c | unchecked((int)0xff000000); continue; }
                var position = start + sx * x + lens.Eye * d;
                float sun = Visibility(Sun.Screen(position));
                // Контактное затенение на стыках фасадов, крыш и бордюров.
                float ao = 0;
                if (x >= step && x < w - step && y >= step && y < h - step)
                {
                    float slope = step / lens.Scale * 1.23f;
                    float Sample(int offset)
                    {
                        var t = z[i + offset] - d - slope;
                        return t > 0 && t < 3 ? Min(1, t * 3) * (1 - t / 3) : 0;
                    }
                    ao = Sample(step) + Sample(-step) + Sample(step * w) + Sample(-step * w)
                      + .6f * (Sample(step * w + step) + Sample(-step * w - step) + Sample(step * w - step) + Sample(-step * w + step));
                }
                float grit = ((uint)(i * 1327217885) >> 27) * .00077f;
                pixels[i] = Paint(c, .745f + .253f * sun - Min(.20f, ao * .055f) - grit, (1 - sun) * 8);
            }
        });
    }
    void Lights(Mesh mesh)
    {
        foreach (var light in mesh.Lights)
        {
            var v = lens.Screen(light.Position);
            int x = (int)v.X, y = (int)v.Y, r = (int)(light.Radius * lens.Scale);
            if (x < 0 || y < 0 || x >= w || y >= h || z[y * w + x] > v.Z + .45f || r < 1) continue;
            int k = light.Color;
            for (int j = Math.Max(0, y - r); j <= Math.Min(y + r, h - 1); j++)
                for (int l = Math.Max(0, x - r); l <= Math.Min(x + r, w - 1); l++)
                {
                    float f = 1 - ((j - y) * (j - y) + (l - x) * (l - x)) / (float)(r * r);
                    if (f < 0) continue;
                    int ind = j * w + l, c = pixels[ind]; f = f * f * f * .39f;
                    pixels[ind] = RGB((c >> 16 & 255) + (k >> 16 & 255) * f, (c >> 8 & 255) + (k >> 8 & 255) * f, (c & 255) + (k & 255) * f);
                }
        }
    }
    // Расфокусировка удалённых кварталов без размытия интерфейса и указателей.
    void Miniature()
    {
        int radius = Math.Max(2, w / 285);
        var scratch = new int[pixels.Length];
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                int r = 0, g = 0, b = 0;
                for (int d = -radius; d <= radius; d++)
                {
                    int q = pixels[y * w + Math.Clamp(x + d, 0, w - 1)];
                    r += q >> 16 & 255; g += q >> 8 & 255; b += q & 255;
                }
                int m = 2 * radius + 1;
                scratch[i] = RGB(r / m, g / m, b / m);
            }
        });
        Parallel.For(0, h, y =>
        {
            float edge = Abs(y / (float)h - .5f) * 2;
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x, c = pixels[i];
                float t = Math.Clamp((edge - .66f) * 2.8f, 0f, .96f);
                if (t <= 0) continue;
                int r = 0, g = 0, b = 0;
                for (int d = -radius; d <= radius; d++)
                {
                    int q = scratch[Math.Clamp(y + d, 0, h - 1) * w + x];
                    r += q >> 16 & 255; g += q >> 8 & 255; b += q & 255;
                }
                float m = t / (2 * radius + 1);
                pixels[i] = RGB((c >> 16 & 255) * (1 - t) + r * m, (c >> 8 & 255) * (1 - t) + g * m, (c & 255) * (1 - t) + b * m);
            }
        });
    }
    internal void Begin(Lens camera)
    {
        if (lens != camera)
        {
            lens = camera; w = lens.Width; h = lens.Height;
            if (z.Length != w * h)
            {
                pixels = new int[w * h]; z = new float[w * h];
                backdrop = new int[w * h]; heights = new float[w * h];
            }
            Array.Fill(z, -1000f);
            Draw(blocks, true); Shade(); Lights(blocks);
            if (lens.Elevation < 1.45f) Miniature();
            pixels.CopyTo(backdrop, 0); z.CopyTo(heights, 0);
        }
        else { backdrop.CopyTo(pixels, 0); heights.CopyTo(z, 0); }
    }
    internal void Finish(Mesh moving) { Draw(moving, false); Lights(moving); }
}
