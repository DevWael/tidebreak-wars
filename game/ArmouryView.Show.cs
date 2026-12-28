using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What a piece does while somebody stands before it: it drives and brakes, turns its turret, fires over the water, opens its doors, flies a round.
public sealed partial class ArmouryView
{
    public ArmouryPiece? Chosen { get; private set; }
    private double _moves = -1, _shoots = -1, _shotAt = -1, _landsAt = -1;
    private Vector3 _landsOn;
    private float _landsSize;
    private int _fired;

    public bool CanMove => Chosen is { Type: { IsBuilding: false, IsGiant: false } };
    public bool CanShoot => Chosen is { Type.Guns.Length: > 0 } one && one.Type.Damage > 0;
    public bool CanOpen => Chosen is { Type.IsBuilding: true };

    /// <summary>Goes to a piece, or back into the hall.</summary>
    public void Choose(ArmouryPiece? piece)
    {
        if (Chosen is { } old) { (old.Place, old.Heading, old.Speed, old.Aim, old.Bank, old.Works) = (old.Home, 0, 0, null, 0, false); }
        Chosen = piece;
        (_moves, _shoots, _shotAt) = (-1, -1, -1);
        if (piece == null) return;
        LookAtPiece();
        Battle.Sounds.Voices.Greet(piece.Type);
        if (CanMove) _moves = Eye.Clock + 1.1; else if (CanOpen) Open();
    }

    public void LookAtPiece()
    {
        if (Chosen is not { } piece) return;
        float size = Math.Max(piece.Size, piece.High);
        float far = piece.Kind == ArmouryKind.Soldiers ? 9.5f + piece.High : size * (piece.Kind is ArmouryKind.Giants ? 1.75f : 1.55f) + 5;
        WantedAt = piece.Home + Vector3.Up * piece.High * (piece.Type.IsGiant ? 0.46f : 0.40f);
        (WantedYaw, WantedPitch, WantedFar) = (piece.IsNato ? 0.62f : -0.62f, piece.Kind is ArmouryKind.Soldiers ? -0.08f : piece.Type.IsGiant ? 0.12f : -0.20f, far);
        // Ships are seen from the water, a little from the side.
        if (piece.Kind == ArmouryKind.Ships) (WantedYaw, WantedAt) = (WantedYaw * 1.35f, piece.Home + Vector3.Up * 4);
    }

    public void Move() { if (CanMove && _moves < 0) _moves = Eye.Clock; }
    public void Open() { if (Chosen is { } one && CanOpen) one.Works = !one.Works; }
    public void Shoot() { if (CanShoot && _shoots < 0) (_shoots, _fired) = (Eye.Clock, 0); }
    /// <summary>Whole, or shot at and burning.</summary>
    public void Hurt() { if (Chosen is { } one) one.Hurt = one.Hurt > 0 ? 0 : 0.8f; }

    private void RunShow(float delta)
    {
        if (_landsAt > 0 && Eye.Clock > _landsAt) { _landsAt = -1; Battle.HitWater(_landsOn, _landsSize); }
        if (Chosen is not { } one) return;
        if (_moves > 0 && Eye.Clock > _moves && !GoesOn(one, (float)(Eye.Clock - _moves), delta)) (_moves, one.Place, one.Heading, one.Speed, one.Bank) = (-1, one.Home, 0, 0, 0);
        if (_shoots < 0) return;
        float since = (float)(Eye.Clock - _shoots);
        // The turret looks to both sides, comes to the middle, and fires.
        one.Aim = one.Heading + (since < 0.9f ? 0.75f : since < 1.9f ? -0.75f : 0.02f);
        Weapon gun = one.Type.Guns.Where(g => g.Damage > 0).MaxBy(g => g.Damage * g.Volley)!;
        if (since > 2.6f + _fired * 0.9f && _fired < 3)
        {
            Vector3 to = new(one.Place.X + 5 * Mathf.Sin(_fired * 2f), 0, Math.Max(ArmouryPlan.Edge + 34, one.Place.Z + Math.Min(gun.Range / 1000f, 70)));
            if (gun.Range < 30_000) to = one.Place + new Vector3(0, 1.5f, gun.Range / 1000f);
            Battle.FirePiece(one, gun, to, _fired % 2 == 1);
            if (to.Y == 0) (_landsAt, _landsOn, _landsSize) = (Eye.Clock + Math.Max(0.08, gun.FlightTicks((int)(one.Place.DistanceTo(to) * 1000)) / (double)Tide.TicksPerSecond), to, Math.Clamp(gun.Damage / 110f, 0.7f, 4));
            _fired++;
        }
        if (since > 5.6f) (_shoots, one.Aim) = (-1, null);
    }

