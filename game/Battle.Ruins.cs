using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Buildings that are hit, burn and fall, for the eye only: docs/hits-buildings.md. Which pieces go and where they fall: Collapse.Buildings.cs.
public partial class Battle
{
    private const float RuinStays = 100; // s
    private static readonly float[] Worse = [1, 0.75f, 0.50f, 0.25f]; // the health below which each state of damage begins
    private static readonly int[] MostWounds = [10, 20, 32];          // buildings that stand with holes, by the setting Effects

    /// <summary>A building that stands with holes.</summary>
    private sealed class Hole
    {
        public int Id, Harm;
        public Vector3 Hit;                         // where the first shots came from: the hole grows and does not jump
        public Breakage.Broken Broken = null!;
        public Breakage.Broken? Before;             // it stands there until the way of the new one is known
    }

    private readonly Dictionary<int, (int Id, Vector3 From)> _hitFrom = []; // where the last shot at a building came from, by slot

    private static int HarmOf(float health) => health < Worse[3] ? 3 : health < Worse[2] ? 2 : health < Worse[1] ? 1 : 0;

    private Vector3 HitFrom(int i, Vector3 spot) => _hitFrom.TryGetValue(i, out (int Id, Vector3 From) last) && last.Id == Now.Id[i] ? last.From : BlowFrom(i, spot);

    /// <summary>It was drawn already, here. One that is hit before its first picture, or that came into the place of a fallen one in the list, has its holes and marks a picture later.</summary>
    private bool HasStood(int slot) => _buildings.LastOf(slot).Where is var where && where.Basis.X != Vector3.Zero && where.Origin.DistanceTo(Now.Place[slot]) <= 12;

    /// <summary>A shot has hit a building.</summary>
    private void Marks(Weapon gun, int slot, Vector3 way)
    {
        if (slot < 0 || Now.Kind[slot] != Mover.Fixed || !Now.Alive[slot] || !HasStood(slot)) return;
        if (way == Vector3.Zero) way = Now.Place[slot] - BlowFrom(slot, Now.Place[slot]);
        if ((way = way.Normalized()) == Vector3.Zero) return;
        _buildings.HitFrom(slot, way);
        _hitFrom[slot] = (Now.Id[slot], Now.Place[slot] - way with { Y = 0 } * 30);
        UnitType type = Match.World.Types[Now.Type[slot]];
        // The older renderer keeps too few digits for the row.
        if (Telling.Renderer == "gl_compatibility" || LookOf(type) is not { Cut: { } cut }) return;
        // Large enough to be seen from the usual height, and never larger than what a small building can bear.
        Scar kind = HitMarks.Of(gun);
        float size = Effects.Might(gun) * (kind switch { Scar.Shell => 1.7f, Scar.Blast => 2.2f, Scar.Flame => 3.4f, Scar.Cut => 2.4f, Scar.Branch => 2.6f, Scar.Frost => 3.6f, _ => 1.7f });
        _buildings.Marks.Hit(slot, Now.Id[slot], Now.Health[slot], cut.Skin, _buildings.LastOf(slot).Where.Basis.Inverse() * way, kind, Math.Clamp(size, kind is Scar.Frost ? 5.5f : kind == Scar.Flame ? 2.6f : 0.9f, Math.Max(kind is Scar.Frost ? 5.5f : 2.6f, 0.30f * cut.Box.Size.Length())), _clock);
    }

    /// <summary>Everything that is breaking, once in each picture. Before the units and buildings are drawn.</summary>
    private void DrawWounds()
    {
        for (int i = 0; i < Now.Count; i++) if (Now.Kind[i] == Mover.Fixed) _buildings.Marks.Look(i, Now.Id[i], Now.Health[i], Now.Alive[i]);
        _buildings.Marks.Draw(_clock);
        // Who was repaired, sold or lost is whole again, or gone.
        foreach (int slot in _wounds.Keys.ToArray())
            if (!Now.Alive[slot] && !Now.Remembered[slot] || Now.Id[slot] != _wounds[slot].Id || Now.Health[slot] > Worse[1] + 0.05f) Heal(slot);
    }

    private Collapse.Scene SceneOf(int i, UnitType type, Transform3D stands, Color pose, int harm, Vector3 hit) => new(Ruin.Wound, stands, pose, (part, at) => BuildingModels.Moved(type, pose, part, at, BuildingModels.LiftIn(stands.Basis)), _terrain.Land.HeightAt, WaterLevel, hit, Now.Id[i], Harm: harm);

