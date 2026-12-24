using Xcsf.Core;

namespace Xcsf.Navigation;

// Поставляет веса графа. При чтении прогноза состояние популяции не меняется.
public sealed class Forecast
{
    private readonly XcsfModel model;
    public int Samples { get; private set; }
    public Forecast(City city)
    {
        model = new(2, 137, new(PopulationLimit: 48, LearningRate: .32, ErrorTolerance: .6));
        // Контрольные участки исключаются до перемешивания и остаются за пределами всех эпох.
        var training = city.Roads.Where(r => !HeldOut(r)).ToArray();
        var random = new Random(137);
        for (int epoch = 0; epoch < 40; epoch++)
        {
            random.Shuffle(training);
            foreach (var r in training)
            {
                model.Train(r.Features, Conditions.History(r));
                if (++Samples % 128 == 0) model.Evolve();
            }
        }
    }
    private Forecast(XcsfModel copy, int samples) => (model, Samples) = (copy, samples);
    public Forecast Copy() => new(model.CopyForOnlineLearning(), Samples);
    public static bool HeldOut(Road r) => r.Id % 6 == 2 || r.Snow > .9;
    public Prediction Predict(Road r) => model.Predict(r.Features);
    public RuleSnapshot[] Rules => model.Snapshot();
    // Во время смены корректируем существующие правила или покрываем новую область.
    // Эволюция с отбором родителей выполняется только во время начальной подготовки.
    public void Observe(Road r, double seconds)
    {
        model.Train(r.Features, seconds);
        Samples++;
    }
}

public sealed record Route(double Seconds, IReadOnlyList<Road> Roads);

public sealed class Router(City city, Func<Road, Prediction> predict)
{
    public static double Reserve(Road r) => .32 * r.Metres;
    public double Cost(Road r) => Math.Max(.1, predict(r).Value ?? Reserve(r));

    // Дейкстра по прогнозам. Второй ключ обеспечивает стабильный порядок при равенстве.
    public Route Find(int from, int to)
    {
        var time = Enumerable.Repeat(double.PositiveInfinity, City.Count).ToArray();
        var via = new Road[City.Count];
        var queue = new PriorityQueue<int, (double, int)>();
        time[from] = 0;
        queue.Enqueue(from, (0, from));
        while (queue.TryDequeue(out var u, out var key))
        {
            if (key.Item1 > time[u]) continue;
            if (u == to) break;
            foreach (var road in city.Adjacent[u])
            {
                int v = road.Other(u);
                double candidate = time[u] + Cost(road);
                if (candidate >= time[v]) continue;
                time[v] = candidate;
                via[v] = road;
                queue.Enqueue(v, (candidate, v));
            }
        }
        if (!double.IsFinite(time[to])) throw new InvalidOperationException("Нет пути");
        List<Road> path = [];
        for (int v = to; v != from; v = via[v].Other(v)) path.Add(via[v]);
        path.Reverse();
        return new(time[to], path);
    }
}
