using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What goes with the units that everybody has, by country: so an army is told from the others from its first squad on. Only a look. docs/ten-countries.md
public partial class Battle
{
    private Companions _companions = null!;
    private readonly Fellow[] _fellows = new Fellow[Snapshot.Capacity];
    private readonly List<(Company, int, Vector3)> _carriers = [];

    /// <summary>Where the one beside a unit is: it comes after it a little late.</summary>
    private struct Fellow { public int Id; public Vector3 Place; public float Heading, Phase, Size; }

    /// <summary>So far from each other fly the large ones of one army (m).</summary>
    private static float ApartOf(Company company) => company switch { Company.Balloons => 22, Company.Dragons => 18, _ => 0 };

    private void DrawCompany(int i, UnitType type, Vector3 place, float heading, float level, float delta)
    {
        Company company = Companions.Of(Match.Setup.Players[Now.Player[i]].Country);
        // Only with what the whole union has: its own things say it by themselves.
        if (company == Company.None || _zoom > 340 || type.Army is not ("nato" or "soviet") || Now.Depths[i] != Depth.None || type.IsGiant) return;
        bool foot = Now.Kind[i] == Mover.Foot, air = Now.Kind[i] == Mover.Air, ship = Now.Kind[i] == Mover.Ship;
        if (air || company == Company.Dogs && !foot || company == Company.Dragons && !foot && !ship || company is Company.Balloons or Company.Snow or Company.Falcons && foot) return;
        ref Fellow one = ref _fellows[i];
        if (one.Id != Now.Id[i] + 1 || one.Place.DistanceSquaredTo(place) > 30 * 30) one = new Fellow { Id = Now.Id[i] + 1, Place = Goal(company, i, place, heading), Heading = heading, Phase = i * 1.7f };
        bool flies = Alone(company, i, place);
        one.Size = Mathf.MoveToward(one.Size, flies ? 1 : 0, delta * 1.6f);
        Vector3 goal = Goal(company, i, place, heading), before = one.Place;
        one.Place = before.Lerp(goal, 1 - Mathf.Exp(-delta * (company == Company.Dogs ? 3.4f : 1.7f)));
        if (one.Size <= 0.01f || !_companions.Sees(place)) return;
        float clock = (float)_clock + i * 1.37f;
        switch (company)
        {
            case Company.Dogs: DrawDog(ref one, before, goal, i, level, clock, delta); break;
            case Company.Balloons: _companions.Balloon(_units.PlaceOn(i, UnitModels.MountOf(type).RearTop with { X = 0 }), one.Place, clock, one.Size); break;
            case Company.Dragons: _companions.Dragon(place + Vector3.Up * (ship ? 4 : 1.6f), one.Place, clock, one.Size); break;
            case Company.Falcons: _companions.Falcon(one.Place, clock, one.Size * FromHigh); break;
            case Company.Snow: DrawSnow(i, type, place, heading, level, delta, one.Size); break;
        }
    }

    /// <summary>What is small grows a little when one looks from high above.</summary>
    private float FromHigh => Mathf.Lerp(1, 1.4f, Mathf.SmoothStep(80, 210, _zoom));

    /// <summary>What goes with a unit just now, for the self-test.</summary>
    public Company CompanyAt(int i) => _fellows[i].Id == Now.Id[i] + 1 && _fellows[i].Size > 0.5f ? Companions.Of(Match.Setup.Players[Now.Player[i]].Country) : Company.None;

    private Vector3 Goal(Company company, int i, Vector3 place, float heading)
    {
        (float sin, float cos) = MathF.SinCos(heading);
        float high = Now.Kind[i] == Mover.Ship ? 4 : 0;
        return company switch
        {
            Company.Dogs => place + new Vector3(sin * 1.2f + cos * 3.1f, 0, cos * 1.2f - sin * 3.1f),
            Company.Balloons => place + Vector3.Up * (8.5f + high),
            Company.Dragons => place + new Vector3(1.6f, 7.5f + high, 0.6f),
            _ => place + Vector3.Up * (8 + high),
        };
    }

    /// <summary>Of those who are close together only the first one has something in the air, or it would be a cloud of them.</summary>
    private bool Alone(Company company, int i, Vector3 place)
    {
        float apart = ApartOf(company) * (_fellows[i].Size > 0.5f ? 0.8f : 1);
        if (apart <= 0) return true;
        foreach ((Company other, int player, Vector3 at) in _carriers)
            if (other == company && player == Now.Player[i] && at.DistanceSquaredTo(place) < apart * apart) return false;
        _carriers.Add((company, Now.Player[i], place));
        return true;
    }

    private void DrawDog(ref Fellow dog, Vector3 before, Vector3 goal, int i, float level, float clock, float delta)
    {
        var way = new Vector2(dog.Place.X - before.X, dog.Place.Z - before.Z);
        float speed = delta > 0 ? way.Length() / delta : 0;
        if (speed > 0.5f) dog.Heading = Mathf.LerpAngle(dog.Heading, Mathf.Atan2(way.X, way.Y), 1 - Mathf.Exp(-9 * delta));
        dog.Phase += speed * delta * 2.1f;
        // It swims where the squad swims, and stands on what the squad stands on.
        float ground = FootAt(dog.Place.X, dog.Place.Z);
        dog.Place.Y = Math.Abs(ground - goal.Y) > 3 ? goal.Y : Math.Max(ground, level - 1.35f);
        _companions.Dog(dog.Place, dog.Heading, Sides.CoatOf(Now.Team[i], Now.Player[i]), dog.Phase, Math.Clamp(speed / 4, 0, 1), clock, dog.Size * FromHigh);
    }

    private void DrawSnow(int i, UnitType type, Vector3 place, float heading, float level, float delta, float size)
    {
        Mount mount = UnitModels.MountOf(type);
        var unit = new Transform3D(_units.TurnOf(i), _units.PlaceOn(i, Vector3.Zero));
        float wide = 1.15f * mount.Size * size;
        for (int side = -1; side <= 1; side += 2)
        {
            _companions.Snow(unit, mount.RearTop with { X = side * mount.RearTop.X }, wide * (side > 0 ? 1 : 0.85f), side * 0.6f + i);
            _companions.Snow(unit, mount.FrontTop with { X = side * mount.FrontTop.X }, wide * (side > 0 ? 0.75f : 0.9f), side + i * 2);
            _companions.Snow(unit, mount.Middle with { X = side * mount.Middle.X * 1.25f }, wide * (side > 0 ? 0.8f : 0.6f), side * 2 + i);
        }
        if (Now.Moving[i] && Now.Kind[i] != Mover.Ship && _zoom < 290) _effects.Powder(_units.PlaceOn(i, new Vector3(0, 0.3f, mount.Rear * 0.95f)), new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading)), mount.Half, delta);
    }
}