    /// <summary>A building that is hit stands with holes: three states, and back again when it is repaired.</summary>
    private void Wound(int i, UnitType type, float delta)
    {
        float health = Now.Health[i];
        int harm = HarmOf(health);
        bool has = _wounds.TryGetValue(i, out Hole? old);
        // While it is repaired it closes a little later than it opened, so that nothing flickers.
        if (has && harm < old!.Harm && health < Worse[old.Harm] + 0.05f) harm = old.Harm;
        if (has && _breakage.Shows(old!.Broken) && old.Before != null) { _breakage.Free(old.Before); old.Before = null; }
        if (has && (old!.Before ?? old.Broken) is var seen && _breakage.Shows(seen))
        {
            (Transform3D where, Color moves) = _buildings.LastOf(i);
            foreach (Breakage.Broken one in (ReadOnlySpan<Breakage.Broken>)[seen, old.Broken])
                (one.Where, one.Colour, one.Pose) = (where, Paint.Of(Now.Team[i], Now.Player[i]) is var paint ? paint with { A = paint.A + _buildings.Marks.CodeOf(i, Now.Id[i]) } : default, new Color(moves.R, moves.G, moves.A % 1, Mathf.Floor(moves.A)));
            _buildings.InPieces.Add(i);
            if (Now.Alive[i]) BurnsInside(i, type, where, seen, old.Harm, delta);
        }
        if (harm == 0 || has && (old!.Harm == harm || old.Before != null) || !Now.Alive[i] || Now.Unfolded[i] < 1 || _buildings.IsRising(i) || LookOf(type) is not { Cut: { } cut } look) return;
        if (!HasStood(i)) return;
        (Transform3D stands, Color pose) = _buildings.LastOf(i);
        if (!has && _wounds.Count >= MostWounds[Video.Get(Setting.Effects)])
        {
            // There is no room for more with holes: a worse one takes the place of one that is hardly hit, and who gets none burns all the same.
            int slight = harm < 2 ? -1 : _wounds.Where(w => w.Value.Harm < harm && w.Value.Before == null).OrderBy(w => w.Value.Harm).Select(w => w.Key).FirstOrDefault(-1);
            if (slight < 0)
            {
                Vector3 half = cut.Box.Size / 2, top = cut.Box.GetCenter() + Vector3.Up * half.Y * 0.55f;
                BurnAt([stands * (top + new Vector3(half.X * 0.35f, 0, half.Z * 0.3f)), stands * (top - new Vector3(half.X * 0.4f, 0, 0)), stands * (top - new Vector3(0, 0, half.Z * 0.35f))], Transform3D.Identity, harm, Math.Clamp(type.Reach / 9000f, 0.6f, 2.0f), delta, cut.Hull is { } whole ? new Pyre(whole, stands) : null);
                return;
            }
            Heal(slight);
        }
        Vector3 hit = has ? old!.Hit : HitFrom(i, stands.Origin);
        Collapse.Scene scene = SceneOf(i, type, stands, pose, harm, hit);
        // Who comes to see it only now, or loads a match, finds the holes and does not see them happen. Nobody sees a hole close either.
        bool now = i < _before.Count && _before.Alive[i] && _before.Id[i] == Now.Id[i] && _before.Health[i] >= Worse[harm];
        if (_breakage.Break(look, scene, Paint.Of(Now.Team[i], Now.Player[i]), float.MaxValue, 3, lives: true, tag: new Remains(type, scene, false), old: !now) is not { } broken) return;
        _wounds[i] = new Hole { Id = Now.Id[i], Harm = harm, Hit = hit, Broken = broken, Before = has ? old!.Broken : null };
        if (!now) return;
        // The blow that opens it.
        Vector3 size = look.Cut!.Box.Size, at = stands.Origin + Towards(hit, stands.Origin) * 0.32f * Math.Max(size.X, size.Z) + Vector3.Up * size.Y * 0.8f;
        float wide = Math.Max(size.X, size.Z) / 2;
        _plumes.Ball(at, 0.8f + wide * 0.10f + harm * 0.35f);
        _plumes.Shards(Plumes.Form.Slab, at, wide * 0.4f, 7 + harm, 3 + harm * 2, StoneOf(type), 0.7f + wide * 0.05f, 0.3f, 0, 30);
        _plumes.Shards(Plumes.Form.Plate, at, wide * 0.4f, 8 + harm, 1 + harm * 2, new Color(0.14f, 0.13f, 0.12f), 0.7f + wide * 0.05f, 0.7f, 0, 30);
        _plumes.Glass(stands.Origin + Vector3.Up * size.Y * 0.3f, wide, 8, 5 + harm * 3);
        _buildings.Push(i, type, stands.Origin - hit, 0.8f + 0.5f * harm);
    }

