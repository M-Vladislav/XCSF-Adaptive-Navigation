using V = System.Numerics.Vector3;
using static System.Math;
using static Xcsf.Navigation.Desktop.World.Renderer;
namespace Xcsf.Navigation.Desktop.World;

internal sealed partial class Town
{
    const int Snow = 0xDCEBFF, Ice = 0xA6CEE9, White = 0xFFF9E8, Night = 0x243450,
              Metal = 0x3C536C, Red = 0xDF3942, Gold = 0xFFB32E, Light = Lit | 0xFFF79C, Spruce = 0x11615E;
    static readonly int[] Walls = [0xd56050, 0x368e9c, 0x886cae, 0x3e68a5, 0xf5a240, 0xa34b6e, 0x6da778, 0xd78b66, 0x5d84b4];
    static readonly int[] Bulbs = [0xff5d47, 0xffd35e, 0x47ffe2, 0xfff1a4, 0xff9ec2];
    public readonly Mesh City = new();
    readonly Random rng = new(137);
    readonly Mesh m;
    public static V Node(int i) => new((i % 6 - 2.5f) * 20, (i / 6 - 2) * 20, .12f);
    public Town()
    {
        m = City;
        m.Box(0, 0, -.8, 320, 320, .8, 0x303C55);
        // Пять диагональных аллей соответствуют дополнительным рёбрам графа.
        for (int j = -3; j < 7; j++)
            for (int i = -3; i < 8; i++)
            {
                int id = j * 6 + i;
                bool core = i >= 0 && i < 5 && j >= 0 && j < 4;
                double x = (i - 2) * 20, y = (j - 1.5) * 20;
                if (Abs(x) > 85 && Abs(y) > 75) continue;
                m.Place(x, y);
                Streets(core, id);
                m.Place(x, y, .36);
                if (!core)
                {
                    if ((i + j + 20) % 5 == 0) Grove(7);
                    else Building(rng.Next(Walls.Length), rng.Next(2, 5), 0, true);
                    continue;
                }
                switch (id)
                {
                    case 7: case 14: case 16: case 18: case 3: Alley(); if (id % 2 == 0) Snowman(4, -4); break;
                    case 8: Plaza(); break;
                    case 19: Rink(); break;
                    case 6: Building(0, 1, 1); break;
                    case 1: Building(1, 1, 2); break;
                    case 15: Building(5, 1, 3); break;
                    case 2: Market(); break;
                    case 9: Building(4, 2, 0); break;
                    case 13: Building(3, 2, 0); break;
                    case 12: Building(2, 1, 0); break;
                    case 4: Building(0, 3, 0); break;
                    case 0: Clock(); break;
                    case 10: Building(7, 2, 0); break;
                    case 20: Building(0, 2, 0); break;
                    case 21: Building(1, 2, 0); break;
                    default: Building((id * 5 + 4) % Walls.Length, 2 + id % 2, 0); break;
                }
            }
        m.Place();
    }
    void Streets(bool core, int id)
    {
        // Ширина проезжей части 6 единиц, два ряда машин, снежные обочины.
        m.Box(0, 0, 0, 14.4, 14.4, .28, 0x879cb6, .75);
        m.Box(0, 0, .28, 14.18, 14.18, .08, Snow, .8);
        for (int i = 0; i < 4; i++)
        {
            double s = -5.4 + 3.6 * i;
            m.Box(s, -10, .014, 1.8, .115, 0, 0xDCE4EF);
            m.Box(-10, s, .014, .115, 1.8, 0, 0xDCE4EF);
        }
        for (int sign = -1; sign <= 1; sign += 2)
        {
            m.Box(0, sign * 7.52, .012, 13.2, .09, 0, 0xffbc5b);
            m.Box(sign * 7.52, 0, .012, .09, 13.2, 0, 0xffbc5b);
        }
        if (!core && rng.Next(3) != 0) return;
        for (int k = 0; k < 8; k++)
        {
            double a = -12.25 + k * .64;
            m.Box(a, -6.02, .024, .37, 1.54, 0, 0xeaf0f4);
            m.Box(-6.02, a, .024, 1.54, .37, 0, 0xeaf0f4);
        }
        for (int i = 0; i < 4; i++)
        {
            m.Box(-3 + i * 1.9, -6.58, .36, .95, .6, .025, Ice);
            m.Box(-6.58, -3 + i * 1.9, .36, .6, .95, .025, Ice);
        }
        if (core && id == 22)
        {
            m.Box(0, 10, .03, 14, 4.7, .04, 0xc0d5ed, .48);
            foreach (double l in new[] { -1.55, -.9, .9, 1.55 }) m.Box(0, 10 + l, .08, 14, .18, 0, 0x859db9);
        }
    }
    void Pine(double x, double y, double h, bool festive = false)
    {
        const double z = 0;
        m.Cylinder(x, y, z, .075 * h, .23 * h, 0x694540, 7);
        int rings = festive ? 5 : 3;
        for (int i = 0; i < rings; i++)
        {
            double q = i / (double)rings, r = h * (.31 - .225 * q), b = h * (.13 + .73 * q);
            double th = h * (.4 - .14 * q);
            int sides = festive ? 16 : 8;
            m.Cylinder(x, y, b, r, th, i % 2 == 0 ? 0x0B5850 : 0x187064, sides, .02);
            m.Cylinder(x, y, b + th * .205, r * .86, th * .81, Snow, sides, .02);
            if (!festive) continue;
            for (int j = 0; j < 20; j++)
            {
                double a = (j + .5 * i) * PI / 10;
                double u = x + r * .96 * Cos(a), v = y + r * .96 * Sin(a), w = b + .3 + .19 * Sin(a * 4);
                int color = Bulbs[(i + j) % Bulbs.Length];
                m.Ball(u, v, w, .19, Lit | color, 6); m.Glow(u, v, w, color, .86);
                if (j % 3 == 0) m.Ball(u, v, w + .44, .28, j % 2 == 0 ? Gold : Red);
            }
        }
        if (festive) Star(x, y, h * 1.145, 1.47);
    }
    void Star(double x, double y, double z, double size)
    {
        V Ray(int i)
        {
            double t = i * PI / 5, r = i % 2 == 0 ? size : size * .48;
            return m.P(x + .88 * r * Sin(t), y - .48 * r * Sin(t), z + r * Cos(t));
        }
        for (int i = 0; i < 10; i++)
        {
            var a = Ray(i); var b = Ray(i + 1);
            m.Tri(a, b, m.P(x + .24, y + .44, z), i % 2 == 0 ? Light : Lit | Gold);
            m.Tri(b, a, m.P(x - .24, y - .44, z), Lit | Gold);
        }
        m.Glow(x + .25, y + .46, z, 0xffb120, size * 2.7);
    }
    void Lamp(double x, double y)
    {
        m.Cylinder(x, y, 0, .23, .42, Night, 6);
        m.Cylinder(x, y, .3, .085, 2.95, Night, 6);
        m.Cylinder(x, y, 3.2, .29, .69, Light, 6, .37);
        m.Cylinder(x, y, 3.89, .48, .28, Night, 6, .12);
        m.Cylinder(x, y, 4.02, .39, .2, Snow, 6, .07);
        m.Glow(x, y, 3.6, 0xffad39, 1.9);
    }
    void Present(double x, double y, double z, double size, int color)
    {
        double s = size;
        m.Box(x, y, z, s, s, .83 * s, color, s * .045);
        m.Box(x, y, z + .77 * s, 1.08 * s, 1.08 * s, .2 * s, color, s * .045);
        int stripe = color == Gold ? Red : Gold;
        m.Box(x, y, z + .01, s * .17, s * 1.095, s * .97, stripe);
        m.Box(x, y, z + .01, s * 1.095, s * .17, s * .97, stripe);
        for (int side = -1; side <= 1; side += 2)
            m.Rod(x, y, z + s, x + side * s * .28, y, z + s * 1.17, s * .085, stripe);
    }
    void Bench(double x, double y)
    {
        for (int k = -1; k <= 1; k += 2) m.Box(x + k * .93, y, 0, .13, .77, .58, Night);
        for (int i = -1; i <= 1; i++) m.Box(x, y + i * .32, .58, 2.7, .285, .13, 0xb16134);
        m.Box(x, y - .46, .6, 2.7, .13, .7, 0xa6502b);
        m.Box(x, y - .46, 1.3, 2.76, .18, .1, Snow);
    }
    void Grove(int count)
    {
        for (int i = 0; i < count; i++) Pine(rng.Next(-5, 6), rng.Next(-5, 6), rng.Next(3, 9));
    }
    void Alley()
    {
        V a = m.P(-7, -7, 0), b = m.P(7, 7, 0), v = new(1.17f, -1.17f, 0);
        m.Quad(a - v, a + v, b + v, b - v, 0xb0c7dc);
        for (int i = -6; i <= 6; i++)
            foreach (double t in new[] { -.36, .36 }) m.Box(i + t, i - t, .015, .29, .3, .02, 0x829bb5);
        for (int s = -1; s <= 1; s += 2)
        {
            Pine(-3.9 * s, 3.4 * s, 7.6); Pine(-5 * s, .3 * s, 4.2); Pine(-1 * s, 5.25 * s, 4.7);
            Lamp(-2.2 * s, 1.2 * s); Bench(2.6 * s, 5.9 * s);
            m.Ball(-4 * s, 5.4 * s, .12, 1.06, White, 8, .35);
        }
    }
    void Plaza()
    {
        m.Cylinder(0, 0, 0, 6.85, .14, 0x95b2cc, 32);
        m.Cylinder(0, 0, .14, 6.45, .14, 0xd9e6f4, 32);
        m.Cylinder(0, 0, .28, 4.55, .38, 0xc64a43, 32);
        m.Cylinder(0, 0, .66, 4.63, .18, Snow, 32);
        Pine(0, 0, 12.25, true);
        for (int i = 0; i < 15; i++)
        {
            double a = i * PI * 2 / 15;
            Present(3.76 * Cos(a), 3.76 * Sin(a), .84, .85 + rng.NextDouble() * .69, new[] { Red, 0x20969e, 0xb93960, Gold }[i % 4]);
        }
        for (int k = -1; k <= 1; k += 2)
        {
            Lamp(k * 5.7, 5.6); Lamp(k * 5.7, -5.6); Bench(k * 2.6, 5.5);
            Pine(k * 5.3, -4.1, 4.3);
        }
    }
    void Rink()
    {
        m.Box(0, 0, .04, 12, 10, .75, 0x5386ac, 2.5);
        m.Box(0, 0, .79, 11.9, 9.95, .15, White, 2.45);
        m.Box(0, 0, .94, 11.1, 9.15, .06, 0x64bfdf, 2.2);
        m.Box(0, 0, 1, .1, 9, .025, 0xe74f5d);
        m.Cylinder(0, 0, 1.02, 1.69, .035, 0x438ab1, 20);
        m.Cylinder(0, 0, 1.055, 1.53, .02, 0x7dcce5, 20);
        foreach (int sign in new[] { -1, 1 })
        {
            Pine(sign * 5.4, -5.2, 6); Lamp(sign * 5.9, 5.3); Bench(sign * 2.5, 5.83);
            m.Box(sign * 4.86, 0, 1, .62, 2.48, 1, Red);
            m.Box(sign * 4.81, 0, 2, .81, 2.63, .1, White);
        }
    }
    void Market()
    {
        for (int i = -1; i < 2; i++)
        {
            double a = i * 4;
            m.Box(a, -2, 0, 3.7, 4, 2.7, 0x9c4a34);
            m.Box(a, .04, .86, 3, .18, 1.57, Light);
            m.Box(a, .25, .76, 3.6, .6, .22, 0x733231);
            m.Box(a, -1.82, 2.7, 4, 4.7, .4, i == 0 ? Spruce : Red);
            m.Box(a, -1.82, 3.1, 4, 4.7, .18, Snow);
            for (int j = 0; j < 4; j++) m.Ball(a - 1.36 + j * .9, .52, 2.72, .17, Lit | Bulbs[j], 6);
        }
        for (int s = -1; s <= 1; s += 2) { Pine(s * 5, 4, 5.4); Lamp(s * 2.75, 4.3); }
        for (int i = 0; i < 4; i++) Present(-1.9 + i * 1.3, 3.1, 0, 1.12, i % 2 == 0 ? Red : Spruce);
    }
}
