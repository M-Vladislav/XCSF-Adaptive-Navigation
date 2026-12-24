using System.Globalization;
using System.Text;
using Xcsf.Core;
using Xcsf.Navigation;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var checks = new List<string>();
void Check(bool ok, string description)
{
    if (!ok) throw new InvalidOperationException(description);
    checks.Add("OK  " + description);
    Console.WriteLine(checks[^1]);
}
var city = new City();
var model = new Forecast(city);
var unseen = city.Roads.Where(Forecast.HeldOut).ToArray();
Check(city.Roads.Count == 54 && unseen.Length == 10 && model.Samples == 44 * 40,
    "54 участка, 44 учебных × 40 проходов, 10 контрольных");
Check(Prediction.WeightedMean([new(1, 2, 1), new(2, 6, 3)]) == 5, "Взвешивание по приспособленности");
var empty = new XcsfModel(2, 137, new(PopulationLimit: 4));
Check(empty.Predict([.3, .5]).Value is null && empty.Count == 0, "Чтение не создаёт правил");
Check(empty.Train([.3, .5], 8).CreatedRule != null && empty.Predict([.3, .5]).Value > 0, "Покрытие при обучении");
for (int k = 0; k < 40; k++) empty.Evolve();
Check(empty.Count == 4 && model.Rules.Length <= 48, "Лимит популяции при воспроизводстве");
var unknown = city.Between(28, 29);
var router = new Router(city, model.Predict);
Check(model.Predict(unknown).Value == null && router.Cost(unknown) == .32 * unknown.Metres,
    "Вне области правил используется отдельная резервная стоимость");
var copy = model.Copy();
copy.Observe(unknown, 17);
Check(copy.Predict(unknown).Value != null && model.Predict(unknown).Value == null, "Независимые копии модели");

// Независимый эталон Флойда — Уоршелла для всех пар вершин.
const int n = City.Count;
var dist = new double[n, n];
for (int i = 0; i < n; i++)
    for (int j = 0; j < n; j++) dist[i, j] = i == j ? 0 : double.PositiveInfinity;
foreach (var e in city.Roads) dist[e.A, e.B] = dist[e.B, e.A] = router.Cost(e);
for (int k = 0; k < n; k++)
    for (int i = 0; i < n; i++)
        for (int j = 0; j < n; j++) dist[i, j] = Math.Min(dist[i, j], dist[i, k] + dist[k, j]);
bool valid = true;
for (int i = 0; i < n; i++)
    for (int j = 0; j < n; j++)
    {
        var path = router.Find(i, j);
        int node = i;
        foreach (var e in path.Roads) node = e.Other(node);
        valid &= node == j && Math.Abs(path.Seconds - dist[i, j]) < 1e-8 &&
            Math.Abs(path.Seconds - path.Roads.Sum(router.Cost)) < 1e-8;
    }
Check(valid, "Связность, непрерывность и оптимальность по прогнозу для 900 пар");
var shift = new Shift(city, model, true);
Check(shift.Assign(1, 0) && !shift.Assign(0, 0) && !shift.Assign(1, 1), "Запрет занятого ровера и повторной выдачи");
var order = shift.Orders[1];
for (int i = 0; i < 88; i++) shift.Advance();
Check(order.Status == Stage.Collecting && shift.Log.Count == 0 && shift.Model.Samples == model.Samples,
    "До конца участка замеры не поступают");
shift.Advance();
Check(order.Status == Stage.Delivering && order.Picked == 89 && order.Delivered == null &&
    shift.Fleet[0].Node == order.Source && shift.Log.Count == 1, "Получение в пекарне через 8,9 с");
while (order.Delivered == null && shift.Tick < 2000) shift.Advance();
Check(order.Delivered == 504 && shift.Fleet[0].Node == order.Destination && shift.Fleet[0].Task == null &&
    shift.Score == 1 && shift.Assign(2, 0), "Доставка, освобождение и повторное назначение");
