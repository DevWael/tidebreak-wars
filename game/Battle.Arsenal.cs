using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the big arsenal shows on the battlefield: conditions of units, domes, how far a building helps, and drones that fly home.
public partial class Battle
{
    private const float SplitBeamLasts = 0.45f;
    private readonly DomeModels _domes;
    private readonly List<(Weapon Gun, Vector3 From, Vector3 To, double Start, int Team)> _homing = [];
    private readonly int[] _iced = new int[Snapshot.Capacity]; // the id of the one in ice, so that nobody else gets rid of it
    private static readonly Color Shielded = new(0.30f, 0.72f, 1f), Foreign = new(1f, 0.42f, 0.30f);

    /// <summary>What a unit or a building suffers from. Call it for each that is in sight, in every frame.</summary>
    private void DrawAilments(int i, UnitType type, Vector3 place, float heading, float delta)
    {
        bool iced = Now.Suffers(i, ConditionLook.Ice);
        if (iced) _domes.Ice(place, heading, Math.Clamp(type.Reach / 1000f, 0.9f, 7) * (type.Mover == Mover.Foot ? 1.3f : 1));
        else if (_iced[i] == Now.Id[i] && _before.Alive[i]) _effects.Thaw(place + Vector3.Up);
        _iced[i] = iced ? Now.Id[i] : -1;
        if (Now.Ails[i] == 0) return;
        Vector3 middle = place + Vector3.Up * (type.IsBuilding ? 4 : 1.4f);
        if (Now.Suffers(i, ConditionLook.Frost)) _effects.Freeze(middle, 0.3f + Now.Drag[i], delta);
        if (Now.Suffers(i, ConditionLook.Mark)) Target(place + Vector3.Up * 0.5f, Math.Clamp(type.Reach / 1000f, 1.8f, 9) + 0.8f, delta);
        if (Now.Suffers(i, ConditionLook.Drums) && Now.Moving[i]) _effects.Drummed(place, delta);
        if (Now.Suffers(i, ConditionLook.Light)) _effects.Lit(middle, Math.Clamp(type.Reach / 1000f, 1.2f, 7), delta);
        if (Now.Suffers(i, ConditionLook.Supply)) _effects.Supplied(middle, delta);
        if (Now.Suffers(i, ConditionLook.Dust) && Now.Moving[i]) _effects.Salted(place, delta);
        if (Now.Suffers(i, ConditionLook.Sparks)) { _effects.Jammed(middle, delta); _sounds.PlayAt("zap", place, again: true); }
    }

    /// <summary>What belongs to a building besides its walls.</summary>
    private void DrawReach(int i, UnitType type, Vector3 place, float level)
    {
        if (type.Dome > 0 && ShowsDome(i)) _domes.Dome(i, new Vector3(place.X, Math.Max(level, place.Y - 2), place.Z), type.Dome / 1000f, Now.Store[i], Now.Dome[i], IsEnemy(i) ? Foreign : Shielded);
        if (Now.Aim[i] is >= 0 and var held && Now.Alive[held] && Now.Suffers(held, ConditionLook.Cable) && Match.World.Types.GunFor(type.Index, Now.Type[held]) is { Puts.Look: ConditionLook.Cable })
            _domes.Cable(_buildings.Fire(i, type, PlaceOf(held), false), PlaceOf(held) + Vector3.Up * 1.2f);
        if (!Selected.Contains(i)) return;
        foreach (float radius in ReachesOf(type)) Dots(place, level, radius, new Color(0.35f, 0.8f, 1f, 0.7f));
    }

    /// <summary>Circles, rings and shields are there for who is chosen or under the mouse. All others leave the ground free.</summary>
    private bool Points(int i) => Selected.Contains(i) || HoverUnit == i || Filmed || Photo != null;
    private bool PointsAt(Vector3 place, float within) => Filmed || Photo != null || !PointerOnScreen && Pointer is { } at && new Vector2(at.X - place.X, at.Z - place.Z).LengthSquared() < within * within;
    /// <summary>Whether the name over a vent or a place is wanted: the mouse is there, or Alt is held.</summary>
    public bool ShowsNames(Vector3 place, float within) => Input.IsKeyPressed(Key.Alt) || Look.AllKeys || PointsAt(place, within);
    /// <summary>A dome also shows itself for a moment when it is hit, and while it is down or grows back.</summary>
    private bool ShowsDome(int i) => Points(i) || _domes.WasHit(i, 2.5) || Placing >= 0 && Match.World.Types[Placing].Dome > 0;

