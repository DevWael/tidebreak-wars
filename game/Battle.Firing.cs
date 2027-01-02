using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Shots from the barrel to where they land. The rules know the place and the tick of each; what is here only gives them a barrel,
// a height, a look and what they hit. For the eye only.
public partial class Battle
{
    /// <summary>What the screen remembers of a shot on its way.</summary>
    private sealed class Flying
    {
        public Vector3 Muzzle, Last;   // where it left, and where its smoke ends
        public int Target = -1;        // whom it was aimed at
        public Vector3 Carry;          // how fast the aircraft was that let it go, in m/s: at first it goes on with it
        public float Steep = 1;        // how much of its arc it flies: from an aircraft it goes straight out of its tube
        public Effects.Dress Dress;
        public float Gone, Seed;       // how far it has flown
        public int Seen;               // the last tick in which it was in the air
        public Wing Wing;              // the kind of aircraft that let it go, when its shots are its own
        public Vector3 Out, Along, Twin; // from the hull to the wing it left, the way of the aircraft, and where the smoke of the second of two ends
        public bool Lit;               // its engine burns
        public float Part;             // how much of its way it had gone in the last picture
    }

    private readonly Dictionary<(int Gun, int Start, float X, float Z), Flying> _flying = [];
    private readonly Dictionary<string, Effects.Dress> _dresses = [];
    private readonly List<(int Gun, int Start, float X, float Z)> _landed = [];

    private Effects.Dress DressOf(string army) => _dresses.TryGetValue(army, out Effects.Dress known) ? known : _dresses[army] = Effects.Dress.Of(army);

    /// <summary>A volley leaves. Each shot of it is found in what the rules have in the air, so it lands where and when they say.</summary>
    /// <param name="target">Whom it is aimed at, or -1 for a place.</param>
    private void ShowVolley(Weapon gun, int unit, int target, Vector3 from, Vector3 to)
    {
        if (gun.Id == "snare-hold") _caught[unit] = _clock;
        if (Now.Kind[unit] == Mover.Fixed) Thunders(unit, gun, from, to);
        Effects.Dress dress = DressOf(Match.World.Types[Now.Type[unit]].Army);
        Span<Effects.Round> rounds = stackalloc Effects.Round[Math.Clamp(gun.Volley, 1, 16)];
        int found = 0;
        bool flies = Now.Kind[unit] == Mover.Air && Dressing.Shows;
        Vector3 speed = flies && unit < _before.Count && _before.Alive[unit] && _before.Id[unit] == Now.Id[unit] ? ((Now.Place[unit] - _before.Place[unit]) / (float)TickLength).LimitLength(90) : Vector3.Zero;
        // After a jump both pictures are the same, but a jet never stands in the air.
        if (flies && Match.World.Types[Now.Type[unit]] is { Jet: true } jet && speed.LengthSquared() < 1 && !Now.Landed[unit]) speed = new Vector3(Mathf.Sin(Now.Heading[unit]), 0, Mathf.Cos(Now.Heading[unit])) * jet.Speed / 1000f / (float)TickLength;
        Wing wing = flies ? Effects.WingOf(Match.World.Types[Now.Type[unit]], gun) : Wing.None;
        Vector3 along = new(Mathf.Sin(Now.Heading[unit]), 0, Mathf.Cos(Now.Heading[unit])), right = new(along.Z, 0, -along.X);
        foreach (ShotView shot in Now.Shots)
        {
            if (shot.Gun != gun.Index || shot.Shooter != Now.Id[unit] || shot.Start < Now.Tick - 1 || found == rounds.Length) continue;
            Vector3 mouth = Now.Type[unit] is var kind && !Match.World.Types[kind].IsBuilding && (wing != Wing.None ? _units.StoreOf(unit, Match.World.Types[kind], Now.Ammo[unit]) : null) is { } hung ? hung : !Match.World.Types[kind].IsBuilding && _units.MouthOf(unit, Match.World.Types[kind], gun, found) is { } tube ? tube : from;
            if (MissileModels.Shows(gun.Flight)) { var key = (shot.Gun, shot.Start, shot.From.X, shot.From.Z); _flying.TryAdd(key, new Flying { Muzzle = mouth, Last = mouth, Carry = speed, Steep = flies ? 0.14f : 1, Target = target, Dress = dress, Seed = Random.Shared.NextSingle(), Wing = wing, Out = right * (mouth - Now.Place[unit]).Dot(right), Along = along, Twin = mouth }); }
            // On the target itself, unless it goes past.
            Vector3 aim = new Vector2(shot.To.X - to.X, shot.To.Z - to.Z).Length() < 1.6f ? to : shot.To with { Y = target >= 0 && Now.Kind[target] == Mover.Air ? to.Y : shot.To.Y + 0.4f };
            rounds[found++] = new Effects.Round(aim, (shot.Start - Now.Tick + 1) * (float)TickLength, Math.Max(0.05f, (shot.Land - shot.Start) * (float)TickLength)) { From = mouth == from ? null : mouth };
        }
        // Nothing in the air: it is there at once.
        if (found == 0) rounds[found++] = new Effects.Round(to, 0, Math.Max(0.05f, gun.FlightTicks((int)(from.DistanceTo(to) * 1000)) * (float)TickLength));
        _effects.Barrels = Now.Kind[unit] == Mover.Foot ? _units.Barrels : null; // what a man holds is no gun of a tank
        _effects.Naval = Now.Kind[unit] == Mover.Ship;
        _effects.Aloft = flies;
        _effects.Rear = Now.Kind[unit] is Mover.Tank or Mover.Hover ? Math.Clamp(new Vector2(from.X - Now.Place[unit].X, from.Z - Now.Place[unit].Z).Length() + 2.6f, 2, 9) : 0;
        if (flies) _effects.Nose = _units.On(unit, Vector3.Back) - _units.On(unit, Vector3.Zero);
        _effects.Flier = wing;
        _effects.Shot(gun, dress, from, to, rounds[..found]);
        _effects.Flier = Wing.None;
        _effects.Naval = _effects.Aloft = false;
        _effects.Barrels = null;
        if (gun.Flight is Flight.Shell or Flight.Lob && Effects.Might(gun) >= 1.2f) Jolt(from, 1 + Effects.Might(gun) * 0.45f); // one feels a great gun, within the setting for it
    }

