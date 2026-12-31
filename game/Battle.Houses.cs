using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Soldiers in houses: what a click on a house does, and how it looks when somebody goes in, when it burns and when it falls.
public partial class Battle
{
    private bool[] _houseFell = [];             // those that are drawn as ruins
    private readonly HashSet<int> _threatened = []; // somebody has shot at them
    private double[] _houseShakes = [];         // when each was hit last or somebody went in: its sign jumps
    private const float RoofHigh = 6.5f;
    private const int StormReach = 70_000;      // who reaches further shoots at a house and does not go in

    /// <summary>When something last happened at a house.</summary>
    public double HouseNews(int house) => house < _houseShakes.Length ? _houseShakes[house] : -10;

    /// <summary>The middle of a house, on its roof.</summary>
    public Vector3 RoofOf(int number)
    {
        House house = Map.Houses[number];
        // A wall can go around a yard, and its middle is in the air.
        int spot = house.IsWall ? house.Windows.MinBy(w => (long)(Map.CentreX(w) - house.X) * (Map.CentreX(w) - house.X) + (long)(Map.CentreY(w) - house.Y) * (Map.CentreY(w) - house.Y)) : -1;
        return new Vector3((spot < 0 ? house.X : Map.CentreX(spot)) / 1000f, Snapshot.OnGround(Map, house.Windows[0]).Y + (Now.Houses.Length > number && Now.Houses[number].Ruin ? 1.5f : RoofHigh), (spot < 0 ? house.Y : Map.CentreY(spot)) / 1000f);
    }

    /// <summary>The house under a point of the screen, or -1. Its roof stands in front of the ground behind it.</summary>
    public int HouseUnder(Vector2 screen)
    {
        if (Map.Houses.Length == 0) return -1;
        Vector3 from = Camera.ProjectRayOrigin(screen), way = Camera.ProjectRayNormal(screen);
        if (way.Y >= -0.01f || GroundUnder(screen) is not { } ground) return -1;
        for (float up = RoofHigh; up >= 0; up -= 1.3f)
        {
            Vector3 at = ground + way * (up / way.Y);
            int cell = Map.CellAt((int)(at.X * 1000), (int)(at.Z * 1000));
            if (Map.HouseAt(cell) is >= 0 and var house && Now.Knows(cell)) return house;
        }
        return -1;
    }

    /// <summary>Somebody at a window of the house under the mouse, or -1.</summary>
    private int InsideAt(Vector2 screen, Func<int, bool>? wanted)
    {
        if (Now.Houses.Length == 0 || HouseUnder(screen) is not (>= 0 and var house) || Now.Houses[house] is { Ours: 0, Foes: 0 }) return -1;
        int best = -1;
        for (int i = 0; i < Now.Count; i++) if (Now.Alive[i] && Now.Within[i] == house && (wanted == null || wanted(Now.Team[i])) && (best < 0 || Now.Player[i] == Player && Now.Player[best] != Player)) best = i;
        return best;
    }

    /// <summary>Of the selected units those who would go into a house: all soldiers, but against enemies not those who burn it or reach far.</summary>
    private int[] Entering(int house) => [.. Selected.Where(i => World.FitsInside(Match.World.Types[Now.Type[i]]) && (Now.Houses[house].Foes == 0 || Now.Within[i] == house || Storms(Match.World.Types[Now.Type[i]]))).Order()];
    private static bool Storms(UnitType type) => type.Damage > 0 && type.Range < StormReach && !type.Guns.Any(g => g.Flushes || g.DamageType == DamageType.Fire);

    /// <summary>The house at the mouse for which the selected units have a use, or -1.</summary>
    private int HouseForOrder => PointerOnScreen || Selected.Count == 0 || Now.Houses.Length == 0 || HouseUnder(GetViewport().GetMousePosition()) is not (>= 0 and var house) || Entering(house).Length == 0 ? -1 : house;

    private (OrderKind Kind, int Cell)? HouseIntent() => HouseForOrder is >= 0 and var house && (HoverUnit < 0 || Now.Within[HoverUnit] == house) ? (OrderKind.Enter, WindowAt(house, Pointer)) : null;

    /// <summary>The window nearest to the mouse.</summary>
    private int WindowAt(int house, Vector3? at) => at is { } spot ? Map.Houses[house].Windows.MinBy(w => GroundOf(w).DistanceSquaredTo(spot)) : Map.Houses[house].Windows[0];

    /// <summary>What a click would do, in a few words, for the line beside the mouse.</summary>
    public (string Text, bool Can)? HouseAdvice()
    {
        if (Pending != null || HouseForOrder is not (>= 0 and var number) || HoverUnit >= 0 && Now.Within[HoverUnit] != number) return null;
        HouseView house = Now.Houses[number];
        int[] men = Entering(number);
        if (house.Ruin) return (T("Destroyed"), false);
        if (house.Burns) return (T("It burns. Wait"), false);
        if (house.Foes > 0) return (T($"Storm it: {men.Length} against {house.Foes}"), true);
        if (men.All(i => Now.Within[i] == number)) return null; // they are there
        return house.Room == 0 ? (T("Full", "house"), false) : (T($"Go in: room for {house.Room}"), true);
    }

