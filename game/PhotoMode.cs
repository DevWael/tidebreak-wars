using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The photo mode: a free camera over a match that stands still, a thin row of signs, and the shutter. It belongs to no battle, because a step in
/// the time shows another one: see Main.Photo.cs. The signs are in PhotoMode.Signs.cs, what the battle does for it in Battle.Photo.cs. docs/camera.md.
/// </summary>
public sealed partial class PhotoMode : Control
{
    /// <summary>Somebody wants another moment: a tick, or to go on from here.</summary>
    internal event Action<double>? MomentWanted;
    internal event Action? Closed;

    /// <summary>The battle on the screen now.</summary>
    internal Battle Battle { get; private set; }
    internal PhotoEye Eye { get; } = new();
    internal Span Moments { get; set; } = new(0, 0, 0);
    /// <param name="First">The first tick that can be shown.</param>
    /// <param name="Last">The last one.</param>
    /// <param name="Reached">So far everything is ready.</param>
    internal readonly record struct Span(double First, double Last, double Reached);
    /// <summary>The way to another moment is being made.</summary>
    internal bool Busy { get; set; }

    // What the signs turn. Null: as it is in the match.
    internal float? Hour { get; private set; }
    internal WeatherKind? Weather { get; private set; }
    internal int LookNow { get; private set; }
    internal float Edges { get; private set; }
    internal bool Bars { get; private set; }
    internal bool Large { get; private set; }

    private readonly PhotoFilm _film = new();
    private readonly ShaderMaterial _paint = new() { Shader = GD.Load<Shader>("res://photo_frame.gdshader") };
    private readonly ColorRect _over;
    private readonly AudioStreamPlayer _shutter = new() { Bus = "Master" }; // no text. The effects are silent here
    private double _clock, _touched, _look;
    private Vector3 _speed;
    private float _wheel;       // m still to go towards the place under the mouse
    private Vector3 _wheelWay;
    private int _sharpUnit = -1;
    private bool _picked;       // the player has said what is sharp. Until then it is what stands in the middle
    private Vector3 _sharpWish;
    private (Vector3 From, float Yaw, float Pitch, Vector3 To, float ToYaw, float ToPitch, double Since, float Hump)? _flight;

