using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Spies on the battlefield: what is told when one robs somebody or is found out, and the footsteps of who comes out of the sea.
public partial class Battle
{
    private readonly List<(Vector3 Place, float Heading, bool Left, double Born)> _steps = [];
    private readonly Vector3[] _lastStep = new Vector3[Snapshot.Capacity];
    private const float StepLasts = 9;
    public const int NoticedAfter = 2 * Tide.TicksPerSecond;
    private const double Later = 2;                 // s until the robbed one notices it
    private readonly List<(Loot What, Vector3 Place, int Amount, double At)> _notices = [];
    private readonly List<(int Id, bool Ours, double Until)> _stolen = [];
    private readonly List<(int Spy, int Finder, double Until)> _finders = [];
    private readonly List<(Loot What, Vector3 From, Vector3 To, int Spy, double Born)> _loot = [];
    private readonly double[] _bows = new double[Snapshot.Capacity];

    /// <summary>Units that have just gone to a thief, so that both see which one it is.</summary>
    public IEnumerable<(int Unit, bool Ours)> JustStolen => _stolen.Select(s => (Unit: Match.World.SlotOf(s.Id), s.Ours)).Where(s => s.Unit >= 0 && Now.Alive[s.Unit]);

    /// <summary>What was stolen flies out of the building into the bag of the thief: its sign, where it is, and how far it is on its way, from 0 to 1.</summary>
    public IEnumerable<(string Sign, Vector3 Place, float Part)> FlyingLoot
    {
        get
        {
            _loot.RemoveAll(l => _clock - l.Born > LootFlies || _clock < l.Born);
            foreach ((Loot what, Vector3 from, Vector3 to, int spy, double born) in _loot)
            {
                float part = (float)((_clock - born) / LootFlies);
                Vector3 end = Match.World.SlotOf(spy) is >= 0 and var he && Now.Alive[he] ? PlaceOf(he) + Vector3.Up * 2 : to;
                yield return (SignOf(what), from.Lerp(end, part * part) + Vector3.Up * (6 * Mathf.Sin(part * Mathf.Pi)), part);
            }
        }
    }
    private const double LootFlies = 1.3;

    /// <summary>He has done it, and nobody claps: so he bows by himself.</summary>
    private bool Bows(int i) => _clock < _bows[i] && _clock > _bows[i] - 3;

    /// <summary>The sign of what somebody has stolen.</summary>
    public static string SignOf(Loot what) => what switch { Loot.Money => "loot-money", Loot.Power => "loot-power", Loot.Map => "loot-map", Loot.Eyes => "eye", Loot.Unit => "loot-unit", _ => "loot-clock" };

    /// <summary>What the pointer promises over an enemy building.</summary>
    public static string PromiseOf(Loot what) => what switch
    {
        Loot.Money => T($"rob it: +{Match.StolenMoney}"),
        Loot.Power => T($"rob it: power out for {Match.DarkTicks / Tide.TicksPerSecond} s"),
        Loot.Map => T($"rob it: small map frozen for {Match.FrozenTicks / Tide.TicksPerSecond} s"),
        Loot.Eyes => T($"rob it: see the base for {Match.EyesTicks / Tide.TicksPerSecond} s"),
        Loot.Unit => T("rob it: the next unit is yours"),
        _ => T("rob it: its clock starts again"),
    };

    private void ReactToSpies(Event happened, Vector3 place)
    {
        switch (happened.Kind)
        {
            case EventKind.Unmasked:
                _sounds.PlayAt("deny", place, rest: 4);
                if (!Watching && happened.Other == Player && Now.Robbery[happened.Unit] <= 0 && WatcherOf(happened.Unit) is >= 0 and var watcher) _finders.Add((Match.World.IdOf(happened.Unit), Match.World.IdOf(watcher), _clock + 4));
                if (!Watching && happened.Other != Player && IsEnemy(happened.Unit) && NearOwn(place)) { Alerts.Add(AlertKind.Spy, place); Hear("base_attacked", "alert"); }
                break;
            case EventKind.Robbed:
                Theft theft = Match.Thefts.FindLast(t => t.Building == Match.World.IdOf(happened.Unit));
                bool ours = !IsEnemyPlayer(happened.Other), mine = Match.World.Player[happened.Unit] == Player;
                _sounds.PlayAt("taken", place);
                Celebrate(theft.What, happened.Unit, ThiefAt(happened.Unit, happened.Other), place);
                if (Watching) break;
                if (ours && theft.What == Loot.Money) Floats.Add((place, $"+{theft.Amount}", _clock));
                if (ours && happened.Other == Player) Announce(Won(theft.What), Look.Good);
                else if (mine) _notices.Add((theft.What, place, theft.Amount, _clock + Later));
                break;
            case EventKind.UnitStolen:
                _effects.Enchant(place + Vector3.Up * 2, 3, holds: true);
                _stolen.Add((Match.World.IdOf(happened.Unit), !IsEnemyPlayer(happened.Other), _clock + 12));
                if (Watching) break;
                if (happened.Other == Player) { Alerts.Add(AlertKind.Spy, place); Announce(T($"{T(Match.World.TypeOf(happened.Unit).Name)}: yours now"), Look.Good); _sounds.PlayAt("arrive", place); }
                break;
        }
        static string Won(Loot what) => what switch
        {
            Loot.Money => T($"Stolen: {Match.StolenMoney}"), Loot.Power => T("Their power is out"), Loot.Map => T("Their small map is frozen"), Loot.Eyes => T("You see their base"),
            Loot.Unit => T("Their next unit here is yours"), _ => T("Their big weapon starts again"),
        };
    }

