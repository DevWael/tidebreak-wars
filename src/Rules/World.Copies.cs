namespace TidebreakWars.Rules;

/// <summary>A sandstorm that somebody has raised.</summary>
/// <param name="Side">Whose units it hides.</param>
public readonly record struct Storm(int X, int Y, int Radius, int Since, int Until, byte Side, byte Player);

// Things that are not what they seem: copies of units that hurt nobody, and storms that hide an army. The other side is told
// nothing about either, so its crews and its computer are fooled in the same way as a person.
public sealed partial class World
{
    // ---- Copies ----

    private readonly int[] _copyLeast;                      // the health at which one bursts
    private const int CopyStands = 50;                      // percent of the health of whom it looks like
    private readonly int[] _copyOf, _copyUntil;             // the id of the unit that it looks like, plus 1, or 0; and when it fades
    private int _copies;                                    // how many there are now: most matches have none

    /// <summary>It only looks like a unit. Never tell the other side.</summary>
    public bool IsCopy(int i) => _copyOf[i] != 0;
    /// <summary>Ticks until a copy fades.</summary>
    public int CopyLeft(int i) => IsCopy(i) ? Math.Max(0, _copyUntil[i] - Tick) : 0;

    /// <summary>Who has a weapon and stands on the ground or the sea can be copied. Who works for others would give himself away: nothing happens beside him.</summary>
    private static bool CanBeCopied(UnitType type) => type is { IsBuilding: false, Damage: > 0, Guards: 0, Screen: 0, Repairs: false, OneWay: false } && type.Mover != Mover.Air && type.Dives == 0 && type.Role != Role.GoldTruck;

    private readonly List<int> _models = [];

    /// <summary>What a circle has that would be worth copying, in brine-fire.</summary>
    private int WorthCopying(int i, int radius)
    {
        int worth = 0;
        for (int other = 0; other < Count; other++) if (IsModel(i, other, radius)) worth += TypeOf(other).Cost;
        return worth;
    }

    private bool IsModel(int i, int other, int radius) => Alive[other] && Player[other] == Player[i] && other != i && !IsCopy(other) && _landsAt[other] == 0 && CanBeCopied(TypeOf(other)) && DistanceBetween(i, other) < (long)radius * radius && !IsCaught(other) && !IsSwimming(other);

    /// <summary>Copies of the dearest units around somebody, beside them and with the same order.</summary>
    private void MakeCopies(int i, Ability ability)
    {
        _models.Clear();
        for (int other = 0; other < Count; other++) if (IsModel(i, other, ability.Radius)) _models.Add(other);
        if (_models.Count == 0) return;
        _models.Sort((a, b) => TypeOf(b).Cost != TypeOf(a).Cost ? TypeOf(b).Cost - TypeOf(a).Cost : a - b);
        int most = _models.Count;
        for (int n = 0; n < ability.Amount; n++)
        {
            int like = _models[n % most], copy = Add(Type[like], Player[like], CellOf(like), quietly: true);
            if (copy < 0) return;
            (_copyOf[copy], _copyUntil[copy]) = (IdOf(like) + 1, Tick + ability.Lasts);
            (Health[copy], Rank[copy], FaceX[copy], FaceY[copy], Stances[copy], Auto[copy], _reload[copy]) = (Health[like], Rank[like], FaceX[like], FaceY[like], Stances[like], false, _reload[like]);
            _copyLeast[copy] = Health[like] - TypeOf(like).Health * CopyStands;
            _copies++;
            if (Order[like] is OrderKind.Move or OrderKind.AttackMove && GoalOf(like) is >= 0 and var goal) Go(copy, Order[like], goal);
            else if (Order[like] == OrderKind.Attack) Attack(copy, _target[like]);
            Note(EventKind.Copied, copy, like);
        }
    }

    /// <summary>Copies go where the one goes that they look like. Adds them to those who got an order.</summary>
    private int[] WithCopies(int[] units)
    {
        if (_copies == 0) return units;
        List<int>? more = null;
        for (int i = 0; i < Count; i++)
            if (Alive[i] && IsCopy(i) && !units.Contains(i) && SlotOf(_copyOf[i] - 1) is >= 0 and var like && Player[like] == Player[i] && units.Contains(like)) (more ??= [.. units]).Add(i);
        return more == null ? units : [.. more];
    }

    /// <summary>A copy fades when its time is up, and when an enemy drone looks closely.</summary>
    private void FadeCopies()
    {
        if (_copies == 0) return;
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || !IsCopy(i)) continue;
            bool over = Tick >= _copyUntil[i];
            if (Tick % WorkEvery == 0)
                for (int other = 0; other < Count && !over; other++)
                    over = Alive[other] && Team[other] != Team[i] && TypeOf(other).Ability.Effect == Effect.Sweep && IsSweeping(other) && DistanceBetween(i, other) is var far && far < (long)TypeOf(other).Ability.Radius * TypeOf(other).Ability.Radius;
            if (over) Fade(i);
        }
    }

    private void Fade(int i) => Destroy(i, EventKind.CopyGone);

    // ---- Storms ----

    public readonly List<Storm> Storms = [];
    /// <summary>Who stands in a storm of his side is only seen from this near, in mm.</summary>
    public const int StormSight = 9000;
    private Condition? _grit;                               // what a storm does to those who do not belong to it

    /// <summary>Sand only flies where it is dry: over water the storm is half as wide.</summary>
    private void RaiseStorm(int i, Ability ability)
    {
        bool wet = Map.IsClosed(Mover.Land, CellOf(i), Tick) || Map.Clock.Level(Tick) > Map.Floor[CellOf(i)];
        Storms.Add(new Storm(X[i], Y[i], wet ? ability.Radius / 2 : ability.Radius, Tick, Tick + ability.Lasts, Team[i], Player[i]));
        _grit ??= Types.Conditions.FirstOrDefault(c => c.Id == "grit");
        Note(EventKind.StormRaised, i, Storms.Count - 1);
    }

    /// <summary>Whether a unit stands in a storm that its own side has raised.</summary>
    public bool IsVeiled(int i)
    {
        foreach (Storm storm in Storms) if (storm.Side == Team[i] && IsIn(storm, i)) return true;
        return false;
    }

    private bool IsIn(Storm storm, int i)
    {
        long dx = X[i] - storm.X, dy = Y[i] - storm.Y;
        return dx * dx + dy * dy < (long)storm.Radius * storm.Radius;
    }

    private void RunStorms()
    {
        if (Storms.Count == 0) return;
        Storms.RemoveAll(s => Tick >= s.Until);
        if (Tick % WorkEvery != 0 || _grit == null) return;
        foreach (Storm storm in Storms)
            for (int i = 0; i < Count; i++) if (Alive[i] && Team[i] != storm.Side && Kind[i] != Mover.Fixed && _landsAt[i] == 0 && IsIn(storm, i)) Afflict(i, _grit, storm.Player);
    }
}
