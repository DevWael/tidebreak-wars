using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A place to capture as the player knows it. Who holds it is told to everybody, how a fight for it goes only shows to who looks.</summary>
/// <param name="Owner">The player who holds it, or -1, and his side.</param>
/// <param name="Taker">The side that is taking it, or -1, and how far it is, from 0 to 1.</param>
/// <param name="Shut">Nobody can take it yet.</param>
/// <param name="Found">The player has seen where it lies.</param>
public readonly record struct PlaceView(int Owner, int Holder, int Taker, float Taken, bool Contested, bool Found, bool Shut)
{
    public static PlaceView[] Of(Match match, TeamView view, bool all) => [.. match.Landmarks.Select((place, n) =>
    {
        bool watched = all || view.Sees(place.Cell), taken = watched && place.Taker >= 0;
        return new PlaceView(place.Owner, match.HolderOf(place), taken ? match.World.SideOf(place.Taker) : -1, taken ? place.Taken / (float)Match.TakeWork : 0, watched && place.Contested, all || view.Knows(place.Cell), n == match.Locked);
    })];
}

// Places to capture: their signs on the ground, the news about them, and what the mouse rests on.
public partial class Battle
{
    private PlaceMark[] _places = [];
    /// <summary>What a radio mast shows now, and since when. The small map has a ring around it.</summary>
    public List<(Vector3 Place, double Since)> Glimpses { get; } = [];
    /// <summary>The last buildings of a side that cannot make units any more. The small map marks them once.</summary>
    public List<(Vector3 Place, double Since)> LastShown { get; } = [];
    /// <summary>How long that mark stays, in seconds.</summary>
    public const float LastShownFor = 6;

    public Landmark[] Places => Match.Landmarks;
    public Vector3 SpotOf(int place) => Snapshot.OnGround(Map, Places[place].Cell);

    private void SetUpPlaces()
    {
        _places = [.. Places.Select((_, n) => new PlaceMark(SpotOf(n), _terrain.Land))];
        foreach (PlaceMark mark in _places) AddChild(mark);
    }

    /// <summary>The place whose building or flag lies at a point of the ground, or -1.</summary>
    public int PlaceAt(Vector3 at)
    {
        for (int n = 0; n < Now.Places.Length; n++)
        {
            if (!Now.Places[n].Found) continue;
            Vector3 way = (at - SpotOf(n)).Abs();
            UnitType? type = BuildingOf(Places[n]);
            if (type == null ? way.X * way.X + way.Z * way.Z < 36 : way.X < type.Wide + 1 && way.Z < type.Deep + 1) return n;
        }
        return -1;
    }

    /// <summary>A click on the building of a place means the ground beside it: nobody can stand inside.</summary>
    private int BesidePlace(int cell)
    {
        if (Places.Length == 0 || !Map.InGrid(cell) || !Map.IsBlocked(cell) || PlaceAt(GroundOf(cell)) is not (>= 0 and var n) || BuildingOf(Places[n]) == null) return cell;
        Vector3 from = Selected.Count == 0 ? HomePlace : Now.Place[Selected.Min()];
        int best = cell, reach = 7, x = Places[n].Cell % Map.Width, y = Places[n].Cell / Map.Width;
        float nearest = float.MaxValue;
        for (int dy = -reach; dy <= reach; dy++)
            for (int dx = -reach; dx <= reach; dx++)
                if ((y + dy) * Map.Width + x + dx is var near && Map.InGrid(near) && !Map.IsBlocked(near) && Map.CanPark(Mover.Foot, near) && dx * dx + dy * dy < 49
                    && dx * dx + dy * dy + GroundOf(near).DistanceTo(from) * 0.02f is var far && far < nearest) (nearest, best) = (far, near);
        return best;
    }

    public UnitType? BuildingOf(Landmark place) => place.Building is { } id ? Match.World.Types[Match.World.Types.Find(id)] : null;

