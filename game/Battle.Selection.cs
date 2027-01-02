using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Which units are selected, the control groups, and what is under the mouse.
public partial class Battle
{
    public readonly HashSet<int> Selected = [];
    /// <summary>The type of the selected units that the ability key is for, as its number in the catalogue.</summary>
    public int Subgroup { get; private set; }
    public UnitType SubgroupType => Match.World.Types[Subgroup];
    /// <summary>The group that was made last, and when. Its tab lights up.</summary>
    public (int Number, double At) GroupMade { get; private set; } = (-1, -10);
    public double Seconds => _time;
    internal const int MostGroups = 10;
    private readonly HashSet<int>?[] _groups = new HashSet<int>?[MostGroups];

    /// <param name="save">Make the group from the selected units, or with Shift put them into it.</param>
    private void Group(int number, bool save, bool add, bool jump)
    {
        if (!save) { PickGroup(number, add, jump && !add); return; } // adding a group right after making one is no double press
        if (Selected.Count == 0) return;
        if (add && _groups[number] is { } old) old.UnionWith(Selected); else _groups[number] = [.. Selected];
        GroupMade = (number, _time);
    }

    public void PickGroup(int number, bool add, bool jump)
    {
        if (_groups[number] is not { Count: > 0 } group) return;
        Choose(i => group.Contains(i) || Now.Cargo[i] > 0 && group.Any(g => Now.Aboard[g] && Now.Ferry[g] == i), add); // for who is inside, his transport
        if (jump && GroupMembers(number) is { Length: > 0 } there) LookAt(there);
    }

    /// <summary>The way back to the chosen army.</summary>
    public void LookAtSelected() => LookAt([.. Selected.Where(i => Now.Alive[i]).Order()]);

    /// <summary>To the one who stands nearest to the middle: between two halves of an army there would be nobody.</summary>
    private void LookAt(int[] units)
    {
        if (units.Length == 0) return;
        Vector3 middle = Middle(units), at = Now.Place[units.MinBy(i => new Vector2(Now.Place[i].X - middle.X, Now.Place[i].Z - middle.Z).LengthSquared())];
        LookAt(new Vector2(at.X, at.Z));
    }

    /// <summary>Goes to the last event and says what it was, and to older ones when it is called again soon.</summary>
    private void LookBack()
    {
        // What burns now comes before what happened last.
        if (Alerts.BaseHit is { } hit && !OnScreen(hit.OwnPlace)) { LookAt(new Vector2(hit.OwnPlace.X, hit.OwnPlace.Z)); return; }
        if (Alerts.StepBack(_time) is not { } alert) { Say(T("Nothing has happened yet")); return; }
        LookAt(new Vector2(alert.Place.X, alert.Place.Z));
        Say(alert.Text);
    }

    public IReadOnlyCollection<int> UnitsOf(int number) => _groups[number] ?? (IReadOnlyCollection<int>)[];
    public int[]? GroupMembers(int number) => _groups[number]?.Select(i => Now.Aboard[i] ? Now.Ferry[i] : i).Distinct().Where(i => Now.Alive[i] && !Now.Lent[i]).Order().ToArray();

    private Vector3 Middle(IEnumerable<int> units)
    {
        Vector3 sum = units.Aggregate(Vector3.Zero, (total, i) => total + Now.Place[i]) / units.Count();
        return new Vector3(sum.X, 0, sum.Z);
    }

    private void CycleSubgroup(int step)
    {
        int[] types = [.. Selected.Select(i => Now.Type[i]).Distinct().Order()];
        if (types.Length > 0) Subgroup = types[(Array.IndexOf(types, Subgroup) + step + types.Length) % types.Length];
    }

