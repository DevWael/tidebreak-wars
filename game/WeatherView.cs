using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Fog, rain, snow and sand as the player sees them. Everything follows from the tick, so a loaded match looks as it did: how far
/// the front has come, how wet the ground is, how much snow is left. The rules know nothing of this: see World.Sky.cs. What the
/// ground, the sea, trees and units do with it is in weather.gdshaderinc.
/// </summary>
public sealed partial class WeatherView : Node3D
{
    /// <summary>How a kind of weather looks.</summary>
    /// <param name="Mist">The colour of what hangs in the air.</param>
    /// <param name="Thick">How much of the ground it covers at most, 0 to 1.</param>
    /// <param name="Banks">0: an even haze, 1: clouds with holes, more: the holes are clear and the clouds dark and bright.</param>
    /// <param name="Dark">How much of the light of the sun is gone.</param>
    /// <param name="Drift">How fast clouds and mist go over the ground, in m a second.</param>
    /// <param name="Worn">How much of the mist lies over units.</param>
    private sealed record Look(Color Mist, float Thick, float Banks, float Dark, Color Sun, float Wind, float Drift, float Worn, float Colour);

    private static readonly Dictionary<WeatherKind, Look> Looks = new()
    {
        [WeatherKind.Fog] = new(new Color(0.56f, 0.57f, 0.56f), 0.60f, 0.55f, 0.38f, new Color("efe9dc"), 0.12f, 5, 0.22f, 0.96f),
        [WeatherKind.Rain] = new(new Color(0.24f, 0.30f, 0.35f), 0.08f, 2, 0.50f, new Color("bcd0e4"), 0.75f, 17, 0.10f, 0.96f),
        [WeatherKind.Snow] = new(new Color(0.62f, 0.70f, 0.80f), 0.50f, 4, 0.36f, new Color("d9e6f5"), 0.85f, 22, 0.10f, 0.96f),
        [WeatherKind.Sand] = new(new Color(0.52f, 0.345f, 0.18f), 0.68f, 3, 0.34f, new Color("ffd09a"), 1, 30, 0.12f, 1),
    };

    private const float Comes = 35, Goes = 30, Edge = 130; // seconds that the front needs over the map, before the weather counts and after it; Edge: how deep it is, in m
    private const int Pieces = 6500;

    private readonly Terrain _terrain;
    private readonly WeatherClock _clock;
    private readonly ShaderMaterial _paint = new() { Shader = GD.Load<Shader>("res://weather.gdshader"), RenderPriority = 4 };
    private readonly MultiMesh _air;
    private readonly MultiMeshInstance3D _pieces;
    private readonly Vector2 _way;          // from the sea over the land
    private readonly float _from, _to;      // where the map begins and ends along that way
    private double _driftX, _driftY; // in float the small steps of a fast screen would be lost
    private Vector3 _moved;
    private float _shownBox;
    private bool _shown;