    /// <summary>Where it is after so many seconds of its round. False when it is back.</summary>
    private static bool GoesOn(ArmouryPiece one, float t, float delta)
    {
        Vector3 before = one.Place;
        switch (one.Kind)
        {
            case ArmouryKind.Aircraft:
            {
                // A wide round over the water and back to its place.
                const float lasts = 11;
                float part = Mathf.SmoothStep(0, 1, Math.Min(1, t / lasts)), angle = part * Mathf.Tau, wide = 26 + one.Size;
                one.Place = one.Home + new Vector3(wide * (1 - Mathf.Cos(angle)) * (one.IsNato ? 1 : -1) * 0.9f, 4 * Mathf.Sin(angle / 2), wide * 1.25f * Mathf.Sin(angle));
                Turn(0.5f);
                return t < lasts;
            }
            case ArmouryKind.Soldiers:
            {
                const float lasts = 6.5f;
                float angle = Math.Min(1, t / lasts) * Mathf.Tau;
                one.Place = one.Home + new Vector3(3.4f * Mathf.Sin(angle), 0, 3.4f * (1 - Mathf.Cos(angle)));
                Turn(0);
                return t < lasts;
            }
            default:
            {
                // Out of the row and hard on the brakes, so that it dips; a moment there, and slowly back.
                bool ship = one.Kind == ArmouryKind.Ships;
                float far = ship ? 22 : 8 + one.Size * 0.45f, pace = ship ? 7 : 8, starts = ship ? 2.4f : 0.7f, brakes = ship ? 2.2f : 0.38f, runs = Math.Max(0.1f, (far - pace * (starts + brakes) / 2) / pace), there = starts + runs + brakes, stays = 1.3f, back = far / (pace * 0.42f);
                float gone = t < starts ? pace * t * t / (2 * starts) : t < starts + runs ? pace * (starts / 2 + t - starts) : t < there ? far - pace * (there - t) * (there - t) / (2 * brakes) : t < there + stays ? far : far * (1 - Mathf.SmoothStep(0, 1, Math.Min(1, (t - there - stays) / back)));
                float down = ship ? 0 : -ArmouryPlan.Stand * Mathf.SmoothStep(one.Size * 0.25f, one.Size * 0.75f, gone);
                one.Place = one.Home + new Vector3(0, down, gone);
                one.Speed = delta > 0 ? Math.Min(1, one.Place.DistanceTo(before) / delta / pace) : 0;
                return t < there + stays + back;
            }
        }

        void Turn(float bank)
        {
            Vector3 way = one.Place - before;
            if (way.LengthSquared() < 1e-6f) return;
            float heading = Mathf.LerpAngle(one.Heading, Mathf.Atan2(way.X, way.Z), 1 - Mathf.Exp(-5 * delta)), turn = delta > 0 ? Mathf.AngleDifference(one.Heading, heading) / delta : 0;
            one.Bank = Mathf.Lerp(one.Bank, Mathf.Clamp(-turn * bank * 1.6f, -0.8f, 0.8f), 1 - Mathf.Exp(-3 * delta));
            (one.Heading, one.Speed) = (heading, 1);
        }
    }

    // ---- To go through the hall ----

