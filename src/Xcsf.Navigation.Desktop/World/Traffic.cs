using static System.Math;
using static Xcsf.Navigation.Desktop.World.Renderer;
using V = System.Numerics.Vector3;
namespace Xcsf.Navigation.Desktop.World;

// Движение декораций использует независимое время и не подменяет замеры дорог.
internal sealed class Traffic
{
    readonly Mesh m = new();
    static readonly int[] Colors = [0xe0494d, 0xfdb432, 0x57b8cc, 0x748cbe, 0x46a484, 0x984d85];
    const int Dark = 0x172239, Glass = 0x27405b, Black = 0x0c1525, White = 0xfaffff, Headlight = Lit | 0xfffbc3;
    public static V Position(Rover r, double fraction = 0)
    {
        var p = Town.Node(r.Node);
        if (r.Current is not { } road) return p;
        double step = r.Elapsed > 0 ? r.Progress / r.Elapsed : 0;
        return V.Lerp(p, Town.Node(road.Other(r.Node)), (float)Min(1, r.Progress + fraction * step));
    }
    void Person(double x, double y, double z, double angle, double step, int color, double size = 1)
    {
        m.Place(x, y, z, angle, size);
        for (int i = -1; i <= 1; i += 2)
        {
            m.Rod(.23 * i * step, .14 * i, .09, 0, .14 * i, .68, .124, Dark, 5);
            m.Rod(-.26 * i * step, .36 * i, .62, 0, .28 * i, 1.18, .107, color, 5);
        }
        m.Cylinder(0, 0, .51, .37, .79, color, 7, .31);
        m.Ball(.056, 0, 1.51, .32, 0xc57850, 6);
        m.Cylinder(0, 0, 1.66, .35, .28, color, 7, .17);
        m.Ball(0, 0, 2, .119, White, 5);
    }
    void Vehicle(double x, double y, double a, double size, int index)
    {
        m.Place(x, y, .043, a, size);
        bool bus = index % 6 == 0;
        bool taxi = index % 4 == 1;
        double l = bus ? 6.64 : 3.85, w = bus ? 2.16 : 1.88, b = l * .5;
        int color = bus || taxi ? 0xffb524 : Colors[index % 6];
        m.Box(-.13, -.13, 0, l + .5, w + .44, .019, 0x253045, .29);
        m.Box(0, 0, .27, l, w, .84, color, .26);
        m.Box(0, 0, .32, l + .05, w + .04, .14, Dark, .2);
        m.Box(bus ? 0 : -.16, 0, 1.11, bus ? l - .06 : 2.55, w - .1, bus ? 1.09 : .66, Glass, .24);
        m.Box(bus ? 0 : -.16, 0, bus ? 2.2 : 1.77, bus ? l : 2.3, w - .15, .17, bus ? White : color, .22);
        for (int k = -1; k <= 1; k += 2)
        {
            m.Box(b, k * .55, .71, .12, .43, .22, Headlight);
            m.Glow(b + .12, k * .55, .82, 0xffd675, .83);
            m.Box(-b, k * .62, .71, .12, .36, .19, Lit | 0xff392a);
            for (int i = bus ? -2 : 0; i <= (bus ? 2 : 0); i++) m.Box(i * 1.07, k * (w / 2 - .06), 1.1, .12, .09, bus ? 1.1 : .7, color);
            for (int j = -1; j <= 1; j += 2)
            {
                double xx = j * b * .655;
                m.Tube(m.P(xx, k * (w / 2 - .18), .416), m.P(xx, k * (w / 2 + .05), .416), .395, .395, Black, 9);
                m.Tube(m.P(xx, k * (w / 2 + .05), .416), m.P(xx, k * (w / 2 + .075), .416), .198, .198, 0xaec4da, 8);
            }
        }
        if (taxi && !bus) m.Box(0, 0, 1.92, .49, .79, .24, White, .06);
        if (bus) m.Box(-1, 0, 2.38, 1.5, 1.15, .22, 0xc4d8e6, .12);
    }
    // Шесть колёс, отдельные оси, боковые панели и оптика. Ось X направлена вперёд.
    public void Robot(V p, double angle, int id, double spin, double size = 1)
    {
        int accent = id == 1 ? 0x00b7af : 0xff6935;
        m.Place(p.X, p.Y, p.Z, angle, size);
        m.Box(-.16, -.16, .01, 4.71, 2.99, .04, 0x1c2a42, .54);
        m.Box(0, 0, .62, 4.13, 2.37, 1, Dark, .36);
        m.Box(0, 0, 1.29, 4.47, 2.69, .53, 0x111d2a, .32);
        m.Box(-.07, 0, 1.75, 4.49, 2.74, 1.64, White, .35);
        m.Box(-.08, 0, 3.39, 4.32, 2.63, .068, 0x92a6b8, .36);
        m.Box(-.11, 0, 3.46, 4.39, 2.71, .19, White, .37);
        Decal.Mark(m);
        m.Box(1.94, 0, 1.58, .67, 2.61, 1.77, Black, .28);
        m.Box(2.26, 0, 2.89, .09, 1.75, .28, 0x41566f, .04);
        m.Cylinder(.74, 0, 3.65, .43, .34, Black, 16);
        m.Cylinder(.74, 0, 3.99, .38, .07, 0x536976, 16);
        m.Rod(-1.68, -.68, 3.54, -1.84, -.68, 5.76, .04, Dark);
        var f1 = m.P(-1.84, -.68, 5.76); var f2 = m.P(-1.8, -.68, 5.00);
        var tip = m.P(-3.04, -.66 + .23 * Sin(spin * .33), 5.41);
        m.Tri(f1, f2, tip, 0xff322c); m.Tri(f2, f1, tip, 0xff322c);
        for (int k = -1; k <= 1; k += 2)
        {
            m.Box(2.28, .88 * k, 1.84, .12, .216, .88, Lit | 0xe6ffff, .052);
            m.Glow(2.36, .88 * k, 2.25, 0x92f2ff, .8);
            m.Box(-.24, 1.35 * k, 1.59, 3.29, .067, .16, accent);
            m.Box(-2.328, .78 * k, 2.02, .087, .33, .22, Lit | 0xf8312b);
            for (int j = -1; j <= 1; j++)
            {
                double x = j * 1.39;
                V Hub(double a) => m.P(x, a * k, .66);
                m.Tube(Hub(.83), Hub(1.48), .636, .636, Black, 16);
                m.Tube(Hub(1.49), Hub(1.53), .455, .46, 0x314358, 16);
                m.Tube(Hub(1.536), Hub(1.57), .22, .22, Black, 10);
                for (int l = 0; l < 4; l++)
                {
                    double a = l * PI / 2 + spin;
                    m.Ball(x + .33 * Cos(a), 1.55 * k, .66 + .33 * Sin(a), .053, White, 5);
                }
            }
        }
    }
    readonly double[] travel = new double[18];
    double lastTime;
    public Mesh Frame(double t, Shift shift, double fraction = 0)
    {
        m.Clear();
        var dt = Max(0, t - lastTime);
        lastTime = t;
        for (int j = 0; j < travel.Length; j++)
        {
            // Одна полоса на улицу. У перекрёстка пропускаем ровера, на прямой объезжаем.
            bool horizontal = j < 9;
            int k = j % 9, sign = k % 2 == 0 ? 1 : -1;
            double offset = (k - 4) * 20 + (horizontal ? 0 : 10);
            double distance = (travel[j] + 20 * ((k * 5 + 2) % 9)) % 180 - 90;
            double speed = 5, pass = 0;
            foreach (var r in shift.Fleet)
            {
                var pos = Position(r, fraction);
                double ahead = sign * (horizontal ? pos.X : pos.Y) - distance;
                double lateral = Abs((horizontal ? pos.Y : pos.X) - offset);
                if (ahead < -10 || ahead > 13 || lateral > 6) continue;
                var dir = r.Current is { } edge ? Town.Node(edge.Other(r.Node)) - Town.Node(r.Node) : V.Zero;
                if (Abs(horizontal ? dir.Y : dir.X) > 0 && ahead > 3.5)
                {
                    speed = Min(speed, Clamp((ahead - (j % 6 == 0 ? 7 : 5.7)) * 1.6, 0, 5));
                }
                else
                {
                    pass = Max(pass, Clamp((10 - Abs(ahead)) / 5, 0, 1) * Clamp((5 - lateral) / 3, 0, 1));
                }
            }
            travel[j] = (travel[j] + dt * speed) % 180;
            double along = ((travel[j] + 20 * ((k * 5 + 2) % 9)) % 180 - 90) * sign;
            double lane = sign * (1.39 + pass * 1.07);
            double x = horizontal ? along : offset - lane, y = horizontal ? offset + lane : along;
            Vehicle(x, y, (horizontal ? 0 : PI / 2) + (sign > 0 ? 0 : PI), 1 - .18 * pass, j);
        }
        for (int i = 0; i < 18; i++)
        {
            double a = t * .41 + i * 1.47;
            double x = 20 * (i % 5 - 2), y = 20 * ((i / 5) - 1.5);
            Person(x + 5 * Sin(a), y + 6.32, .36, Cos(a) > 0 ? 0 : PI, Sin(t * 6 + i), Colors[i % 6], 1.08);
        }
        for (int i = 0; i < 3; i++)
        {
            double a = t * .86 + i * 2.0944;
            Person(-20 + 3.6 * Cos(a), 30 + 2.6 * Sin(a), 1.1, a + PI / 2, Sin(t * 3 + i), Colors[i + 1]);
        }
        foreach (var r in shift.Fleet)
        {
            var p = Position(r, fraction);
            var dir = r.Current is { } edge ? Town.Node(edge.Other(r.Node)) - Town.Node(r.Node) : new V(1, 0, 0);
            if (r.Current?.Snow > .4) p.Z += .34f;
            float gap = V.Distance(p, Position(shift.Fleet[2 - r.Id], fraction));
            p.X += (r.Id == 1 ? -2.4f : 2.4f) * (float)Clamp(1 - gap / 5.5, 0, 1);
            Robot(p, Atan2(dir.Y, dir.X), r.Id, (r.Driving + (r.Current != null ? fraction : 0)) * .34);
        }
        return m;
    }
}
