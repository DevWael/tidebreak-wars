using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The Thunder Gun: it turns to where its player leads it and fires one shot after the other, each a blue line across the sky.</summary>
public sealed partial class GunStrike(Terrain terrain, Effects effects) : StrikeLook(terrain, effects)
{
    private const float Flies = 0.9f, Muzzle = 13.5f;   // seconds, m
    private sealed record Shot(int Tick, Shaft Up, Shaft Down, Spot Shock) { public Vector3 Place, From, Way; public bool Fired, Landed; }
    private readonly List<Shot> _shots = [];
    private readonly Shaft _sight = new(new Color("5aa8ff"), 0.4f);
    public override void _Ready() => AddChild(_sight);

    /// <summary>It has fired since the last picture: the gun kicks back.</summary>
    public bool Fired { get; private set; }

    public override bool Draw(StrikeState strike, bool over, in Moment at)
    {
        Flash = Shake = Hush = Dazzle = 0;
        Fired = false;
        Opens = !over;
        Target = over ? null : strike.At;
        if (over && strike.Done == 0) return false;
        // All shots are planned at the order, so they are known before the first one falls.
        foreach (Hit hit in strike.Coming.Concat(strike.Landed)) if (_shots.All(s => s.Tick != hit.Tick)) Add(hit.Tick);
        bool some = false;
        // Before the first shot its sight searches the place: a thread of blue light from the sky that gets brighter, and dust that begins to dance.
        float left = Seconds(strike.Start + strike.Power.Warning) - at.Now;
        _sight.Visible = !over && strike.Done == 0 && left is > 0 and < 5;
        if (_sight.Visible && strike.Source is { } from)
        {
            Vector3 there = strike.At with { Y = Math.Max(Terrain.Land.HeightAt(strike.At.X, strike.At.Z), at.Level) }, slant = ((strike.At - from) with { Y = 0 }).Normalized() * 0.55f + Vector3.Down;
            float comes = Mathf.SmoothStep(5, 0.5f, left), beat = 0.75f + 0.25f * Mathf.Sin(at.Now * (6 + 10 * comes));
            _sight.Show(there - slant * 300, there, 0.14f + 0.2f * comes, (0.25f + 0.6f * comes) * beat);
            Effects.Glow(there + Vector3.Up * 0.8f, 5 + 6 * comes, new Color(0.3f, 0.65f, 1.5f) * comes * beat, 0.05f);
            if (GD.Randf() < at.Delta * 9 * comes) Effects.Blow(there + new Vector3(GD.Randf() * 14 - 7, 0.5f, GD.Randf() * 14 - 7), Vector3.Up * 7);
        }
        foreach (Shot shot in _shots)
        {
            float since = at.Now - Seconds(shot.Tick);
            if (since > 3) { shot.Up.Hide(); shot.Down.Hide(); continue; }
            some = true;
            if (since > -Flies && !shot.Fired && strike.Source is { } gun)
            {
                Vector3 aim = ((strike.At - gun) with { Y = 0 }).Normalized();
                (shot.Fired, shot.Way, Fired) = (true, (aim + Vector3.Up * 0.31f).Normalized(), true);
                shot.From = gun + Vector3.Up * 6.6f + shot.Way * Muzzle;
                Effects.Discharge(shot.From, shot.Way);
            }
            if (shot.Fired)
            {
                float gone = since + Flies;
                shot.Up.Show(shot.From + shot.Way * 420, shot.From, 1.0f + gone * 1.6f, 2.4f * Mathf.Exp(-gone / 0.22f) + 0.42f * Mathf.Exp(-gone / 1.1f));
                Shake = Math.Max(Shake, 0.9f * Nearness(shot.From, at.Focus, 160) * Mathf.Exp(-gone / 0.2f));
            }
            if (since < 0)
            {
                // It comes down where the player leads it: a needle of blue light that gets brighter until it hits.
                if (since < -Flies) continue;
                float comes = Mathf.SmoothStep(-Flies, 0, since);
                Vector3 there = strike.At with { Y = Math.Max(Terrain.Land.HeightAt(strike.At.X, strike.At.Z), at.Level) }, slant = (shot.Way with { Y = 0 }).Normalized() * 0.55f + Vector3.Down;
                shot.Down.Show(there - slant * 300, there, 0.12f + 0.25f * comes, 0.9f * comes);
                Effects.Glow(there + Vector3.Up, 4 + 9 * comes, new Color(0.35f, 0.7f, 1.6f) * comes, 0.05f);
                Dazzle = Math.Max(Dazzle, 0.5f * comes * Nearness(there, at.Focus, 300));
                continue;
            }
            Dazzle = Math.Max(Dazzle, 0.5f * Mathf.Exp(-since / 0.35f) * Nearness(strike.At, at.Focus, 300));
            float reach = strike.Power.Outer / 1000f;
            if (!shot.Landed)
            {
                shot.Landed = true;
                // Where it really came down.
                Hit hit = strike.Landed.FirstOrDefault(h => h.Tick == shot.Tick, new Hit(shot.Tick, (int)(strike.At.X * 1000), (int)(strike.At.Z * 1000)));
                float ground = Terrain.Land.HeightAt(hit.X / 1000f, hit.Y / 1000f);
                bool wet = at.Level > ground + 0.4f;
                shot.Place = new Vector3(hit.X / 1000f, Math.Max(ground, at.Level), hit.Y / 1000f);
                if (since < 1) { Effects.Hammer(shot.Place, reach / 10, wet); Effects.Crown(shot.Place, reach / 8.0f, wet); Crawl(shot.Place, reach, at.Level); Effects.Glow(shot.Place + Vector3.Up * 4, 26, new Color(0.35f, 0.7f, 1.5f), 0.12f); if (!wet) Fountain(shot.Place, reach * 1.4f, 1.6f); else Plumes.Column(shot.Place, 6); if (!wet) { Effects.Explode(shot.Place, 2.6f); Plumes.Ball(shot.Place + Vector3.Up * 3, 5.5f); Plumes.Scatter(shot.Place, 4, 26, 26, new Color(0.16f, 0.12f, 0.08f), 0.7f, hot: 1); } }
                if (since < 1) Shock.Send(shot.Place, 0.34f);
                if (!wet) { Marks.Burn(StrikeMarks.Kind.Frost, shot.Place, Math.Max(30, reach * 1.7f), at.Now - since - 4, 75); Terrain.Trails.Stain(shot.Place, strike.Power.Inner / 1000f, false, 245); Marks.Burn(StrikeMarks.Kind.Heat, shot.Place, reach * 0.22f, at.Now - since, 26); BurnFor(strike, shot.Place, at.Now - since); Terrain.Scenery?.Fell(shot.Place, reach, true, 0.3f); Dig(shot.Place, 8); Marks.Burn(StrikeMarks.Kind.Star, shot.Place, reach * 1.25f, at.Now - since, 45); if (since < 1) Plumes.Fire(shot.Place + new Vector3(4, 0, 3), 2.6f, 32); }
            }
            Vector3 fall = (shot.Way with { Y = 0 }).Normalized() * 0.55f + Vector3.Down;
            shot.Down.Show(shot.Place - fall * 300, shot.Place, 1.7f + since * 1.8f, 2.6f * Mathf.Exp(-since / 0.22f) + 0.42f * Mathf.Exp(-since / 1.0f));
            shot.Shock.Show(shot.Place, 0, reach * 1.5f, at.Level, since < 0.5f ? 0.8f * (1 - since / 0.5f) : 0, since * 70 + 2);
            float near = Nearness(shot.Place, at.Focus, 300);
            Flash = Math.Max(Flash, 0.22f * near * Mathf.Exp(-since / 0.09f));
            Shake = Math.Max(Shake, 1.7f * near * Mathf.Exp(-since / 0.3f));
        }
        return some;
    }

    /// <summary>What is left of the bolt crawls over the ground in all directions until it finds an end.</summary>
    private void Crawl(Vector3 place, float reach, float level)
    {
        float first = GD.Randf() * Mathf.Tau;
        for (int n = 0; n < 9; n++)
        {
            float turn = first + n * Mathf.Tau / 9 + 0.5f * GD.Randf(), far = reach * (1.1f + 0.9f * GD.Randf());
            Vector3 end = place + new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * far;
            end.Y = Math.Max(Terrain.Land.HeightAt(end.X, end.Z), level) + 0.8f;
            Effects.Lightning(place + Vector3.Up * 2, end, 1.4f, 4);
        }
    }

    private void Add(int tick)
    {
        var shot = new Shot(tick, new Shaft(new Color("5aa8ff"), 0.6f), new Shaft(new Color("5aa8ff"), 0.5f), new Spot(Terrain, Spot.Kind.Shock, new Color("d9ecff")));
        AddChild(shot.Up);
        AddChild(shot.Down);
        AddChild(shot.Shock);
        _shots.Add(shot);
    }
}
