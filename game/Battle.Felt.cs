using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the world does when something great comes down (docs/great-moments.md): the front of the blast runs out from it and throws up a line of dust, and
// whoever it passes feels it. Soldiers duck, what stands on wheels rocks, ships roll when the ridge in the sea reaches them, birds go up, corn catches fire,
// the windows of villages go dark, and what has burnt comes down again as ash. Only for the eye, and by the clock of the match.
public partial class Battle
{
    /// <param name="Hot">Whether it burns: a giant that stands up only shakes the ground.</param>
    private sealed record Wave(Vector3 Place, float Size, bool Hot, double From) { public float Ran, Swam, Owed; public int Lit; }

    private const int MostBlows = 6;
    private readonly List<Wave> _blows = [];
    private readonly List<(Vector3 Place, float Reach, double From, double Until)> _blackouts = [];
    private readonly HashSet<Vector3> _outHomes = [];
    private readonly List<(Vector3 Place, float Reach, double From, double Until, float Much)> _ashfalls = [];
    private float _flakes;

    private void DrawFelt(float delta)
    {
        foreach ((Vector3 place, float size, bool hot) in Shock.Fresh) Feels(place, size, hot);
        Shock.Fresh.Clear();
        for (int n = _blows.Count - 1; n >= 0; n--) if (!Runs(_blows[n], delta)) _blows.RemoveAt(n);
        GoesDark();
        DrawStorm(delta);
        CloseClouds();
        if (_ashfalls.Count > 0 && delta > 0) AshFalls(delta);
    }

    private void Feels(Vector3 place, float size, bool hot)
    {
        if (size < 0.03f || !Now.Knows(place)) return;
        _seaLife.Scare(place, 60 + 0.8f * Shock.Reach(size));
        if (size >= 0.28f)
        {
            _blackouts.Add((place, 1.15f * Shock.Reach(size), _clock, _clock + 24 + 26 * size));
            if (hot && BedAt(place.X, place.Z) > WaterLevel - 1) LetAshFall(place, 70 + 60 * size, 5, 34 + 30 * size, 0.6f + 0.7f * size);
        }
        if (size >= 0.9f) (_torn, _tornAt) = (place, _clock);
        if (_blows.Count == MostBlows) _blows.Remove(_blows.MinBy(b => b.Size)!);
        _blows.Add(new Wave(place, size, hot, _clock));
    }

    private Vector3 _torn;
    private double _tornAt = -1000;
    private bool _tears;

    /// <summary>The largest blasts tear the clouds open: the sun falls through the hole, until it closes after a minute.</summary>
    private void CloseClouds()
    {
        float age = (float)(_clock - _tornAt), much = age is < 0 or > 75 ? 0 : Mathf.SmoothStep(0.4f, 3, age) * Mathf.SmoothStep(75, 35, age);
        if (much <= 0 && !_tears && _clock > 1) return;
        _tears = much > 0;
        RenderingServer.GlobalShaderParameterSet(Telling.Name("cloud_torn"), new Vector4(_torn.X, _torn.Z, Math.Min(230, 30 + 90 * age) * (1 - 0.35f * Mathf.SmoothStep(20, 75, age)), much));
    }

    /// <summary>What burnt comes down again, grey, for a while. The land around it turns pale.</summary>
    private void LetAshFall(Vector3 place, float reach, double wait, double lasts, float much)
    {
        if (_ashfalls.Exists(a => a.Place.DistanceTo(place) < a.Reach * 0.5f && a.Until > _clock + lasts * 0.7)) return;
        if (_ashfalls.Count == 4) _ashfalls.RemoveAt(0);
        _ashfalls.Add((place, reach, _clock + wait, _clock + wait + lasts, much));
        for (int n = 0; n < 7; n++)
        {
            float turn = n * 2.4f + place.X, far = reach * (0.25f + 0.42f * Mathf.Sqrt(n / 7f));
            Vector3 at = place + new Vector3(Mathf.Sin(turn) * far, 0, Mathf.Cos(turn) * far) + new Vector3(0.10f, 0, 0.04f) * reach; // the wind carries it a little
            Soon(wait + 2 + 1.7 * n, () => { if (BedAt(at.X, at.Z) > WaterLevel - 0.2f) Strikes.Marks.Burn(StrikeMarks.Kind.Snow, at, 17 + 9 * _plumes.Any(0, 1), Now.Tick / (float)Tide.TicksPerSecond, 150); });
        }
    }

