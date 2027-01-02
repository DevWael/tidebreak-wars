using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Dusk and night as the player sees them. Sun, moon and sky: Terrain.Night.cs. All lamps, headlights, shots and fires are painted
/// into one small picture of the ground in view, and ground, sea and units look into it once (night.gdshaderinc). So there can be
/// any number of them, and none is a real light. Who has a lamp is in Battle.Night.cs. The rules know nothing of it: see World.Night.cs.
/// <para>A match by day has no NightView.</para>
/// </summary>
public sealed partial class NightView : Node3D
{
    private const float Farthest = 650; // m. A camera near the ground sees to the horizon, and its picture must stay fine enough for the lamps around it
    private const int MostLamps = 1500, MostBeams = 96, Numbers = 16; // of a lamp in the list: its place (8), its colour (4), its shape (4)
    private static readonly int[] Sizes = [384, 640, 896]; // points of the picture along a side, for each step of the setting Effects

    private readonly Terrain _terrain;
    private readonly DayClock _clock;
    private readonly SubViewport _picture;
    private readonly MultiMesh _lamps, _beams;
    private readonly float[] _list = new float[MostLamps * Numbers];
    private int _count, _shafts, _borne;
    private float _throng; // how many beams of machines there were a moment ago
    private Rect2 _area;
    private float _side;

    /// <summary>Development only: --day=Night, Dusk, Changing or a number from 0 to 1 shows that hour, whatever the match has.</summary>
    private static readonly string? Wanted = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--day="))?[6..];
    public static DayChoice? WantedDay => Wanted == null ? null : Enum.TryParse(Wanted, out DayChoice day) && Enum.IsDefined(day) ? day : DayChoice.Night;

    /// <summary>For the photo mode: this dark, whatever the match has. Only for the eye.</summary>
    public static float? Held { get; set; }

    /// <summary>How dark it is: 0 by day, 0.5 in the middle of dusk, 1 at night.</summary>
    public float Dark { get; private set; }
    /// <summary>For the last minute of a match: so dark it is, whatever the hour is.</summary>
    internal float? Ending { get; set; }
    /// <summary>What is left of the light in fog and rain.</summary>
    public Color Mist => Colors.White.Lerp(new Color(0.24f, 0.31f, 0.44f), Mathf.SmoothStep(0.12f, 0.95f, Dark));
    /// <summary>How many lamps, shots and fires were lit in the last picture.</summary>
    public int Lit => _count;
    /// <summary>Whether the shaders look into the picture of this one.</summary>
    public bool IsShown => _shown == this;
    /// <summary>The ground that the picture shows, in m.</summary>
    public Rect2 Area => _area;

    /// <summary>For a match with another hour than day, and otherwise null.</summary>
    public static NightView? For(Terrain terrain, DayClock clock) => (WantedDay ?? clock.Choice) == DayChoice.Day ? null : new NightView(terrain, WantedDay is { } day ? new DayClock(day) : clock);

