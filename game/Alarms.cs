using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>All that can call the player, the gravest first: what can cost the match, then what costs units, then what only slows him down. This is the one place for it: docs/interface.md.</summary>
public enum AlarmKind { Strike, WeaponReady, Harbour, Base, Weapon, Sea, Wild, Attack, Turn, Power, Money, Weather }

/// <param name="Of">Which of several: the weapon, see <see cref="Alarms.WeaponOf"/>.</param>
public readonly record struct Alarm(AlarmKind Kind, int Of = 0);

/// <summary>One alarm at a time. Of all that call only the first has colour and moves. The others stand still and grey, can be read and pressed, and come up when the first is over.</summary>
public sealed class Alarms(Hud hud)
{
    /// <summary>For so many seconds an attack is news. When it goes on after that, the next alarm has its turn.</summary>
    public const double Fresh = 7;
    private const int Soon = 60 * Tide.TicksPerSecond;

    /// <summary>All that call now, the first in rank first.</summary>
    public IReadOnlyList<Alarm> Calls => _calls;
    private readonly List<Alarm> _calls = [];
    private double _next = -1;

    /// <summary>For the self-test: what the parts of the screen have painted with colour since somebody emptied it, and all that they have painted.</summary>
    public HashSet<Alarm> Lit { get; } = [];
    public HashSet<Alarm> Asked { get; } = [];

    /// <summary>Whether this one has colour and may move now. The parts of the screen ask it while they paint.</summary>
    public bool Lights(AlarmKind kind, int of = 0)
    {
        var alarm = new Alarm(kind, of);
        if (_calls.Contains(alarm)) Asked.Add(alarm);
        bool first = _calls.Count > 0 && _calls[0] == alarm;
        if (first) Lit.Add(alarm);
        return first;
    }

    public static int WeaponOf(int player, int type) => player * 1000 + type;

    /// <summary>What a piece of news counts as, or nothing when it is good.</summary>
    public static AlarmKind? KindOf(Alert alert) => alert.Good ? null : alert.Kind switch
    {
        AlertKind.Strike => AlarmKind.Strike,
        AlertKind.EnemyPower or AlertKind.BaseAttacked or AlertKind.BuildingLost or AlertKind.Capturing or AlertKind.Hacked or AlertKind.Spy => AlarmKind.Base,
        AlertKind.Harbour => AlarmKind.Harbour,
        AlertKind.TideRisk => AlarmKind.Sea,
        AlertKind.NoPower => AlarmKind.Power,
        AlertKind.NoMoney => AlarmKind.Money,
        _ => AlarmKind.Attack,
    };

    /// <summary>The weapons that stand at the end of the clock: the own one first, then who is ready first. The one that calls is not among them: it stands in the clock itself.</summary>
    public IReadOnlyList<(PowerState Power, int Type)> Weapons => _weapons;
    private readonly List<(PowerState Power, int Type)> _weapons = [];
    /// <summary>The weapon that calls first of all, or nothing.</summary>
    public (PowerState Power, int Type)? Weapon { get; private set; }
    /// <summary>How many of them have room beside the clock. The last one says how many more there are.</summary>
    public int Columns { get; private set; }

    private void SortWeapons(Snapshot now)
    {
        _weapons.Clear();
        Weapon = null;
        foreach (PowerState power in now.Powers)
            foreach (int type in power.Types)
                if (_calls.Count > 0 && _calls[0].Kind is AlarmKind.Weapon or AlarmKind.WeaponReady && _calls[0].Of == WeaponOf(power.Player, type)) Weapon = (power, type);
                else _weapons.Add((power, type));
        if (_weapons.Count == 0) { Columns = 0; return; }
        bool Own(PowerState power) => power.Player == Battle.Player && hud.Battle.Replay == null;
        _weapons.Sort((a, b) => Own(a.Power) != Own(b.Power) ? Own(a.Power) ? -1 : 1 : a.Power.Left.CompareTo(b.Power.Left));
        World world = hud.Battle.Match.World;
        int signs = (world.Day.Choice != DayChoice.Day ? 1 : 0) + (world.Sky.Known(now.Tick).Kind != WeatherKind.Clear ? 1 : 0) + (hud.Battle.Upheaval != null ? 1 : 0);
        float room = hud.MapFrame.Position.X - (hud.Battle.HasHelpers ? 62 : 0) - hud.Part<TideClock>().Main.End.X - signs * 108;
        Columns = Math.Min(_weapons.Count, Math.Clamp((int)(room / TideClock.Column), 1, 3));
    }