    /// <summary>What a shot on its way looks like in this picture. Call it for each that is in the air.</summary>
    private void DrawFlying(ShotView shot, Weapon gun, float tick, float delta)
    {
        float all = Math.Max(1, shot.Land - shot.Start), part = Math.Clamp((tick - shot.Start) / all, 0, 1);
        if (!_flying.TryGetValue((shot.Gun, shot.Start, shot.From.X, shot.From.Z), out Flying? flying))
        {
            // In the air already when the picture began: out of the fog, after loading, or after a jump in a replay.
            int shooter = -1;
            for (int n = 0; n < Now.Count && shooter < 0; n++) if (Now.Alive[n] && Now.Id[n] == shot.Shooter) shooter = n;
            float high = shooter >= 0 && Now.Kind[shooter] == Mover.Air ? Math.Max(2, Now.Place[shooter].Y - shot.From.Y) : 2;
            flying = new Flying { Muzzle = shot.From + Vector3.Up * high, Dress = DressOf(shooter >= 0 ? Match.World.Types[Now.Type[shooter]].Army : ArmyOf(gun)), Seed = Random.Shared.NextSingle(), Steep = high > 5 && Dressing.Shows ? 0.14f : 1 };
            flying.Last = MissileModels.Between(gun, flying.Muzzle, shot.To, part, flying.Seed, flying.Steep);
            _flying[(shot.Gun, shot.Start, shot.From.X, shot.From.Z)] = flying;
        }
        Vector3 end = shot.To;
        if (flying.Target >= 0 && Now.Alive[flying.Target] && Now.Kind[flying.Target] == Mover.Air) end.Y = PlaceOf(flying.Target).Y;
        Vector3 carry = MissileModels.Carry(gun, flying.Muzzle, end, flying.Carry * all * (float)TickLength);
        bool powered = flying.Wing is Wing.Dart or Wing.Brute or Wing.Pair or Wing.Bee;
        Vector3 At(float share) => WayOf(flying, gun, end, carry, share, 1);
        Vector3 here = At(part), next = At(part + 0.02f), way = (next - here).Normalized();
        if (gun.Id == "harpoons" && Dressing.Shows) { DrawHarpoon(flying, end, part, shot.Team == Sides.Own, gun); return; }
        // It runs under the surface. From above that would hide it, so there it only goes down when a camera is in the water too.
        bool dives = gun.Flight == Flight.Torpedo && _dive is { Near: true };
        if (dives) { here.Y -= 1.3f * Math.Min(1, part * 7); _dive!.Machines.Run(here, way, (float)(_wet * 21 % Math.Tau), shot.Team == Sides.Own); }
        else if (gun.Id != "talon-charge") _missiles.Draw(gun, here, next - here, shot.Team == Sides.Own, flying.Wing, part);
        if (powered && !flying.Lit && flying.Gone >= Effects.Free) { flying.Lit = true; _effects.Ignites(flying.Wing, flying.Dress, here, way); }
        Vector3 before = flying.Last;
        // So fast that it goes some metres from one picture to the next: its smoke bends with its way all the same.
        if (flying.Wing != Wing.None && delta > 0)
            for (int n = 1, all_ = Math.Clamp((int)(flying.Last.DistanceTo(here) / 1.6f), 1, 6); n < all_; n++)
            {
                float share = Mathf.Lerp(flying.Part, part, n / (float)all_);
                Vector3 at = At(share);
                flying.Last = _effects.Fly(gun, flying.Dress, flying.Last, at, way, flying.Muzzle.DistanceTo(at), flying.Seed, delta, flying.Wing, between: true);
                if (flying.Wing != Wing.Pair) continue;
                Vector3 other = WayOf(flying, gun, end, carry, share, -1);
                flying.Twin = _effects.Fly(gun, flying.Dress, flying.Twin, other, way, flying.Muzzle.DistanceTo(at), flying.Seed * 0.7f, delta, Wing.Pair, between: true);
            }
        flying.Part = part;
        if (flying.Wing != Wing.None) flying.Gone = flying.Muzzle.DistanceTo(here); // or the last piece of its smoke would not fit to the others
        if (flying.Wing is Wing.Pair or Wing.Stick or Wing.Hand or Wing.Silent) DrawBeside(flying, gun, end, carry, part, here, way, shot.Team == Sides.Own, delta);
        flying.Last = dives ? here : _effects.Fly(gun, flying.Dress, flying.Last, here, way, flying.Gone, flying.Seed, delta, flying.Wing);
        flying.Gone = flying.Muzzle.DistanceTo(here);
        if (gun.Flight != Flight.Torpedo) return;
        _terrain.Trails.Track(here);
        if (shot.Team == Sides.Own && (_torpedo.Tick < Now.Tick - 1 || shot.Start <= _torpedo.Start)) _torpedo = (Now.Tick, shot.Start, here, way, end);
        if (delta > 0 && here.Y < WaterLevel && flying.Last != before) Stir(here - way * 2.8f, (before - way * 2.8f) with { Y = here.Y }, 0);
    }

