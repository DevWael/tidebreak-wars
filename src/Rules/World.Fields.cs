namespace TidebreakWars.Rules;

/// <summary>A place on the ground that does something to whoever is there: ice that a bomb has left, or a crate of ammunition.</summary>
/// <param name="What">The number of the condition in Catalogue.Conditions.</param>
/// <param name="Helps">It is for the side that made it. Otherwise it is against all others.</param>
public readonly record struct Field(int What, int X, int Y, int Radius, int Since, int Until, byte Side, byte Player, bool Helps);

public sealed partial class World
{
    public readonly List<Field> Fields = [];
    private Condition? _supplied;

    private void LeaveField(Shot shot, Weapon gun) =>
        Fields.Add(new Field(gun.Leaves!.Index, shot.ToX, shot.ToY, gun.LeavesWide, Tick, Tick + gun.LeavesFor, shot.Team, (byte)Math.Max(0, OwnerOf(shot.Shooter)), false));

    private void DropCrate(int i, Ability ability)
    {
        _supplied ??= Types.Conditions.FirstOrDefault(c => c.Id == "supplied");
        if (_supplied != null) Fields.Add(new Field(_supplied.Index, X[i], Y[i], ability.Radius, Tick, Tick + ability.Amount * Tide.TicksPerSecond, Team[i], Player[i], true));
    }

    /// <summary>How many friends beside it shoot at somebody and have no crate yet.</summary>
    private int FightersBeside(int i, int radius)
    {
        int fighters = 0;
        for (int other = 0; other < Count; other++)
            if (Alive[other] && Team[other] == Team[i] && Aim[other] >= 0 && !IsYoung(other) && Kind[other] != Mover.Air && !Beyond(CellOf(i), X[other], Y[other], radius)) fighters++;
        foreach (Field field in Fields) if (field.Helps && field.Side == Team[i] && !Beyond(CellOf(i), field.X, field.Y, radius)) return 0;
        return fighters;
    }

    private void RunFields()
    {
        if (Fields.Count == 0) return;
        Fields.RemoveAll(f => Tick >= f.Until);
        if (Tick % WorkEvery != 0) return;
        foreach (Field field in Fields)
        {
            Condition what = Types.Conditions[field.What];
            for (int i = 0; i < Count; i++)
                if (Alive[i] && Team[i] == field.Side == field.Helps && !IsUp(i) && Kind[i] != Mover.Fixed && _landsAt[i] == 0 && Square(X[i] - field.X) + Square(Y[i] - field.Y) < Square(field.Radius)) Afflict(i, what, field.Player);
        }
    }
}