    private static Vector3 Towards(Vector3 to, Vector3 from) => (to - from) with { Y = 0 } is { } way && way.LengthSquared() > 0.01f ? way.Normalized() : Vector3.Back;

    /// <summary>What it is built of: brick or concrete.</summary>
    private static Color StoneOf(UnitType type) => type.Army == "soviet" ? new Color(0.30f, 0.16f, 0.11f) : new Color(0.40f, 0.385f, 0.36f);

    /// <summary>Smoke and fire come out of the holes: a thin thread at first, then flames and a black column.</summary>
    private void BurnsInside(int i, UnitType type, Transform3D stands, Breakage.Broken seen, int harm, float delta)
    {
        if (seen.Way is not { Open.Count: > 0 } way || seen.Tag is not Remains it) return;
        Transform3D moved = stands * it.Scene.Stands.AffineInverse(); // it may float
        BurnAt(way.Open, moved, harm, Math.Clamp(type.Reach / 9000f, 0.6f, 2.0f), delta, way.Left is { } left ? new Pyre(left, stands, Most: 1.2f) : null, way.Holes, gun: type.Tab == Tab.Defences && type.Guns.Length > 0); // a gun is small: its own smoke must not hide how it stands
    }

    private void BurnAt(List<Vector3> open, Transform3D moved, int harm, float size, float delta, Pyre? seat = null, IReadOnlyList<Vector3>? holes = null, bool gun = false)
    {
        if (harm == 1)
        {
            // A thin thread that is narrow at the hole and wide above it.
            if (_plumes.Any(0, 1) < delta * 4.5f) _plumes.Puff(Plumes.Of.Smoke, (seat?.On(moved * open[0]) ?? moved * open[0]) + _plumes.Around(0.15f), Vector3.Up * _plumes.Any(2.6f, 3.4f) + _plumes.Around(0.2f), 0.32f * size, 1.5f * size, _plumes.Any(3.2f, 4.6f), new Color(0.24f, 0.23f, 0.22f, 0.42f), 0.5f, 0, brake: 0.35f);
            return;
        }
        for (int n = 0; n < Math.Min(open.Count, harm == 2 ? 2 : 5); n++)
            _effects.Burn(moved * open[n], harm == 2 ? n == 0 ? 0.50f : 0.36f : (n == 0 ? 1.15f : 0.8f) * (gun ? 0.62f : 1), delta, size * (gun ? 1.15f : 1.25f + 0.25f * harm), seat: seat, hole: holes != null ? moved * holes[n] : null); // the fire stands low inside, and its smoke leaves through the hole above, so one still sees the building
    }

    // ---- The fall ----

