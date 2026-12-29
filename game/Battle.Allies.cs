using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The player asks his allies for help: a key or a button, then a click on an enemy or on the ground. The same again takes it
// back. Nobody answers. Whoever comes shows it with his mark: see AllyMarks.cs.
public partial class Battle
{
    public const int Everybody = -1, Nobody = -2;
    /// <summary>The ally whom the next click asks, Everybody, or Nobody when no click is awaited.</summary>
    public int Asking { get; private set; } = Nobody;

    /// <summary>Whether there is a computer on the side of the player that can be asked.</summary>
    public bool HasHelpers => !Watching && !_demo && Now.Helpers.Contains(true);

    /// <summary>The rings around what was asked for are seen while the player asks, and for a moment afterwards: so he knows that it was heard.</summary>
    public bool ShowsWishes => Asking != Nobody || _clock - _asked < 6;
    private double _asked = -100;

    /// <summary>The next click says what is wanted. The same button again ends it.</summary>
    public void AskAlly(int ally)
    {
        bool same = Asking == ally;
        EndMode();
        if (!same && HasHelpers && (ally < 0 || Now.Helpers[ally])) Asking = ally;
    }

    private bool ClickAsk(InputEventMouseButton button)
    {
        if (Asking == Nobody) return false;
        if (!button.Pressed) return true;
        if (button.ButtonIndex == MouseButton.Right) Asking = Nobody;
        else if (WishAt(place => SignAt(place), button.Position, 26) is { } old) Wish(old.Cell, old.Target, old.Place);
        else if (UnitAt(button.Position, team => team != Side) is >= 0 and var enemy) Wish(CellAt(Now.Place[enemy]), enemy, Now.Place[enemy]);
        else if (GroundUnder(button.Position) is { } place) Wish(CellAt(place), -1, place);
        _swallow = button.ButtonIndex == MouseButton.Left && Asking == Nobody;
        return true;
    }

    /// <summary>A click on the small map asks for the enemy building there, or for the place.</summary>
    /// <param name="near">How far from the click something may be to be meant, in m: a dot there is small.</param>
    public void AskOnMap(Vector3 place, float near)
    {
        if (WishAt(p => new Vector2(p.X, p.Z), new Vector2(place.X, place.Z), near) is { } old) { Wish(old.Cell, old.Target, old.Place); return; }
        int best = -1;
        float nearest = near;
        for (int i = 0; i < Now.Count; i++)
        {
            if (Now.Kind[i] != Mover.Fixed || !IsEnemy(i) || !Now.Alive[i] && !Now.Remembered[i]) continue;
            float far = new Vector2(Now.Place[i].X - place.X, Now.Place[i].Z - place.Z).Length() - Match.World.Types[Now.Type[i]].Wide;
            if (far < nearest) (nearest, best) = (far, i);
        }
        Wish(best >= 0 ? CellAt(Now.Place[best]) : CellAt(place), best, best >= 0 ? Now.Place[best] : place);
    }

    /// <summary>What the player has asked for near a place, or nothing: a click there takes it back.</summary>
    private WishView? WishAt(Func<Vector3, Vector2?> shown, Vector2 at, float near)
    {
        foreach (WishView wish in Now.Wishes) if ((Asking == Everybody || wish.To == Asking) && shown(wish.Place) is { } there && there.DistanceTo(at) < near) return wish;
        return null;
    }

    private void Wish(int cell, int target, Vector3 place)
    {
        // It is no order for units, so neither a plan nor a voice belongs to it.
        _orders.Add(new Command(Player, OrderKind.AskAllies, cell, target, [], Type: Asking));
        Mark(place, Sides.ColourOf(Player));
        (Asking, _asked) = (Nobody, _clock);
    }

    /// <summary>A place on the ground as it is drawn.</summary>
    public Vector3 OnLand(float x, float z) => new(x, HeightAt(x, z), z);
}