    /// <summary>What is seen at the door in the moment of a theft.</summary>
    private void Celebrate(Loot what, int building, int spy, Vector3 place)
    {
        Vector3 over = place + Vector3.Up * (3 + Match.World.TypeOf(building).Wide * 0.5f);
        if (spy >= 0 && (Watching || !IsEnemyPlayer(Match.World.Player[spy]))) _loot.Add((what, over, PlaceOf(spy) + Vector3.Up * 2, Match.World.IdOf(spy), _clock));
        if (spy >= 0 && Match.World.TypeOf(spy).ComesBack) _bows[spy] = _clock + 1.8;
        else if (spy >= 0) _effects.Splash(place + (PlaceOf(spy) - place) * 0.9f, 0.8f); // only a puddle is left
        switch (what)
        {
            case Loot.Money: for (int n = 0; n < 4; n++) _effects.Promote(place + new Vector3(n % 2 * 4 - 2, 1, n / 2 * 4 - 2), 3); break;
            case Loot.Power:
                // The light goes out in one building after the other.
                for (int i = 0; i < Now.Count; i++)
                    if (Now.Alive[i] && Now.Kind[i] == Mover.Fixed && Now.Player[i] == Now.Player[building]) { Vector3 at = Now.Place[i] + Vector3.Up * (2 + Match.World.TypeOf(i).Wide * 0.5f); _effects.Held(at, 5, new Color(0.6f, 0.85f, 1)); _effects.Vapour(at); }
                break;
            case Loot.Eyes: _effects.Photo(over, 26); break;
            case Loot.Map: _effects.Shock(over, 9, new Color(0.6f, 0.9f, 1)); break;
            case Loot.Unit: _effects.Enchant(over, 5, holds: true); break;
            default: _effects.Shimmer(over, 6, gone: true); break;
        }
    }

    /// <summary>The spy at the door of a building, also one who is gone since this tick.</summary>
    private int ThiefAt(int building, int thief)
    {
        World world = Match.World;
        int best = -1;
        for (int i = 0; i < world.Count; i++)
            if (world.TypeOf(i).Robs && world.Player[i] == thief && world.DistanceBetween(i, building) < 60_000L * 60_000 && (best < 0 || world.DistanceBetween(i, building) < world.DistanceBetween(best, building))) best = i;
        return best;
    }

    /// <summary>The robbed one hears of it a little later. In every frame.</summary>
    private void NoticeThefts()
    {
        _stolen.RemoveAll(s => _clock > s.Until);
        for (int n = _notices.Count - 1; n >= 0; n--)
        {
            (Loot what, Vector3 place, int amount, double at) = _notices[n];
            if (_clock < at) continue;
            _notices.RemoveAt(n);
            if (what == Loot.Money) Floats.Add((place, $"-{amount}", _clock));
            Announce(Lost(what), Look.Danger);
            Alerts.Add(AlertKind.Spy, place);
            _sounds.Play("alert");
        }
        static string Lost(Loot what) => what switch
        {
            Loot.Money => T($"A spy took {Match.StolenMoney}"), Loot.Power => T("A spy cut your power"), Loot.Map => T("A spy froze your small map"), Loot.Eyes => T("A spy sees your base"),
            Loot.Unit => T("A spy gets the next unit here"), _ => T("A spy set your big weapon back"),
        };
    }

    private bool IsEnemyPlayer(int player) => Match.World.SideOf(player) != Side;

    /// <summary>From how far somebody in sight sees through a mask, in m, or 0.</summary>
    private float WatchesWithin(int i)
    {
        UnitType type = Match.World.Types[Now.Type[i]];
        return !Now.Alive[i] || Now.Team[i] == Side || Now.Asleep[i] || Now.Unpowered[i] ? 0 : type.Role == Role.Scout ? World.ScoutSeesThrough / 1000f : type.IsBuilding && type.Damage > 0 && !type.IsOfPlace ? World.TurretSeesThrough / 1000f : 0;
    }