    /// <summary>The front of one blast goes on. False when it has died away.</summary>
    private bool Runs(Wave blow, float delta)
    {
        float age = (float)(_clock - blow.From), reach = Shock.Reach(blow.Size);
        if (age < 0 || age > 12) return false;
        float ran = Math.Min(reach, Shock.Run(blow.Size, age)), swam = Math.Min(reach * 0.85f, Shock.Swims(blow.Size, age));
        if (delta <= 0) return true;
        var from = new Vector2(blow.Place.X, blow.Place.Z);
        float most = Math.Max(ran, swam) + 0.1f, least = Math.Min(blow.Ran, blow.Swam) - 0.1f;
        if (ran > blow.Ran || swam > blow.Swam)
            for (int i = 0; i < Now.Count; i++)
            {
                // Nearly all are far from the front: that is seen at once.
                if (Now.Place[i] is var there && (there.X - from.X) * (there.X - from.X) + (there.Z - from.Y) * (there.Z - from.Y) is var wide && (wide > most * most || least > 0 && wide < least * least)) continue;
                if (!Now.Alive[i] || Now.Within[i] >= 0 || Now.IsInside(i) || Now.Kind[i] is not (Mover.Foot or Mover.Ship or Mover.Land or Mover.Hover)) continue;
                Vector3 place = Now.Place[i];
                float far = from.DistanceTo(new Vector2(place.X, place.Z));
                bool ship = Now.Kind[i] == Mover.Ship;
                if (ship ? far <= blow.Swam || far > swam : far <= blow.Ran || far > ran) continue;
                float weak = Mathf.Clamp(1.1f - far / reach, 0, 1) * Mathf.Sqrt(blow.Size);
                if (ship) { if (Now.Depths[i] != Depth.Under) Sailing.Shot(i, Match.World.Types[Now.Type[i]], Mathf.AngleDifference(Now.Heading[i], Mathf.Atan2(from.X - place.X, from.Y - place.Z)), 0.55f * weak); }
                else _units.Passes(i, blow.Place, weak);
            }
        // Dust stands up along the front, water where it goes over the sea. A nuclear one brings its own.
        if (blow.Size < 0.9f && ran > blow.Ran && ran < reach * 0.9f)
        {
            float thin = 1 - ran / reach;
            for (blow.Owed += delta * (26 + 150 * blow.Size); blow.Owed > 1; blow.Owed--)
            {
                float turn = _plumes.Any(0, Mathf.Tau);
                var way = new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn));
                Vector3 at = blow.Place + way * _plumes.Any(blow.Ran, ran);
                float bed = BedAt(at.X, at.Z);
                if (bed < WaterLevel - 0.2f) { if (_plumes.Any(0, 1) < 0.4f * thin) _effects.Tear(at with { Y = WaterLevel }, way, true); continue; }
                _effects.Front(at with { Y = bed }, way, 0.5f + 0.9f * Mathf.Sqrt(blow.Size), thin);
            }
        }
        // Ripe corn catches fire behind it.
        if (blow.Hot && blow.Size > 0.04f)
            for (int all = 2 + (int)(9 * blow.Size); blow.Lit < all && ran > reach * 0.55f * (blow.Lit + 1) / all; blow.Lit++)
                for (int tries = 0; tries < 5; tries++)
                {
                    float turn = _plumes.Any(0, Mathf.Tau), far = reach * 0.55f * (blow.Lit + 1) / all;
                    LightField(blow.Place + new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * far);
                }
        (blow.Ran, blow.Swam) = (Math.Max(blow.Ran, ran), Math.Max(blow.Swam, swam));
        return ran < reach || swam < reach * 0.85f - 0.5f;
    }

    /// <summary>Whether a home has no light, because a great blow has torn the lines. They come back one after the other, and flicker before.</summary>
    private bool IsOut(Vector3 home)
    {
        foreach ((Vector3 place, float reach, double from, double until) in _blackouts)
        {
            float far = place.DistanceTo(home);
            if (far > reach || _clock < from + far / 150) continue;
            double left = until + home.X * 0.37 % 9 - _clock;
            if (left > 0.9 || left > 0 && Math.Sin(_clock * 31 + home.Z) > -0.2) return true;
        }
        return false;
    }

    private void GoesDark()
    {
        if (_blackouts.Count == 0) return;
        if (_night != null)
            foreach ((Vector3 home, _, bool beacon, _) in _homes)
            {
                if (beacon || IsOut(home) == _outHomes.Contains(home)) continue;
                bool dark = _outHomes.Add(home) || !_outHomes.Remove(home);
                if (_life?.IsDarkAt(home) != true && !Sleeps(home)) _terrain.Scenery?.Dim(home, dark);
            }
        _blackouts.RemoveAll(b => _clock > b.Until + 10 || _clock < b.From - 1);
    }

    private void AshFalls(float delta)
    {
        for (int n = _ashfalls.Count - 1; n >= 0; n--)
        {
            (Vector3 place, float reach, double from, double until, float much) = _ashfalls[n];
            if (_clock > until || _clock < from - 60) { _ashfalls.RemoveAt(n); continue; }
            if (_clock < from || new Vector2(place.X - _focus.X, place.Z - _focus.Z).Length() > reach + _zoom) continue;
            float now = Mathf.SmoothStep(0, 4, (float)(_clock - from)) * Mathf.SmoothStep(0, 12, (float)(until - _clock));
            for (_flakes += delta * 26 * much * now; _flakes > 1; _flakes--)
            {
                float turn = _plumes.Any(0, Mathf.Tau), far = reach * Mathf.Sqrt(_plumes.Any(0, 1));
                Vector3 at = place + new Vector3(Mathf.Sin(turn) * far, 0, Mathf.Cos(turn) * far);
                _effects.Flake(at with { Y = Math.Max(BedAt(at.X, at.Z), WaterLevel) + _plumes.Any(9, 26) });
            }
        }
    }
}
