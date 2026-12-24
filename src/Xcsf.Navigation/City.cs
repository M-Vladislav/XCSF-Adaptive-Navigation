namespace Xcsf.Navigation;

// Узлы нумеруются слева направо по шесть в строке. Граф неориентированный.
public sealed record Road(int Id, int A, int B, int Metres, double Snow)
{
    public int Other(int node) => node == A ? B : node == B ? A : throw new ArgumentException();
    public double[] Features => [Metres / 100.0, Snow];
    public string Name => $"{A}–{B}";
}

public sealed class City
{
    public const int Count = 30;
    public List<Road> Roads { get; } = [];
    public List<Road>[] Adjacent { get; } = Enumerable.Range(0, Count).Select(_ => new List<Road>()).ToArray();
    public City()
    {
        void Link(int a, int b, int length, double snow)
        {
            var road = new Road(Roads.Count, a, b, length, snow);
            Roads.Add(road);
            Adjacent[a].Add(road);
            Adjacent[b].Add(road);
        }
        for (int i = 0; i < Count; i++)
        {
            if (i % 6 < 5) Link(i, i + 1, 49 + i * 7 % 10, i == 28 ? .95 : .08);
            if (i < 24) Link(i, i + 6, 43 + i * 3 % 8, .13);
        }
        foreach (int i in new[] { 7, 14, 16, 18 }) Link(i, i + 7, 68 + i % 5, .52);
        Link(3, 10, 71, .52);
    }
    public Road Between(int a, int b) => Adjacent[a].Single(r => r.Other(a) == b);
}

// Скрытая часть симуляции. Эти величины недоступны поиску пути.
// Один такт = 0,1 с. Исторический замер и проезд в смену разделены.
public static class Conditions
{
    public static double History(Road r) => Math.Round(r.Metres * (.18 + .12 * r.Snow)
        + (r.Id * 13 % 9 - 4) * .11, 1);
    public static int Ticks(Road r) => (int)Math.Round(10 * (History(r)
        + (r.Id * 7 % 11 - 5) * .12 + (r.Snow == .52 ? 7 : 0)));
}
