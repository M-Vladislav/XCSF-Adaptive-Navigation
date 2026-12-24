using V = System.Numerics.Vector3;
using static System.Math;
using static Xcsf.Navigation.Desktop.World.Renderer;
namespace Xcsf.Navigation.Desktop.World;

internal sealed partial class Town
{
    void Chalet(double h, int tint)
    {
        for (int s = -1; s <= 1; s += 2)
        {
            var peak = m.P(0, -6.03, h + 3.45);
            var eave = m.P(s * 5.31, -6.03, h - .09);
            var v = m.Y * 10.67f;
            void Panel(V a, V b, int color)
            {
                if (s > 0) m.Quad(a, b, b + v, a + v, color); else m.Quad(b, a, a + v, b + v, color);
            }
            Panel(peak, eave, tint);
            Panel(peak + .23f * m.Z, eave + .23f * m.Z, Snow);
            m.Rod(s * 5.32, -6.04, h, s * 5.32, 4.64, h, .16, tint);
            m.Rod(0, 4.63, h + 3.45, s * 5.3, 4.63, h, .23, tint);
            m.Rod(0, 4.63, h + 3.68, s * 5.31, 4.63, h + .22, .15, Snow);
            double y = s > 0 ? 4.56 : -5.96;
            m.Tri(m.P(-5.3 * s, y, h - .1), m.P(0, y, h + 3.45), m.P(5.3 * s, y, h - .1), tint);
            m.Tube(m.P(0, y, h + 1.22), m.P(0, y + .11 * s, h + 1.22), .87, .87, Night, 12);
            m.Tube(m.P(0, y + .11 * s, h + 1.22), m.P(0, y + .15 * s, h + 1.22), .66, .66, Light, 12);
            for (int j = 0; j < 4; j++) m.Rod(s * 5.27, -4 + j * 2.7, h + .13, s * 5.27, -4 + j * 2.7, h - .61, .063, Ice);
        }
        m.Box(2.6, -2.8, h + 1, 1.52, 1.25, 2.77, 0x964743);
        m.Box(2.6, -2.8, h + 3.77, 1.76, 1.49, .33, Snow);
        m.Box(2.6, -2.8, h + 4.1, 1.14, 1, .04, Night);
    }
    void Clock()
    {
        m.Box(0, 0, 0, 7, 7, .6, Night);
        m.Box(0, 0, .6, 6.6, 6.6, 6, 0xb8433b, .3);
        m.Box(0, 0, 6.6, 7.2, 7.2, .35, White, .45);
        m.Box(0, 0, 6.95, 6.4, 6.4, 5.7, 0x1e6875, .25);
        var origin = m.Origin;
        for (int i = 0; i < 4; i++)
        {
            m.Place(origin.X, origin.Y, origin.Z, i * PI / 2);
            m.Tube(m.P(0, 3.2, 9.78), m.P(0, 3.53, 9.78), 2.52, 2.52, Gold, 32);
            m.Tube(m.P(0, 3.53, 9.78), m.P(0, 3.62, 9.78), 2.21, 2.21, Lit | 0xffedbe, 32);
            for (int j = 0; j < 12; j++)
            {
                double a = j * PI / 6;
                m.Ball(1.91 * Sin(a), 3.7, 9.78 + 1.91 * Cos(a), .12, Night, 6);
            }
            m.Rod(0, 3.69, 9.78, .74, 3.69, 10.81, .15, Night);
            m.Rod(0, 3.69, 9.78, .14, 3.69, 11.38, .13, Night);
            for (int k = -1; k <= 1; k++)
            {
                m.Box(1.7 * k, 3.31, .13, 1.33, .24, 4.67, White);
                m.Box(1.7 * k, 3.52, .13, 1, .24, 4.52, 0x224658);
                m.Box(1.7 * k, 3.68, 1.43, .67, .06, 2.84, Light);
            }
        }
        m.Place(origin.X, origin.Y, origin.Z);
        m.Box(0, 0, 12.65, 7, 7, .53, Snow, .3);
        m.Cylinder(0, 0, 13.16, 4.62, 4.3, 0x175968, 8, .35);
        m.Cylinder(0, 0, 13.87, 4, 3.65, Snow, 8, .1);
        m.Ball(0, 0, 17.65, .53, Gold);
        for (int s = -1; s <= 1; s += 2)
        {
            Pine(s * 4.77, -4.75, 7.38); Lamp(s * 5.81, 5.82); Bench(s * 3, 5.2);
        }
    }
    void Snowman(double x, double y)
    {
        m.Ball(x, y, .81, .97, White, 10);
        m.Ball(x, y, 1.81, .78, White, 10);
        m.Cylinder(x, y, 2.12, .74, .28, Red);
        m.Ball(x, y, 2.7, .64, White, 12);
        m.Tube(m.P(x, y + .51, 2.69), m.P(x + .33, y + 1.2, 2.68), .16, 0, 0xff6a00);
        for (int k = -1; k <= 1; k += 2)
        {
            m.Ball(x + .26 * k, y + .57, 2.89, .089, Night);
            m.Rod(x + .42 * k, y, 1.68, x + 1.39 * k, y, 2.2, .063, 0x53271e);
        }
        m.Cylinder(x, y, 3.2, .8, .12, Night);
        m.Cylinder(x, y, 3.32, .56, .63, Night);
        m.Cylinder(x, y, 3.32, .58, .21, Red);
    }
}
