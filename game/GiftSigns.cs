using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The first seconds of a battle of the war: over everything that a region gave stands which region it was. A turret that is
/// there from the start looks like any other, and nobody would know what he has won his regions for. Match.Aids.cs gives the things.
/// </summary>
public sealed partial class GiftSigns(Hud hud) : HudPart(hud)
{
    private const float Lasts = 40, Fades = 4, High = 44;

    /// <summary>What stands there, for the self-test: the kind of the gift and the words.</summary>
    internal IReadOnlyDictionary<Aid, string> Said => _said;
    private readonly Dictionary<Aid, string> _said = [];
    private readonly List<Rect2> _boxes = [];
    private (Aid Aid, string Names)[]? _gifts;

    protected override void Paint(Snapshot now)
    {
        _said.Clear();
        _boxes.Clear();
        MatchSetup setup = Battle.Match.Setup;
        float left = Lasts - now.Tick / (float)Tide.TicksPerSecond;
        if (left <= 0 || setup.War == 0 || Battle.Replay != null || Battle.HudHidden || setup.Players[Battle.Player].Aids is not { Length: > 0 } aids) return;
        _gifts ??= [.. aids.Distinct().Select(aid => (aid, RegionsWith(aid, setup.War)))];
        foreach ((Aid aid, string names) in _gifts)
            if (Newest(now, aid) is >= 0 and var thing) Sign(now.Place[thing], aid, names, Math.Min(1, left / Fades));
    }

    /// <summary>The regions that gave it. With friends each has his part of all of them, so then it says only what it is.</summary>
    private string RegionsWith(Aid aid, int mark) => Conquests.Current is not { } war || !war.HasMark(mark) || Battle.Together != null ? ""
        : string.Join(T(", ", "list"), Coast.Regions.Where(r => r.Aid == aid && war.Posts[r.Number].Owner == War.Player).Take(Match.MostAids).Select(r => T(r.Name)));

    /// <summary>The gifts come after all that everybody starts with, so it is the last one of its kind.</summary>
    private int Newest(Snapshot now, Aid aid)
    {
        for (int i = now.Count - 1; i >= 0; i--)
        {
            if (!now.Alive[i] || now.Player[i] != Battle.Player || now.Within[i] >= 0) continue;
            UnitType type = Battle.Match.World.Types[now.Type[i]];
            if (aid switch { Aid.Ship => type.Mover == Mover.Ship, Aid.Money => type.Role == Role.Command, Aid.Walls => type.Role is Role.Turret or Role.AntiAir, Aid.Sight => type.Role == Role.Tech, Aid.Aircraft => type.Role == Role.Airfield, _ => type.Role == Role.Tank }) return i;
        }
        return -1;
    }

    private void Sign(Vector3 foot, Aid aid, string names, float strength)
    {
        if (!Hud.Sight.See(foot + Vector3.Up * 16, out Vector2 at) || !Hud.Sight.See(foot + Vector3.Up * 2, out Vector2 ground) || !new Rect2(Vector2.Zero, Size).HasPoint(ground)) return;
        string gift = CoastScreen.NameOf(aid), name = names == "" ? gift : names, about = names == "" ? "" : gift;
        float wide = Math.Max(Wide(name, Kit.Small, Strong), Wide(about, Kit.Mark)) + 56;
        var box = new Rect2(at.X - wide / 2, at.Y - High, wide, High);
        for (int n = 0; n < 6 && _boxes.Any(b => b.Grow(4).Intersects(box)); n++) box.Position -= new Vector2(0, High + 6);
        if (Hud.IsUnderPanel(box)) return;
        _boxes.Add(box);
        _said[aid] = $"{name}. {about}";
        DrawLine(new Vector2(box.GetCenter().X, box.End.Y), ground, new Color(Gold, 0.6f * strength), 2, true);
        Part(this, box, new Color(Dark, 0.84f * strength), new Color(Gold, 0.8f * strength), 1.4f);
        Icon(this, CoastSigns.IconOf(aid), box.Position + new Vector2(24, High / 2), 26, new Color(Gold, strength));
        Plain(this, box.Position + new Vector2(46, about == "" ? 28 : 19), name, Kit.Small, new Color(Ink, strength), font: Strong);
        Plain(this, box.Position + new Vector2(46, 36), about, Kit.Mark, new Color(Kit.Quiet, strength));
    }
}