    /// <summary>Where a shot is on its way, from 0 to 1. A missile of a jet falls free of its wing, and then its engine carries it away, faster and faster.</summary>
    /// <param name="hand">1, or -1 for the second of two, into which the missile splits.</param>
    private static Vector3 WayOf(Flying flying, Weapon gun, Vector3 end, Vector3 carry, float share, int hand)
    {
        bool powered = flying.Wing is Wing.Dart or Wing.Brute or Wing.Pair or Wing.Bee;
        Vector3 at = MissileModels.Between(gun, flying.Muzzle, end, powered ? share * (0.45f + 0.55f * share) : share, flying.Seed, flying.Steep) + carry * share * (1 - share) * (1 - share);
        if (powered) at += Swings(flying, share, hand);
        if (flying.Wing is Wing.Stick or Wing.Silent or Wing.Crystal or Wing.Hand)
        {
            // Its aircraft flies on above it, just as fast, and would hide it all the way: so it falls behind and a little to one side.
            at.Y = Mathf.Lerp(flying.Muzzle.Y, end.Y, 0.55f * share + 0.45f * share * share);
            at += (new Vector3(flying.Along.Z, 0, -flying.Along.X) * (flying.Seed < 0.5f ? 38 : -38) - carry * 0.5f) * share * (1 - share) * (1 - share);
        }
        if (flying.Wing == Wing.Glider)
        {
            // The jet is as fast as its bomb and would hide it all the way. So it drops like a stone, then its wings open and carry it flat to where it must be.
            at.Y = Mathf.Lerp(flying.Muzzle.Y, end.Y, 1 - (1 - share) * (1 - share));
            at += new Vector3(flying.Along.Z, 0, -flying.Along.X) * (flying.Seed < 0.5f ? 52 : -52) * share * (1 - share) * (1 - share);
        }
        return at;
    }

