using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Which units are selected, the control groups, and what is under the mouse.
public partial class Battle
{
    public readonly HashSet<int> Selected = [];
    public Mover Subgroup { get; private set; }
    private readonly HashSet<int>?[] _groups = new HashSet<int>?[10];

    /// <param name="save">Make the group from the selected units, or with Shift put them into it.</param>
    private void Group(int number, bool save, bool add, bool jump)
    {
        if (!save) { PickGroup(number, add, jump); return; }
        if (Selected.Count == 0) return;
        if (add && _groups[number] is { } old) old.UnionWith(Selected); else _groups[number] = [.. Selected];
        Say($"Group {number}: {_groups[number]!.Count} units");
    }

    public void PickGroup(int number, bool add, bool jump)
    {
        if (_groups[number] is not { Count: > 0 } group) return;
        Choose(group.Contains, add);
        if (jump) _focus = Middle(group);
    }

    /// <summary>A unit is gone. Its number may soon belong to another one.</summary>
    private void Forget(int unit)
    {
        Selected.Remove(unit);
        foreach (HashSet<int>? group in _groups) group?.Remove(unit);
    }

    /// <summary>Goes to the last event, and to older ones when it is called again soon.</summary>
    private void LookBack()
    {
        if (Alerts.StepBack(_time) is not { } alert) { Say("Nothing has happened yet"); return; }
        _focus = new Vector3(alert.Place.X, 0, alert.Place.Z);
    }

    /// <summary>Shows the place of an event and selects the units it is about.</summary>
    public void LookInto(Alert alert)
    {
        _focus = new Vector3(alert.Place.X, 0, alert.Place.Z);
        if (alert.Units.Any(i => Now.Alive[i])) Choose(alert.Units.Contains);
    }

    public int[]? GroupMembers(int number) => _groups[number]?.Where(i => Now.Alive[i]).Order().ToArray();

    private Vector3 Middle(IEnumerable<int> units)
    {
        Vector3 sum = units.Aggregate(Vector3.Zero, (total, i) => total + Now.Place[i]) / units.Count();
        return new Vector3(sum.X, 0, sum.Z);
    }

    private void CycleSubgroup(int step)
    {
        for (int n = 1; n <= 3; n++)
        {
            int kind = ((int)Subgroup + step * n + 9) % 3;
            if (!Selected.Any(i => (int)Now.Kind[i] == kind)) continue;
            Subgroup = (Mover)kind;
            return;
        }
    }

    private int UnitAt(Vector2 screen, int? team)
    {
        int best = -1;
        float nearest = float.MaxValue;
        for (int i = 0; i < Now.Count; i++)
        {
            if (!Now.Alive[i] || team != null && Now.Team[i] != team) continue;
            Vector3 place = PlaceOf(i) + Vector3.Up * 1.5f;
            if (Camera.IsPositionBehind(place)) continue;
            float distance = (Camera.UnprojectPosition(place) - screen).Length(), reach = 1500f / _zoom * (Now.Kind[i] == Mover.Ship ? 4.6f : 2.8f);
            if (distance > Math.Max(16, reach) || distance >= nearest) continue;
            nearest = distance;
            best = i;
        }
        return best;
    }

    private void Choose(Func<int, bool> wanted, bool add = false)
    {
        if (!add) Selected.Clear();
        for (int i = 0; i < Now.Count; i++) if (Now.Alive[i] && Now.Team[i] == Player && wanted(i)) Selected.Add(i);
        FixSubgroup();
        if (Selected.Count == 0) return;
        _sounds.Play("select");
        _sounds.Voices.Answer(Subgroup, "select");
    }

    private void FixSubgroup()
    {
        if (Selected.Count > 0 && !Selected.Any(i => Now.Kind[i] == Subgroup)) Subgroup = Selected.Select(i => Now.Kind[i]).Min();
    }

    public void Deselect(int unit) { Selected.Remove(unit); FixSubgroup(); }
    public void SelectOnly(int unit) => Choose(i => i == unit);
    public void SelectAll(Mover? kind) => Choose(i => kind == null || Now.Kind[i] == kind);

    private void SelectAt(Vector2 screen, bool add)
    {
        int unit = UnitAt(screen, Player);
        if (unit < 0) { if (!add) Selected.Clear(); return; }
        if (add && Selected.Contains(unit)) Deselect(unit); else Choose(i => i == unit, add);
    }

    private void SelectKindAt(Vector2 screen)
    {
        int unit = UnitAt(screen, Player);
        if (unit >= 0) Choose(i => Now.Kind[i] == Now.Kind[unit] && OnScreen(i));
    }

    private void SelectKinds(bool everywhere)
    {
        var kinds = Selected.Select(i => Now.Kind[i]).ToHashSet();
        if (kinds.Count > 0) Choose(i => kinds.Contains(Now.Kind[i]) && (everywhere || OnScreen(i)));
    }

    private void SelectBox(Rect2 box, bool add) =>
        Choose(i => !Camera.IsPositionBehind(PlaceOf(i)) && box.HasPoint(Camera.UnprojectPosition(PlaceOf(i))), add);
}
