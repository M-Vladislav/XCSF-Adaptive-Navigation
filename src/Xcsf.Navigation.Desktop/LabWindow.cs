using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using System.Diagnostics;
using Xcsf.Navigation;
using static Xcsf.Navigation.Desktop.Art;

namespace Xcsf.Navigation.Desktop;

public sealed partial class LabWindow : Window
{
    const string Navy = "142b48", Muted = "50657d", Light = "f1f5fb", Blue = "234fa9";
    readonly Dispatcher controller = new();
    Shift Game => controller.Game;
    readonly CityView scene;
    readonly StackPanel cards = new() { Spacing = 8 }, inspector = new() { Spacing = 10 };
    readonly ScrollViewer scroll = new();
    readonly Button[] orders = new Button[3], rovers = new Button[2];
    readonly TextBlock[] times = new TextBlock[3], states = new TextBlock[3], jobs = new TextBlock[2];
    readonly TextBlock score = Label("", 18, Navy, true), clock = Label("", 17, Navy, true),
        hint = Label("", 14, Muted), status = Label("", 15, Navy, true), selection = Label("", 14, Muted);
    readonly Button assign, pause, example, reset, view, plus, minus, back, labels, locateFirst, locateSecond;
    int order = -1, rover = -1;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    readonly Stopwatch watch = new();
    double carry;
    static TextBlock Label(string s, double size = 15, string color = Navy, bool bold = false) =>
        new()
        {
            Text = s,
            FontSize = size,
            FontWeight = bold ? FontWeight.Bold : FontWeight.Normal,
            Foreground = Ink(color),
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        };
    static StackPanel Row(params Control[] controls)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        foreach (var c in controls) row.Children.Add(c);
        return row;
    }
    static Button Key(object title, Action press, string bg = "e7eef9", string fg = Navy)
    {
        var b = new Button
        {
            Content = title,
            Background = Ink(bg),
            Foreground = Ink(fg),
            FontWeight = FontWeight.SemiBold,
            Padding = new Thickness(13, 9),
            FontSize = 14,
            CornerRadius = new CornerRadius(10),
            MinHeight = 36,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        b.Resources["ButtonBackgroundDisabled"] = Ink("e7edf6");
        b.Resources["ButtonForegroundDisabled"] = Ink("586b86");
        b.Resources["ButtonBorderBrushDisabled"] = Ink("dbe5f1");
        b.Click += (_, _) => press();
        return b;
    }
    static Border Pad(Control inner, string color, Thickness space) => new() { Child = inner, Background = Ink(color), Padding = space };
    static void Add(Grid g, Control c, int col = 0, int row = 0)
    {
        Grid.SetRow(c, row); Grid.SetColumn(c, col); g.Children.Add(c);
    }
    static string TimeLeft(int tick)
    {
        int seconds = (Math.Abs(tick) + 9) / 10;
        return $"{seconds / 60:00}:{seconds % 60:00}";
    }
    public LabWindow(string[] args)
    {
        Title = "Новогодняя смена 3D  ·  XCSF 137";
        Width = 1360; Height = 815; MinWidth = 1040; MinHeight = 660;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Ink(Light);
        scene = new(controller) { ClipToBounds = true };
        scene.Selected += Inspect;
        var root = new Grid { RowDefinitions = new("66,*,36") };
        var head = new Grid { ColumnDefinitions = new("*,Auto") };
        var logo = Pad(Label("❄", 27, "ffffff", true), Blue, new(9, 3)); logo.CornerRadius = new(12);
        Add(head, Row(logo, Label("Новогодняя смена", 23, Navy, true), Label("  /  XCSF  3D", 14, Muted, true)));
        pause = Key("Пауза", () => { controller.Pause(); Refresh(); });
        reset = Key("Начать заново", () => Start(false));
        example = Key("Показать пример", () => Start(true), Navy, "ffffff");
        Add(head, Row(score, Label("  ·  ", 15, Muted), clock, pause, reset, example), 1);
        Add(root, Pad(head, "ffffff", new(18, 0)));
        var area = new Grid { ColumnDefinitions = new("*,348") };
        Add(root, area, 0, 1);
        var map = new Grid { RowDefinitions = new("*,54") };
        Add(area, map); Add(map, scene);
        view = Key("Вид сверху", () => { scene.ToggleView(); Refresh(); }, "ffffff");
        minus = Key("−", () => scene.ChangeZoom(scene.Zoom - .25), "ffffff");
        plus = Key("+", () => scene.ChangeZoom(scene.Zoom + .25), "ffffff");
        var tools = Row(view, minus, plus,
            Key("↺", () => { scene.Rotate(-Math.PI / 6); Refresh(); }, "ffffff"),
            Key("↻", () => { scene.Rotate(Math.PI / 6); Refresh(); }, "ffffff"),
            Key("Площадь", () => { scene.Plaza(); Refresh(); }, "ffffff"),
            Key("Весь город", () => { scene.Home(); Refresh(); }, "ffffff"));
        tools.Spacing = 6;
        labels = Key("Скрыть метки", () => { scene.ToggleLabels(); Refresh(); }, "ffffff");
        labels.VerticalAlignment = VerticalAlignment.Top;
        labels.HorizontalAlignment = HorizontalAlignment.Right;
        labels.Margin = new Thickness(14);
        Add(map, labels);
        tools.VerticalAlignment = VerticalAlignment.Top; tools.Margin = new(14);
        tools.HorizontalAlignment = HorizontalAlignment.Left;
        Add(map, tools);
        var bar = new Grid { ColumnDefinitions = new("*,Auto") };
        Add(bar, status);
        Add(bar, Key("Правила XCSF", () => Inspect(scene.FocusRoad ?? Game.City.Between(7, 14))), 1);
        Add(map, Pad(bar, "e8f0fc", new(16, 6)), 0, 1);
        scroll.Content = cards;
        Add(area, Pad(scroll, "f8fafe", new(15, 12)), 1);
        var footer = new Grid { ColumnDefinitions = new("*,Auto") };
        Add(footer, hint);
        Add(footer, Label("Учебная симуляция  ·  Не является продуктом Яндекса", 12, Muted), 1);
        Add(root, Pad(footer, "ffffff", new(18, 0)), 0, 2);
        Content = root;
        back = Key("←  К заказам", () => { scroll.Content = cards; scroll.Offset = default; scene.FocusRoad = null; Refresh(); });
        cards.Children.Add(Label("Заказы", 21, Navy, true));
        for (int i = 0; i < 3; i++)
        {
            int k = i; var o = Game.Orders[i];
            var col = new StackPanel { Spacing = 5 };
            col.Children.Add(Label($"{o.Shop}  →  Дом {o.House}", 17, Navy, true));
            col.Children.Add(Row(times[i] = Label("", 14, Blue, true), states[i] = Label("", 14, Muted)));
            var num = Pad(Label($"0{i + 1}", 14, Navy, true), new[] { "ffe4bb", "ffd8d2", "caecdf" }[i], new(7, 8));
            num.CornerRadius = new(9);
            cards.Children.Add(orders[i] = Card(Row(num, col), () => { order = k; Refresh(); }));
        }
        cards.Children.Add(new Border { Height = 2 });
        var fleetHeader = new Grid { ColumnDefinitions = new("*,Auto") };
        Add(fleetHeader, Label("Роверы", 20, Navy, true));
        Button Locate(int k)
        {
            var b = Key($"Найти 0{k + 1}", () => { scene.Locate(k); Refresh(); }, k == 0 ? "d7f0ee" : "ffebe0", k == 0 ? "006762" : "a23c18");
            b.FontSize = 13; b.MinHeight = 26; b.Padding = new Thickness(9, 4);
            ToolTip.SetTip(b, $"Приблизить камеру к роверу 0{k + 1}");
            return b;
        }
        Add(fleetHeader, Row(locateFirst = Locate(0), locateSecond = Locate(1)), 1);
        cards.Children.Add(fleetHeader);
        for (int i = 0; i < 2; i++)
        {
            int k = i;
            var col = new StackPanel { Spacing = 3 };
            col.Children.Add(Label($"Ровер 0{i + 1}", 17, i == 0 ? "00767b" : "bd461e", true));
            col.Children.Add(jobs[i] = Label("", 14, Muted));
            cards.Children.Add(rovers[i] = Card(Row(new Portrait(i) { Width = 81, Height = 68 }, col), () => { rover = k; Refresh(); }));
            rovers[i].Padding = new(10, 3);
        }
        cards.Children.Add(selection);
        assign = Key("Назначить заказ", Send, Blue, "ffffff");
        assign.HorizontalAlignment = HorizontalAlignment.Stretch; assign.FontSize = 17; assign.Height = 48;
        cards.Children.Add(assign);
        // На небольшом экране все назначения должны оставаться доступными без прокрутки.
        SizeChanged += (_, _) =>
        {
            bool compact = Bounds.Height < 720;
            cards.Spacing = compact ? 4 : 8;
            foreach (var b in orders) b.Padding = new Thickness(10, compact ? 5 : 10);
            foreach (var b in rovers)
            {
                b.Padding = new Thickness(10, compact ? 0 : 3);
                var art = (Portrait)((StackPanel)b.Content!).Children[0];
                art.Height = compact ? 56 : 68;
            }
            assign.Height = compact ? 40 : 48;
        };
        Refresh();
        timer.Tick += (_, _) => Pulse();
        // Проверка запускается только до первого назначения. Каждый запуск пишет в отдельный каталог.
        KeyDown += async (_, e) =>
        {
            if (!checking && !controller.Started && e.Key == Avalonia.Input.Key.T &&
                e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Shift))
            {
                e.Handled = true;
                await VerifyAndClose(Directory.CreateTempSubdirectory("Winter137-").FullName);
            }
        };
        Opened += async (_, _) =>
        {
            watch.Start(); timer.Start();
            if (args is ["--verify", var directory])
                await VerifyAndClose(directory);
        };
        Closed += (_, _) => timer.Stop();
    }

    bool checking;
    async Task VerifyAndClose(string directory)
    {
        checking = true;
        try { await Capture(directory); }
        catch (Exception ex)
        {
            Environment.ExitCode = 1;
            File.WriteAllText(Path.Combine(directory, "error.txt"), ex.ToString());
        }
        finally { Close(); }
    }

    static Button Card(Control content, Action press)
    {
        var b = Key(content, press, "ffffff");
        b.Resources["ButtonBackgroundDisabled"] = Ink("f0f5fc");
        b.BorderThickness = new(2); b.Padding = new(10, 10);
        b.HorizontalContentAlignment = HorizontalAlignment.Left;
        b.HorizontalAlignment = HorizontalAlignment.Stretch;
        return b;
    }
    void Start(bool demo)
    {
        controller.Reset(demo); order = rover = -1;
        scene.FocusRoad = null;
        scene.Home(); scene.Fraction = 0;
        scroll.Content = cards; scroll.Offset = default;
        carry = 0; watch.Restart(); Refresh();
    }
    void Send()
    {
        bool start = !controller.Started;
        if (order >= 0 && rover >= 0 && controller.Assign(order, rover))
        {
            if (start) watch.Restart();
            order = rover = -1;
            Refresh();
        }
    }
    void Pulse()
    {
        double seconds = watch.Elapsed.TotalSeconds;
        watch.Restart();
        scene.Animate(seconds);
        if (!controller.Started || controller.Paused || Game.Done) return;
        carry += seconds * (controller.Demo ? 50 : 10);
        int before = Game.Log.Count, old = Game.Tick;
        while (carry >= 1 && !Game.Done) { controller.Step(); carry--; }
        scene.Fraction = carry;
        if (old == Game.Tick) return;
        if (before != Game.Log.Count || old / 10 != Game.Tick / 10) Refresh();
        else scene.InvalidateVisual();
    }
    void Refresh()
    {
        scene.SelectedOrder = order;
        scene.InvalidateVisual();
        score.Text = $"Вовремя: {Game.Score} из 3";
        clock.Text = TimeLeft(Game.Tick / 10 * 10);
        pause.IsEnabled = controller.Started && !Game.Done;
        pause.Content = controller.Paused ? "Продолжить" : "Пауза";
        labels.Content = scene.Labels ? "Скрыть метки" : "Метки";
        view.Content = scene.Top ? "Объёмный вид" : "Вид сверху";
        for (int i = 0; i < 3; i++)
        {
            var o = Game.Orders[i];
            int t = o.Deadline - Game.Tick;
            times[i].Text = o.Delivered is { } end ? $"{end / 10.0:F1} с" :
                t >= 0 ? "Осталось " + TimeLeft(t) : "Просрочка " + TimeLeft(t);
            times[i].Foreground = Ink(o.Delivered.HasValue ? o.OnTime ? "087055" : "bd372e" : t < 150 ? "bd372e" : Blue);
            states[i].Text = o.Status switch
            {
                Stage.Waiting => "Ожидает",
                Stage.Collecting => $"Едет 0{o.AssignedTo}",
                Stage.Delivering => $"В пути · 0{o.AssignedTo}",
                _ => o.OnTime ? "Вовремя" : "Опоздание"
            };
            orders[i].BorderBrush = Ink(i == order ? Blue : "dbe5f1");
            orders[i].Background = Ink(i == order ? "eaf1ff" : "ffffff");
            orders[i].IsEnabled = !controller.Demo && o.Status == Stage.Waiting;
        }
        for (int i = 0; i < 2; i++)
        {
            var r = Game.Fleet[i];
            jobs[i].Text = r.Status + (r.Task?.Status == Stage.Delivering ? $" · Дом {r.Task.House}" : "");
            rovers[i].IsEnabled = !controller.Demo && r.Task == null && !Game.Done;
            rovers[i].BorderBrush = Ink(i == rover ? Blue : "dbe5f1");
            rovers[i].Background = Ink(i == rover ? "eaf1ff" : "ffffff");
        }
        assign.IsEnabled = order >= 0 && rover >= 0 && !controller.Demo;
        if (assign.IsEnabled)
        {
            var o = Game.Orders[order];
            var toShop = Game.Router.Find(Game.Fleet[rover].Node, o.Source);
            var toHome = Game.Router.Find(o.Source, o.Destination);
            selection.Text = $"До выдачи {toShop.Seconds:F0} с  ·  Всего ≈ {toShop.Seconds + toHome.Seconds:F0} с";
        }
        else selection.Text = Game.Done ? $"Завершено 3 из 3   ·   Опозданий {Game.Late}" :
            controller.Demo ? "Демонстрация  ·  Скорость ×5" : Game.Orders.All(o => o.Status != Stage.Waiting) ? "Все заказы назначены" : order < 0 ? "Выберите заказ" : "Выберите свободного ровера";
        status.Text = Game.Done ? $"Смена завершена   ·   Вовремя {Game.Score} из 3   ·   Опозданий {Game.Late}" :
            controller.Paused ? "Пауза   ·   Можно назначать заказы" :
            !controller.Started ? "Время пойдёт после первого назначения" :
            controller.Demo ? "Показ примера   ·   Автоматические назначения ×5" :
            Game.Fleet.All(x => x.Task != null) ? "Оба ровера в пути" : Game.Orders.Any(o => o.Status == Stage.Waiting) ? "Свободный ровер ждёт назначения" : "Последний заказ в пути";
        hint.Text = "Колесо — масштаб   ·   Перетаскивание — обзор   ·   Нажатие на дорогу — прогноз";
        if (scroll.Content == inspector && scene.FocusRoad is { } e && (Game.Log.Count != inspectedCount)) Inspect(e);
    }

    int inspectedCount;
    void Inspect(Road road)
    {
        bool changed = scroll.Content != inspector || road != shown;
        shown = scene.FocusRoad = road;
        inspectedCount = Game.Log.Count;
        var list = inspector.Children;
        list.Clear(); list.Add(back);
        list.Add(Label($"Участок {road.Name}", 21, Navy, true));
        list.Add(Label($"{road.Metres} м   ·   Снежность {road.Snow:P0}", 15, Muted));
        var pred = Game.Model.Predict(road);
        var last = Game.Log.LastOrDefault(x => x.Road == road);
        list.Add(Label(pred.Value is { } value ? $"Прогноз XCSF   {value:F2} с" : "Нет прогноза", 18, Blue, true));
        list.Add(Label(last is null ? "В эту смену замеров ещё нет" : $"Последний замер   {last.Actual:F1} с\nРовер 0{last.Rover}  ·  {last.Tick / 10.0:F1} с от старта\nДо замера   {Format(last.Before)}\nПосле замера   {Format(last.After)}"));
        if (!Forecast.HeldOut(road)) list.Add(Label($"Архивный замер   {Conditions.History(road):F1} с", 14, Muted));
        list.Add(Label(pred.Value == null ? $"Дейкстра берёт резерв\n0,32 с/м × {road.Metres} м = {Router.Reserve(road):F2} с" : "Дейкстра суммирует прогнозы времени по пути.", 14, Muted));
        list.Add(Label($"Совпавшие правила · {pred.Rules.Count}", 17, Navy, true));
        double total = pred.Rules.Sum(x => x.Fitness);
        var snapshots = Game.Model.Rules;
        foreach (var rule in pred.Rules.OrderByDescending(c => c.Fitness))
        {
            var snap = snapshots.Single(x => x.Id == rule.RuleId);
            var box = Pad(Label($"№{rule.RuleId}    {rule.Value:F2} с     Доля {rule.Fitness / total:P1}\nДлина {snap.Lower[0] * 100:F1}–{snap.Upper[0] * 100:F1} м\nСнежность {snap.Lower[1]:P1}–{snap.Upper[1]:P1}", 14), "e6eefb", new(10));
            box.CornerRadius = new(10); list.Add(box);
        }
        scroll.Content = inspector;
        if (changed) scroll.Offset = default;
        scene.InvalidateVisual();
    }
    Road? shown;
    static string Format(double? v) => v.HasValue ? $"{v:F2} с" : "нет прогноза";
}
