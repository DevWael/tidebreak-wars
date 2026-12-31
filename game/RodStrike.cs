using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The Hammer from Orbit: a light from above draws the line, then heavy rods fall along it, white with heat.</summary>
public sealed partial class RodStrike(Terrain terrain, Effects effects) : StrikeLook(terrain, effects)
{
    private const float Falls = 1.1f, Speed = 420, Cools = 24, Stands = 150, Long = 34;   // seconds, m in a second, seconds, seconds, m
    private static readonly Vector3 Way = new Vector3(0.10f, -1, 0.06f).Normalized();
    private static readonly CylinderMesh _shape = new() { TopRadius = 0.95f, BottomRadius = 1.25f, Height = Long, RadialSegments = 10, Rings = 0 };

    private sealed class Rod
    {
        public required Hit Hit;
        public required Vector3 Place;
        public required MeshInstance3D Body;
        public required Shaft Trail, Needle;
        public required Spot Shock;
        public required bool Wet;
        public bool Landed;
    }

    private readonly List<Rod> _rods = [];
    private readonly List<(Vector3 Place, float When)> _seam = []; // where the ground between two holes melts open, and when
    private Rod? _last;
    private readonly Shaft _pointer = new(new Color("66b8ff"), 0, 0.35f), _halo = new(new Color("2c6bff"));

    public override void _Ready() { AddChild(_pointer); AddChild(_halo); }

    public override bool Draw(StrikeState strike, bool over, in Moment at)
    {
        Flash = Shake = Hush = Dazzle = 0;
        float age = at.Now - Seconds(strike.Start), warning = Seconds(strike.Power.Warning), hits = Seconds(strike.Start + strike.Power.Warning);
        Opens = !over;
        // The pointer runs up and down the line, faster and faster, and stops at its beginning.
        float left = warning - age, wander = left < 1 ? 0 : 0.5f - 0.5f * Mathf.Cos(age * age * 0.16f);
        Vector3 spot = strike.Places[0].Lerp(strike.Places[1], wander);
        spot.Y = Math.Max(Terrain.Land.HeightAt(spot.X, spot.Z), at.Level);
        float shine = over || age < 0.5f || left < 0 ? 0 : Mathf.Clamp(age - 0.5f, 0, 1);
        _pointer.Show(spot - Way * 420, spot, 0.35f, 1.1f * shine);
        _halo.Show(spot - Way * 420, spot, 1.6f, 0.30f * shine);
        if (shine > 0) Effects.Glow(spot + Vector3.Up * 0.8f, 5, new Color(0.25f, 0.55f, 1.3f), 0.05f);

        foreach (Hit hit in strike.Coming.Concat(strike.Landed)) if (_rods.All(r => r.Hit != hit)) _rods.Add(Make(hit, at.Level));
        bool some = false;
        // The day goes out while it aims.
        if (!over && left > 0) Dazzle = 0.72f * Mathf.SmoothStep(6.5f, 1.5f, left) * Nearness(strike.Places[0].Lerp(strike.Places[1], 0.5f), at.Focus, 300);
        foreach (Rod rod in _rods)
        {
            float since = at.Now - Seconds(rod.Hit.Tick);
            if (since > Stands) { rod.Body.Hide(); continue; }
            some = true;
            Fall(rod, since, strike, at);
        }
        for (int n = _seam.Count - 1; n >= 0; n--)
        {
            if (at.Now < _seam[n].When) continue;
            (Vector3 place, float when) = _seam[n];
            _seam.RemoveAt(n);
            place.Y = Terrain.Land.HeightAt(place.X, place.Z);
            if (place.Y < at.Level - 0.2f || at.Now - when > 1) continue;
            Marks.Burn(StrikeMarks.Kind.Glass, place, 6.2f + 1.6f * GD.Randf(), when, 170);
            Effects.Scorch(place, 2.2f, false, 0.06f);
        }
        return some;
    }

