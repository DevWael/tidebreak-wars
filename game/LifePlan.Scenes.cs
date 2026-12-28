using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Small scenes that one finds by chance. Few of each on a map and far from each other, and most of them only happen now and then: see LifeView.Scenes.cs.
public sealed partial class LifePlan
{
    /// <summary>A great animal far out in deep water. It swims in a circle around its place.</summary>
    public readonly record struct Sight(LifeKind Kind, Vector3 Place, float Luck);
    /// <summary>A fire on the shore where people of a village sit in the evening.</summary>
    public readonly record struct Hearth(Vector3 Place, int Village);

    public readonly List<Sight> Sights = [];
    public readonly List<Hearth> Fires = [];
    /// <summary>How wide the circle of a whale or of dolphins is, in m.</summary>
    public const float Wide = 24;

    private void SetScenes()
    {
        bool large = _map.Wide * _map.High > 300_000;
        if (Style.Deep is { } deep) FindDeep(deep, large ? 3 : 1);
        if (Style.Weddings) for (int n = 0; n < (large ? 2 : 1); n++) Adorn();
        if (Birds.Count > 0 && Style.Shore.Contains(LifeKind.Seal) && !Birds.Any(b => b.Kind == LifeKind.Seal)) Birds[^1] = Birds[^1] with { Kind = LifeKind.Seal, Count = 6 };
        Village[] shore = [.. Villages.Where(v => v.Homes.Length > 1).OrderBy(_ => _dice.Next())];
        int kites = large ? 3 : 1, painters = large ? 2 : 1, fires = large ? 5 : 2;
        foreach (Village v in shore)
        {
            if (kites > 0 && Send(LifeTask.Kite, v, 25, 130)) { kites--; continue; }
            if (painters > 0 && Send(LifeTask.Paint, v, 30, 150)) { painters--; continue; }
        }
        foreach (Village v in Villages.Where(v => v.Homes.Length > 2).OrderBy(_ => _dice.Next())) if (fires > 0 && Light(v)) fires--;
    }

    private void FindDeep(LifeKind kind, int wanted)
    {
        // The deepest water first. Where the sea is shallow everywhere there is none.
        for (int least = -9000; least <= (kind == LifeKind.Whale ? -5000 : -3000) && wanted > 0; least += 1000)
            for (int n = 0; n < 1500 && wanted > 0; n++)
            {
                Vector2 at = new(Any(Wide + 30, _land.MapWide - Wide - 30), Any(Wide + 30, _land.MapHigh - Wide - 30));
                if (IsForWar(at, 40) || Sights.Any(s => new Vector2(s.Place.X, s.Place.Z).DistanceTo(at) < 260)) continue;
                bool free = true;
                for (int r = 0; r < 12 && free; r++) { int c = CellAt(at.X + Mathf.Sin(r * 0.524f) * (Wide + 8), at.Y + Mathf.Cos(r * 0.524f) * (Wide + 8)); free = _map.Ground[c] < least && _sea[c] > 7 && !_map.IsIce(c) && _map.BridgeAt(c) < 0; }
                if (!free) continue;
                Sights.Add(new Sight(kind, new Vector3(at.X, 0, at.Y), _dice.NextSingle()));
                wanted--;
            }
    }

    /// <summary>A boat of a village is decorated for a wedding.</summary>
    private void Adorn()
    {
        int[] fit = [.. Enumerable.Range(0, Boats.Count).Where(n => Boats[n] is { Village: >= 0 } b && b.Way.Length > 110 && b.Kind != LifeKind.WeddingBoat && !Boats.Any(o => o.Kind == LifeKind.WeddingBoat && o.Way.Start.DistanceTo(b.Way.Start) < 300))];
        // It is slow, and a party does not wait for the tide: from deep water when there is one.
        int[] deep = [.. fit.Where(n => Math.Max(Boats[n].Bed, Boats[n].Way.Highest) < -0.45f)];
        if (deep.Length > 0) fit = deep;
        if (fit.Length == 0) return;
        int chosen = One(fit);
        Boats[chosen] = Boats[chosen] with { Model = null, Draft = 0.15f, Kind = LifeKind.WeddingBoat, Empty = LifeKind.LongboatEmpty, Size = 1.15f };
    }

    /// <summary>Somebody of a village goes to the shore, not near and not too far.</summary>
    private bool Send(LifeTask task, Village v, float from, float to)
    {
        int home = One(v.Homes);
        _search.Spread(Homes[home].Cell, _onFoot, 900, to);
        // Open ground: a kite wants no trees, and a painter wants to see the water.
        List<int> open = Find(c => _search.CostOf(c) > from && IsShore(c) && !IsRoad(c) && !_taken[c] && KindOf(c) is not ("forest" or "field" or "farm") && !IsForWar(Flat(c)));
        if (open.Count == 0) return false;
        int goal = One(open);
        AddPerson(task, home, _search.WayTo(goal), null);
        Take(Flat(goal), 1);
        return true;
    }

    private bool Light(Village v)
    {
        // Near the water where there is some, and otherwise at the edge of the village.
        _search.Spread(Homes[v.Homes[0]].Cell, _onFoot, 900, 130);
        List<int> beach = Find(c => _search.CostOf(c) > 14 && IsShore(c));
        Vector2? found = null;
        for (int n = 0; n < 12 && beach.Count > 0 && found == null; n++) found = FreeSpot(Flat(One(beach)), 0, 7, 1, null, 8);
        found ??= FreeSpot(new Vector2(v.Middle.X, v.Middle.Z), v.Reach * 0.6f, v.Reach + 20, 2, null, 40);
        if (found is not { } at) return false;
        int cell = CellAt(at.X, at.Y), came = 0;
        float first = Any(0, Mathf.Tau);
        foreach (int home in v.Homes.OrderBy(_ => _dice.Next()).Concat(v.Homes))
        {
            if (came >= 5) break;
            _search.Spread(Homes[home].Cell, _onFoot, 900, 190);
            if (_search.CostOf(cell) > 1e6f) continue;
            float round = first + came * 1.2f;
            AddPerson(LifeTask.Fire, home, _search.WayTo(cell)[..^1], at + new Vector2(Mathf.Sin(round), Mathf.Cos(round)) * 1.75f);
            came++;
        }
        if (came < 3) { People.RemoveRange(People.Count - came, came); return false; }
        Take(at, 2);
        Props.Add(new Prop(LifeKind.Campfire, Stand(at), Any(0, Mathf.Tau), 1.2f, Colors.White, v.Number));
        Fires.Add(new Hearth(Stand(at), v.Number));
        return true;
    }
}
