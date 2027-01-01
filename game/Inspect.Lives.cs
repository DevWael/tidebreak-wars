using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --lives=4: only how a building lives while it stands there: so many pictures from near and as many from the height of play, a second and a half apart. --busy: it works. --loaded=0.9: how far
// a great weapon is loaded. See docs/bases-work.md and tools/base_life.py.
public partial class Inspect
{
    private async Task Lives(UnitType type, int one, Action<float, float, float> see, Action<float> above, float side, int count)
    {
        async Task Rest(float seconds) { int until = World.Tick + Mathf.RoundToInt(seconds * Tide.TicksPerSecond); while (World.Tick < until) await Frame(); }
        if (GetWindow() is { Size.X: > 700 } window) (window.MinSize, window.Size) = (Vector2I.Zero, new Vector2I(640, 360)); // enough, and quick
        bool busy = OS.GetCmdlineUserArgs().Contains("--busy");
        while ((World.Tick - World.Born[one]) / (float)Tide.TicksPerSecond < 28) { _battle.WorksForShow = busy ? one : -1; await Frame(); }
        see(side, 16, 0.86f);
        for (int n = 0; n < count; n++) { await Take($"{type.Id}-near-{n + 1}"); await Rest(1.5f); }
        above(95);
        for (int n = 0; n < 3; n++) await Frame();
        for (int n = 0; n < count; n++) { await Take($"{type.Id}-play-{n + 1}"); await Rest(1.5f); }
        _battle.WorksForShow = -1;
    }

    // --town=6 --with=usa,russia --put=ID,ID,...: a base with these buildings beside the main one, so many pictures from the height of play, then from near beside the lorry. One more unit is made, and comes out.
    private async Task Town(int count)
    {
        string[] sides = Option("with", "usa,russia").Split(',');
        _battle = main.StartMatch(MatchSetup.Bases(3).With(sides[0], sides[1]) with { Map = Option("map", Map.WaddenSea) });
        _battle.HideHud();
        await Frame();
        if (GetWindow() is { Size.X: > 700 } window) (window.MinSize, window.Size) = (Vector2I.Zero, new Vector2I(960, 540));
        int home = Enumerable.Range(0, World.Count).First(i => World.Alive[i] && World.Player[i] == 0 && World.Kind[i] == Mover.Fixed);
        foreach (string id in Option("put", "fusion-plant,fusion-plant,fusion-plant,radar-uplink,war-hangar,barracks,airfield,oil-refinery,gold-refinery,field-hospital,tech-center,missile-silo").Split(','))
        {
            int type = World.Types.Find(id);
            float Far(int c) => new Vector2(World.Map.CentreX(c) - World.X[home], World.Map.CentreY(c) - World.Y[home]).Length() / 1000;
            int cell = Enumerable.Range(0, World.Map.Cells).Where(c => Far(c) is > 24 and < 120).OrderBy(Far).FirstOrDefault(c => World.CanPlace(type, c) && Enumerable.Range(0, World.Count).All(i => !World.Alive[i] || World.Kind[i] != Mover.Fixed
                || Math.Max(Math.Abs(World.X[i] - World.Map.MiddleX(World.Types[type], c)) - World.TypeOf(i).Wide * 1000, Math.Abs(World.Y[i] - World.Map.MiddleY(World.Types[type], c)) - World.TypeOf(i).Deep * 1000) > (World.Types[type].Wide + 4) * 1000), -1);
            if (cell >= 0) World.Add(type, 0, cell, quietly: true); else GD.Print($"town: no room for {id}");
        }
        GetViewport().Disable3D = true;
        if (Option("folk", "") != "") { await Folk(); return; } // Inspect.Crews.cs
        void Over(float high) { _eye = null; _battle.Cameraman = null; _battle.LookFrom(new Vector2(World.X[home], World.Y[home] + 8000) / 1000, high, 0); }
        Over(150);
        LifeView life = _battle.Life!;
        for (int n = 0; n < 1500 && life.Hauling == 0; n++) await Frame();
        GD.Print($"town: {life.Hauling} on the way at {World.Tick}");
        for (int n = 0; n < count; n++) { _fresh = n == 0; await Take($"town-{n + 1}"); await Wait(1); }
        for (int n = 0; n < count; n++)
        {
            if (n == count / 2) for (int k = 0; k < 1500 && life.Unloading == 0; k++) await Frame();
            _eye = (() => life.LorryAt, 26, 0.5f, 0.6f, 40);
            _battle.Cameraman = Hold;
            await Frame(); await Frame();
            _fresh = true;
            await Take($"lorry-{n + 1}");
            await Wait(1.5f);
        }
        GD.Print($"town: wrong {life.LorriesWrong}");
    }
}