    /// <param name="wanted">Which teams count. Left out: all.</param>
    private int UnitAt(Vector2 screen, Func<int, bool>? wanted)
    {
        int best = -1;
        int building = -1;
        float nearest = float.MaxValue;
        Vector3? ground = GroundUnder(screen);
        _sight.Refresh(Camera, again: true);
        for (int i = 0; i < Now.Count; i++)
        {
            if (!Now.Alive[i] && !Now.Remembered[i] || Now.Young[i] && !IsEnemy(i) || Now.IsInside(i) || wanted != null && !wanted(Now.Team[i])) continue;
            if (Match.World.Types[Now.Type[i]].IsOfIsle)
            {
                if (OffPart(i, screen) is var off && off < nearest) (nearest, best) = (off, i);
                continue;
            }
            // A building is where its walls are. A unit in front of it goes first.
            if (Now.Kind[i] == Mover.Fixed)
            {
                UnitType type = Match.World.Types[Now.Type[i]];
                if (best >= 0 || ground is not { } spot || Math.Abs(spot.X - Now.Place[i].X) > type.Wide + 1 || Math.Abs(spot.Z - Now.Place[i].Z) > type.Deep + 1) continue;
                building = i;
                continue;
            }
            Vector3 place = PlaceOf(i) + Vector3.Up * 1.5f;
            if (!_sight.See(place, out Vector2 seen)) continue;
            float distance = (seen - screen).Length(), reach = 1500f / _zoom * (Now.Kind[i] == Mover.Ship ? 4.6f : 2.8f);
            // A giant is as high as a tower: any place on it will do.
            if (IsGiant(Match.World.Types[Now.Type[i]]))
            {
                Vector2 foot = Camera.UnprojectPosition(PlaceOf(i)), head = Camera.UnprojectPosition(PlaceOf(i) + Vector3.Up * 0.85f * GiantModels.HeightOf(Match.World.Types[Now.Type[i]].Model));
                // Its body and its legs reach far to both sides. While it walked, a click on it went past it into the water.
                float side = (Camera.UnprojectPosition(PlaceOf(i) + Camera.GlobalBasis.X * Match.World.Types[Now.Type[i]].Radius / 1000f * 0.8f) - foot).Length();
                (distance, reach) = (Geometry2D.GetClosestPointToSegment(screen, foot, head).DistanceTo(screen), Math.Max(1500f / _zoom * 2.6f, side));
            }
            if (wanted != null && OnSpySign(i, screen)) distance = 0; // only for a click that chooses: the mouse over an enemy building still tells about the building
            if (distance > Math.Max(16, reach) || distance >= nearest) continue;
            nearest = distance;
            best = i;
        }
        return best >= 0 ? best : building >= 0 ? building : InsideAt(screen, wanted);
    }

    private readonly Sight _sight = new();

    /// <summary>Where the masks over the own spies stand on the screen, as they are painted: in a crowd it is the only thing by which a spy can be told from the others, so a click on it is meant for him.</summary>
    internal readonly Dictionary<int, Vector2> SpySigns = [];
    private bool OnSpySign(int i, Vector2 screen) => SpySigns.TryGetValue(i, out Vector2 sign) && (sign - screen).Length() < 15;

    private void Choose(Func<int, bool> wanted, bool add = false)
    {
        if (!add) Selected.Clear();
        for (int i = 0; i < Now.Count; i++) if (Now.Alive[i] && Now.Player[i] == Player && !Now.Young[i] && wanted(i)) Selected.Add(i);
        FixSubgroup();
        // A factory shows what it makes.
        if (Base != null && Selected.Count > 0 && Selected.All(i => Now.Kind[i] == Mover.Fixed) && SubgroupType.Makes.Length > 0 && !Match.World.Types[SubgroupType.Makes[0]].IsBuilding && Match.World.Types[SubgroupType.Makes[0]].Tab != OpenTab)
            OpenTab = Match.World.Types[SubgroupType.Makes[^1]].Tab;
        if (Selected.Count == 0) return;
        _sounds.Play("select");
        _sounds.Voices.Answer(SubgroupType, "select");
    }

    private void FixSubgroup()
    {
        if (Selected.Count == 0) Pending = null; // nobody is left to carry it out
        if (Selected.Count > 0 && !Selected.Any(i => Now.Type[i] == Subgroup)) Subgroup = Selected.Select(i => Now.Type[i]).Min();
    }

