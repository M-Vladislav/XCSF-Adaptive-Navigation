using V = System.Numerics.Vector3;
using static System.Math;
using static Xcsf.Navigation.Desktop.World.Renderer;
namespace Xcsf.Navigation.Desktop.World;

internal sealed partial class Town
{
    // Четыре фасада позволяют осматривать каждый дом с любой стороны.
    void Building(int palette, int floors, int shop, bool fringe = false)
    {
        int wall = Walls[palette], trim = shop switch { 1 => Red, 2 => 0x17746e, 3 => 0xbc244e, _ => wall };
        double height = 3.45 * floors + .55;
        var origin = m.Origin;
        m.Box(0, -.7, 0, 9.95, 9.35, .61, Metal, .25);
        m.Box(0, -.7, .58, 9.55, 9.05, height - .58, wall, .15);
        for (int side = 0; side < 4; side++)
        {
            m.Place(origin.X, origin.Y - .7, origin.Z, side * PI / 2);
            double f = side % 2 == 0 ? 4.53 : 4.78;
            bool detail = !fringe || side == 0 || side == 3;
            for (int level = 0; level < floors; level++)
            {
                double z = level * 3.45;
                m.Box(0, f, z + .51, 9.54, .25, .16, White);
                for (int col = -1; col <= 1; col++)
                {
                    double x = col * 2.88;
                    bool door = level == 0 && col == 0 && side == 0;
                    double b = z + (door ? .11 : 1), h = door ? 2.77 : 1.88, w = shop == 0 ? 1.64 : 2.28;
                    int glass = rng.Next(9) < (fringe ? 4 : 2) && !door ? 0x25445f : rng.Next(2) == 0 ? Lit | 0xffc362 : Lit | 0xffe396;
                    m.Box(x, f + .05, b - .12, w + .28, .19, h + .29, Night);
                    m.Box(x, f + .16, b, w, .075, h, glass);
                    if (!detail) continue;
                    m.Box(x, f + .23, b, .084, .085, h, Metal);
                    m.Box(x, f + .23, b + h * .68, w, .08, .09, Metal);
                    m.Box(x, f + .21, b + h + .12, w + .34, .49, .11, White);
                    if (!door) m.Box(x, f + .22, b - .16, w + .34, .49, .14, Snow);
                    if (level == 0 && glass != 0x25445f) m.Glow(x, f + .36, b + .7, 0xff9634, 1.3);
                }
                if (detail && level > 0 && (side + palette) % 2 == 0)
                {
                    m.Box(0, f + .65, z + .59, 5.9, 1.39, .25, 0x354462);
                    m.Box(0, f + .66, z + .84, 6, 1.43, .09, Snow);
                    m.Box(0, f + 1.29, z + 1.76, 5.9, .12, .1, Night);
                    for (int i = -5; i <= 5; i++) m.Box(.56 * i, f + 1.29, z + .9, .073, .09, .92, Night);
                }
            }
            if (side == 0 || (side == 3 && shop != 0))
            {
                for (int k = -6; k <= 6; k++)
                {
                    int c = k % 2 == 0 ? trim : White;
                    double x = .689 * k;
                    var a = m.P(x - .35, f, 3.54); var b = m.P(x + .35, f, 3.54);
                    var v = m.Y * 1.49f - m.Z * .67f;
                    m.Quad(b, a, a + v, b + v, c);
                    m.Box(x, f + 1.48, 2.52, .69, .14, .39, c);
                    if (!fringe)
                    {
                        int bulb = Bulbs[(k + 6) % 5];
                        m.Ball(x, f + 1.56, 2.47, .113, Lit | bulb, 6);
                        m.Glow(x, f + 1.59, 2.45, bulb, .68);
                    }
                }
            }
        }
        m.Place(origin.X, origin.Y, origin.Z);
        m.Box(0, -.7, height, 10.17, 9.7, .44, Night, .14);
        m.Box(0, -.7, height + .44, 10.22, 9.76, .29, Snow, .23);
        m.Box(0, 4, .03, 3.6, 1.48, .2, 0xaabbd1);
        m.Box(0, 4, .23, 3.33, 1.17, .16, White);
        double h0 = height + .73;
        if (shop == 0 && palette is 0 or 2 or 4 or 7)
        {
            Chalet(h0, wall);
        }
        else if (shop == 0)
        {
            m.Box(0, -.7, h0, 8.94, 8.46, .06, 0x90abc7, .19);
            m.Box(-2.2, -2.37, h0, 3.1, 2.65, .91, Metal, .1);
            m.Box(-2.2, -2.37, h0 + .91, 3.18, 2.69, .15, Snow);
            m.Cylinder(-2.2, -2.37, h0 + 1.06, 1.05, .14, Night);
            m.Cylinder(-2.2, -2.37, h0 + 1.2, .65, .13, Metal);
            m.Box(2.95, -3.3, h0, 1.31, 1.38, 1.94, wall);
            m.Box(2.95, -3.3, h0 + 1.94, 1.52, 1.6, .24, White);
            m.Cylinder(2.95, -3.3, h0 + 2.18, .52, .06, Night);
            if (palette is 1 or 3 or 5 or 6)
            {
                m.Cylinder(1.42, .9, h0, .143, 1.75, Metal);
                m.Tube(m.P(1.4, .9, h0 + 1.49), m.P(1.93, 1.3, h0 + 2.27), .18, 1.43, White, 14);
                m.Rod(1.9, 1.32, h0 + 2.22, 2.63, 1.9, h0 + 3.16, .098, Night);
            }
        }
        if (shop == 1) Croissant(h0);
        if (shop == 2) Cup(h0);
        if (shop == 3)
        {
            Present(0, -.7, h0, 4.87, Red);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 16; i++)
                {
                    V Bow(int k) => m.P(s * (1.15 + 1.2 * Cos(k * PI / 8)), -.7, h0 + 5.73 + .82 * Sin(k * PI / 8));
                    m.Tube(Bow(i), Bow(i + 1), .23, .23, Gold);
                }
            }
        }
        if (fringe) { Pine(5.24, 4.83, 6.1); return; }
        Lamp(-5.84, 5.88); Pine(5.28, 4.86, 5.6); Pine(-5.52, -4.59, 4.08);
        if (shop != 0)
        {
            Bench(2.84, 5.7);
            m.Box(-3.52, 5.47, 0, 1.4, .43, 1.86, 0x874c38);
            m.Box(-3.52, 5.7, .32, 1.2, .15, 1.4, Night);
            for (int i = 0; i < 3; i++) m.Box(-3.52, 5.8, .72 + i * .29, .83 - i * .084, .02, .08, White);
        }
        else
        {
            m.Box(-3.89, 5, 0, 1.36, 1.12, 1.36, Red, .14);
            m.Box(-3.89, 5.01, 1.36, 1.46, 1.2, .14, Snow, .17);
            m.Box(-3.89, 5.6, .91, .87, .09, .2, Night);
        }
    }
    void Cup(double z)
    {
        m.Cylinder(0, -.7, z, 3.34, .4, 0x147275, 28, 3.7);
        m.Cylinder(0, -.7, z + .39, 3.64, .15, White, 28);
        m.Cylinder(0, -.7, z + .53, 1.63, 3.39, 0x169b96, 28, 2.7);
        m.Cylinder(0, -.7, z + 3.89, 2.74, .22, White, 28);
        m.Cylinder(0, -.7, z + 4.12, 2.46, .035, 0x662e21, 28);
        for (int i = 0; i < 20; i++)
        {
            V Handle(int k) => m.P(2.47 + 1.21 * Cos(k * PI / 10), -.7, z + 2.43 + 1.05 * Sin(k * PI / 10));
            m.Tube(Handle(i), Handle(i + 1), .32, .32, 0x1aa498);
        }
        for (int i = 0; i < 6; i++) m.Ball(-.52 + i * .25, -.6, z + 4.17, .49, 0xffdfad, 8, .1, .76 + Sin(i * .66));
        m.Ball(0, 1.57, z + 2.42, .88, White, 14, 1, .28);
        m.Ball(0, 1.81, z + 2.42, .47, 0x603028, 12, 1.37, .21);
    }
    void Croissant(double z)
    {
        m.Cylinder(0, -.7, z, 3.68, .37, Red, 26, 4.03);
        m.Cylinder(0, -.7, z + .36, 3.92, .17, White, 26);
        for (int i = -5; i <= 5; i++)
        {
            double a = i * .46, x = Sin(a) * 2.65, y = -.29 - Cos(a) * 2.52;
            double radius = 1.5 - Abs(i) * .19;
            var u = m.P(x, y, z + .48 + radius);
            var v = (m.X * (float)Cos(a) + m.Y * (float)Sin(a)) * .71f;
            m.Tube(u - v, u, radius * .79, radius, 0xe68c24, 12);
            m.Tube(u, u + v, radius, radius * .76, 0xffb636, 12);
            m.Ball(x, y, z + .45 + radius * 2, .24, White, 6, .45);
        }
    }
}