    /// <summary>
    /// Development only: --weather=Rain:60 shows that weather 60 seconds after it began, Rain:-20 20 seconds after its end, and Rain:20:before 20 seconds before it begins. With several of them
    /// (Rain:60,Fog:60) Views.cs takes every picture in each. The rules know nothing of it.
    /// </summary>
    public static readonly (WeatherKind Kind, int Seconds, bool Before)[] Wanted = [.. (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--weather="))?[10..] ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(w => w.Split(':')).Select(w => (Enum.Parse<WeatherKind>(w[0]), w[1].ToInt(), w.Length > 2))];
    public static int Shows { get; set; }
    /// <summary>Development only: with --goes=20 it does not stand still, but begins 20 seconds after the first picture.</summary>
    private static readonly int ComesIn = Wanted.Length > 0 && OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--goes=")) is { } goes ? goes[7..].ToInt() : 0;
    private int _goes = -1;

    private static (WeatherKind Kind, int Seconds, bool Before)? Held => Forced ?? (Wanted.Length > 0 ? Wanted[Shows] : null);
    /// <summary>For the speed test: this weather, whatever the match has.</summary>
    public static (WeatherKind Kind, int Seconds, bool Before)? Forced { get; set; }

    /// <summary>What lasts near the view now, and how strongly, for the sound.</summary>
    public (WeatherKind Kind, float Strength) Now { get; private set; }
    /// <summary>Where its wind goes.</summary>
    public Vector3 Way => new(_way.X, 0, _way.Y);
    /// <summary>How many drops, flakes or grains are in the air now.</summary>
    public int InTheAir => _pieces.Visible ? _air.VisibleInstanceCount : 0;
    /// <summary>What the hour leaves of the light in the mist: see NightView.</summary>
    public Color Night { get; set; } = Colors.White;
    /// <summary>A flash of lightning far away: 1 at its height.</summary>
    public float Flash { get; private set; }
    /// <summary>Set for one frame when its thunder is heard.</summary>
    public bool Thunders { get; private set; }

    public WeatherView(Terrain terrain, WeatherClock clock)
    {
        (_terrain, _clock) = (terrain, clock);
        Landscape land = terrain.Land;
        _way = FromTheSea(land);
        float[] corners = [.. ((Vector2[])[new(0, 0), new(land.MapWide, 0), new(0, land.MapHigh), new(land.MapWide, land.MapHigh)]).Select(c => c.Dot(_way))];
        (_from, _to) = (corners.Min() - Edge, corners.Max() + 2 * Edge);
        var random = new Random(22);
        _air = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new QuadMesh { Size = Vector2.One, Material = _paint }, InstanceCount = Pieces };
        for (int n = 0; n < Pieces; n++) _air.SetInstanceTransform(n, new Transform3D(Basis.Identity, new Vector3(random.NextSingle(), random.NextSingle(), random.NextSingle())));
        AddChild(_pieces = new MultiMeshInstance3D { Multimesh = _air, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false, CustomAabb = Landscape.Field(land, new Vector3(-400, -50, -400), new Vector3(1500, 500, 1500)) });
    }

    public override void _EnterTree()
    {
        // The mist is made of the clouds of the unknown ground, also where nothing is unknown.
        if (Any) RenderingServer.GlobalShaderParameterSet(Telling.Name("cloud_map"), GD.Load<Texture2D>("res://assets/terrain/clouds.webp"));
        Clear();
    }

    public override void _ExitTree() => Clear();

    /// <summary>A wall of sand of the wild land: where it goes, and where its front and its back are along that way, in m.</summary>
    public (Vector2 Way, float Front, float Back)? Wall { get; set; }

    private bool Any => Held != null || Wall != null || _clock.Spells.Length > 0;

    private static void Clear()
    {
        foreach (string name in (ReadOnlySpan<string>)["weather", "weather_falls", "mist_colour", "mist_front"]) RenderingServer.GlobalShaderParameterSet(Telling.Name(name), new Vector4());
        RenderingServer.GlobalShaderParameterSet(Telling.Name("weather_drift"), Vector2.Zero);
    }

    /// <summary>The side of the map with the most sea: fog and rain come from there. Always more from the left or the right than from above: rain and sand that fly towards the player look as if they only fell.</summary>
    internal static Vector2 FromTheSea(Landscape land)
    {
        Vector2 best = Vector2.Right;
        int most = -1;
        for (int n = 0; n < 8; n++)
        {
            Vector2 way = Vector2.FromAngle((n % 4 - 1.5f) * 0.42f + (n < 4 ? 0 : Mathf.Pi)), size = new(land.MapWide, land.MapHigh);
            int wet = 0;
            for (int row = 0; row < 24; row++)
                for (int far = 0; far < 8; far++)
                {
                    Vector2 at = size / 2 - way * size.Length() * (0.28f + far * 0.03f) + way.Orthogonal() * (row / 23f - 0.5f) * size.Length() * 0.7f;
                    if (at.X >= 0 && at.Y >= 0 && at.X < size.X && at.Y < size.Y && land.HeightAt(at.X, at.Y) < -0.5f) wet++;
                }
            if (wet > most) (most, best) = (wet, way);
        }
        return best;
    }

    /// <summary>The photo mode gives the weather back to the match: nothing of its own stays behind.</summary>
    public void Forget()
    {
        Clear();
        (_shown, _pieces.Visible, Now, Flash) = (false, false, default, 0);
        RenderingServer.GlobalShaderParameterSet(Telling.Name("snow_cover"), _terrain.Land.Air.Snow);
        _terrain.Darken(0, Colors.White, 1, 0);
    }

    /// <summary>Rain and snow that fall now where one looks, from 0 to 1.</summary>
    public (float Rain, float Snow) Falls { get; private set; }

    private static float Smooth(float from, float to, float at) => Mathf.SmoothStep(from, to, at);

    /// <summary>Call it in every picture.</summary>
    /// <param name="delta">Seconds that were played.</param>
    public void Show(float tick, Vector3 focus, float zoom, float level, float delta)
    {
        Thunders = false;
        (Face, Strikes) = (null, -1);
        Falls = default;
        if (!Any) { if (_shown) { (_shown, _pieces.Visible, Now) = (false, false, default); Clear(); _terrain.Darken(0, Colors.White, 1, 0); } return; }
        if (!_shown) { _shown = true; RenderingServer.GlobalShaderParameterSet(Telling.Name("cloud_map"), GD.Load<Texture2D>("res://assets/terrain/clouds.webp")); } // a mission can call it in the middle
        const float second = Tide.TicksPerSecond;
        float now = tick / second;
        // The spell that comes or lasts, and the one before, of which something may still lie on the ground.
        int next = _clock.NextAt((int)tick);
        if (next < 0) next = _clock.Spells.Length;
        Spell spell = next < _clock.Spells.Length ? _clock.Spells[next] : default, old = next > 0 ? _clock.Spells[next - 1] : default;
        if (ComesIn > 0) (spell, old) = (new Spell(Wanted[0].Kind, _goes < 0 ? _goes = (int)tick + ComesIn * (int)second : _goes, int.MaxValue / 2), default);
        else if (Held is { } held)
            (spell, old) = (held.Seconds >= 0 ? new Spell(held.Kind, (int)tick - held.Seconds * (held.Before ? -1 : 1) * (int)second, int.MaxValue / 2) : new Spell(held.Kind, (int)tick + (held.Seconds - 150) * (int)second, (int)tick + held.Seconds * (int)second), default);
        else if (spell.Kind == WeatherKind.Clear || spell.From - tick > (Comes + 5) * second) (spell, old) = (old, default);
        if (Wall != null) (spell, old) = (new Spell(WeatherKind.Sand, (int)(tick - 60 * second), int.MaxValue / 2), default);
        float wet = 0, snow = 0, sand = 0;
        foreach (Spell one in (ReadOnlySpan<Spell>)[spell, old])
        {
            float after = now - one.From / second, over = now - one.Until / second;
            if (one.Kind == WeatherKind.Rain) wet = Math.Max(wet, Smooth(-6, 14, after) * Smooth(85, 0, over));
            if (one.Kind == WeatherKind.Snow) snow = Math.Max(snow, Smooth(-5, 50, after) * Smooth(130, 0, over));
            if (one.Kind == WeatherKind.Sand) sand = Math.Max(sand, 0.75f * Smooth(-5, 45, after) * Smooth(100, 0, over));
        }
        if (!Looks.TryGetValue(spell.Kind, out Look? look)) look = Looks[WeatherKind.Rain]; // clear: nothing of it counts
        float since = now - spell.From / second, gone = now - spell.Until / second;
        Vector2 way = spell.Kind == WeatherKind.Sand ? -_way : _way;
        (float from, float to) = spell.Kind == WeatherKind.Sand ? (-_to + Edge, -_from + Edge) : (_from, _to);
        // Its face goes over the map before it counts, and its back when it is over.
        float front = Mathf.Lerp(from, to, Mathf.Clamp((since + Comes) / (Comes + 4), 0, 1)), back = Mathf.Lerp(from, to, Mathf.Clamp((gone + 4) / Goes, 0, 1));
        if (since < -Comes || spell.Kind == WeatherKind.Clear) front = from - 1000;
        if (Wall is { } wall) (way, front, back) = (wall.Way, wall.Front + 70, wall.Back); // the haze reaches up to the clouds of its face
        else if (spell.Kind is WeatherKind.Rain or WeatherKind.Snow or WeatherKind.Sand && since > -Comes && since < 4) Face = (way, front);
        float along = new Vector2(focus.X, focus.Z).Dot(way), here = Smooth(front, front - 1.6f * Edge, along) * Smooth(back - 1.6f * Edge, back, along);
        if (Wall != null) sand = 0.75f * Smooth(front - 40, front - 260, along) * Smooth(back - 700, back - 200, along);
        bool calm = Video.Get(Setting.Weather) == 0;
        float amount = calm ? 0.35f : 1, dark = look.Dark * here * (calm ? 0.55f : 1);

        float rain = spell.Kind == WeatherKind.Rain ? here : 0;
        Falls = (rain, spell.Kind == WeatherKind.Snow ? here : 0);
        if (spell.Kind == WeatherKind.Fog) wet = Math.Max(wet, 0.25f * here);
        double carried = look.Drift * here * (double)delta; // a few km in a whole match, so it never starts again
        (_driftX, _driftY) = (_driftX - way.X * carried, _driftY - way.Y * carried);
        Set("weather", new Vector4(wet, snow, sand, look.Wind * here));
        Set("weather_falls", new Vector4(rain, look.Banks, dark, look.Worn));
        Color mist = look.Mist * Night;
        // At dusk the ground is dark and the mist still pale: as thick as by day it was one grey soup, and nobody saw who shot out of it.
        // By day fog alone did the same to a bright coast: sand, grass and tanks were all of one grey.
        float evening = 1 - Math.Max(0.38f * Mathf.Clamp(1 - Math.Abs(Night.G - 0.68f) / 0.3f, 0, 1), spell.Kind == WeatherKind.Fog ? 0.38f * Smooth(0.68f, 0.95f, Night.G) : 0);
        Set("mist_colour", new Vector4(mist.R, mist.G, mist.B, spell.Kind != WeatherKind.Clear && since > -Comes && gone < Goes ? (Wall != null ? 0.90f : look.Thick * evening) * (calm ? 0.5f : 1) : 0));
        Set("mist_front", new Vector4(way.X, way.Y, front, back));
        RenderingServer.GlobalShaderParameterSet(Telling.Name("weather_drift"), new Vector2((float)_driftX, (float)_driftY));
        RenderingServer.GlobalShaderParameterSet(Telling.Name("snow_cover"), Math.Max(_terrain.Land.Air.Snow, 0.55f * snow));
        Now = (spell.Kind, here);
        Storm(spell, now, rain * (calm ? 0 : 1));
        _terrain.Darken(dark, look.Sun, Mathf.Lerp(1, look.Colour, here), Flash);
        ShowAir(spell.Kind, focus, zoom, level, here * amount, way, delta);

        static void Set(string name, Vector4 value) => RenderingServer.GlobalShaderParameterSet(Telling.Name(name), value);
    }

    /// <summary>Lightning somewhere in the clouds: it lights the land for a moment, and the thunder comes later. The same moments in every picture of a match.</summary>
    private void Storm(Spell spell, float now, float strength)
    {
        Flash = 0;
        if (strength < 0.3f) return;
        const float every = 19;
        int n = (int)((now - spell.From / (float)Tide.TicksPerSecond) / every);
        if (n < 0) return;
        if (_rolled != (spell.From, n))
        {
            var luck = new Random(spell.From + n * 7919);
            (_rolled, _luck) = ((spell.From, n), (luck.NextSingle(), luck.NextSingle(), luck.NextSingle()));
        }
        float at = spell.From / (float)Tide.TicksPerSecond + n * every + 2 + _luck.When * 10, age = now - at, late = 0.8f + 2.5f * _luck.Late;
        if (_luck.Any < 0.25f) return;
        if (age is >= 0 and < 0.7f) Flash = strength * (Settings.Has(Habit.BrightFlashes) ? 1 : 0.25f) * (Mathf.Exp(-age / 0.09f) + 0.6f * Mathf.Exp(-Math.Abs(age - 0.24f) / 0.05f));
        if (age is >= 0 and < 0.7f && _struck != (spell.From, n)) (_struck, Strikes) = ((spell.From, n), spell.From + n * 977);
        if (age >= late && age < late + 1 && _heard != (spell.From, n)) (_heard, Thunders) = ((spell.From, n), true);
    }

    /// <summary>The face of rain, snow or sand while it goes over the map: its way, and how far along that way it is, in m.</summary>
    internal (Vector2 Way, float At)? Face { get; private set; }
    /// <summary>A lightning of the weather has begun: a number that says where it goes down, else -1.</summary>
    internal int Strikes { get; private set; } = -1;
    private (int, int) _struck;
    private (int, int) _heard, _rolled = (-1, -1);
    private (float When, float Late, float Any) _luck;

    /// <summary>Rain, flakes or sand in the air around the view.</summary>
    private void ShowAir(WeatherKind kind, Vector3 focus, float zoom, float level, float strength, Vector2 way, float delta)
    {
        _pieces.Visible = strength > 0.02f && kind != WeatherKind.Fog;
        if (!_pieces.Visible) return;
        var wind = new Vector3(way.X, 0, way.Y);
        float high = Mathf.Clamp(zoom / 130, 1, 1.5f); // from high up a drop is too small to see: there the streaks are longer
        (Vector3 speed, float wide, float tall, float points, float flutter, Color colour, float part) = kind switch
        {
            WeatherKind.Rain => (wind * 38 + Vector3.Down * 72, 0.05f, 6.5f * high, 1.4f, 0f, new Color(0.80f, 0.88f, 0.96f, 0.50f), 0.45f),
            WeatherKind.Snow => (wind * 30 + Vector3.Down * 9, 0.26f, 2.6f, 1.9f, 1.2f, new Color(0.96f, 0.98f, 1, 0.85f), 0.5f),
            _ => (wind * 48 + Vector3.Down * 1.5f, 0.08f, 6f, 1.7f, 0.8f, new Color(1, 0.86f, 0.62f, 0.16f), 0.33f),
        };
        // The box grows in steps with the distance of the camera, so that the pieces do not swim while it moves.
        float wanted = zoom * 1.9f;
        if (wanted > _shownBox || wanted < _shownBox * 0.6f) _shownBox = wanted * 1.15f;
        var box = new Vector3(_shownBox, zoom * (kind == WeatherKind.Sand ? 0.3f : 0.75f), _shownBox);
        _moved += speed * delta;
        _air.VisibleInstanceCount = (int)(Pieces * part * strength * (Video.Get(Setting.Effects) == 0 ? 0.6f : 1));
        _paint.Tell("middle", new Vector3(focus.X, Math.Max(level, focus.Y) - 2, focus.Z));
        _paint.Tell("box", box);
        _paint.Tell("moved", _moved);
        _paint.Tell("way", speed.Normalized());
        _paint.Tell("uneven", kind == WeatherKind.Rain ? 0.06f : 0.22f);
        _paint.Tell("apart", kind == WeatherKind.Snow ? 1f : 0f);
        _paint.Tell("wide", wide);
        _paint.Tell("tall", tall);
        _paint.Tell("points", points);
        _paint.Tell("flutter", flutter);
        _paint.Tell("colour", colour with { A = colour.A * Math.Min(1, 0.4f + strength) });
    }
}
