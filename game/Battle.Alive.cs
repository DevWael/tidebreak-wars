using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Vehicles that live: what Alive.cs has to know of them. docs/alive.md
public partial class Battle
{
    private Alive _alive = null!;
    /// <summary>Of tank crews, in the order of countries.csv; the last is for who has no country.</summary>
    private static readonly Color[] Overalls = [new("8a8d72"), new("9a9070"), new("7c8478"), new("a8986c"), new("848a60"), new("7a7868"), new("77794a"), new("b09a70"), new("827a50"), new("8c8a70"), new("85856e")];

    private void SetUpAlive() => AddChild(_alive = new Alive(_terrain.Land, Map, _units, _effects));

    private void BeginAlive(float level, float delta) => _alive.Begin(Camera.GlobalPosition, _clock, level, delta, _weather.Falls.Rain, _weather.Falls.Snow);

    /// <summary>For each vehicle that drives, once it is drawn: then one knows where its hatch is.</summary>
    private void DrawAlive(int i, UnitType type, Vector3 place, Basis turn)
    {
        if (Now.Depths[i] != Depth.None || type.Chain || type.Figures > 1 || Now.Crosses[i] == Crossing.Leap) return;
        bool digs = type.Role == Role.GoldTruck && (Now.Hauls[i] == TruckJob.Digging || i < _before.Count && _before.Alive[i] && Now.Load[i] > _before.Load[i]);
        int country = (int)Paint.Of(Now.Team[i], Now.Player[i]).A / 2;
        bool soviet = type.Army == "soviet" || country is >= 5 and < 10;
        _alive.One(i, type, place, _terrain.Land.HeightAt(place.X, place.Z), turn, new Doing(Now.Id[i], Now.Moving[i], Now.Aim[i] >= 0, digs, Now.Afloat[i], Now.Health[i], soviet, Overalls[Math.Clamp(country, 0, 10)]));
    }
}