    /// <summary>The piece under a point of the screen.</summary>
    public ArmouryPiece? PieceAt(Vector2 screen)
    {
        Vector3 from = Battle.Camera.ProjectRayOrigin(screen), way = Battle.Camera.ProjectRayNormal(screen);
        (ArmouryPiece? best, float nearest) = (null, float.MaxValue);
        foreach (ArmouryPiece piece in Plan.Pieces)
        {
            float half = piece.Type.IsBuilding ? piece.Type.Wide : piece.Kind == ArmouryKind.Soldiers ? 1.9f : piece.Kind is ArmouryKind.Aircraft or ArmouryKind.Giants ? piece.Size * 0.45f : piece.Size * 0.24f + 1;
            var reach = new Vector3(half, Math.Max(3, piece.High) / 2, Math.Max(3, piece.Size) / 2);
            if (Battle.RayHits(from, way, piece.Place + Vector3.Up * (reach.Y - (piece.Kind == ArmouryKind.Aircraft ? 2 : 0)), reach) is not { } far) continue;
            if (far > 0 && far < nearest) (best, nearest) = (piece, far);
        }
        return best;
    }

    /// <summary>The next one of the same bay and kind, and after the last one the first of the next bay.</summary>
    public ArmouryPiece Next(int step)
    {
        ArmouryPiece[] row = [.. Plan.Pieces.Where(p => p.Kind == (Chosen?.Kind ?? ArmouryKind.Vehicles)).OrderBy(p => p.Home.X)];
        return row[(Array.IndexOf(row, Chosen) + step + row.Length) % row.Length];
    }

    public string BayNow => Plan.Reach.MinBy(r => WantedAt.X < r.Value.From ? r.Value.From - WantedAt.X : WantedAt.X > r.Value.To ? WantedAt.X - r.Value.To : 0).Key;

    public static readonly (Vector3 At, float Yaw, float Pitch, float Far) Entry = (new(ArmouryPlan.Middle, 24, 170), 0.30f, 0.10f, 96);

    public void LookAtHall()
    {
        (WantedAt, WantedYaw, WantedPitch, WantedFar) = Entry;
        if (Chosen is not { } old) return;
        // One steps back from what one has seen, along the hall.
        (WantedAt, WantedYaw, WantedPitch, WantedFar) = (new Vector3(old.Home.X, 14, 200), old.IsNato ? -1.0f : 1.0f, -0.10f, 56);
    }

    public void GoTo(string bay)
    {
        (float from, float to) = Plan.Reach[bay];
        bool nato = bay == "nato" || Country.Find(bay)?.Union == Union.Nato;
        WantedAt = new Vector3((from + to) / 2, 10, 184);
        (WantedYaw, WantedPitch, WantedFar) = (nato ? 0.42f : -0.42f, -0.16f, 46 + (to - from) * 0.52f);
    }

    public void GoTo(ArmouryKind kind)
    {
        if (kind == ArmouryKind.Giants)
        {
            // Both of them, from the water, with everybody small at their feet.
            (WantedAt, WantedYaw, WantedPitch, WantedFar) = (new Vector3(ArmouryPlan.Middle, 31, 160), WantedAt.X < ArmouryPlan.Middle ? 0.34f : -0.34f, 0.05f, 128);
            return;
        }
        if (Plan.Pieces.Where(p => p.Kind == kind).MinBy(p => Math.Abs(p.Home.X - WantedAt.X)) is not { } near) return;
        ArmouryPiece[] row = [.. Plan.Pieces.Where(p => p.Kind == kind && p.Bay == near.Bay)];
        Vector3 middle = row.Aggregate(Vector3.Zero, (sum, p) => sum + p.Middle) / row.Length;
        float wide = row.Max(p => p.Home.X) - row.Min(p => p.Home.X) + row.Max(p => p.Size);
        if (kind == ArmouryKind.Soldiers)
        {
            // Along the row at the height of their eyes, or one would see dots.
            WantedAt = near.Home with { X = middle.X, Y = ArmouryPlan.Deck + 2.4f };
            (WantedYaw, WantedPitch, WantedFar) = (near.IsNato ? 1.12f : -1.12f, -0.10f, 21);
            return;
        }
        WantedAt = middle;
        (WantedYaw, WantedPitch, WantedFar) = (near.IsNato ? 0.7f : -0.7f, kind == ArmouryKind.Aircraft ? 0.02f : -0.18f, Math.Clamp(wide * 0.75f, 24, 120));
    }
}
