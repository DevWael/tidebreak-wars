using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What goes with the units that everybody has, by country: so an army is told from the others from its first squad on. Only a look. docs/ten-countries.md
public partial class Battle
{
    private Companions _companions = null!;
    private readonly Fellow[] _fellows = new Fellow[Snapshot.Capacity];
    /// <summary>Who had something with him in the last picture, and who has it in this one. How many units of each player could have it, then and now.</summary>
    private List<(int Unit, int Player, Vector3 Place)> _carriers = [], _carriersNow = [];
    private int[] _could = new int[World.MostPlayers], _couldNow = new int[World.MostPlayers];
    /// <summary>In a real battle they all go: white puffs look like smoke there, and balloons lie over the tanks. How many of each player fight, and until when it is loud.</summary>
    private readonly int[] _fighters = new int[World.MostPlayers];
    private readonly double[] _loudUntil = new double[World.MostPlayers];
    private const int InBattle = 10;
    private const double Quiet = 5; // s

    /// <summary>Where the one beside a unit is: it comes after it a little late.</summary>
    private struct Fellow { public int Id; public Vector3 Place; public float Heading, Phase, Size, Speed; public Vector2 Tips; }

    /// <summary>So far from each other are those of one army (m).</summary>
    private static float ApartOf(Company company) => company switch { Company.Balloons => 22, Company.Dragons => 18, _ => 9 };

    /// <summary>One of them for so many units, or one would see them and not the army.</summary>
    private static int ForEach => Video.Get(Setting.Effects) == 0 ? 8 : 4;

    private void BeginCompanies()
    {
        _companions.Begin(Camera);
        (_carriers, _carriersNow, _could, _couldNow) = (_carriersNow, _carriers, _couldNow, _could);
        _carriersNow.Clear();
        Array.Clear(_couldNow);
        for (int p = 0; p < _fighters.Length; p++) if (_fighters[p] > InBattle) _loudUntil[p] = _clock + Quiet;
        Array.Clear(_fighters);
    }

    private void DrawCompany(int i, UnitType type, Vector3 place, float heading, float level, float delta)
    {
        Company company = Companions.Of(Match.Setup.Players[Now.Player[i]].Country);
        // Only with what the whole union has: its own things say it by themselves.
        if (company == Company.None || Companions.Away || _zoom > 340 || type.Army is not ("nato" or "soviet") || Now.Depths[i] != Depth.None || type.IsGiant) return;
        if (Now.Aim[i] >= 0) _fighters[Now.Player[i]]++;
        bool foot = Now.Kind[i] == Mover.Foot, air = Now.Kind[i] == Mover.Air, ship = Now.Kind[i] == Mover.Ship;
        if (air || company == Company.Dogs && !foot || company == Company.Dragons && !foot && !ship || company is Company.Balloons or Company.Snow or Company.Falcons && foot) return;
        ref Fellow one = ref _fellows[i];
        if (one.Id != Now.Id[i] + 1 || one.Place.DistanceSquaredTo(place) > 30 * 30) one = new Fellow { Id = Now.Id[i] + 1, Place = Goal(company, i, place, heading), Heading = heading, Phase = i * 1.7f };
        // A burning unit goes alone: its smoke has to be seen.
        bool flies = Now.Health[i] >= 0.6f && _clock >= _loudUntil[Now.Player[i]] && (company == Company.Snow || Chosen(company, i, place));
        one.Size = Mathf.MoveToward(one.Size, flies ? 1 : 0, delta * 1.6f);
        Vector3 goal = Goal(company, i, place, heading), before = one.Place;
        one.Place = before.Lerp(goal, 1 - Mathf.Exp(-delta * (company == Company.Dogs ? 3.4f : 1.7f)));
        if (one.Size <= 0.01f || !_companions.Sees(place)) return;
        float clock = (float)_clock + i * 1.37f;
        Color coat = Sides.CoatOf(Now.Team[i], Now.Player[i]); // what flies over an army may not have the colour of another one
        switch (company)
        {
            case Company.Dogs: DrawDog(ref one, before, goal, i, level, clock, delta); break;
            case Company.Balloons: _companions.Balloon(_units.PlaceOn(i, UnitModels.MountOf(type).RearTop with { X = 0 }), one.Place, coat, clock, one.Size); break;
            case Company.Dragons: _companions.Dragon(place + Vector3.Up * (ship ? 4 : 1.6f), one.Place, coat, clock, one.Size); break;
            case Company.Falcons: _companions.Falcon(one.Place, coat, clock, one.Size * FromHigh); break;
            case Company.Snow: DrawSnow(i, type, place, heading, level, delta, one.Size); break;
        }
    }

    /// <summary>What is small grows a little when one looks from high above.</summary>
    private float FromHigh => Mathf.Lerp(1, 1.4f, Mathf.SmoothStep(80, 210, _zoom));

    /// <summary>What goes with a unit just now, for the self-test.</summary>
    public Company CompanyAt(int i) => Now.Alive[i] && _fellows[i].Id == Now.Id[i] + 1 && _fellows[i].Size > 0.5f ? Companions.Of(Match.Setup.Players[Now.Player[i]].Country) : Company.None;

