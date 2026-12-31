using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What a controller asks of the battle beyond what the mouse and the keys can do. It keeps nothing here: see PadHand.
public partial class Battle
{
    /// <summary>The next click is no plain one: it puts something down, aims, or gives the order that waits.</summary>
    public bool AwaitsClick => Placing >= 0 || Tool != Tool.None || Aiming >= 0 || Steering || BoonAim != null || Asking != Nobody || _byButton || Pending != null;

    /// <summary>Goes one step back: first what is under way, then what is selected. Tells whether there was anything.</summary>
    public bool StepBack()
    {
        if (EndMode()) return true;
        if (Selected.Count == 0) return false;
        SelectOnly(_ => false);
        return true;
    }

    /// <summary>Everything within a circle on the screen, with the same choice as a box: units first, trucks and buildings only alone.</summary>
    /// <param name="only">What the circle has touched so far, so that it can be moved over the units.</param>
    public void SelectCircle(HashSet<int> only, bool add) => SelectWithin(only.Contains, add);

    public void AddWithin(HashSet<int> into, Vector2 middle, float radius)
    {
        for (int i = 0; i < Now.Count; i++)
            if (Now.Alive[i] && Now.Player[i] == Player && !Now.Young[i] && !into.Contains(i) && PlaceOf(i) is var place && !Camera.IsPositionBehind(place) && Camera.UnprojectPosition(place).DistanceTo(middle) <= radius) into.Add(i);
    }

    /// <summary>The same type as what is selected, on the whole map.</summary>
    public void SelectKindEverywhere() => SelectKinds(everywhere: true);

    /// <summary>How far the pointer is from the nearest unit that can be chosen or attacked, and which it is. Buildings count when it is on them.</summary>
    public (int Unit, float Distance, Vector2 Place) Nearest(Vector2 screen, float reach)
    {
        (int best, float least, Vector2 where) = (-1, reach, screen);
        for (int i = 0; i < Now.Count; i++)
        {
            if (!Now.Alive[i] || Now.Kind[i] == Mover.Fixed || Now.Young[i] && !IsEnemy(i) || Now.Player[i] != Player && !IsEnemy(i)) continue;
            Vector3 place = PlaceOf(i) + Vector3.Up * 1.5f;
            if (Camera.IsPositionBehind(place) || Camera.UnprojectPosition(place) is var at && at.DistanceTo(screen) is var far && far >= least) continue;
            (best, least, where) = (i, far, at);
        }
        return (best, least, where);
    }

    /// <summary>Takes up the building that is ready. Tells whether there was one.</summary>
    public bool PlaceReady()
    {
        if (Base == null || Watching || Base.Jobs.FirstOrDefault(j => j.State == JobState.Ready, new JobView(-1, -1, default, 0, 0)) is not { Type: >= 0 } ready) return false;
        StartPlacing(ready.Type);
        return true;
    }

    /// <summary>One press selects the group, two go there. An empty one is made of what is selected.</summary>
    public void PressGroup(int number, bool add, bool again)
    {
        if (Watching) return;
        if (GroupMembers(number) is not { Length: > 0 }) MakeGroup(number, false); else PickGroup(number, add, again);
    }

    public void MakeGroup(int number, bool add) { if (!Watching) Group(number, save: true, add, jump: false); }

    /// <summary>Fire at a place, whatever is there: the same as Ctrl and a click.</summary>
    public void AwaitFire() => Await(OrderKind.ForceFire);

    /// <summary>Lets go of everything that waits for a click, for the menu.</summary>
    public void EndModes() { for (int n = 0; n < 4 && AwaitsClick && EndMode(); n++) { } }

    /// <summary>Whether something that a key does means anything now.</summary>
    public bool CanDo(Act act) => !Watching || WorksForWatchers(act);

    /// <summary>Whether somebody is selected who can be sent somewhere.</summary>
    public bool HasMovers => Selected.Any(i => Now.Kind[i] != Mover.Fixed);

    public void TurnView(float angle) => _yaw += angle;

    /// <summary>One step of the view, for a button that cannot be held because holding it means something else.</summary>
    public void StepView(Vector2 way) => Pan(way * 160);
}
