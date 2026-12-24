namespace Xcsf.Navigation;

public sealed class Dispatcher
{
    public Shift Game { get; private set; } = new();
    public bool Paused { get; private set; }
    public bool Started { get; private set; }
    public bool Demo { get; private set; }
    public void Reset(bool example = false)
    {
        Game = new();
        Started = Demo = example;
        Paused = false;
        if (example)
        {
            Game.Assign(0, 1);
            Game.Assign(1, 0);
        }
    }
    public void Pause()
    {
        if (Started && !Game.Done) Paused = !Paused;
    }
    public bool Assign(int order, int rover)
    {
        if (Demo || !Game.Assign(order, rover)) return false;
        Started = true;
        return true;
    }
    // Деморежим повторяет фиксированный план 211. Модель не принимает решений за игрока.
    public void Step()
    {
        if (!Started || Paused || Game.Done) return;
        Game.Advance();
        if (Demo && Game.Orders[2].Status == Stage.Waiting && Game.Fleet[0].Task == null)
            Game.Assign(2, 0);
    }
}