    private void DrawPlaces(float level, float delta)
    {
        for (int n = 0; n < _places.Length; n++)
        {
            PlaceView place = Now.Places[n];
            // All are drawn once behind the loading screen, so that finding one does not hold up a frame.
            bool shown = _places[n].Visible = Fog == null || _clock == 0 || Fog.FoundAt(SpotOf(n)) > 0.6f;
            if (!shown) continue;
            _places[n].Show(place, level, _clock, _clock < 1 || PointsAt(SpotOf(n), Match.LandmarkRadius / 1000f));
            Vector3 foot = SpotOf(n), pole = foot + new Vector3(3, 0, 3);
            if (BuildingOf(Places[n]) is { } type && _buildings.Has(type))
            {
                (float ground, float low) = Snapshot.BedOf(Map, type, (int)(foot.X * 1000), (int)(foot.Z * 1000));
                _buildings.Draw(Snapshot.Capacity - 1 - n, type, place.Holder, Math.Max(0, place.Owner), foot with { Y = ground }, 0, ground, false, false, works: place.Holder >= 0, footing: ground - low);
                pole = foot + new Vector3(type.Wide + 1.5f, 0, type.Deep + 1.5f);
                pole.Y = Math.Max(HeightAt(pole.X, pole.Z), level);
            }
            // The flag of his country says whose it is, from far away too.
            if (place.Owner >= 0) _flags.Draw(Sides.NationOf(place.Owner), pole, 1);
        }
    }

    /// <summary>What happened to the places since the last tick. Only what is about the own side is news.</summary>
    private void ForgetGlimpses() { LastShown.RemoveAll(l => _clock - l.Since > LastShownFor); ForgetMasts(); }
    private void ForgetMasts() => Glimpses.RemoveAll(g => _clock - g.Since > Match.ShowsFor / (double)Tide.TicksPerSecond);

    private void TellPlaces()
    {
        ForgetGlimpses();
        if (Now.PlayerOut) return;
        for (int n = 0; n < Now.Places.Length && n < _before.Places.Length; n++)
        {
            PlaceView now = Now.Places[n], was = _before.Places[n];
            // Also when he looked there as it began, and has looked away since.
            if (now.Holder == Side && now.Taker >= 0 && (was.Taker < 0 || !Alerts.Has(AlertKind.PlaceThreat, SpotOf(n)))) Threaten(n, now.Taker);
        }
    }

    /// <summary>Enemies are at a place of the own side.</summary>
    private void Threaten(int n, int enemy)
    {
        Vector3 spot = SpotOf(n);
        bool known = Alerts.Has(AlertKind.PlaceThreat, spot);
        if (!known && OnScreen(spot)) return;
        Alerts.Add(AlertKind.PlaceThreat, spot, side: enemy, spot: n);
        if (!known) _sounds.Play("alert");
    }

    /// <summary>The side of the armed enemy who is seen nearest to a gun, or -1.</summary>
    private int AttackerOf(int gun)
    {
        int best = -1;
        for (int i = 0; i < Now.Count; i++)
            if (Now.Alive[i] && IsEnemy(i) && Match.World.Types[Now.Type[i]].Damage > 0 && Now.Place[i].DistanceTo(Now.Place[gun]) < 150 && (best < 0 || Now.Place[i].DistanceSquaredTo(Now.Place[gun]) < Now.Place[best].DistanceSquaredTo(Now.Place[gun]))) best = i;
        return best < 0 ? -1 : Now.Team[best];
    }

    /// <summary>The fort whose gun this is, or -1.</summary>
    private int FortOf(int gun)
    {
        if (!Match.World.Types[Now.Type[gun]].IsOfPlace) return -1;
        Vector3 at = Now.Place[gun];
        int best = -1;
        for (int n = 0; n < Places.Length; n++) if (Places[n].IsFort && (best < 0 || SpotOf(n).DistanceSquaredTo(at) < SpotOf(best).DistanceSquaredTo(at))) best = n;
        return best;
    }

    private void ReactToPlace(Event happened, Vector3 at)
    {
        if (happened.Kind == EventKind.PlaceShows)
        {
            if (happened.Other == Side) Glimpses.Add((at, _clock));
            return;
        }
        bool ours = Sides.SideOf(happened.Other) == Side, had = _before.Places.Length > happened.Unit && _before.Places[happened.Unit].Holder == Side;
        if (!ours && !had || Watching) return; // the others take places from each other all the time
        Alerts.Add(ours ? AlertKind.PlaceTaken : AlertKind.PlaceLost, SpotOf(happened.Unit), side: Sides.SideOf(happened.Other), spot: happened.Unit);
        _sounds.Play(ours ? "taken" : "lost");
        if (ours && happened.Other == Player) _sounds.PlayAt("capture", at);
        _sounds.Excite(0.15f);
    }
}