    internal PhotoMode(Battle battle)
    {
        (Battle, ProcessPriority, MouseFilter) = (battle, -50, MouseFilterEnum.Ignore);
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        _over = new ColorRect { Material = _paint, MouseFilter = MouseFilterEnum.Ignore, ShowBehindParent = true };
        Transform3D camera = battle.Camera.GlobalTransform;
        Vector3 ahead = -camera.Basis.Z;
        (Eye.Place, Eye.Yaw, Eye.Pitch, Eye.Lens) = (camera.Origin, Mathf.Atan2(-ahead.X, -ahead.Z), Mathf.Asin(Mathf.Clamp(ahead.Y, -1, 1)), battle.Camera.Fov);
        Eye.Sharp = _sharpWish = battle.Focus;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_over);
        _over.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_film);
        AddChild(_shutter);
        _shutter.Stream = GD.Load<AudioStream>("res://sounds/shutter.wav");
        _shutter.VolumeDb = Mathf.LinearToDb(Math.Max(0.0001f, Settings.Volume(2))) - 4;
        _touched = 1.2; // the signs are there at once and stay a little longer than later
        _showsHands = !_handsShown;
    }

    public override void _ExitTree() { if (!Pad.InUse) Input.MouseMode = Input.MouseModeEnum.Visible; }

    /// <summary>Another battle shows another moment. The camera and all that was turned stay.</summary>
    internal void Use(Battle battle)
    {
        Battle = battle;
        if (battle.Photo == null) battle.BeginPhoto(Eye);
        battle.PhotoHour(Hour);
        battle.PhotoWeather(Weather);
        battle.PhotoLook(PhotoLooks.Cube(LookNow));
    }

    /// <summary>For development pictures.</summary>
    internal bool Hides { set { _hides = value; Touch(); } }

    public override void _Process(double delta)
    {
        float step = (float)Math.Min(delta, 0.1);
        if (_leaves && !_film.Busy) { Closed?.Invoke(); return; }
        _clock += delta;
        Eye.Clock = _clock;
        Fly(step);
        Focus(step);
        _paint.Tell("edges", Edges);
        _paint.Tell("bars", _bars = Mathf.MoveToward(_bars, Bars ? 1 : 0, step * 5));
        _paint.Tell("size", Size);
        _over.Visible = Edges > 0.001f || _bars > 0;
        if (Eye.Pace > 0 && (Battle.AtEnd || Battle.TickNow >= Moments.Last - 0.02)) Stand();
        _shown = Mathf.MoveToward(_shown, Shows ? 1 : 0, step * (Shows ? 9 : 3.5f));
        if (!Pad.InUse) Input.MouseMode = _pull != Pull.None && _pulled ? Input.MouseModeEnum.Captured : _shown > 0 || _hides == false && _clock - _touched < Rests ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Hidden;
        QueueRedraw();
    }
    private float _bars;

    // ---- The camera ----

    private const float Glide = 1.0f; // s to fly to something

    /// <summary>High up it is quick, near the ground it is as slow as somebody who walks.</summary>
    private float Pace => Mathf.Clamp(5 + 0.62f * Math.Max(0, Eye.Place.Y - Battle.FloorBelow(Eye.Place)), 5, 130) * (Input.IsKeyPressed(Key.Shift) ? 2.6f : Input.IsKeyPressed(Key.Alt) ? 0.3f : 1);

    private void Fly(float delta)
    {
        if (_flight is { } flight)
        {
            float part = Mathf.SmoothStep(0, 1, (float)((_clock - flight.Since) / Glide));
            Vector3 at = flight.From.Lerp(flight.To, part);
            at.Y += Mathf.Sin(part * Mathf.Pi) * flight.From.DistanceTo(flight.To) * flight.Hump;
            (Eye.Place, Eye.Yaw, Eye.Pitch) = (at, Mathf.LerpAngle(flight.Yaw, flight.ToYaw, part), Mathf.Lerp(flight.Pitch, flight.ToPitch, part));
            if (part >= 1) (_flight, Eye.Place) = (null, flight.To);
            return;
        }
        Vector3 way = _stickFly;
        if (Holds(Key.A) || Keys.Holds(Act.ScrollLeft)) way.X--;
        if (Holds(Key.D) || Keys.Holds(Act.ScrollRight)) way.X++;
        if (Holds(Key.W) || Keys.Holds(Act.ScrollUp)) way.Z--;
        if (Holds(Key.S) || Keys.Holds(Act.ScrollDown)) way.Z++;
        if (Holds(Key.Q) || Holds(Key.Pagedown)) way.Y--;
        if (Holds(Key.E) || Holds(Key.Pageup)) way.Y++;
        if (way.LengthSquared() > 1) way = way.Normalized();
        if (way != Vector3.Zero) Moved();
        // Ahead is where it looks, but level: looking down at something must not drive it into the ground.
        Vector3 wanted = (new Basis(Vector3.Up, Eye.Yaw) * (way with { Y = 0 }) + Vector3.Up * way.Y * 0.8f) * Pace;
        _speed = _speed.Lerp(wanted, 1 - Mathf.Exp(-(way == Vector3.Zero ? 7 : 5) * delta));
        if (_speed.LengthSquared() < 0.0004f) _speed = Vector3.Zero;
        Vector3 to = Eye.Place + _speed * delta;
        if (Math.Abs(_wheel) > 0.01f)
        {
            float part = _wheel * (1 - Mathf.Exp(-10 * delta));
            _wheel -= part;
            to += _wheelWay * part;
        }
        if (_stickLook != Vector2.Zero) { Turn(_stickLook * delta * 620); Moved(); }
        Vector3 before = Eye.Place;
        Eye.Place = Battle.PhotoStep(Eye.Place, to);
        if (_speed != Vector3.Zero && delta > 0) _speed = _speed.Lerp((Eye.Place - before) / delta, 0.35f); // against a wall it loses its speed
    }

    private static bool Holds(Key key) => Input.IsPhysicalKeyPressed(key) && !Input.IsKeyPressed(Key.Ctrl) && !Input.IsKeyPressed(Key.Meta);
    private void Moved() { _showsHands = false; _handsShown = true; }

    /// <summary>Turns the head. A long lens turns slowly, so that the hand stays quiet.</summary>
    private void Turn(Vector2 points)
    {
        float by = 0.0030f * Mathf.Tan(Mathf.DegToRad(Eye.Lens / 2)) / Mathf.Tan(Mathf.DegToRad(20)) + 0.0004f;
        points = points.Rotated(-Eye.Tilt);
        Eye.Yaw = Mathf.Wrap(Eye.Yaw - points.X * by, -Mathf.Pi, Mathf.Pi);
        Eye.Pitch = Mathf.Clamp(Eye.Pitch - points.Y * by, -1.54f, 1.1f);
    }

    /// <summary>Goes around a place, which stays where it is on the screen.</summary>
    private void Circle(Vector3 around, Vector2 points)
    {
        float yaw = -points.X * 0.0055f, pitch = Mathf.Clamp(Eye.Pitch - points.Y * 0.0040f, -1.5f, 0.9f) - Eye.Pitch;
        Vector3 off = Eye.Place - around, across = new Basis(Vector3.Up, Eye.Yaw) * Vector3.Right;
        Vector3 to = around + new Basis(Vector3.Up, yaw) * (new Basis(across, pitch) * off), there = Battle.PhotoStep(Eye.Place, to);
        if (there.DistanceTo(to) > 0.4f + 0.02f * off.Length()) return; // a wall or the ground: it goes no further round
        (Eye.Place, Eye.Yaw, Eye.Pitch) = (there, Mathf.Wrap(Eye.Yaw + yaw, -Mathf.Pi, Mathf.Pi), Eye.Pitch + pitch);
    }

    /// <summary>What is sharp follows what the player has clicked on, or what stands in the middle.</summary>
    private void Focus(float delta)
    {
        if (_picked && _sharpUnit >= 0) _sharpWish = Battle.SeesUnit(_sharpUnit) ? Battle.PhotoBox(_sharpUnit).Middle : _sharpWish;
        if (_picked && (_sharpWish - Eye.Place).Dot(Eye.Ahead) < 0.3f) (_picked, _sharpUnit) = (false, -1);
        if (!_picked && Eye.Soft > 0.01f && _clock > _look) { _look = _clock + 0.12; if (Battle.PhotoHit(Size / 2) is { } middle) _sharpWish = middle.Place; else _sharpWish = Eye.Place + Eye.Ahead * 300; }
        // By the distance and not by the place, or the plane would swing through everything in between.
        float now = (Eye.Sharp - Eye.Place).Dot(Eye.Ahead), wanted = (_sharpWish - Eye.Place).Dot(Eye.Ahead);
        now = now < 0.5f ? wanted : Mathf.Exp(Mathf.Lerp(Mathf.Log(now), Mathf.Log(Math.Max(0.6f, wanted)), 1 - Mathf.Exp(-9 * delta)));
        Eye.Sharp = Eye.Place + Eye.Ahead * now;
    }

    private void Pick(Vector2 screen)
    {
        if (Battle.PhotoHit(screen) is not { } hit) { (_picked, _sharpUnit) = (false, -1); return; }
        bool again = hit.Unit >= 0 && hit.Unit == _sharpUnit;
        (_picked, _sharpUnit, _sharpWish, _mark) = (true, hit.Unit, hit.Place, _clock);
        // Whoever clicks on something wants to see that it is sharp.
        if (Eye.Soft < 0.01f && !_softened && Battle.CanBlur) Eye.Soft = 0.42f;
        _softened = true;
        if (again) Battle.Pose(hit.Unit);
    }
    private bool _softened;
    private double _mark = -10;

    /// <summary>Flies down to something and stands before it, as high as the eyes of a soldier or a little higher.</summary>
    private void Approach(Vector2 screen)
    {
        if (Battle.PhotoHit(screen) is not { } hit || Battle.PhotoStand(hit.Unit, hit.Place, Eye) is not { } stand) return;
        Vector3 to = (hit.Unit >= 0 ? Battle.PhotoBox(hit.Unit).Middle : hit.Place + Vector3.Up * 1.5f) - stand;
        _flight = (Eye.Place, Eye.Yaw, Eye.Pitch, stand, Mathf.Atan2(-to.X, -to.Z), Mathf.Asin(Mathf.Clamp(to.Normalized().Y, -1, 1)), _clock, Battle.PhotoHump(Eye.Place, stand));
        (_speed, _wheel) = (Vector3.Zero, 0);
        (_picked, _sharpUnit, _sharpWish) = (true, hit.Unit, hit.Place);
        Moved();
    }

    // ---- Hands ----

    private enum Pull { None, Head, Circle, Slider }
    private Pull _pull;
    private bool _pulled; // the mouse has clearly moved since the button went down
    private Vector2 _from;
    private Vector3 _around;
    private Vector3 _stickFly;
    private Vector2 _stickLook;

    // Everything ends here: nothing of it may reach the match.
    public override void _Input(InputEvent input)
    {
        if (input is InputEventMouse or InputEventKey or InputEventGesture) GetViewport().SetInputAsHandled();
        switch (input)
        {
            case InputEventMouseMotion motion: Move(motion); break;
            case InputEventMouseButton button: Press(button); break;
            case InputEventMagnifyGesture pinch: Nearer(pinch.Factor > 1 ? 1 : -1, pinch.Position, Math.Abs(pinch.Factor - 1) * 8); break;
            case InputEventPanGesture swipe: if (SignAt(swipe.Position) == null) Turn(swipe.Delta * 14); break;
            case InputEventKey { Pressed: true } key: Type(key); break;
        }
    }

    private void Move(InputEventMouseMotion motion)
    {
        if (_pull == Pull.None || _pull == Pull.Slider) { if (motion.Relative.LengthSquared() > 0.5f) Touch(); }
        if (_pull == Pull.None) return;
        if (_pull == Pull.Slider) { Slide(motion.Position); return; }
        if (!_pulled && (motion.Position - _from).Length() < 5) return;
        if (!_pulled) { _pulled = true; _touched = -10; } // the row goes while one looks around
        Moved();
        if (_pull == Pull.Head) Turn(motion.Relative); else Circle(_around, motion.Relative);
    }

    private void Press(InputEventMouseButton button)
    {
        if (button.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            if (!button.Pressed) return;
            int way = (button.ButtonIndex == MouseButton.WheelUp ? 1 : -1) * MouseWays.WheelWay;
            if (SignAt(button.Position) is { } sign) { Touch(); Change(sign, way); } else Nearer(way, button.Position, button.Factor > 0 ? button.Factor : 1);
            return;
        }
        if (!button.Pressed)
        {
            if (_pull is Pull.Circle && !_pulled && button.ButtonIndex == MouseButton.Left) Pick(button.Position);
            if (_pulled && _pull != Pull.Slider) { Input.MouseMode = Input.MouseModeEnum.Visible; Input.WarpMouse(GetViewport().GetScreenTransform() * _from); } // it was held: here it began
            (_pull, _pulled) = (Pull.None, false);
            return;
        }
        if (button.ButtonIndex is MouseButton.Left or MouseButton.Right && PressSign(button)) return;
        (_from, _pulled) = (button.Position, false);
        if (button.ButtonIndex == MouseButton.Left)
        {
            if (button.DoubleClick) { Approach(button.Position); return; }
            _pull = Pull.Circle;
            _around = Battle.PhotoHit(button.Position)?.Place ?? Eye.Place + Eye.Ahead * 60;
        }
        else if (button.ButtonIndex is MouseButton.Right or MouseButton.Middle) _pull = Pull.Head;
        _flight = null;
    }

    /// <summary>Towards what is under the mouse, a part of the way each time, and never quite there.</summary>
    private void Nearer(int way, Vector2 screen, float times)
    {
        _flight = null;
        float far = Math.Min(Battle.PhotoHit(screen) is { } hit ? hit.Place.DistanceTo(Eye.Place) : 60, 400);
        _wheelWay = Battle.Camera.ProjectRayNormal(screen);
        float left = far - Math.Max(0, _wheel);
        _wheel += way * times * Mathf.Clamp(left * 0.16f, way > 0 ? 0 : 0.8f, 40);
        if (way > 0) _wheel = Math.Min(_wheel, Math.Max(0, far - 3.2f));
        Moved();
    }

    private void Type(InputEventKey key)
    {
        if (key.PhysicalKeycode == Key.Escape && !key.Echo) { Leave(); return; }
        if (Keys.Find(Combo.Of(key)) is { } act)
            switch (act)
            {
                case Act.Photo when !key.Echo: Leave(); return;
                case Act.Picture when !key.Echo: Shoot(); return;
                case Act.HideScreen when !key.Echo: _hides = !_hides; Touch(); return;
                case Act.Slower: Do(Sign.Back); return;
                case Act.Faster: Do(Sign.Forward); return;
                case Act.Freeze when !key.Echo: Do(Sign.Slow); return;
            }
        if (key.PhysicalKeycode is Key.Space or Key.Enter or Key.KpEnter && !key.Echo) Shoot();
    }

    // ---- A controller ----

    /// <summary>The sticks and triggers, in every picture.</summary>
    internal void Hold(Vector2 fly, Vector2 look, float down, float up)
    {
        _stickFly = new Vector3(fly.X, up - down, fly.Y);
        _stickLook = look;
        if (_stickFly.LengthSquared() > 0.01f) _flight = null;
    }

    internal void Press(PadKey key)
    {
        switch (key)
        {
            case PadKey.Back: if (_open != null) { _open = null; Touch(); } else Leave(); break;
            case PadKey.Choose: Shoot(); break;
            case PadKey.Order: if (_picked && _clock - _mark < 0.6) Approach(Size / 2); else Pick(Size / 2); break;
            case PadKey.Ability: _hides = !_hides; Touch(); break;
            case PadKey.Orders: Do(Sign.Back); break;
            case PadKey.Build: Do(Sign.Slow); break;
            case PadKey.Group1 or PadKey.Group2 or PadKey.Group3 or PadKey.Group4: Cross(key); break;
            case PadKey.Menu: Leave(); break;
        }
    }

    // ---- Time ----

    /// <summary>It stands still again.</summary>
    internal void Stand() => Eye.Pace = 0;

    private const double Slowly = 0.2; // of the normal speed: an explosion takes five times as long
    private const double Steps = Tide.TicksPerSecond; // one second back

    private void StepBack() { Stand(); Want((_wanted ?? Battle.TickNow) - Steps); }

    private void StepOn()
    {
        Stand();
        if (Busy || Battle.TickNow >= Moments.Last - 0.5) return;
        if (Battle.Replay != null && !Battle.Paused) Battle.RunTo(Math.Min(Battle.TickNow + 2, Moments.Last)); // a tenth of a second
        else Want(Battle.TickNow + 2);
    }

    private void RunSlowly()
    {
        if (Eye.Pace > 0) { Stand(); return; }
        if (Busy) return;
        // At the end of all moments there is nothing to come: then the last seconds once more.
        if (Battle.TickNow >= Moments.Last - 1) { _runs = true; Want(Moments.Last - 4 * Tide.TicksPerSecond); return; }
        if (Battle.Paused) { _runs = true; Want(Battle.TickNow - 0.6); return; } // the match itself stays as it is: another battle runs on from here
        Eye.Pace = Slowly;
    }

    private bool _runs;       // it goes on as soon as the wanted moment is there
    private double? _wanted;

    private void Want(double tick)
    {
        tick = Math.Clamp(tick, Moments.First, Moments.Last);
        _wanted = tick;
        MomentWanted?.Invoke(tick);
    }

    /// <summary>The wanted moment is on the screen, or it cannot be had.</summary>
    internal void Arrived()
    {
        (Busy, _wanted) = (false, null);
        if (_runs && !Battle.Paused) Eye.Pace = Slowly;
        _runs = false;
    }

    // ---- The picture ----

    /// <summary>The last file, for tests.</summary>
    internal string? LastFile { get; private set; }
    internal int Taken { get; private set; }
    private bool _shoots, _leaves;
    private int _writes; // so many are on their way to the disk

    /// <summary>Back to the match. A photo that is just being taken is taken to its end.</summary>
    private void Leave() { if (_film.Busy) _leaves = true; else Closed?.Invoke(); }


    private async void Shoot()
    {
        if (_shoots || _flight != null || _writes > 2) return; // more would fill the memory
        (_shoots, _failed) = (true, false);
        try
        {
            // The small pictures of the looks may be under way.
            while (_film.Busy) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (!IsInstanceValid(this) || !IsInsideTree()) return; }
            Image? image = await _film.Take(Battle.Camera, _paint, GetWindow().Size * (Large ? 2 : 1));
            if (!IsInstanceValid(this) || !IsInsideTree()) return;
            if (image == null) { _failed = true; return; }
            (_flash, _smallSince) = (1, _clock);
            _shutter.Play();
            Image small = Image.CreateFromData(image.GetWidth(), image.GetHeight(), false, image.GetFormat(), image.GetData());
            small.Resize(480, Math.Max(1, 480 * small.GetHeight() / small.GetWidth()), Image.Interpolation.Bilinear);
            _small = Handed.Texture(small);
            (_file, Taken) = (null, Taken + 1);
            (string folder, string map) = (PhotoFilm.Folder, Shown(Battle.Match.Setup.Map));
            Keep(image, folder, map, Taken);
        }
        finally { _shoots = false; }
    }

    private async void Keep(Image image, string folder, string map, int number)
    {
        _writes++;
        string? file = await PhotoFilm.Keep(image, folder, map);
        _writes--;
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        LastFile = file;
        if (number == Taken) (_file, _failed) = (file, file == null); // the copy in the corner is that of the newest
        else _failed |= file == null;
    }

    private float _flash;
    private Texture2D? _small;
    private double _smallSince = -100;
    private string? _file;
    private bool _failed;

    /// <summary>For tests: whether a file was opened, instead of opening it.</summary>
    internal static Action<string>? InsteadOfFolder { get; set; }
    private void OpenFolder()
    {
        if (_file == null) return;
        if (InsteadOfFolder is { } instead) { instead(_file); return; }
        if (OS.ShellShowInFileManager(_file) != Error.Ok) OS.ShellOpen(Path.GetDirectoryName(_file)!);
    }

    /// <summary>For pictures and tests: the photo itself, and the row as if somebody had just touched it.</summary>
    internal Task<Image?> Develop() => _film.Take(Battle.Camera, _paint, GetWindow().Size * (Large ? 2 : 1));
    internal void Stir() => Touch();

    /// <summary>For pictures and tests: puts the camera somewhere and turns everything at once.</summary>
    internal void Pose(Vector3 place, float yaw, float pitch, float lens = PhotoEye.Normal, float tilt = 0)
    {
        (Eye.Place, Eye.Yaw, Eye.Pitch, Eye.Lens, Eye.Tilt, _flight, _speed) = (Battle.PhotoStep(place, place), yaw, pitch, lens, tilt, null, Vector3.Zero);
    }

    internal void Set(float? hour = null, WeatherKind? weather = null, int look = 0, float soft = 0, float edges = 0, bool bars = false, Vector3? sharp = null, bool large = false)
    {
        (Hour, Weather, LookNow, Eye.Soft, Edges, Bars, Large, _softened) = (hour, weather, look, soft, edges, bars, large, true);
        if (sharp is { } place) (_picked, _sharpUnit, _sharpWish, Eye.Sharp) = (true, -1, place, place);
        Use(Battle);
    }
}
