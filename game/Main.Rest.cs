namespace TidebreakWars.Game;

// When a match is decided there is much to write down: the match itself, its replay, the records, and the work on its film begins. In the moment of victory
// nobody wants to wait for that. So the last blow comes at once, and the rest one thing with each picture after it. Before the table comes, or before anybody
// leaves the match or closes the game, all of it is done.
public partial class Main
{
    private readonly Queue<Action> _rest = [];

    private void Later(Action one) => _rest.Enqueue(one);

    private Action? _thenTable; // without a last scene: the table, as soon as the rest is done

    private void DoOneOfTheRest()
    {
        if (_rest.TryDequeue(out Action? one)) { one(); return; }
        if (_thenTable is not { } table) return;
        _thenTable = null;
        table();
    }

    private void DoTheRest() { while (_rest.TryDequeue(out Action? one)) one(); }
}