    /// <summary>How a missile of a jet leaves the straight line: down and out at first, and then as its kind flies.</summary>
    /// <param name="hand">1, or -1 for the second of two.</param>
    private static Vector3 Swings(Flying flying, float share, int hand)
    {
        Vector3 to = flying.Out.LengthSquared() > 0.01f ? flying.Out.Normalized() : new Vector3(flying.Along.Z, 0, -flying.Along.X);
        float bend = 4 * share * (1 - share), drop = 1.3f * Mathf.Sin(Mathf.Pi * Math.Min(1, share * 2.4f));
        return Vector3.Down * drop + flying.Wing switch
        {
            Wing.Dart => to * 2.4f * bend,
            Wing.Brute => (to * Mathf.Sin(share * 17) + Vector3.Up * Mathf.Cos(share * 17)) * 0.8f * bend, // it screws through the air
            Wing.Pair => (to * Mathf.Cos(share * 11) + Vector3.Up * Mathf.Sin(share * 11)) * hand * 1.7f * bend, // they fly around each other
            _ => to * (1.2f * bend + 0.5f * Mathf.Sin(share * 20) * bend),
        };
    }

    /// <summary>The second of two missiles, which left the other wing, or the other bombs of a row. Only for the eye: the one in the middle is the one that counts.</summary>
    private void DrawBeside(Flying flying, Weapon gun, Vector3 end, Vector3 carry, float part, Vector3 here, Vector3 way, bool ours, float delta)
    {
        if (flying.Wing == Wing.Silent) { _missiles.Silk(here, way, part); return; }
        if (flying.Wing == Wing.Hand)
        {
            Vector3 right = new(flying.Along.Z, 0, -flying.Along.X);
            foreach (float far in (ReadOnlySpan<float>)[-1, 1]) _missiles.Draw(gun, here + (flying.Along * 2.6f + right * 1.6f) * far * part + Vector3.Up * 0.5f * Mathf.Sin(part * 9 + far * 2), (way + Vector3.Up * 1.3f * Mathf.Sin(part * 14 + far)).Normalized(), ours, Wing.Hand);
            return;
        }
        if (flying.Wing == Wing.Stick)
        {
            foreach (float far in (ReadOnlySpan<float>)[-4.6f, 4.6f]) _missiles.Draw(gun, here + flying.Along * far * part + Vector3.Up * far * 0.16f, way, ours, Wing.Stick);
            return;
        }
        Vector3 place = WayOf(flying, gun, end, carry, part, -1), goes = (WayOf(flying, gun, end, carry, part + 0.02f, -1) - place).Normalized();
        _missiles.Draw(gun, place, goes, ours, Wing.Pair, part);
        flying.Twin = _effects.Fly(gun, flying.Dress, flying.Twin, place, goes, flying.Gone, flying.Seed * 0.7f, delta, Wing.Pair);
        if (!flying.Lit && flying.Gone >= Effects.Free) _effects.Ignites(Wing.Pair, flying.Dress, place, goes);
    }