    public void Refresh(Snapshot now)
    {
        if (hud.Clock < _next && hud.Clock >= _next - 1) return;
        _next = hud.Clock + 0.1;
        _calls.Clear();
        Battle battle = hud.Battle;
        if (now.Winner >= 0) { SortWeapons(now); return; }
        foreach (StrikeState strike in now.Strikes) if (strike.Done == 0) { Call(AlarmKind.Strike); break; }
        foreach (PowerState power in now.Powers)
            if (power.Team != Sides.Own && !power.Held && power.Left < Soon)
                foreach (int type in power.Types) Call(power.Left == 0 ? AlarmKind.WeaponReady : AlarmKind.Weapon, WeaponOf(power.Player, type));
        if (now.Harbour is { Holder: >= 0 and var holder } harbour && holder != Sides.Own && harbour.Held[holder] >= Harbour.Goal * 9 / 10) Call(AlarmKind.Harbour);
        if (battle.Upheaval is { } wild && now.Tick < wild.From) Call(AlarmKind.Wild);
        if (battle.Match.World.Sky.Known(now.Tick) is { Kind: not WeatherKind.Clear } spell && now.Tick < spell.From && spell.From - now.Tick < 10 * Tide.TicksPerSecond) Call(AlarmKind.Weather);
        TideClock clock = hud.Part<TideClock>();
        if (clock.Threatens(now) > 0) Call(AlarmKind.Sea);
        else if (clock.TurnsSoon(now)) Call(AlarmKind.Turn);
        if (battle.Replay == null && !battle.LooksOn)
        {
            // As long as somebody shoots at the main building, or one building falls after the other, nothing else is as grave: without them the match is lost.
            if (battle.Alerts.BaseHit is { } hit && battle.Alerts.IsGrave(hit)) Call(AlarmKind.Base);
            foreach (Alert alert in battle.Alerts.Newest)
                if (battle.Alerts.Clock - alert.Born < Fresh && KindOf(alert) is AlarmKind.Base or AlarmKind.Attack or AlarmKind.Harbour) Call(KindOf(alert)!.Value);
            if (battle.Base is { } own)
            {
                if (own.LowPower) Call(AlarmKind.Power);
                if (!own.Unlimited && Stopped(own)) Call(AlarmKind.Money);
            }
        }
        _calls.Sort((a, b) => a.Kind != b.Kind ? a.Kind.CompareTo(b.Kind) : a.Of.CompareTo(b.Of));
        // What is hit where the player looks shows nothing in the clock. Then the weapon keeps its red, or nobody would see its last minute.
        if (_calls.Count > 0 && _calls[0].Kind == AlarmKind.Base && _calls.FindIndex(c => c.Kind == AlarmKind.Weapon) is > 0 and var at
            && (battle.Alerts.BaseHit is not { } seen || battle.OnScreen(seen.OwnPlace) && !(battle.Base is { } base_ && seen.OwnType == base_.Command)))
        {
            Alarm weapon = _calls[at];
            _calls.RemoveAt(at);
            _calls.Insert(0, weapon);
        }
        SortWeapons(now);

        void Call(AlarmKind kind, int of = 0) { if (!_calls.Contains(new Alarm(kind, of))) _calls.Add(new Alarm(kind, of)); }
    }

    private static bool Stopped(BaseView own) { foreach (JobView job in own.Jobs) if (job.State == JobState.NoMoney) return true; return false; }

    /// <summary>The red of an alarm, darker and lighter in turn.</summary>
    public Color Red => hud.Clock % 1 < 0.5 ? Look.Bad : Look.Danger;
    public float Beat => 0.5f + 0.5f * Mathf.Sin((float)hud.Clock * 6);
}

/// <summary>The steel under the small map, money, power and the build menu: one piece along the right edge, which ends below the last picture.</summary>
public sealed partial class SteelConsole(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.1;
    public const float Wide = 344;

    protected override void Paint(Snapshot now)
    {
        float left = Hud.MapFrame.Position.X, right = Size.X + 8, foot = Hud.MapFrame.End.Y, cut = Slab.Cut;
        if (Battle.Base == null || Battle.Replay != null || Battle.OnlyWatches) { Slab.Paint(this, [new(left, -8), new(right, -8), new(right, foot), new(left + cut, foot), new(left, foot - cut)]); return; }
        Rect2 money = Hud.Part<ResourcePanel>().Frame;
        foot = Math.Max(Hud.Part<BuildMenu>().Foot, money.End.Y + 80); // the menu is painted later than the first steel
        // A wide map with the bar of the power may need a little more than the cards: then the steel steps back below it.
        float step = money.Position.X - left, under = left + step;
        Slab.Paint(this, step < 1 ? [new(left, -8), new(right, -8), new(right, foot), new(left + cut, foot), new(left, foot - cut)]
            : [new(left, -8), new(right, -8), new(right, foot), new(under + cut, foot), new(under, foot - cut), new(under, money.Position.Y + step), new(left, money.Position.Y)]);
        foreach (float y in (ReadOnlySpan<float>)[money.Position.Y, money.End.Y]) Slab.Line(this, new Vector2(money.Position.X + 8, y), new Vector2(money.End.X - 8, y));
    }
}
