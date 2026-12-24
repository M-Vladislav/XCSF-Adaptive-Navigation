using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Xcsf.Navigation;

namespace Xcsf.Navigation.Desktop;

public sealed partial class LabWindow
{
    async Task Capture(string dir)
    {
        Directory.CreateDirectory(dir);
        var log = new List<string>();
        void Check(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException(name);
            log.Add("OK  " + name);
        }
        void Click(Button b)
        {
            if (!b.IsEnabled) throw new InvalidOperationException("Недоступная команда " + b.Content);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        async Task Shot(string name)
        {
            await Task.Delay(180);
            var view = (Control)Content!;
            using var image = new RenderTargetBitmap(new PixelSize((int)view.Bounds.Width * 2, (int)view.Bounds.Height * 2), new Vector(192, 192));
            image.Render(view); image.Save(Path.Combine(dir, name + ".png"));
        }
        await Task.Delay(400);
        await Shot("initial");
        Click(locateSecond); await Shot("rover");
        Check(scene.Zoom > 4 && !scene.Top, "Приближение камеры к роверу");
        scene.Plaza(); Click(labels);
        await Shot("plaza");
        scene.Rotate(Math.PI / 6); await Shot("rotate");
        var test = Game.City.Between(7, 14);
        Check(scene.SelectAt(scene.Center(test)) && scene.FocusRoad == test, "Определение участка при повороте камеры");
        Click(back);
        scene.Home(); Click(labels); Refresh();
        var frames = scene.Frames;
        await Task.Delay(1050);
        Check(scene.Frames - frames > 5 && Game.Tick == 0, "Транспорт до первого назначения при неподвижных часах");
        log.Add($"За 1,05 с отрисовано кадров: {scene.Frames - frames}");

        Click(orders[0]); Click(rovers[1]);
        await Shot("start");
        Click(assign); Click(pause);
        int t = Game.Tick; await Task.Delay(250);
        Check(controller.Paused && Game.Tick == t && !rovers[1].IsEnabled, "Пауза и блокировка занятого ровера");
        Click(orders[1]); Click(rovers[0]); Click(assign);
        Check(Game.Fleet.All(r => r.Task != null), "Два назначения через карточки");
        await Shot("manual");
        scene.Rotate(-Math.PI / 6); await Shot("angle"); scene.Home();
        Click(view); Click(plus);
        var unknown = Game.City.Between(28, 29);
        Check(scene.SelectAt(scene.Center(unknown)) && scene.FocusRoad == unknown, "Выбор участка в другой проекции");
        Check(inspector.GetVisualDescendants().OfType<TextBlock>().Any(x => x.Text == "Нет прогноза"), "Нет прогноза в инспекторе");
        Click(minus); await Shot("reserve");
        Click(back); Click(reset);
        Check(Game.Tick == 0 && Game.Score == 0 && Game.Log.Count == 0 && Game.Fleet.All(x => x.Task == null), "Сброс");
        Click(example);
        var limit = DateTime.UtcNow.AddSeconds(70);
        async Task Wait(int tick)
        {
            while (Game.Tick < tick && !Game.Done)
            {
                if (DateTime.UtcNow > limit) throw new TimeoutException();
                await Task.Delay(35);
            }
        }
        await Wait(143); await Shot("routes");
        scene.Plaza(); await Shot("detail"); scene.Home();
        await Wait(615); Click(pause);
        var edge = Game.City.Between(7, 14);
        Check(scene.SelectAt(scene.Center(edge)) && scene.FocusRoad == edge && Game.Log.Any(x => x.Road == edge), "Выбор пройденного участка с замером");
        await Shot("rules"); Click(back); Click(pause);
        await Wait(3000);
        Check(Game.Done && Game.Score == 3 && Game.Tick == 1181, "Демонстрация от старта до завершения, 118,1 с");
        await Shot("finish");
        Width = MinWidth; Height = MinHeight;
        Click(reset); await Shot("compact");
        File.WriteAllLines(Path.Combine(dir, "window.txt"), log);
    }
}
