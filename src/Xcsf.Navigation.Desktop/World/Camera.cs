using V = System.Numerics.Vector3;
using static System.MathF;
namespace Xcsf.Navigation.Desktop.World;

internal readonly record struct Lens(int Width, int Height, float Scale, float Angle, float Elevation, V Target)
{
    internal V Right { get; } = new(Cos(Angle), -Sin(Angle), 0);
    internal V Down { get; } = new(Sin(Angle) * Sin(Elevation), Cos(Angle) * Sin(Elevation), -Cos(Elevation));
    internal V Eye { get; } = new(Sin(Angle) * Cos(Elevation), Cos(Angle) * Cos(Elevation), Sin(Elevation));
    public V Screen(V p)
    {
        p -= Target;
        return new V(Width * .5f + V.Dot(p, Right) * Scale, Height * .5f + V.Dot(p, Down) * Scale, V.Dot(p, Eye));
    }
    public V Ground(float x, float y)
    {
        var v = Target + (Right * (x - Width * .5f) + Down * (y - Height * .5f)) / Scale;
        return v - Eye * (v.Z / Eye.Z);
    }
}