    public bool CarriesCompany(int i) => _carriersNow.Any(c => c.Unit == i);

    /// <summary>On the ground, away from who looks.</summary>
    private Vector3 Beyond() => (-Camera.GlobalBasis.Z with { Y = 0 }).Normalized();

    private Vector3 Goal(Company company, int i, Vector3 place, float heading)
    {
        (float sin, float cos) = MathF.SinCos(heading);
        float high = Now.Kind[i] == Mover.Ship ? 4 : 0;
        return company switch
        {
            Company.Dogs => place + new Vector3(sin * 1.2f + cos * 3.1f, 0, cos * 1.2f - sin * 3.1f),
            Company.Balloons => place + Vector3.Up * (8.5f + high) + Beyond() * 6, // straight above it hid its own tank from the camera
            Company.Dragons => place + new Vector3(1.6f, 7.5f + high, 0.6f),
            _ => place + Vector3.Up * (8 + high),
        };
    }

    /// <summary>One for about four units, and not two close together. Who has it keeps it, or they would jump from one to the other.</summary>
    private bool Chosen(Company company, int i, Vector3 place)
    {
        int player = Now.Player[i], most = (Math.Max(_could[player], 1) + ForEach - 1) / ForEach, had = 0, have = 0;
        _couldNow[player]++;
        bool mine = false;
        foreach ((int unit, int of, _) in _carriers) if (of == player) { had++; mine |= unit == i; }
        foreach ((_, int of, _) in _carriersNow) if (of == player) have++;
        if (have >= most || !mine && Math.Max(had, have) >= most) return false;
        float apart = ApartOf(company) * (mine ? 0.7f : 1);
        foreach ((int unit, int of, Vector3 at) in _carriersNow) if (of == player && at.DistanceSquaredTo(place) < apart * apart) return false;
        if (!mine) foreach ((int unit, int of, Vector3 at) in _carriers) if (of == player && at.DistanceSquaredTo(place) < apart * apart) return false;
        _carriersNow.Add((i, player, place));
        return true;
    }

    private void DrawDog(ref Fellow dog, Vector3 before, Vector3 goal, int i, float level, float clock, float delta)
    {
        var way = new Vector2(dog.Place.X - before.X, dog.Place.Z - before.Z);
        float speed = delta > 0 ? way.Length() / delta : 0;
        float was = dog.Heading, slower = dog.Speed;
        if (speed > 0.5f) dog.Heading = Mathf.LerpAngle(dog.Heading, Mathf.Atan2(way.X, way.Y), 1 - Mathf.Exp(-7 * delta));
        dog.Phase = (dog.Phase + speed * delta * 1.9f) % (40 * Mathf.Tau);
        if (delta > 0)
        {
            // It leans into the start and the turn, and sits back when it stops.
            dog.Speed += (speed - dog.Speed) * (1 - Mathf.Exp(-9 * delta));
            var wants = new Vector2(Mathf.Clamp(Mathf.AngleDifference(was, dog.Heading) / delta * speed * 0.022f, -0.24f, 0.24f), Mathf.Clamp((dog.Speed - slower) / delta * 0.030f, -0.22f, 0.22f));
            dog.Tips += (wants - dog.Tips) * (1 - Mathf.Exp(-8 * delta));
        }
        // It swims where the squad swims, and stands on what the squad stands on.
        float ground = FootAt(dog.Place.X, dog.Place.Z);
        dog.Place.Y = Math.Abs(ground - goal.Y) > 3 ? goal.Y : Math.Max(ground, level - 1.35f);
        _companions.Dog(dog.Place, dog.Heading, Sides.CoatOf(Now.Team[i], Now.Player[i]), dog.Phase, Math.Clamp(dog.Speed / 4, 0, 1), clock, dog.Size * FromHigh, dog.Tips);
    }

    private void DrawSnow(int i, UnitType type, Vector3 place, float heading, float level, float delta, float size)
    {
        Mount mount = UnitModels.MountOf(type);
        var unit = new Transform3D(_units.TurnOf(i), _units.PlaceOn(i, Vector3.Zero));
        // The colour of the side stays free: a heap at the back, and in a small army more of it.
        _couldNow[Now.Player[i]]++;
        bool few = Video.Get(Setting.Effects) == 0, crowd = few || _could[Now.Player[i]] > 4; // five white roofs in a base had no side any more
        float wide = 0.95f * mount.Size * size;
        for (int side = -1; side <= 1; side += 2)
            if (side > 0 || !crowd) _companions.Snow(unit, mount.RearTop with { X = side * mount.RearTop.X }, wide * (side > 0 ? 1 : 0.85f), side * 0.6f + i);
        if (!crowd) _companions.Snow(unit, mount.FrontTop with { X = (i % 2 * 2 - 1) * mount.FrontTop.X }, wide * 0.8f, i * 2);
        if (Now.Moving[i] && Now.Kind[i] != Mover.Ship && _zoom < 290 && !few && size > 0.9f && place.Y > level) _effects.Powder(_units.PlaceOn(i, new Vector3(0, 0.1f, mount.Rear * 0.9f)), new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading)), mount.Half, delta);
    }
}
