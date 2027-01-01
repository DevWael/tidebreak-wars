using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Ships reach further at high water: what the player sees of it. Selected ships draw one line around all that they reach now, and
// before high water a second one, in dots, around all that they will reach from here. docs/sea-power.md
public partial class Battle
{
    private const int MostGuns = 16;                // so many ships draw their reach; more of them lie side by side anyway
    private readonly List<(Vector2 Place, float Now, float High)> _guns = [];
    private bool? _wasHigh;                         // null before the first picture: a loaded match has no turn of the sea behind it
    private const int MostStrokes = 3000;
    private const float Moment = 4;                 // s
    private float _moment;
    private float _swell = 1;                       // from 0 to 1 while the reach grows at the turn of the sea

    private static readonly Color ReachColour = new(0.55f, 0.95f, 1f, 0.5f), HighColour = new(0.35f, 1f, 0.85f, 0.7f), HitColour = new(1f, 0.72f, 0.25f, 0.9f);

    private bool IsGunship(int i) => Now.Alive[i] && Now.Within[i] < 0 && Now.Kind[i] == Mover.Ship && TypeAt(i) is { Damage: > 0, IsSnare: false };
    private UnitType TypeAt(int i) => Match.World.Types[Now.Type[i]];

    private void DrawSeaPower(float level, float delta)
    {
        bool high = Tides.Phase(Now.Tick) == TidePhase.Flood;
        if (high && _wasHigh == false) (_swell, _moment) = (0, Moment);
        _wasHigh = high;
        _swell = Math.Min(1, _swell + delta / 1.2f);
        if (_moment > 0 && _ringDraw.Visible) // not in a picture without rings
        {
            // The moment itself: one line grows around all own warships, as far as they reach from now on, and fades.
            _moment -= delta;
            _guns.Clear(); _hits.Clear();
            for (int i = 0; i < Now.Count && _guns.Count < MostGuns; i++) if (IsGunship(i) && Now.Player[i] == Player && !Selected.Contains(i)) Aboard(i);
            ReachLine(level, 1 - (1 - _swell) * (1 - _swell), HighColour with { A = HighColour.A * Math.Clamp(_moment / 1.5f, 0, 1) }, 2.2f, 0.5f);
        }
        _guns.Clear(); _hits.Clear();
        foreach (int i in Selected)
        {
            if (_guns.Count == MostGuns) break;
            if (!IsGunship(i) || Now.Player[i] != Player) continue;
            Aboard(i);
        }
        DrawReach(level, high, foe: false);
        // An enemy ship under the mouse: what of the own base it reaches.
        _guns.Clear(); _hits.Clear();
        if (HoverUnit >= 0 && HoverUnit < Now.Count && IsGunship(HoverUnit) && Now.Team[HoverUnit] != Side) Aboard(HoverUnit);
        DrawReach(level, high, foe: true);
    }

    private readonly List<int> _hits = [];          // the types of those ships

    private void Aboard(int i)
    {
        if (!_hits.Contains(Now.Type[i])) _hits.Add(Now.Type[i]);
        _guns.Add((new Vector2(Now.Place[i].X, Now.Place[i].Z), Match.World.RangeOf(Now.Player[i], Now.Type[i]) / 1000f, Match.World.RangeAtHighWater(Now.Player[i], Now.Type[i]) / 1000f));
    }

    private void DrawReach(float level, bool high, bool foe)
    {
        if (_guns.Count == 0) return;
        float grown = high ? 1 - (1 - _swell) * (1 - _swell) : 0;
        ReachLine(level, grown, foe ? HitColour with { A = 0.6f } : high ? HighColour : ReachColour, 2.2f, 0.34f);
        if (high && !Tides.Still) ReachLine(level, 0, ReachColour with { A = 0.42f }, 5.5f, 0.42f); // what it was before
        if (!high && !Tides.Still) ReachLine(level, 1, foe ? HitColour with { A = 0.6f } : HighColour, 5.5f, 0.5f);
        // What the guns can hit when the sea is high: buildings that one sees or remembers.
        if (Tides.Still && !high) return;
        for (int i = 0; i < Now.Count; i++)
        {
            if (!Now.Alive[i] && !Now.Remembered[i] || Now.Kind[i] != Mover.Fixed || !_hits.Exists(gun => Match.World.Types.GunFor(gun, Now.Type[i]) != null) || Now.Team[i] == Side != foe || TypeAt(i).IsOfPlace) continue;
            var place = new Vector2(Now.Place[i].X, Now.Place[i].Z);
            if (!_guns.Exists(g => g.Place.DistanceTo(place) <= g.High)) continue;
            bool now = _guns.Exists(g => g.Place.DistanceTo(place) <= Mathf.Lerp(g.Now, g.High, grown));
            Ring(new Vector3(place.X, Math.Max(HeightAt(place.X, place.Y), level) + 0.8f, place.Y), Vector3.Up, TypeAt(i).Reach / 1000f + 1.5f, now ? 0.5f : 0.22f, now ? HitColour : HighColour);
        }
    }

    /// <summary>One line of short strokes around all circles together: what lies inside of another one is left out.</summary>
    private void ReachLine(float level, float grown, Color colour, float step, float size)
    {
        // Never more than some thousand strokes, however many ships there are.
        step = Math.Max(step, _guns.Sum(g => g.High) * Mathf.Tau / MostStrokes);
        foreach ((Vector2 middle, float low, float top) in _guns)
        {
            float reach = Mathf.Lerp(low, top, grown);
            int count = (int)(reach * Mathf.Tau / step);
            for (int n = 0; n < count; n++)
            {
                float angle = n * Mathf.Tau / count;
                var at = new Vector2(middle.X + reach * Mathf.Sin(angle), middle.Y + reach * Mathf.Cos(angle));
                bool inside = false;
                foreach ((Vector2 other, float less, float more) in _guns) if (other.DistanceTo(at) < Mathf.Lerp(less, more, grown) - 0.05f) { inside = true; break; }
                if (!inside) Ring(new Vector3(at.X, Math.Max(HeightAt(at.X, at.Y), level) + 0.6f, at.Y), Vector3.Up, size, size, colour);
            }
        }
    }
}