    /// <summary>How far a building works on others besides shooting, in m.</summary>
    public IEnumerable<float> ReachesOf(UnitType type)
    {
        if (type.Dome > 0) yield return type.Dome / 1000f;
        if (type.Aura != null) yield return type.AuraReach / 1000f;
        if (type.Returns > 0) yield return type.ReturnsWithin / 1000f;
        foreach (Bond bond in Match.World.Types.Bonds) if (bond.Taker == type.Index) { yield return bond.Reach / 1000f; break; }
    }

    /// <summary>What happened to conditions, domes and beams in the last tick.</summary>
    private void ReactToArsenal(Event happened)
    {
        int unit = happened.Unit, other = happened.Other;
        var place = new Vector3(happened.X / 1000f, 0, happened.Y / 1000f);
        switch (happened.Kind)
        {
            case EventKind.Arced:
                if (!Shown(unit) || !Shown(other)) return;
                Vector3 from = SpotOf(unit), to = SpotOf(other);
                if (Match.World.Types.Weapons[happened.X].Flight == Flight.Lightning) _effects.Lightning(from, to, 0.75f);
                else _effects.Beam(from, to, IsEnemy(unit) ? new Color("8fd8ff") : new Color("ffb27a"), 1.3f, SplitBeamLasts);
                return;
            case EventKind.Afflicted:
                _sounds.PlayAt(Match.World.Types.Conditions[other].Look switch { ConditionLook.Ice => "freeze", ConditionLook.Sparks => "power_down", _ => "" }, Now.Place[unit]);
                return;
            case EventKind.Swallowed:
                Vector3 middle = Now.Place[unit];
                float radius = Match.World.Types[Now.Type[unit]].Dome / 1000f, far = new Vector2(place.X - middle.X, place.Z - middle.Z).Length();
                // On the skin, where the shot came through.
                float side = Math.Min(1, far / radius);
                Vector3 skin = place with { Y = middle.Y + radius * DomeModels.Flat * Mathf.Sqrt(1 - side * side) + 0.5f };
                _domes.Hit(unit);
                _effects.Swallow(skin);
                _sounds.PlayAt("dome_hit", skin);
                return;
            case EventKind.DomeDown:
                _effects.Break(Now.Place[unit], Match.World.Types[Now.Type[unit]].Dome / 1000f);
                _sounds.PlayAt("dome_down", Now.Place[unit]);
                if (Now.Player[unit] == Player) Say(T("Shield down. Recharging"));
                return;
            case EventKind.PaidBack:
                if (!Shown(other)) return;
                _effects.Lightning(SpotOf(unit) + Vector3.Up * 3, SpotOf(other), 0.45f);
                _sounds.PlayAt("zap", Now.Place[unit]);
                return;
            case EventKind.CameThrough:
                _effects.Whirl(Now.Place[unit]);
                return;
        }

        bool Shown(int i) => Now.Alive[i] || _before.Alive[i];
        Vector3 SpotOf(int i) => (Now.Alive[i] ? Now : _before).Place[i] + Vector3.Up * 1.8f;
    }

    /// <summary>A drone that has dropped its load flies back to where it came from.</summary>
    private void SendHome(Weapon gun, Vector3 place)
    {
        ShotView? came = null;
        foreach (ShotView shot in _before.Shots)
            if (Match.World.Types.Weapons[shot.Gun] == gun && (came == null || Away(shot) < Away(came.Value))) came = shot;
        if (came is { } one) _homing.Add((gun, place with { Y = 0 } + Vector3.Up * one.To.Y, one.From, _clock, one.Team));
        float Away(ShotView shot) => new Vector2(shot.To.X - place.X, shot.To.Z - place.Z).LengthSquared() + Math.Abs(shot.Land - Now.Tick) * 4;
    }

    private void DrawHoming()
    {
        _homing.RemoveAll(h => (_clock - h.Start) * h.Gun.Speed * Tide.TicksPerSecond / 1000 > h.From.DistanceTo(h.To));
        foreach ((Weapon gun, Vector3 from, Vector3 to, double start, int team) in _homing)
        {
            float part = (float)((_clock - start) * gun.Speed * Tide.TicksPerSecond / 1000) / Math.Max(1, from.DistanceTo(to));
            Vector3 here = MissileModels.On(gun, from, to, part) + Vector3.Up * 3 * Mathf.Sin(part * Mathf.Pi);
            if (team != Side && !Now.Sees(here)) continue; // where it lives is not told
            _missiles.Draw(gun, here, to - from, team == Sides.Own);
        }
    }
}