    /// <summary>An iron shaft that flies over the water and pulls its rope behind it. docs/air-sea-guns.md</summary>
    private void DrawHarpoon(Flying flying, Vector3 end, float part, bool ours, Weapon gun)
    {
        Vector3 At(float share) => flying.Muzzle.Lerp(end + Vector3.Up * 0.8f, share) + Vector3.Up * flying.Muzzle.DistanceTo(end) * 0.05f * 4 * share * (1 - share);
        Vector3 head = At(part), way = (At(part + 0.02f) - head).Normalized(), tail = head - way * 3.4f;
        _missiles.Draw(gun, head, way, ours);
        _domes.Cable(tail, head, 0.22f);
        // The rope hangs a little.
        Vector3 last = flying.Muzzle;
        for (int n = 1; n <= 4; n++)
        {
            float share = n / 4f;
            Vector3 next = flying.Muzzle.Lerp(tail, share) + Vector3.Down * 0.05f * flying.Muzzle.DistanceTo(tail) * 4 * share * (1 - share);
            _domes.Cable(last, next, 0.07f);
            last = next;
        }
        flying.Last = head;
    }

    private (int Tick, int Start, Vector3 Place, Vector3 Way, Vector3 To) _torpedo = (-100, 0, default, default, default);
    /// <summary>The first torpedo of the player that runs now, for a camera that goes with it.</summary>
    internal (int Start, Vector3 Place, Vector3 Way, Vector3 To)? TorpedoOnItsWay => _torpedo.Tick >= Now.Tick - 1 ? (_torpedo.Start, _torpedo.Place, _torpedo.Way, _torpedo.To) : null;

    /// <summary>What was hit at a place, and how high.</summary>
    /// <param name="slot">The unit, or -1.</param>
    private (Struck On, Vector3 Place) StruckAt(Weapon gun, int slot, Vector3 place, bool wet, bool onWall)
    {
        if (onWall) return (Struck.Stone, place);
        if (slot >= 0)
        {
            Snapshot seen = Now.Alive[slot] ? Now : _before;
            UnitType type = Match.World.Types[Now.Type[slot]];
            return seen.Kind[slot] switch
            {
                Mover.Foot => (Struck.Men, place),
                Mover.Air => (Struck.Air, place with { Y = Math.Max(place.Y, seen.Place[slot].Y + 0.5f) }),
                Mover.Fixed => (type.OnWater ? Struck.Steel : Struck.Stone, place + Vector3.Up * 1.2f),
                Mover.Ship => (Struck.Steel, place + Vector3.Up * 1.6f),
                _ => (Struck.Steel, place),
            };
        }
        if (gun.Prefers[(int)Armour.Air] > 0 && gun.Prefers[(int)Armour.Heavy] == 0)
        {
            // Past an aircraft: it bursts as high as that flies.
            float best = 30 * 30, high = 13;
            for (int i = 0; i < Now.Count; i++)
                if (Now.Alive[i] && Now.Kind[i] == Mover.Air && !Now.Landed[i] && (Now.Place[i] - place) with { Y = 0 } is var way && way.LengthSquared() < best) (best, high) = (way.LengthSquared(), Now.Place[i].Y - place.Y);
            return (Struck.Air, place + Vector3.Up * Math.Max(3, high));
        }
        if (wet) return (Struck.Water, place);
        // What the sea covers at other times is dark and heavy.
        return (Map.Ground[CellAt(place)] < Tide.FloodLevel ? Struck.WetSand : Struck.Ground, place);
    }

