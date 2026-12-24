using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using System.Runtime.InteropServices;
using Xcsf.Navigation.Desktop.World;
using static System.Math;
using V = System.Numerics.Vector3;
using P = Avalonia.Point;
namespace Xcsf.Navigation.Desktop;

internal sealed class CityView(Dispatcher controller) : Control
{
    readonly Renderer renderer = new(new Town().City);
    readonly Traffic traffic = new();
    readonly (double X, double Y, double Speed)[] flakes = Snowfall();
    static readonly string[] ColorsById = ["007978", "da4a18"];
    public event Action<Road>? Selected;
    public Road? FocusRoad;
    public int SelectedOrder = -1;
    public bool Top { get; private set; }
    public bool Labels { get; private set; } = true;
    public double Zoom { get; private set; } = 1;
    public double Angle { get; private set; } = .49;
    public double Seconds { get; private set; }
    public double Fraction;
    public int Frames { get; private set; }
    V target = new(0, 0, 3);
    P? down;
    V pivot;
    double settled;
    WriteableBitmap? bitmap;
    Shift Game => controller.Game;
    static (double, double, double)[] Snowfall()
    {
        var rng = new Random(215);
        return Enumerable.Range(0, 185).Select(_ => (rng.NextDouble(), rng.NextDouble(), .25 + rng.NextDouble() * .82)).ToArray();
    }
    public void Animate(double seconds)
    {
        if (!controller.Paused && !Game.Done) Seconds += seconds;
        if (!controller.Paused && !Game.Done || settled > 0) InvalidateVisual();
        settled = Max(0, settled - seconds);
    }
    public void Home()
    {
        Angle = .49; Top = false; Zoom = 1; target = new(0, 0, 3); settled = 0; InvalidateVisual();
    }
    public void Plaza()
    {
        Top = false; Angle = .54; Zoom = 2.28; target = new(0, -8, 4); settled = 0; InvalidateVisual();
    }
    public void Locate(int index)
    {
        target = Traffic.Position(Game.Fleet[index], Fraction) with { Z = 2.3f };
        Angle = .54; Top = false; Zoom = 4.2; settled = 0; InvalidateVisual();
    }
    public void ToggleView() { Top = !Top; target = new(0, 0, 3); Zoom = 1; InvalidateVisual(); }
    public void ToggleLabels() { Labels = !Labels; InvalidateVisual(); }
    public void Rotate(double turn) { Angle += turn; Top = false; InvalidateVisual(); }
    public void ChangeZoom(double z)
    {
        Zoom = Clamp(z, 1, 4.7);
        if (Zoom == 1) target = new(0, 0, 3);
        InvalidateVisual();
    }
    Lens Camera(double pixels = 1)
    {
        double w = Max(1, Bounds.Width), h = Max(1, Bounds.Height);
        double a = Top ? 0 : Angle, e = Top ? PI / 2 : .70;
        double horizontal = 100 * Abs(Cos(a)) + 80 * Abs(Sin(a));
        double vertical = (80 * Abs(Cos(a)) + 100 * Abs(Sin(a))) * Sin(e);
        double scale = Min(Max(1, w - 106) / horizontal, Max(1, h - 86) / vertical) * Zoom;
        int x = (int)Round(w * pixels), y = (int)Round(h * pixels);
        return new(x, y, (float)(pixels * scale), (float)a, (float)e, target);
    }
    static P Project(Lens camera, V world) { var p = camera.Screen(world); return new(p.X, p.Y); }
    public P Center(Road e) => Project(Camera(), (Town.Node(e.A) + Town.Node(e.B)) * .5f);
    static V OnGround(Lens camera, P p) => camera.Ground((float)p.X, (float)p.Y);
    static V Limit(V v) => new(Clamp(v.X, -51, 51), Clamp(v.Y, -41, 41), v.Z);
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        var p = e.GetPosition(this);
        var before = OnGround(Camera(), p);
        ChangeZoom(Zoom * Pow(1.13, e.Delta.Y));
        if (Zoom > 1) target = Limit(target + before - OnGround(Camera(), p));
        settled = .13; e.Handled = true;
    }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        down = e.GetPosition(this); pivot = target; e.Pointer.Capture(this);
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        if (down is not { } start || Zoom <= 1) return;
        var lens = Camera();
        target = Limit(pivot + OnGround(lens, start) - OnGround(lens, e.GetPosition(this)));
        settled = .12; InvalidateVisual();
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        var p = e.GetPosition(this);
        if (down is { } a && ((Vector)(p - a)).Length < 5) SelectAt(p);
        down = null; e.Pointer.Capture(null); InvalidateVisual();
    }
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) { down = null; base.OnPointerCaptureLost(e); }
    public bool SelectAt(P p)
    {
        var lens = Camera();
        double Distance(Road edge)
        {
            var a = Project(lens, Town.Node(edge.A));
            Vector v = Project(lens, Town.Node(edge.B)) - a, w = p - a;
            return (w - v * Clamp((v.X * w.X + v.Y * w.Y) / (v.X * v.X + v.Y * v.Y), 0, 1)).Length;
        }
        var best = Game.City.Roads.MinBy(Distance)!;
        if (Distance(best) > Max(11, lens.Scale * 2.15)) return false;
        FocusRoad = best; Selected?.Invoke(best); InvalidateVisual(); return true;
    }
    void Route(Mesh mesh)
    {
        mesh.Place();
        void Segment(V a, V b, int color, double r)
        {
            if (V.DistanceSquared(a, b) < .01f) return;
            var v = V.Normalize(b - a);
            var side = new V(v.Y, -v.X, 0);
            float length = V.Distance(a, b);
            var z = V.UnitZ * ((Abs(v.X) > .1 && Abs(v.Y) > .1) ? .57f : .17f);
            V start = a + z, end = b + z;
            mesh.Tube(start, end, r, r, Renderer.Lit | color, 7);
            for (float i = 2.8f; i < length - 1; i += 5f)
            {
                V c = start + v * i + V.UnitZ * (float)r;
                mesh.Tube(c - v * .63f + side * .37f, c, .115, .115, 0x1ffffff);
                mesh.Tube(c - v * .63f - side * .37f, c, .115, .115, 0x1ffffff);
            }
        }
        foreach (var r in Game.Fleet)
        {
            int node = r.Node;
            foreach (var edge in Game.Preview(r))
            {
                V a = Town.Node(node); node = edge.Other(node);
                if (edge == r.Current) a = Traffic.Position(r, Fraction);
                Segment(a, Town.Node(node), r.Id == 1 ? 0x00ddca : 0xff6636, .43);
            }
        }
        if (FocusRoad is { } e) Segment(Town.Node(e.A), Town.Node(e.B), 0xb075ff, .63);
    }
    public override void Render(DrawingContext dc)
    {
        if (Bounds.Width < 5 || Bounds.Height < 5) return;
        var clip = new Rect(Bounds.Size);
        using var limit = dc.PushClip(clip);
        double ratio = Min(settled > 0 ? .83 : 2.0, 2300 / Bounds.Width);
        var cam = Camera(ratio);
        var size = new PixelSize(cam.Width, cam.Height);
        if (bitmap == null || bitmap.PixelSize != size)
        {
            bitmap?.Dispose();
            bitmap = new WriteableBitmap(size, new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        }
        renderer.Begin(cam);
        var moving = traffic.Frame(Seconds, Game, Fraction);
        Route(moving); renderer.Finish(moving);
        using (var target = bitmap.Lock())
        {
            if (target.RowBytes == cam.Width * 4) Marshal.Copy(renderer.Pixels, 0, target.Address, renderer.Pixels.Length);
            else for (int i = 0; i < cam.Height; i++) Marshal.Copy(renderer.Pixels, i * cam.Width, target.Address + i * target.RowBytes, cam.Width);
        }
        dc.DrawImage(bitmap, clip);
        DrawOverlay(new Art(dc), Camera());
        Frames++;
    }
    void DrawOverlay(Art a, Lens lens)
    {
        double w = Bounds.Width, h = Bounds.Height;
        foreach (var f in flakes)
        {
            double x = (f.X * w + Seconds * 4 * f.Speed + Sin(f.X * 51 + Seconds * .66) * 10 + w) % w;
            double y = (f.Y * h + Seconds * 23 * f.Speed) % h;
            double r = f.Speed * 1.72;
            a.Oval(x, y, r, r, f.Speed > .8 ? "bdffffff" : "8cffffff");
        }
        var avoid = new List<Rect>();
        void Pin(P point, string message, string bg, string fg, double width, double dy, bool marker = false)
        {
            if (point.X < 0 || point.X > w || point.Y < 0 || point.Y > h) return;
            double x = Clamp(point.X, width / 2 + 3, w - width / 2 - 3), y = point.Y + dy;
            double ht = marker ? 23 : 24;
            if (y < 16) y = point.Y + 25;
            if (y > h - 16) y = point.Y - 25;
            Rect Box() => new(x - width / 2 - 2, y - ht / 2 - 2, width + 4, ht + 4);
            for (int i = 0; i < 4 && avoid.Any(b => b.Intersects(Box())); i++) y += y < h / 2 ? 29 : -29;
            avoid.Add(Box());
            if (!marker)
            {
                a.Line(point, new(x, y), "f7ffffff", 2.5);
                a.Oval(point.X, point.Y, 4, 4, "ffffff");
                a.Oval(point.X, point.Y, 2.4, 2.4, fg);
            }
            a.Box(x - width / 2, y - ht / 2 + 2, width, ht, "4523334f", 9);
            a.Box(x - width / 2 - 1.3, y - ht / 2 - 1.3, width + 2.6, ht + 2.6, "eaffffff", 10);
            a.Box(x - width / 2, y - ht / 2, width, ht, bg, 9);
            a.Text(message, x, y, 13, fg);
        }
        if (!Labels) return;
        foreach (var r in Game.Fleet)
        {
            var p = Project(lens, Traffic.Position(r, Fraction));
            Pin(p, $"0{r.Id}", ColorsById[r.Id - 1], "ffffff", 33, Min(lens.Scale * 2 + 10, 47), true);
        }
        for (int i = 0; i < Game.Orders.Length; i++)
        {
            var o = Game.Orders[i];
            if (o.Status == Stage.Done) continue;
            bool focus = i == SelectedOrder;
            if (SelectedOrder >= 0 && !focus) continue;
            if (o.Status != Stage.Delivering)
                Pin(Project(lens, Town.Node(o.Source)), o.Shop, focus ? "ffe074" : "142d47", focus ? "132438" : "ffffff", o.Shop.Length * 8 + 23, -29);
            Pin(Project(lens, Town.Node(o.Destination)), "Дом " + o.House, focus ? "ffe074" : "ffffff", "142b43", 71, -29);
        }
    }
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        bitmap?.Dispose(); bitmap = null; base.OnDetachedFromVisualTree(e);
    }
}
