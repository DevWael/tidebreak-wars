using Godot;

namespace TidebreakWars.Game;

// When a match is decided there is much to write down: the match itself, its replay, the records, and the work on its film begins. In the moment of victory
// nobody wants to wait for that. So the last blow comes at once, and the rest one thing with each picture after it. Before the table comes, or before anybody
// leaves the match or closes the game, all of it is done.
public partial class Main
{
    private readonly Queue<Action> _rest = [];

    private void Later(Action one) => _rest.Enqueue(one);

    private Action? _thenTable; // without a last scene: the table, as soon as the rest is done

    private string _behind = ""; // the picture behind it, which comes from the disk meanwhile

    private void ShowSoon(Action table, bool won)
    {
        (_thenTable, _behind) = (table, $"res://assets/menu/{(won ? "victory" : "defeat")}.webp"); // no text
        ResourceLoader.LoadThreadedRequest(_behind);
    }

    private void DoOneOfTheRest()
    {
        if (_rest.TryDequeue(out Action? one)) { one(); return; }
        if (_thenTable is not { } table || !_writing.IsCompleted || ResourceLoader.LoadThreadedGetStatus(_behind) == ResourceLoader.ThreadLoadStatus.InProgress) return;
        Resource? held = ResourceLoader.LoadThreadedGet(_behind); // the page finds it
        _thenTable = null;
        DoTheRest();
        table();
        GC.KeepAlive(held);
    }

    private void DoTheRest()
    {
        while (_rest.TryDequeue(out Action? one)) one();
        try { _writing.Wait(); }
        catch (AggregateException problem) { GD.PushError($"The record of the match: {problem.InnerException}"); } // no text
    }

    // The records are a file with every match that was ever played: they are read and written beside the drawing. Until that is done there is no table.
    private Task _writing = Task.CompletedTask;
    private void LaterBeside(Action one) => Later(() => _writing = Beside.Run(one));
}