    /// <summary>A right-click on a house. Soldiers go in, everybody else shoots at who is inside or goes beside it.</summary>
    private bool OrderAtHouse(Vector2 screen, int enemy, bool queue)
    {
        if (Now.Houses.Length == 0 || HouseUnder(screen) is not (>= 0 and var house) || enemy >= 0 && Now.Within[enemy] != house || Now.Houses[house].Ruin) return false;
        int[] men = Entering(house), others = [.. Selected.Except(men).Where(i => Now.Kind[i] != Mover.Fixed).Order()];
        if (men.Length == 0) return false;
        if (Now.Houses[house].Burns && enemy < 0) { _sounds.Play("deny"); return true; }
        int cell = WindowAt(house, GroundUnder(screen));
        Submit(new Command(Player, OrderKind.Enter, cell, -1, men, Queue: queue || Planning));
        if (others.Length > 0) Submit(enemy >= 0 ? new Command(Player, OrderKind.Attack, CellAt(Now.Place[enemy]), enemy, others, Queue: queue || Planning) : new Command(Player, OrderKind.Move, cell, -1, others, Queue: queue || Planning));
        Mark(RoofOf(house) + Vector3.Up * 0.3f, enemy >= 0 ? new Color("ff6a50") : new Color("8ff0a8"));
        return true;
    }

    /// <summary>Flames on those that burn, smoke on those that are nearly down, and ruins where one has fallen.</summary>
    private readonly Queue<Landscape.Thing> _toCut = []; // the parts of houses that somebody shoots at. One with each picture: a whole house was a stop of 13 to 40 ms

    private void DrawHouses(float delta)
    {
        if (Now.Houses.Length == 0) return;
        if (_toCut.TryDequeue(out Landscape.Thing part)) LookOf(part);
        if (_houseFell.Length != Now.Houses.Length) (_houseFell, _houseShakes) = (new bool[Now.Houses.Length], [.. Enumerable.Repeat(-10.0, Now.Houses.Length)]);
        for (int n = 0; n < Now.Houses.Length; n++)
        {
            HouseView house = Now.Houses[n];
            if (house.Left < 0.92f && !house.Ruin && _threatened.Add(n)) foreach (Landscape.Thing thing in ThingsOf(n)) _toCut.Enqueue(thing);
            if (house.Ruin && !_houseFell[n]) { _houseFell[n] = true; _terrain.Scenery?.Fall(Map, n); }
            WoundHouse(n, house, delta);
            if (!house.Burns && (house.Left > 0.6f || _houseHoles.ContainsKey((n, 0))) || house.Ruin) continue;
            int[] windows = Map.Houses[n].Windows;
            if (house.Burns) _effects.Burn(RoofOf(n) + new Vector3(2.5f * Mathf.Sin((float)_clock * 3), 0, 2.5f * Mathf.Cos((float)_clock * 2.3f)), 1, delta * 2);
            for (int w = 0; w < windows.Length; w += house.Burns ? 1 : 2)
                _effects.Burn(Snapshot.OnGround(Map, windows[w]) + Vector3.Up * (house.Burns ? 5.5f : 6.5f), house.Burns ? 0.9f : 0.75f - house.Left, delta);
        }
    }

    private void ReactToHouse(Event happened, Vector3 place)
    {
        int number = happened.Kind is EventKind.WentIn or EventKind.Stormed ? happened.Other : happened.Unit;
        if (number < _houseShakes.Length) _houseShakes[number] = _clock;
        Vector3 at = RoofOf(number);
        switch (happened.Kind)
        {
            case EventKind.WentIn: if (!IsEnemy(happened.Unit)) _sounds.PlayAt("lock", at, softer: 9); break;
            case EventKind.Stormed: _effects.Burst(at - Vector3.Up * 2); _sounds.PlayAt("capture", at); break;
            case EventKind.HouseBurns: _sounds.PlayAt("flame", at); break;
            case EventKind.HouseFell:
                foreach (int window in Map.Houses[number].Windows) _effects.Explode(Snapshot.OnGround(Map, window) + Vector3.Up * 2, 0.9f);
                BreakHouse(number, at);
                for (int n = 0; n < 8; n++) _effects.Whirl(at + new Vector3(Random.Shared.NextSingle() * 14 - 7, -4 * Random.Shared.NextSingle(), Random.Shared.NextSingle() * 14 - 7));
                _effects.Explode(at - Vector3.Up * 3, 1.8f);
                _terrain.Trails.Stain(at, 8, false, 110);
                _sounds.PlayAt("explode", at);
                _sounds.PlayAt("fall", at);
                _sounds.Excite(0.2f);
                break;
        }
    }
}
