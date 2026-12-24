using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using System.Globalization;
using P = Avalonia.Point;

namespace Xcsf.Navigation.Desktop;

// Общие примитивы для сцены и карточек. Все координаты заданы в единицах карты.
internal sealed class Art(DrawingContext dc)
{
    static readonly Dictionary<string, IBrush> BrushesByColor = [];
    public static IBrush Ink(string hex)
    {
        if (!BrushesByColor.TryGetValue(hex, out var brush))
            BrushesByColor.Add(hex, brush = new SolidColorBrush(Color.Parse("#" + hex)).ToImmutable());
        return brush;
    }
    public void Box(double x, double y, double w, double h, string color, double radius = 0)
        => dc.DrawRectangle(Ink(color), null, new Rect(x, y, w, h), radius, radius);
    public void Oval(double x, double y, double rx, double ry, string color)
        => dc.DrawEllipse(Ink(color), null, new P(x, y), rx, ry);
    public void Line(P a, P b, string color, double width = 1) =>
        dc.DrawLine(new Pen(Ink(color), width, lineCap: PenLineCap.Round), a, b);
    public void Poly(string color, params P[] points)
    {
        var path = new StreamGeometry();
        using (var ctx = path.Open())
        {
            ctx.BeginFigure(points[0], true);
            foreach (var p in points.AsSpan(1)) ctx.LineTo(p);
            ctx.EndFigure(true);
        }
        dc.DrawGeometry(Ink(color), null, path);
    }
    public void Text(string s, double x, double y, double size, string color, bool bold = true)
    {
        var text = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, bold ? FontWeight.Bold : FontWeight.Normal), size, Ink(color));
        dc.DrawText(text, new P(x - text.Width / 2, y - text.Height / 2));
    }
    // Передняя панель разворачивается, надпись всегда остаётся читаемой.
    public void Robot(double x, double y, double scale, int dir, string accent, double wheel = 0)
    {
        using var anchor = dc.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(x, y));
        Oval(1, 15, 51, 11, "4e102344");
        using (dc.PushTransform(Matrix.CreateScale(dir, 1)))
        {
            Box(-39, -28, 76, 45, "172436", 10);
            Oval(33, 8, 10, 11, "0b1425");
            Poly("a1b7cf", new(-46, -28), new(-22, -39), new(39, -34), new(46, -26), new(36, 4), new(-43, 2));
            Box(-46, -30, 65, 35, "fdfefe", 7);
            Poly("e1edf9", new(-44, -29), new(-27, -39), new(36, -36), new(16, -26));
            Line(new(-42, -26), new(14, -24), "b7c8db", 2);
            Box(-46, 0, 65, 8, "263040", 3);
            Box(-43, 0, 57, 3, accent, 1);
            Box(13, -28, 33, 36, "101927", 8);
            Box(16, -26, 27, 6, "344050", 3);
            foreach (int i in new[] { 18, 38 })
            {
                Box(i - 1, -18, 6, 18, "314b56", 3);
                Box(i, -17, 4, 16, "dbffff", 2);
            }
            Oval(29, -13, 4, 4, "30394a"); Oval(29, -13, 2, 2, "070b14");
            Box(0, -45, 15, 10, "222a39", 4); Oval(7, -44, 8, 3, "495974");
            Line(new(-35, -32), new(-37, -67), "142343", 2);
            Poly("f4413b", new(-37, -67), new(-18, -62), new(-37, -55));
            for (int i = 0; i < 3; i++)
            {
                int a = i * 24 - 34;
                Oval(a + 3, 11, 11, 12, "080e1a"); Oval(a, 11, 10, 12, "222e41");
                Oval(a, 11, 6, 7, "58657b"); Oval(a, 11, 3, 4, "141c29");
                Oval(a + 4 * Math.Cos(wheel), 11 + 5 * Math.Sin(wheel), 1.2, 1.2, "c1d1da");
            }
        }
        Text("Яндекс", -14 * dir, -12, 14, "101722");
    }
}
internal sealed class Portrait(int id) : Control
{
    public override void Render(DrawingContext context) =>
        new Art(context).Robot(40, Bounds.Height * .70, Bounds.Height / 87, 1, id == 0 ? "00bfba" : "fa8048");
}