    /// <summary>A building comes down: the blow, the breath, then storey after storey from the side of the blow, and the last thump.</summary>
    private void FallDown(Remains it, Breakage.Broken broken, Collapse way)
    {
        (UnitType type, Collapse.Scene scene, bool wet) = (it.Type, it.Scene, it.Water);
        Vector3 size = broken.Look.Cut!.Box.Size, foot = scene.Stands.Origin, from = Towards(scene.Hit, foot);
        float wide = Math.Max(size.X, size.Z) / 2, begin = way.Falls.From, end = Math.Max(way.Falls.To, begin + 0.6f);
        Vector3 struck = foot + from * wide * 0.7f + Vector3.Up * size.Y * 0.55f, ground = foot with { Y = Math.Max(foot.Y, WaterLevel) };
        Color stone = StoneOf(type), dust = type.Army == "soviet" ? new Color(0.46f, 0.35f, 0.27f, 0.44f) : new Color(0.50f, 0.46f, 0.40f, 0.42f);
        bool fuel = type.Role is Role.OilRefinery or Role.Extractor or Role.Silo or Role.Airfield;

        // The blow, and light that runs from window to window while it holds its breath.
        _effects.Explode(struck, 0.8f + wide * 0.045f);
        _plumes.Shards(Plumes.Form.Slab, struck, wide * 0.4f, 7 + wide * 0.45f, 5 + (int)(wide * 0.7f), stone, 0.8f + wide * 0.07f, 0.2f, 0, 45);
        _plumes.Shards(Plumes.Form.Plate, struck, wide * 0.4f, 8 + wide * 0.5f, 3 + (int)(wide * 0.4f), new Color(0.14f, 0.13f, 0.12f), 0.8f + wide * 0.07f, 0.8f, 0, 45);
        int runs = Math.Clamp((int)(wide / 1.8f), 2, 8);
        for (int n = 0; n < runs; n++)
        {
            float part = (n + 0.5f) / runs;
            Vector3 side = Vector3.Up.Cross(from) * (n % 2 == 0 ? 1 : -1), at = foot + from * wide * (0.8f - 1.6f * part) + side * wide * 0.75f + Vector3.Up * size.Y * _plumes.Any(0.2f, 0.6f);
            _plumes.Ball(at, 0.55f + wide * 0.045f, begin * part * 1.2f);
            _plumes.Glass(at with { Y = foot.Y + size.Y * 0.3f }, 0.5f, 10, 3 + (int)(wide / 4), begin * part * 1.2f);
        }
        // Each part throws up its dust where it hits the ground. It rolls out low, and one goes on seeing what falls.
        for (int n = 0; n < 4; n++)
            if (n == 0 || wide > 3.5f) Skirt(ground + from * wide * (0.6f - 0.4f * n), wide * 0.75f, dust, begin + (end - begin) * (0.25f + 0.24f * n), Math.Clamp((int)(4 + wide * 0.8f), 5, 14));
        Soon(end, () =>
        {
            Skirt(ground, wide * 1.15f, dust with { A = dust.A * 1.15f }, 0, Math.Clamp((int)(8 + wide * 1.6f), 9, 30));
            _plumes.Shards(Plumes.Form.Beam, foot + Vector3.Up, wide * 0.7f, 6 + wide * 0.3f, 3 + (int)(wide * 0.6f), new Color(0.12f, 0.08f, 0.06f), 1 + wide * 0.08f, 0.6f, 0, 60);
            _plumes.Shards(Plumes.Form.Slab, foot + Vector3.Up, wide * 0.8f, 5 + wide * 0.25f, 4 + (int)(wide * 0.8f), stone, 0.7f + wide * 0.05f, 0, 0, 60);
            Jolt(foot, 1.3f + wide * 0.22f);
        });
        // What burns in it shines out between the walls that sink, so that one sees them fall at night too.
        for (int n = 0; n < 3; n++)
        {
            Vector3 inside = foot + from * wide * (0.45f - 0.45f * n) + Vector3.Up * size.Y * (0.42f - 0.10f * n);
            float after = begin + (end - begin) * (0.12f + 0.27f * n);
            _plumes.Ball(inside, 0.9f + wide * 0.09f, after);
            _plumes.Fire(inside with { Y = foot.Y + 0.8f }, 1.6f + wide * 0.14f, end - after + 3, 0, after);
        }
        // A large one has a last blast of its own while it is half way down.
        if (type.Role != Role.Command && wide > 6) Soon(end - 0.75, () => { _effects.Explode(foot + Vector3.Up * size.Y * 0.3f, 1.2f + wide * 0.055f); _plumes.Ball(foot + from * wide * -0.4f + Vector3.Up * 2, 1.4f + wide * 0.10f, 0.1f); });
        if (type.Role == Role.Command) HeartFalls(foot, wide, size.Y, wet, end);
        for (int n = 0; n < (fuel ? 4 : 1 + (int)(wide / 7)); n++) _plumes.Ball(foot + new Vector3(_plumes.Any(-0.6f, 0.6f) * wide, 2.5f, _plumes.Any(-0.6f, 0.6f) * wide), fuel ? 2.4f + wide * 0.22f : 1.3f + wide * 0.09f, begin + n * (fuel ? 0.45f : 0.3f));
        if (wide > 5) Shock.Send(foot, 0.05f + wide * (fuel ? 0.014f : 0.008f));
        _terrain.Scenery?.Fell(foot, wide * 1.35f, true);
        if (wet) { WaterMarks.Ring(foot with { Y = WaterLevel }, Math.Min(7, wide * 0.6f)); WaterMarks.Foam(foot with { Y = WaterLevel }, wide * 1.3f, 9); if (fuel) WaterMarks.Oil(foot with { Y = WaterLevel }, wide * 1.2f, 45); return; }
        // Then it burns in the rubble, each fire for its own time, and a black column stands over it.
        _plumes.Pillar(foot + Vector3.Up * 2, 0.9f + wide * 0.17f, fuel ? 60 : 45, fuel ? 1 : 0.8f, end, 9);
        for (int n = 0; n < Math.Clamp((int)(wide / 2.6f), 2, 6) + (fuel ? 3 : 0); n++)
            _plumes.Fire(foot + new Vector3(Mathf.Sin(n * 2.4f + foot.X) * wide * 0.62f, 0.8f, Mathf.Cos(n * 1.9f + foot.Z) * wide * 0.62f), (_plumes.Any(1.3f, 2.4f) + (fuel ? 1.2f : 0)) * (0.7f + wide * 0.05f), _plumes.Any(26, 55) + (fuel ? 14 : 0), n % 3 == 0 ? 0.5f : 0, end + n * 0.4f);
        // At last only thin smoke comes out of the heap.
        _plumes.Pillar(foot + Vector3.Up, 0.6f + wide * 0.12f, 50, 0.3f, end + 42, 5, new Color(0.30f, 0.28f, 0.26f));
    }