    /// <summary>The nearest of those in sight who has found him, or -1.</summary>
    private int WatcherOf(int spy)
    {
        int best = -1;
        for (int i = 0; i < Now.Count; i++)
            if (WatchesWithin(i) is > 0 and var reach && Now.Place[i].DistanceTo(Now.Place[spy]) is var far && far < reach + 6 && (best < 0 || far < Now.Place[best].DistanceTo(Now.Place[spy]))) best = i;
        // Nobody of those: he has stood too long beside a building, and its people look out of the window.
        if (best < 0 && !Now.Moving[spy])
            for (int i = 0; i < Now.Count; i++)
                if (Now.Alive[i] && Now.Team[i] != Side && Now.Kind[i] == Mover.Fixed && Now.Place[i].DistanceTo(Now.Place[spy]) is var far && far < World.LoiterReach / 1000f + Match.World.Types[Now.Type[i]].Reach / 1000f
                    && (best < 0 || far < Now.Place[best].DistanceTo(Now.Place[spy]))) best = i;
        return best;
    }

    /// <summary>Whoever leads a spy sees how far those look who would find him.</summary>
    private void DrawWatchers(float level)
    {
        if (Watching) return;
        // Whoever looks at him, and whoever has just found him: a line on the ground from the one to the other.
        for (int i = 0; i < Now.Count; i++)
            if (Now.LookedAt[i] > 0 && Now.Player[i] == Player && WatcherOf(i) is >= 0 and var eye) Glance(eye, i, Now.LookedAt[i]);
        _finders.RemoveAll(f => _clock > f.Until);
        foreach ((int found, int finder, _) in _finders)
            if (Match.World.SlotOf(found) is >= 0 and var him && Match.World.SlotOf(finder) is >= 0 and var by && Now.Alive[him] && Now.Alive[by]) Glance(by, him, 1);
        int spy = -1;
        foreach (int i in Selected) if (i < Now.Count && Now.Alive[i] && Now.Spies[i] != SpyLook.None) { spy = i; break; }
        if (spy < 0) return;
        for (int i = 0; i < Now.Count; i++)
            if (WatchesWithin(i) is > 0 and var reach && Now.Place[i].DistanceTo(Now.Place[spy]) < 110) Dots(PlaceOf(i), level, reach, new Color(1, 0.3f, 0.2f, 0.75f));
    }

    /// <summary>The look of somebody runs over the ground towards a spy, and arrives when he is found.</summary>
    private void Glance(int from, int to, float part)
    {
        Vector3 a = PlaceOf(from), b = PlaceOf(to);
        float far = new Vector2(b.X - a.X, b.Z - a.Z).Length();
        for (float along = 3; along < far * part; along += 1.3f)
        {
            Vector3 at = a.Lerp(b, along / Math.Max(1, far));
            Ring(new Vector3(at.X, HeightAt(at.X, at.Z) + 0.6f, at.Z), Vector3.Up, 0.5f, 0.6f, new Color(1, 0.25f, 0.15f, part >= 1 ? 0.95f : 0.7f));
        }
    }

    /// <summary>Whether a place is beside an own building.</summary>
    private bool NearOwn(Vector3 place)
    {
        for (int i = 0; i < Now.Count; i++) if (Now.Alive[i] && Now.Kind[i] == Mover.Fixed && Now.Team[i] == Side && Now.Place[i].DistanceTo(place) < 70) return true;
        return false;
    }

    /// <summary>Whoever comes out of the sea leaves dark wet steps, also with a mask. Call it for each in sight, in every frame.</summary>
    private void DrawSpy(int i, Vector3 place, float heading)
    {
        if (!Now.Wet[i] || _lastStep[i].DistanceTo(place) < 1.1f) return;
        _lastStep[i] = place;
        if (_steps.Count < 300) _steps.Add((place, heading, _steps.Count % 2 == 0, _clock));
    }

    private void DrawSteps(float level)
    {
        DrawWatchers(level);
        NoticeThefts();
        _steps.RemoveAll(s => _clock - s.Born > StepLasts || _clock < s.Born);
        foreach ((Vector3 at, float heading, bool left, double born) in _steps)
        {
            Vector3 aside = new Vector3(Mathf.Cos(heading), 0, -Mathf.Sin(heading)) * (left ? 0.55f : -0.55f);
            Ring(at + aside + Vector3.Up * 0.12f, Vector3.Up, 0.55f, 0.5f, new Color(0.03f, 0.10f, 0.14f, 0.85f * (1 - (float)(_clock - born) / StepLasts)));
        }
    }
}