    /// <summary>A shot lands where the rules say, in this moment.</summary>
    private void ShowHit(Weapon gun, int slot, Vector3 place, bool wet, bool onWall)
    {
        (Struck on, Vector3 spot) = StruckAt(gun, slot, place, wet, onWall);
        // The one of the last picture that was to land here tells where it came from.
        ShotView? came = null;
        float nearest = 7 * 7;
        foreach (ShotView shot in _before.Shots)
            if (shot.Gun == gun.Index && shot.Land <= Now.Tick + 1 && new Vector2(shot.To.X - place.X, shot.To.Z - place.Z).LengthSquared() is var far && far < nearest) (nearest, came) = (far, shot);
        Vector3 way = came is { } one ? (one.To - one.From).Normalized() : Vector3.Zero;
        Flying? flying = null;
        Effects.Dress dress = came is { } other && _flying.TryGetValue((other.Gun, other.Start, other.From.X, other.From.Z), out flying) ? flying.Dress : DressOf(ArmyOf(gun));
        _onSkin = false;
        if (OnShield(slot, place, way) is { } skin) { _onSkin = true; _domes.Hit(skin.Slot); _effects.Land(gun, dress, Struck.Air, skin.At, way); return; }
        _effects.Land(gun, dress, on, spot, way);
        if (flying is { Wing: not Wing.None }) _effects.Lands(flying.Wing, dress, on, spot, way, flying.Along);
        if (on == Struck.Stone && slot >= 0 && way != Vector3.Zero && IsNaval(gun)) _effects.Broadside(gun, spot, way);
        SlagLands(gun, spot, wet);
        if (wet) GoesOff(gun, slot, spot);
        if (onWall) _walls.Strikes(place, way);
        Shakes(gun, slot, way);
        Marks(gun, slot, way);
        if (gun.Damage >= 400 && gun.Blast < 6000 && gun.Flight is Flight.Missile or Flight.Shell) Jolt(spot, 2.3f);
    }

    private bool _onSkin; // the last hit burst on a shield, and leaves nothing on the ground
    /// <summary>A shot at a giant whose shield stands bursts on its skin, not at his feet. Null when none is in the way.</summary>
    private (int Slot, Vector3 At)? OnShield(int slot, Vector3 place, Vector3 way)
    {
        if (way == Vector3.Zero) return null;
        foreach (GiantView giant in Now.Giants)
        {
            if (giant.Shield <= 0.03f || slot >= 0 && slot != giant.Slot || !Now.Alive[giant.Slot]) continue;
            Vector3 middle = Now.Place[giant.Slot];
            if (new Vector2(place.X - middle.X, place.Z - middle.Z).Length() > 26) continue;
            Vector3 back = -way with { Y = Math.Max(-way.Y, 0.1f) };
            return (giant.Slot, middle + back / new Vector3(back.X / 27, back.Y / 67, back.Z / 27).Length());
        }
        return null;
    }

    private bool[]? _naval; // of each weapon: a ship carries it

    private bool IsNaval(Weapon gun)
    {
        if (_naval == null) { _naval = new bool[Match.World.Types.Weapons.Length]; foreach (UnitType type in Match.World.Types.All) if (type.Mover == Mover.Ship) foreach (Weapon one in type.Guns) _naval[one.Index] = true; }
        return _naval[gun.Index];
    }

    private readonly Dictionary<int, string> _armies = []; // of each weapon: who has it

    private string ArmyOf(Weapon gun)
    {
        if (!_armies.TryGetValue(gun.Index, out string? army)) _armies[gun.Index] = army = Match.World.Types.All.FirstOrDefault(t => t.Guns.Contains(gun))?.Army ?? "none";
        return army;
    }

    /// <summary>Forgets what has landed. Once in each tick.</summary>
    private void ForgetLanded()
    {
        if (_flying.Count == 0) return;
        foreach (ShotView shot in Now.Shots) if (_flying.TryGetValue((shot.Gun, shot.Start, shot.From.X, shot.From.Z), out Flying? flying)) flying.Seen = Now.Tick;
        _landed.Clear();
        foreach (var (key, flying) in _flying) if (flying.Seen < Now.Tick) _landed.Add(key);
        foreach (var key in _landed) _flying.Remove(key);
    }
}