    /// <summary>Dust that runs out low over the ground from where something has come down.</summary>
    private void Skirt(Vector3 place, float size, Color dust, float wait, int count)
    {
        for (int n = 0; n < count; n++)
        {
            float angle = n * Mathf.Tau / count + _plumes.Any(-0.25f, 0.25f);
            var way = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            _plumes.Puff(Plumes.Of.Smoke, place + way * size * _plumes.Any(0.5f, 1.0f) + Vector3.Up * 0.5f, way * (4 + size * 1.1f) * _plumes.Any(0.7f, 1.2f) + Vector3.Up * _plumes.Any(0, 0.8f), 0.6f + size * _plumes.Any(0.10f, 0.18f), 0.5f + size * 0.10f, _plumes.Any(1.8f, 3.6f), dust with { A = dust.A * _plumes.Any(0.7f, 1.1f) }, _plumes.Any(0.05f, 0.3f), wait + _plumes.Any(0, 0.2f), brake: 1.5f);
        }
    }

    // ---- Houses of the land ----

    private readonly Dictionary<(int House, int Part), Hole> _houseHoles = [];

    /// <summary>A house of the land that is hit has the same three states: its models are drawn in pieces instead of the ones of the scenery.</summary>
    private void WoundHouse(int number, HouseView house, float delta)
    {
        int harm = house.Ruin ? 0 : HarmOf(house.Left);
        if (harm == 0) { if (_houseHoles.Count > 0) HealHouse(number); return; }
        int part = -1;
        foreach (Landscape.Thing thing in ThingsOf(number).ToArray())
        {
            part++;
            bool has = _houseHoles.TryGetValue((number, part), out Hole? old);
            if (has && _breakage.Shows(old!.Broken))
            {
                if (old.Before != null) { _breakage.Free(old.Before); old.Before = null; }
                if (old.Id == 0) { old.Id = 1; _terrain.Scenery?.Hide(thing, true); }
                old.Broken.Pose = new Color(0, 0, 0.75f - house.Left, 0);
                if (part < 3) BurnAt(old.Broken.Way!.Open, Transform3D.Identity, old.Harm, 0.8f, delta);
            }
            if (has && (old!.Harm >= harm || old.Before != null) || !has && _wounds.Count + _houseHoles.Count >= MostWounds[Video.Get(Setting.Effects)] || LookOf(thing) is not { Cut: { } cut } look) continue;
            Transform3D where = StandsOf(thing);
            Vector3 hit = has ? old!.Hit : where.Origin + new Vector3(Mathf.Sin(number * 2.4f), 0, 1.2f) * 20;
            var scene = new Collapse.Scene(Ruin.Wound, where, default, (_, at) => at, _terrain.Land.HeightAt, WaterLevel, hit, number * 31 + part, Harm: harm);
            if (_breakage.Break(look, scene, new Color(0.85f, 0, 0), float.MaxValue, 2, lives: true, tag: _bricks) is not { } broken) continue;
            _houseHoles[(number, part)] = new Hole { Id = has ? old!.Id : 0, Harm = harm, Hit = hit, Broken = broken, Before = has ? old!.Broken : null };
            if (part > 2) continue;
            Vector3 top = where.Origin + Vector3.Up * cut.Box.Size.Y * thing.Size * 0.8f;
            _plumes.Ball(top, 1.2f + 0.4f * harm);
            _plumes.Scatter(top, 2, 7, 5 + 3 * harm, new Color(0.42f, 0.26f, 0.19f), 0.35f, 0.5f);
        }
    }

    private void HealHouse(int number)
    {
        for (int part = 0; part < MostOfHouse; part++)
            if (_houseHoles.Remove((number, part), out Hole? hole))
            {
                _breakage.Free(hole.Broken);
                if (hole.Before != null) _breakage.Free(hole.Before);
                if (hole.Id == 1 && ThingsOf(number).ElementAt(part) is var thing) _terrain.Scenery?.Hide(thing, false);
            }
    }

    private Transform3D StandsOf(Landscape.Thing thing) => new(new Basis(Vector3.Up, thing.Turn).Scaled(Vector3.One * thing.Size), new Vector3(thing.X, _terrain.Land.HeightAt(thing.X, thing.Z) - thing.Sink, thing.Z));
}
