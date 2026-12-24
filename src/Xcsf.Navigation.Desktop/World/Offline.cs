using System.Diagnostics;
using System.Globalization;
using V = System.Numerics.Vector3;
namespace Xcsf.Navigation.Desktop.World;

internal static class Offline
{
    // Контрольный кадр без запуска оконного сервера, тот же движок, что в окне.
    public static void Shot(string[] args)
    {
        var sw = Stopwatch.StartNew();
        var town = new Town();
        Console.WriteLine($"{town.City.Faces.Count} faces, {sw.ElapsedMilliseconds} ms");
        var renderer = new Renderer(town.City);
        Console.WriteLine($"shadow {sw.ElapsedMilliseconds} ms");
        float Arg(int i, float def) => i >= args.Length ? def : float.Parse(args[i], CultureInfo.InvariantCulture);
        var lens = new Lens(2000, 1360, Arg(2, 14), Arg(3, .46f), Arg(4, .78f), new(Arg(5, 0), Arg(6, 0), 3));
        renderer.Begin(lens);
        Console.WriteLine($"render {sw.ElapsedMilliseconds} ms");
        var motion = new Traffic(); var shift = new Shift();
        renderer.Finish(motion.Frame(0, shift));
        sw.Restart();
        for (int i = 0; i < 20; i++) { renderer.Begin(lens); renderer.Finish(motion.Frame(i * .125, shift)); }
        Console.WriteLine($"moving {sw.ElapsedMilliseconds / 20.0} ms");
        using var img = File.Create(args[1] + ".ppm");
        img.Write("P6\n2000 1360\n255\n"u8);
        var result = new byte[2000 * 1360 * 3]; int k = 0;
        foreach (int c in renderer.Pixels) { result[k++] = (byte)(c >> 16); result[k++] = (byte)(c >> 8); result[k++] = (byte)c; }
        img.Write(result);
    }
}
