namespace Xcsf.Navigation;

public enum Stage { Waiting, Collecting, Delivering, Done }

public sealed class Order(string shop, int source, int house, int destination, int deadline)
{
    public string Shop { get; } = shop;
    public int Source { get; } = source;
    public int House { get; } = house;
    public int Destination { get; } = destination;
    // Срок абсолютный, отсчитывается от начала смены в десятых долях секунды.
    public int Deadline { get; } = 10 * deadline;
    public Stage Status { get; internal set; }
    public int? Picked { get; internal set; }
    public int? Delivered { get; internal set; }
    public int? AssignedTo { get; internal set; }
    public bool OnTime => Delivered <= Deadline;
}

public sealed class Rover(int id, int node)
{
    public int Id { get; } = id;
    public int Node { get; internal set; } = node;
    public Order? Task { get; internal set; }
    public Road? Current { get; internal set; }
    public int Elapsed { get; internal set; }
    internal int Duration { get; set; }
    public int Driving { get; internal set; }
    public double Progress => Current == null ? 0 : (double)Elapsed / Duration;
    public string Status => Task?.Status switch
    {
        Stage.Collecting => "Едет за заказом",
        Stage.Delivering => "Доставляет",
        _ => "Свободен"
    };
}

public record Reading(int Tick, int Rover, Road Road, double? Before, double Actual, double? After);

public sealed class Shift
{
    public City City { get; }
    public Forecast Model { get; }
    public Router Router { get; }
    public bool Adaptive { get; }
    public int Tick { get; private set; }
    public List<Reading> Log { get; } = [];
    public Order[] Orders { get; } = [new("Кофейня", 7, 8, 16, 95), new("Пекарня", 6, 14, 25, 60), new("Лавка", 22, 21, 4, 162)];
    public Rover[] Fleet { get; } = [new(1, 12), new(2, 3)];
    public int Score => Orders.Count(x => x.OnTime);
    public int Late => Orders.Count(x => x.Delivered > x.Deadline);
    public bool Done => Orders.All(x => x.Status == Stage.Done);
    public Shift() : this(new City(), null, true) { }
    public Shift(City city, Forecast? initial, bool adaptive)
    {
        City = city;
        Model = initial?.Copy() ?? new(city);
        Adaptive = adaptive;
        Router = new(city, Model.Predict);
    }
    public bool Assign(int order, int rover)
    {
        var o = Orders[order];
        var r = Fleet[rover];
        if (r.Task != null || o.Status != Stage.Waiting) return false;
        o.Status = Stage.Collecting;
        o.AssignedTo = r.Id;
        r.Task = o;
        Depart(r);
        return true;
    }

    // Всегда учитываем пройденную часть текущего ребра. Перестроение только в узлах.
    public IEnumerable<Road> Preview(Rover r)
    {
        if (r.Task is not { } o) yield break;
        int n = r.Node;
        if (r.Current is { } edge) { yield return edge; n = edge.Other(n); }
        if (o.Status == Stage.Collecting)
        {
            foreach (var a in Router.Find(n, o.Source).Roads) yield return a;
            n = o.Source;
        }
        foreach (var a in Router.Find(n, o.Destination).Roads) yield return a;
    }
    private void Depart(Rover r)
    {
        var o = r.Task!;
        if (o.Status == Stage.Collecting && r.Node == o.Source)
        {
            o.Picked = Tick;
            o.Status = Stage.Delivering;
        }
        if (o.Status == Stage.Delivering && r.Node == o.Destination)
        {
            o.Delivered = Tick;
            o.Status = Stage.Done;
            r.Task = null;
            return;
        }
        int goal = o.Status == Stage.Collecting ? o.Source : o.Destination;
        r.Current = Router.Find(r.Node, goal).Roads[0];
        // Реальное время симулятор определяет лишь после выбора дороги.
        r.Duration = Conditions.Ticks(r.Current);
    }

    public void Advance()
    {
        if (Done) return;
        Tick++;
        foreach (var r in Fleet)
        {
            if (r.Current is not { } edge) continue;
            r.Driving++;
            if (++r.Elapsed < r.Duration) continue;
            // Фиксируем прогноз до обучения, чтобы не оценивать ошибку по исправленному ответу.
            var before = Model.Predict(edge).Value;
            double seconds = r.Elapsed / 10.0;
            if (Adaptive) Model.Observe(edge, seconds);
            Log.Add(new(Tick, r.Id, edge, before, seconds, Model.Predict(edge).Value));
            r.Node = edge.Other(r.Node);
            r.Current = null;
            r.Elapsed = 0;
        }
        // При одновременном прибытии оба ровера видят все завершённые замеры.
        foreach (var r in Fleet)
            if (r.Task != null && r.Current == null) Depart(r);
    }
}