    public void Lead(int type) { if (Selected.Any(i => Now.Type[i] == type)) Subgroup = type; }
    public void SelectOnly(Func<int, bool> wanted) { Selected.RemoveWhere(i => !wanted(i)); FixSubgroup(); }
    public void Deselect(int unit) { Selected.Remove(unit); FixSubgroup(); }
    public void SelectOnly(int unit) => Choose(i => i == unit);
    /// <summary>This one, and those of its type that stand with it.</summary>
    public void SelectWith(int unit) => Choose(i => Now.Type[i] == Now.Type[unit] && Now.Place[i].DistanceSquaredTo(Now.Place[unit]) < 50 * 50);
    public void SelectAll(Mover? kind) => Choose(i => (kind == null || Now.Kind[i] == kind) && !IsSnare(i));
    private bool IsSnare(int i) => Match.World.Types[Now.Type[i]].IsSnare; // it takes no orders

    private void SelectAt(Vector2 screen, bool add)
    {
        int unit = UnitAt(screen, team => team == Side);
        if (unit < 0) { if (!add && WallUnder(screen) < 0) Selected.Clear(); return; } // a click on a wall is meant for the wall
        if (!Selected.Contains(unit) && Now.Within[unit] is >= 0 and var house) { Choose(i => Now.Within[i] == house, add); return; } // all of them, and a second click takes one
        if (add && Selected.Contains(unit)) Deselect(unit); else Choose(i => i == unit, add);
    }

    /// <summary>Tells whether a unit was there.</summary>
    private bool SelectKindAt(Vector2 screen, bool everywhere)
    {
        int unit = UnitAt(screen, team => team == Side);
        if (unit < 0) return false;
        Choose(i => Now.Type[i] == Now.Type[unit] && (everywhere || OnScreen(i)));
        return true;
    }

    /// <summary>What works or becomes a base does not go to the front, and a spy goes his own way.</summary>
    private bool IsOfTheArmy(int i) => Now.Kind[i] != Mover.Fixed && Match.World.Types[Now.Type[i]].Role is not (Role.BaseVehicle or Role.GoldTruck or Role.Transport) && !Match.World.Types[Now.Type[i]].Robs;

    /// <summary>The army on the screen, or all of it. With nobody there the first press takes all, as with the same type.</summary>
    private void SelectInView(bool everywhere)
    {
        everywhere |= !Enumerable.Range(0, Now.Count).Any(i => Now.Alive[i] && Now.Player[i] == Player && IsOfTheArmy(i) && OnScreen(i));
        Choose(i => IsOfTheArmy(i) && (everywhere || OnScreen(i)));
    }

    private void SelectKinds(bool everywhere)
    {
        var types = Selected.Select(i => Now.Type[i]).ToHashSet();
        if (types.Count == 0) return;
        everywhere |= !Enumerable.Range(0, Now.Count).Any(i => Now.Alive[i] && Now.Player[i] == Player && types.Contains(Now.Type[i]) && OnScreen(i)); // none here: then all of them, and not nobody
        Choose(i => types.Contains(Now.Type[i]) && (everywhere || OnScreen(i)));
    }

    /// <summary>A box takes units. Buildings only come along when there is nothing else in it.</summary>
    private void SelectBox(Rect2 box, bool add) => SelectWithin(i => !Camera.IsPositionBehind(PlaceOf(i)) && box.HasPoint(Camera.UnprojectPosition(PlaceOf(i))), add);

    private void SelectWithin(Func<int, bool> Inside, bool add)
    {
        bool units = Enumerable.Range(0, Now.Count).Any(i => Now.Alive[i] && Now.Player[i] == Player && Now.Kind[i] != Mover.Fixed && !IsSnare(i) && !Now.IsInside(i) && Inside(i));
        // Trucks go on with their work when soldiers are in the box too.
        bool fighters = units && Enumerable.Range(0, Now.Count).Any(i => Now.Alive[i] && Now.Player[i] == Player && Now.Kind[i] != Mover.Fixed && !IsTruck(i) && !IsSnare(i) && !Now.IsInside(i) && Inside(i));
        Choose(i => (Now.Kind[i] != Mover.Fixed || !units) && !(fighters && IsTruck(i)) && !IsSnare(i) && !Now.IsInside(i) && Inside(i), add);
    }
}
