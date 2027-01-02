using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// A gold refinery whose truck is lost earns nothing and looks as if it did. The truck stands over it as a sign until there is another one, and a press orders it.
public sealed partial class UnitBars
{
    private readonly List<(Rect2 Box, int Refinery)> _idle = [];

    /// <summary>The signs over own gold refineries without a truck as they stand now, for the self-test.</summary>
    public IReadOnlyList<(Rect2 Box, int Refinery)> Idle => _idle;

    private void PaintIdleGold(Snapshot now)
    {
        _idle.Clear();
        PaintShutGates(now);
        if (Battle.Base is not { } own || Battle.Watching) return;
        IReadOnlyList<UnitType> types = Battle.Match.World.Types.All; // without the upgrades: they too are ordered, offered and waited for
        int missing = -own.Jobs.Count(j => Battle.Match.World.Types[j.Type].Role == Role.GoldTruck);
        for (int i = 0; i < now.Count; i++)
            if (now.Alive[i] && now.Player[i] == Battle.Player) missing += types[now.Type[i]].Role switch { Role.GoldRefinery => 1, Role.GoldTruck => -1, _ => 0 };
        if (missing <= 0) return;
        int truck = own.Offers(Tab.Vehicles).FirstOrDefault(t => Battle.Match.World.Types[t].Role == Role.GoldTruck, -1);
        if (truck < 0) return;
        for (int i = now.Count - 1; i >= 0 && missing > 0; i--)
        {
            if (!now.Alive[i] || now.Player[i] != Battle.Player || types[now.Type[i]].Role != Role.GoldRefinery) continue;
            missing--;
            if (!Hud.Sight.See(now.Place[i] + Vector3.Up * 13, out Vector2 at)) continue;
            at.Y -= 34; // above its name and the bar of its health
            var box = new Rect2(at - Vector2.One * 19, Vector2.One * 38);
            if (!GetViewportRect().Intersects(box) || Hud.IsUnderPanel(box)) continue;
            _idle.Add((box, i));
            Disc(this, at, 19, Bad);
            Disc(this, at, 16.5f, new Color(Dark, 1));
            Icon(this, "truck", at, 24, Bad);
            Button(box, press => { if (press.ButtonIndex == MouseButton.Left) Battle.Build(truck); }, new Tip(types[truck].Name, $"{own.Price[truck]:N0}"));
        }
    }

    /// <summary>The refineries of his side with a truck behind the shut gate, as their signs stand now, for the self-test.</summary>
    public IReadOnlyList<(Rect2 Box, int Refinery)> Shut => _shut;
    private readonly List<(Rect2 Box, int Refinery)> _shut = [];

    /// <summary>A truck with a shield over the refinery: it is not lost, it waits inside until the raider is gone.</summary>
    private void PaintShutGates(Snapshot now)
    {
        _shut.Clear();
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] || now.Housed[i] < 0 || now.Player[i] != Battle.Player || _shut.Exists(s => s.Refinery == now.Housed[i])) continue;
            if (!Hud.Sight.See(now.Place[now.Housed[i]] + Vector3.Up * 13, out Vector2 at)) continue;
            at.Y -= 34;
            var box = new Rect2(at - Vector2.One * 19, Vector2.One * 38);
            if (!GetViewportRect().Intersects(box) || Hud.IsUnderPanel(box)) continue;
            _shut.Add((box, now.Housed[i]));
            Disc(this, at, 19, Sea);
            Disc(this, at, 16.5f, new Color(Dark, 1));
            Icon(this, "truck", at, 24, Ink);
            Disc(this, at + new Vector2(14, 13), 9, new Color(Dark, 1));
            Icon(this, "shield", at + new Vector2(14, 13), 15, Sea);
        }
    }
}
