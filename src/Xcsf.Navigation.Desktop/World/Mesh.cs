using System.Numerics;
using static System.Math;
using V = System.Numerics.Vector3;

namespace Xcsf.Navigation.Desktop.World;

// Все модели в мировых координатах. XY — плоскость улиц, Z — высота.
internal readonly record struct Face(V A, V B, V C, V N, int Color);
internal readonly record struct Spark(V Position, int Color, float Radius);
internal sealed class Mesh
{
    internal readonly List<Face> Faces = new();
    internal readonly List<Spark> Lights = new();
    internal V Origin;
    internal V X = V.UnitX, Y = V.UnitY, Z = V.UnitZ;
    public void Place(double x = 0, double y = 0, double z = 0, double angle = 0, double size = 1)
    {
        Origin = new((float)x, (float)y, (float)z);
        X = new((float)(size * Cos(angle)), (float)(size * Sin(angle)), 0);
        Y = new(-X.Y, X.X, 0);
        Z = new(0, 0, (float)size);
    }
    public V P(double x, double y, double z) => Origin + X * (float)x + Y * (float)y + Z * (float)z;
    public void Tri(V a, V b, V c, int color)
    {
        var n = V.Cross(b - a, c - a);
        if (n.LengthSquared() > 1e-14f) Faces.Add(new(a, b, c, V.Normalize(n), color));
    }
    public void Quad(V a, V b, V c, V d, int color)
    {
        Tri(a, b, c, color); Tri(a, c, d, color);
    }
    public void Glow(double x, double y, double z, int color, double r)
        => Lights.Add(new(P(x, y, z), color, (float)r * Z.Z));
    // Координаты задают центр основания. Радиус скругления формирует фаски по углам.
    public void Box(double x, double y, double z, double w, double d, double h, int color, double radius = 0)
    {
        if (radius > 0)
        {
            double a = w / 2, b = d / 2, r = Min(radius, Min(a, b) * .98);
            Span<V> ring = stackalloc V[8]{
                P(x-a+r,y-b,z),P(x+a-r,y-b,z),P(x+a,y-b+r,z),P(x+a,y+b-r,z),
                P(x+a-r,y+b,z),P(x-a+r,y+b,z),P(x-a,y+b-r,z),P(x-a,y-b+r,z)};
            V dz = Z * (float)h;
            for (int i = 0; i < 8; i++)
            {
                V s = ring[i], t = ring[(i + 1) % 8];
                Quad(s, t, t + dz, s + dz, color);
                if (i > 0 && i < 7) Tri(ring[0] + dz, s + dz, t + dz, color);
            }
            return;
        }
        V p = P(x - w / 2, y - d / 2, z), u = X * (float)w, v = Y * (float)d, k = Z * (float)h;
        V q = p + u, rp = p + u + v, s0 = p + v;
        Quad(p + k, q + k, rp + k, s0 + k, color);
        if (h <= 0) return;
        Quad(p, q, q + k, p + k, color); Quad(q, rp, rp + k, q + k, color);
        Quad(rp, s0, s0 + k, rp + k, color); Quad(s0, p, p + k, s0 + k, color);
        Quad(p, s0, rp, q, color);
    }
    public void Tube(V a, V b, double r, double top, int color, int sides = 8)
    {
        var axis = V.Normalize(b - a);
        var u = V.Normalize(V.Cross(axis, Abs(axis.Z) > .95 ? V.UnitY : V.UnitZ)) * Z.Z;
        var v = V.Cross(axis, u);
        V s = u;
        for (int i = 1; i <= sides; i++)
        {
            double t = 2 * PI * i / sides;
            V e = u * (float)Cos(t) + v * (float)Sin(t);
            V m = a + s * (float)r, n = a + e * (float)r, g = b + e * (float)top, l = b + s * (float)top;
            Quad(m, n, g, l, color);
            if (top > 0) Tri(b, l, g, color);
            if (r > 0) Tri(a, n, m, color);
            s = e;
        }
    }
    public void Cylinder(double x, double y, double z, double r, double h, int c, int sides = 12, double end = -1)
        => Tube(P(x, y, z), P(x, y, z + h), r, end < 0 ? r : end, c, sides);
    public void Ball(double x, double y, double z, double r, int c, int sides = 8, double height = 1, double depth = 1)
    {
        int n = Max(3, sides / 2);
        V o = P(x, y, z);
        V Vertex(int i, int j)
        {
            double a = PI * (j / (double)n - .5), t = i * PI * 2 / sides;
            return o + X * (float)(r * Cos(a) * Cos(t)) + Y * (float)(r * depth * Cos(a) * Sin(t)) + Z * (float)(r * height * Sin(a));
        }
        for (int j = 0; j < n; j++)
            for (int i = 0; i < sides; i++)
                Quad(Vertex(i, j), Vertex(i + 1, j), Vertex(i + 1, j + 1), Vertex(i, j + 1), c);
    }
    public void Rod(double x, double y, double z, double x2, double y2, double z2, double radius, int color, int sides = 6)
        => Tube(P(x, y, z), P(x2, y2, z2), radius, radius, color, sides);
    public void Clear() { Faces.Clear(); Lights.Clear(); Place(); }
}