    public NightView(Terrain terrain, DayClock clock)
    {
        (_terrain, _clock) = (terrain, clock);
        terrain.OwnLight = true;
        _lamps = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform2D, UseColors = true, UseCustomData = true, Mesh = new QuadMesh { Size = new Vector2(2, 2) }, InstanceCount = MostLamps, VisibleInstanceCount = 0 };
        AddChild(_picture = new SubViewport { Size = new Vector2I(16, 16), Disable3D = true, UseHdr2D = true, TransparentBg = false, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, RenderTargetClearMode = SubViewport.ClearMode.Always, GuiDisableInput = true });
        _picture.AddChild(new ColorRect { Color = Colors.Black, Position = new Vector2(-20000, -20000), Size = new Vector2(60000, 60000) });
        var lamps = new MultiMeshInstance2D { Multimesh = _lamps, Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://night_lamp.gdshader") } };
        _picture.AddChild(lamps);
        RenderingServer.CanvasItemSetCustomRect(lamps.GetCanvasItem(), true, new Rect2(-20000, -20000, 60000, 60000));
        _beams = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = new QuadMesh { Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://night_beam.gdshader"), RenderPriority = 3 } }, InstanceCount = MostBeams, VisibleInstanceCount = 0 };
        AddChild(new MultiMeshInstance3D { Multimesh = _beams, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = Landscape.Field(terrain.Land, new Vector3(-200, -20, -200), new Vector3(900, 200, 900)) });
    }

    // After a jump in a replay the new battle comes before the old one goes.
    private static NightView? _shown;
    /// <summary>A match has the lamps now: whoever else had them leaves them alone.</summary>
    public static bool Any => _shown != null;

    public override void _EnterTree()
    {
        _shown = this;
        Clear();
        Video.Changed += SetSize;
        SetSize();
        RenderingServer.GlobalShaderParameterSet(Telling.Name("night_map"), _picture.GetTexture());
    }

    public override void _ExitTree()
    {
        Video.Changed -= SetSize;
        if (_shown != this) return;
        _shown = null;
        RenderingServer.GlobalShaderParameterSet(Telling.Name("night_map"), default);
        Clear();
    }

    private static void Clear() { PaperWhite.Dark = 0; foreach (string name in (ReadOnlySpan<string>)["night", "night_area", "hour_surf"]) RenderingServer.GlobalShaderParameterSet(Telling.Name(name), new Vector4()); }

    private void SetSize() => _picture.Size = Vector2I.One * Sizes[Video.Own(Setting.Effects)]; // not what a slow battle takes for a moment: another size makes the picture anew

    /// <summary>How dark it is at a tick: 0 to 1, and slowly from one to the other.</summary>
    public static float DarkAt(DayClock clock, float tick)
    {
        if (clock.Morning >= 0) return Mathf.Clamp(1 - (tick - clock.Morning) / (DayClock.Rises * 1.3f), 0, 1);
        if (clock.Choice != DayChoice.Changing) return clock.At(0) switch { Daylight.Dusk => 0.5f, Daylight.Night => 1, _ => 0 };
        float now = tick % DayClock.Cycle;
        const float ease = 12 * Tide.TicksPerSecond; // the first red comes a little before the rules call it dusk
        return now < DayClock.DawnAt ? Mathf.Clamp((now - DayClock.DuskAt + ease) / (DayClock.NightAt - DayClock.DuskAt + ease), 0, 1) : Mathf.Clamp((DayClock.Cycle - now) / (DayClock.Cycle - DayClock.DawnAt), 0, 1);
    }

    /// <summary>Sets sun, moon and sky. Call it in every picture before the weather, which takes its part of the light.</summary>
    public void Begin(float tick, Camera3D camera, float level)
    {
        Dark = Held ?? Ending ?? (Wanted != null && float.TryParse(Wanted, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float held) ? held : DarkAt(_clock, tick));
        _terrain.SetHour(Dark);
        (_count, _shafts, _borne) = (0, 0, 0);
        See(camera, level);
        // Lamps are lit while the sun sets, and evening light is on everything in the middle of it.
        float lamps = Mathf.SmoothStep(0.10f, 0.40f, Dark), evening = Mathf.SmoothStep(0.05f, 0.45f, Dark) * Mathf.SmoothStep(0.80f, 0.55f, Dark);
        Vector3 back = camera.GlobalBasis.Z;
        float road = Math.Max(evening, Mathf.SmoothStep(0.70f, 1, Dark));
        PaperWhite.Dark = Mathf.SmoothStep(0.12f, 0.95f, Dark);
        RenderingServer.GlobalShaderParameterSet(Telling.Name("night"), new Vector4(PaperWhite.Dark, evening, road, 1.3f * lamps));
        // The mirror of the camera, a little lower, so that the road of light lies in the upper half of the view.
        Vector3 moon = new Vector3(-back.X, back.Y * 0.80f, -back.Z).Normalized();
        RenderingServer.GlobalShaderParameterSet(Telling.Name("night_moon"), new Vector4(moon.X, moon.Y, moon.Z, 0));
    }

    /// <summary>Finds the ground that the camera sees, and lays the picture over it.</summary>
    private void See(Camera3D camera, float level)
    {
        Vector2 size = camera.GetViewport().GetVisibleRect().Size;
        Vector2 least = new(float.MaxValue, float.MaxValue), most = -least;
        foreach (Vector2 corner in (ReadOnlySpan<Vector2>)[new(0, 0), new(1, 0), new(0, 1), new(1, 1), new(0.5f, 0)])
        {
            Vector3 from = camera.ProjectRayOrigin(corner * size), way = camera.ProjectRayNormal(corner * size);
            float far = way.Y < -0.05f ? Math.Min((from.Y - level) / -way.Y, Farthest) : Farthest;
            var at = new Vector2(from.X + way.X * far, from.Z + way.Z * far);
            (least, most) = (least.Min(at), most.Max(at));
        }
        Vector2 wide = most - least;
        // The size goes in steps and the corner by whole points, or the lights would swim while the camera moves.
        float wanted = Math.Max(wide.X, wide.Y) * 1.12f + 20;
        if (wanted > _side || wanted < _side * 0.7f) _side = Mathf.Pow(1.2f, Mathf.Ceil(Mathf.Log(wanted) / Mathf.Log(1.2f)));
        float point = _side / _picture.Size.X;
        Vector2 corner0 = ((least + most) / 2 - Vector2.One * _side / 2) / point;
        _area = new Rect2(corner0.Floor() * point, Vector2.One * _side);
        _picture.CanvasTransform = new Transform2D(0, Vector2.One / point, 0, -_area.Position / point);
        RenderingServer.GlobalShaderParameterSet(Telling.Name("night_area"), new Vector4(_area.Position.X, _area.Position.Y, 1 / _side, 0));
    }

    /// <summary>Whether a light of this size would be seen.</summary>
    public bool Shows(Vector3 place, float reach) => place.X > _area.Position.X - reach && place.Z > _area.Position.Y - reach && place.X < _area.End.X + reach && place.Z < _area.End.Y + reach;

    /// <summary>Light on the ground around a place.</summary>
    /// <param name="colour">1 is about as bright as day.</param>
    public void Glow(Vector3 place, float reach, Color colour)
    {
        if (Shows(place, reach)) Add(new Vector2(place.X, place.Z), new Vector2(reach, 0), new Vector2(0, reach), colour, 0);
    }

    /// <summary>A cone of light on the ground.</summary>
    /// <param name="heading">0 is along Z, as with units.</param>
    public void Cone(Vector3 place, float heading, float length, float wide, Color colour)
    {
        if (!Shows(place, length)) return;
        var way = new Vector2(Mathf.Sin(heading), Mathf.Cos(heading));
        Add(new Vector2(place.X, place.Z) + way * length / 2, new Vector2(way.Y, -way.X) * wide / 2, way * length / 2, colour, 1);
    }

    public float Part => _part;
    private float _part = 1; // of its light that the lamp has whose turn it is

    /// <summary>In the evening one lamp goes on after the other, and in the morning they go out in the same way. Whatever is painted after this belongs to one that has this luck, from 0 to 1. False while it is out.</summary>
    public bool Turn(float luck)
    {
        float on = 0.14f + 0.32f * luck;
        _part = Dark >= 0.52f ? 1 : Mathf.SmoothStep(on, on + 0.035f, Dark);
        if (_part > 0) return true;
        _part = 1;
        return false;
    }

    /// <summary>The same for a house of the land, in the moment in which its windows light up: scenery.gdshader.</summary>
    public bool TurnHouse(Vector3 place)
    {
        float own = 0.42f * LuckOf(place);
        _part = Mathf.SmoothStep(own, own + 0.10f, PaperWhite.Dark);
        if (_part > 0) return true;
        _part = 1;
        return false;
    }

    /// <summary>The luck of a place: the same one that the shader of the houses finds.</summary>
    public static float LuckOf(Vector3 place) => Mathf.PosMod(MathF.Sin(MathF.Floor(place.X) * 12.99f + MathF.Floor(place.Z) * 78.23f) * 437.58f, 1);

    /// <summary>From here on everything that is painted has all of its light.</summary>
    public void TurnsEnd() => _part = 1;

    /// <summary>Whether there is room for lamps that are only for beauty: those of houses and shots go first.</summary>
    public bool HasRoom => _count < MostLamps * 2 / 3;

    private void Add(Vector2 middle, Vector2 across, Vector2 along, Color colour, float kind)
    {
        if (_count == MostLamps) return;
        int at = _count++ * Numbers;
        (_list[at], _list[at + 1], _list[at + 2], _list[at + 3]) = (across.X, along.X, 0, middle.X);
        (_list[at + 4], _list[at + 5], _list[at + 6], _list[at + 7]) = (across.Y, along.Y, 0, middle.Y);
        (_list[at + 8], _list[at + 9], _list[at + 10], _list[at + 11]) = (colour.R * _part, colour.G * _part, colour.B * _part, 1);
        (_list[at + 12], _list[at + 13], _list[at + 14], _list[at + 15]) = (kind, 0, 0, 0);
    }

    /// <summary>A beam that can be seen in the air.</summary>
    /// <param name="from">The lamp.</param>
    /// <param name="near">Half of its width at the lamp, and at its end.</param>
    public void Beam(Vector3 from, Vector3 to, float near, float far, Color colour)
    {
        if (_shafts == MostBeams || !Shows(from, from.DistanceTo(to))) return;
        _beams.SetInstanceTransform(_shafts, new Transform3D(new Vector3(near, 0, 0), new Vector3(0, far, 0), to - from, from));
        _beams.SetInstanceColor(_shafts++, colour * _part * Mathf.SmoothStep(0.15f, 0.7f, Dark));
    }

    /// <summary>A beam of a lamp on a machine. What they cover together is never more than a few of them alone would: in a crowd each one is shorter and narrower, so an army is no fog
    /// and costs no more than a patrol.</summary>
    public void BeamAmong(Vector3 from, Vector3 to, float near, float far, Color colour)
    {
        if (Video.Get(Setting.Effects) == 0 || !Shows(from, from.DistanceTo(to))) return; // with Low only the ground is lit
        _borne++;
        float part = Mathf.Sqrt(Math.Min(1, 4 / Math.Max(_throng, 1)));
        Beam(from, from.Lerp(to, part), near, Mathf.Lerp(near, far, part), colour);
    }

    /// <summary>Call it when all lamps of this picture are known.</summary>
    public void End()
    {
        RenderingServer.MultimeshSetBuffer(_lamps.GetRid(), _list);
        _lamps.VisibleInstanceCount = _count;
        _beams.VisibleInstanceCount = _shafts;
        _throng = _throng == 0 ? _borne : Mathf.Lerp(_throng, _borne, 0.06f); // slowly, so that nothing jumps when one more comes into the picture
    }
}