bool Boundary(int delay)
{
    var s = new Shift(city, model, true);
    for (int i = 0; i < delay; i++) s.Advance();
    s.Assign(1, 0);
    while (s.Orders[1].Delivered == null && s.Tick < 1000) s.Advance();
    return s.Score == 1 && s.Late == 0;
}
Check(Boundary(96) && !Boundary(97), "Ровно 60,0 с считается вовремя, 60,1 с даёт просрочку");
var dispatcher = new Dispatcher();
dispatcher.Step();
Check(dispatcher.Game.Tick == 0, "До первого назначения часы остановлены");
dispatcher.Reset(true);
dispatcher.Pause();
dispatcher.Step();
Check(dispatcher.Game.Tick == 0 && !dispatcher.Assign(2, 0), "Пауза и защита демонстрации");
dispatcher.Pause();
for (int i = 0; i < 2000; i++) dispatcher.Step();
Check(dispatcher.Game is { Done: true, Tick: 1181, Score: 3 }, "Пример завершён, повторные такты не меняют счёт");
dispatcher.Reset();
Check(!dispatcher.Started && dispatcher.Game.Tick == 0 && dispatcher.Game.Log.Count == 0 &&
      dispatcher.Game.Model.Samples == model.Samples, "Сброс времени, журнала и модели");

var rows = new List<string> { "a;b;metres;snow;history_s;shift_s;prediction_s;abs_history_s;abs_shift_s" };
var errors = new List<double>();
var actualErrors = new List<double>();
foreach (var e in unseen)
{
    double? p = model.Predict(e).Value;
    double h = Conditions.History(e), t = Conditions.Ticks(e) / 10.0;
    if (p.HasValue) { errors.Add(Math.Abs(p.Value - h)); actualErrors.Add(Math.Abs(p.Value - t)); }
    rows.Add($"{e.A};{e.B};{e.Metres};{e.Snow};{h:F1};{t:F1};{p:F6};{(p == null ? null : (double?)Math.Abs(p.Value - h)):F6};{(p == null ? null : (double?)Math.Abs(p.Value - t)):F6}");
}
Check(errors.Count == 9 && errors.Average() < .3, "Контрольная выборка до первого обновления");
var summary = new List<string>{"seed;rules;predicted;total;coverage;mae_history_s;mae_shift_s",
    $"137;{model.Rules.Length};{errors.Count};{unseen.Length};{(double)errors.Count/unseen.Length};{errors.Average():F6};{actualErrors.Average():F6}"};
var runs = new List<string> { "plan;adaptive;coffee_s;bakery_s;store_s;finish_s;driving_s;on_time;late" };
var log = new List<string> { "plan;adaptive;time_s;rover;a;b;before_s;actual_s;after_s" };
// Цифры плана — номера роверов для кофейни, пекарни и лавки.
// Заказ лавки назначаем в первый свободный такт выбранного ровера.
foreach (int first in new[] { 2, 1 })
    foreach (int third in new[] { 1, 2 })
        foreach (bool adaptive in new[] { true, false })
        {
            string plan = $"{first}{3 - first}{third}";
            var s = new Shift(city, model, adaptive);
            s.Assign(0, first - 1);
            s.Assign(1, 2 - first);
            while (!s.Done && s.Tick < 3000)
            {
                if (s.Orders[2].Status == Stage.Waiting && s.Fleet[third - 1].Task == null) s.Assign(2, third - 1);
                s.Advance();
            }
            Check(s.Done && s.Score == (first == 2 ? 3 : 2) && s.Orders.All(o => o.Picked < o.Delivered) &&
                s.Model.Samples == model.Samples + (adaptive ? s.Log.Count : 0) &&
                (adaptive ? s.Log.Any(x => x.Before != x.After) : s.Log.All(x => x.Before == x.After)) &&
                s.Fleet.Sum(r => r.Driving) == s.Log.Sum(x => (int)Math.Round(x.Actual * 10)),
                $"План {plan}, обучение {(adaptive ? "включено" : "отключено")}, порядок этапов и сумма времени");
            runs.Add($"{plan};{adaptive};{s.Orders[0].Delivered / 10.0:F1};{s.Orders[1].Delivered / 10.0:F1};{s.Orders[2].Delivered / 10.0:F1};{s.Tick / 10.0:F1};{s.Fleet.Sum(r => r.Driving) / 10.0:F1};{s.Score};{s.Late}");
            foreach (var x in s.Log)
                log.Add($"{plan};{adaptive};{x.Tick / 10.0:F1};{x.Rover};{x.Road.A};{x.Road.B};{x.Before:F6};{x.Actual:F1};{x.After:F6}");
        }
Console.WriteLine($"Проверок пройдено: {checks.Count}");
if (args is ["--experiment", var folder])
{
    Directory.CreateDirectory(folder);
    void Save(string name, IEnumerable<string> content) =>
        File.WriteAllLines(Path.Combine(folder, name), content, new UTF8Encoding(true));
    Save("tests.txt", checks);
    Save("forecast.csv", summary);
    Save("holdout.csv", rows);
    Save("shifts.csv", runs);
    Save("measurements.csv", log);
}