    private Rod Make(Hit hit, float level)
    {
        float x = hit.X / 1000f, z = hit.Y / 1000f, ground = Terrain.Land.HeightAt(x, z);
        var rod = new Rod
        {
            Hit = hit, Place = new Vector3(x, Math.Max(ground, level), z), Wet = level > ground + 0.4f, Trail = new Shaft(new Color("ffb070"), 1), Needle = new Shaft(new Color("ffe6c4")), Shock = new Spot(Terrain, Spot.Kind.Shock, new Color("ffe9cf")),
            Body = new MeshInstance3D { Mesh = _shape, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("2b2a2c"), Metallic = 0.7f, Roughness = 0.45f, EmissionEnabled = true }, Visible = false },
        };
        AddChild(rod.Body);
        AddChild(rod.Trail);
        AddChild(rod.Needle);
        AddChild(rod.Shock);
        return rod;
    }

    private void Fall(Rod rod, float since, StrikeState strike, in Moment at)
    {
        Power power = strike.Power;
        var turn = new Basis(new Quaternion(Vector3.Down, Way));
        if (since < 0)
        {
            rod.Body.Visible = since > -Falls;
            if (!rod.Body.Visible)
            {
                // Long before it falls its line is drawn: one thread of light after the other stands on the ground, until all of them wait.
                float left = Seconds(strike.Start + power.Warning) - at.Now, own = _rods.IndexOf(rod) * 0.42f;
                rod.Needle.Show(rod.Place - Way * 420, rod.Place, 0.20f + 0.10f * Mathf.Exp(-3 * Math.Max(0, 6 - own - left)), left > 6 - own ? 0 : 0.42f + 1.6f * Mathf.Exp(-4 * (6 - own - left)));
                if (left < 6 - own) Effects.Glow(rod.Place + Vector3.Up, 5.5f, new Color(0.9f, 0.6f, 0.35f) * 0.7f, 0.05f);
                return;
            }
            Vector3 tip = rod.Place + Way * since * Speed;
            Heat(rod, 7);
            rod.Body.Transform = new Transform3D(turn, tip - Way * Long / 2);
            rod.Trail.Show(tip - Way * 190, tip, 2.4f, 2.4f);
            rod.Needle.Show(rod.Place - Way * 420, rod.Place, 0.22f, 0.5f * Mathf.Clamp(1 + since / Falls, 0, 1)); // it is seen where it will hit
            return;
        }
        float reach = power.Outer / 1000f, near = Nearness(rod.Place, at.Focus, 300);
        Dazzle = Math.Max(Dazzle, 0.55f * near * Mathf.Exp(-since / 0.45f));
        if (!rod.Landed)
        {
            rod.Landed = true;
            if (since < 1) { Effects.Hammer(rod.Place, reach / 16, rod.Wet); Effects.Crown(rod.Place, reach / 12, rod.Wet); Shock.Send(rod.Place, strike.Coming.Length == 0 ? 0.30f : 0.06f); if (rod.Wet) Plumes.Column(rod.Place, 5.5f); else Fountain(rod.Place, reach, 1.4f, fire: true); }
            // The line tears open from one hole to the next, and what is below shines out of it.
            if (_last is { Wet: false } before && !rod.Wet && since < 1)
                for (float gone = 3, long_ = before.Place.DistanceTo(rod.Place); gone < long_ - 2; gone += 3.6f) _seam.Add((before.Place.Lerp(rod.Place, gone / long_), at.Now + 0.12f + 0.6f * gone / long_));
            _last = rod;
            if (!rod.Wet) { Terrain.Trails.Stain(rod.Place, power.Inner / 1000f * 1.5f, false, 245); Dig(rod.Place, 6); Marks.Burn(StrikeMarks.Kind.Heat, rod.Place, reach * 0.6f, at.Now - since, 70); if (BurntList.Of(power) is var (wide, hot)) Marks.Blast(rod.Place, wide, at.Now - since, hot); Terrain.Scenery?.Fell(rod.Place, reach * 1.15f, false, 0.25f); if (since < 1) Plumes.Fire(rod.Place + new Vector3(reach * 0.4f, 0, reach * 0.2f), 2.4f, 36); }
        }
        // It sticks in the ground, a third of it to be seen, cools down and goes on standing there. In the sea it is gone.
        rod.Body.Visible = !rod.Wet;
        rod.Body.Transform = new Transform3D(turn, rod.Place - Way * (Long * 0.5f - Long * 0.66f - 0.5f * Math.Min(1, since / Cools) - Long * 0.4f * Mathf.SmoothStep(Stands - 12, Stands, since)));
        Heat(rod, 6 * Mathf.Exp(-since / 5) * Mathf.Clamp((Cools - since) / 2, 0, 1));
        if (since > Cools) return;
        rod.Trail.Show(rod.Place - Way * 260, rod.Place, 1.5f + since * 2.2f, 1.9f * Mathf.Exp(-since / 0.28f));
        // For a moment a needle of light stands on the place, up to the sky.
        rod.Needle.Show(rod.Place - Way * 420, rod.Place, 0.75f * Mathf.Exp(-since / 0.35f) + 0.12f, 3.4f * Mathf.SmoothStep(1.0f, 0.1f, since));
        rod.Shock.Show(rod.Place, 0, reach * 1.6f, at.Level, since < 0.5f ? 0.8f * (1 - since / 0.5f) : 0, since * 60 + 2);
        if (!rod.Wet && since < 9) Effects.Burn(rod.Place + Vector3.Up * 1.5f, 0.7f * (1 - since / 9), at.Delta);
        Flash = Math.Max(Flash, 0.20f * near * Mathf.Exp(-since / 0.10f));
        Shake = Math.Max(Shake, 1.5f * near * Mathf.Exp(-since / 0.28f));
    }

    private static void Heat(Rod rod, float amount)
    {
        var paint = (StandardMaterial3D)rod.Body.MaterialOverride;
        paint.Emission = new Color("ff6a1e").Lerp(new Color("fff0d8"), Mathf.Clamp(amount / 7, 0, 1));
        paint.EmissionEnergyMultiplier = amount;
    }
}
