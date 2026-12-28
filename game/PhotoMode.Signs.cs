using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The thin row of signs of the photo mode, the slider or the pictures over one of them, the flash, and the small copy of the photo.
public sealed partial class PhotoMode
{
    internal enum Sign { Back, Slow, Forward, Lens, Soft, Tilt, Hour, Weather, Look, Edges, Bars, Large, Shoot, Close }

    private static readonly Sign[][] Groups = [[Sign.Back, Sign.Slow, Sign.Forward], [Sign.Lens, Sign.Soft, Sign.Tilt], [Sign.Hour, Sign.Weather, Sign.Look], [Sign.Edges, Sign.Bars], [Sign.Large, Sign.Shoot], [Sign.Close]];
    private static readonly WeatherKind?[] Skies = [null, WeatherKind.Clear, WeatherKind.Fog, WeatherKind.Rain, WeatherKind.Snow, WeatherKind.Sand];

    private const float KeySide = 44, Gap = 5, Between = 17, Rests = 2.8f, First = 4.2f, Last = 21.8f; // First, Last: the hours at the ends of the slider
    private const float Widest = 72, Longest = 9; // the lens in degrees
    private Sign? _open;
    private float _shown = 1;
    private bool _hides;       // the player has sent the row away until he calls it again
    private bool _showsHands;  // how one flies, until somebody has flown once
    private static bool _handsShown;

    private readonly Dictionary<Sign, Rect2> _signs = [];
    private readonly List<(Rect2 Box, Action Press)> _choices = [];
    private Rect2 _panel, _row, _bar, _copy;
    private Sign? _padSign;

    /// <summary>Where a sign is, for the self-test.</summary>
    internal IReadOnlyDictionary<Sign, Rect2> Signs => _signs;
    internal IReadOnlyList<Rect2> Choices => [.. _choices.Select(c => c.Box)];
    internal Rect2 SliderBar => _bar;
    internal Rect2 Copy => _copy;
    internal Sign? Open => _open;
    internal bool RowShown => _shown > 0.5f;

    private bool Shows => !_hides && (_pull == Pull.Slider || !_pulled && (_clock - _touched < Rests || OverRow(GetViewport().GetMousePosition()) && !Pad.InUse));
    private bool OverRow(Vector2 at) => _shown > 0.05f && (_row.Grow(6).HasPoint(at) || _open != null && _panel.Grow(6).HasPoint(at));
    private void Touch() => _touched = _clock;

    private Sign? SignAt(Vector2 at)
    {
        if (_shown < 0.05f) return null;
        foreach ((Sign sign, Rect2 box) in _signs) if (box.HasPoint(at)) return sign;
        return _open is { } open && _panel.HasPoint(at) ? open : null;
    }

    private static bool Slides(Sign sign) => sign is Sign.Lens or Sign.Soft or Sign.Tilt or Sign.Hour or Sign.Edges;
    private bool Works(Sign sign) => sign switch
    {
        Sign.Soft => Battle.CanBlur,
        Sign.Back => Battle.TickNow > Moments.First + 1 && Moments.Reached > Moments.First,
        Sign.Forward => !Busy && Battle.TickNow < Moments.Last - 0.5,
        Sign.Slow => Moments.Reached >= Moments.Last - 1 || Battle.TickNow < Moments.Last - 1,
        _ => true,
    };

    // ---- Pressing ----

    private bool PressSign(InputEventMouseButton button)
    {
        Vector2 at = button.Position;
        if (_copy.HasPoint(at) && _small != null) { if (button.ButtonIndex == MouseButton.Left) OpenFolder(); return true; }
        if (_shown < 0.05f) { Touch(); return false; }
        Touch();
        if (_open is { } open && _panel.HasPoint(at))
        {
            if (Slides(open)) { if (button.ButtonIndex == MouseButton.Right || button.DoubleClick) Reset(open); else { _pull = Pull.Slider; Slide(at); } return true; }
            foreach ((Rect2 box, Action press) in _choices) if (box.HasPoint(at)) { Main.Click(); press(); break; }
            return true;
        }
        foreach ((Sign sign, Rect2 box) in _signs)
        {
            if (!box.HasPoint(at)) continue;
            if (button.ButtonIndex == MouseButton.Right) Reset(sign); else if (Works(sign)) { if (sign != Sign.Shoot) Main.Click(); Do(sign); }
            return true;
        }
        if (_row.HasPoint(at)) return true;
        if (_open != null) _open = null; // and the click still counts for the picture
        return false;
    }

    internal void Do(Sign sign)
    {
        Touch();
        if (!Works(sign)) return;
        switch (sign)
        {
            case Sign.Back: StepBack(); break;
            case Sign.Slow: RunSlowly(); break;
            case Sign.Forward: StepOn(); break;
            case Sign.Bars: Bars = !Bars; break;
            case Sign.Large: Large = !Large; break;
            case Sign.Shoot: Shoot(); break;
            case Sign.Close: Closed?.Invoke(); break;
            default:
                _open = _open == sign ? null : sign;
                if (_open == Sign.Look) TakeSmall();
                if (_open == Sign.Soft && Eye.Soft < 0.01f && !_softened) (Eye.Soft, _softened) = (0.42f, true);
                break;
        }
    }

    private void Reset(Sign sign)
    {
        switch (sign)
        {
            case Sign.Lens: Eye.Lens = PhotoEye.Normal; break;
            case Sign.Soft: (Eye.Soft, _picked, _sharpUnit) = (0, false, -1); break;
            case Sign.Tilt: Eye.Tilt = 0; break;
            case Sign.Hour: SetHour(null); break;
            case Sign.Weather: SetWeather(null); break;
            case Sign.Look: SetLook(0); break;
            case Sign.Edges: Edges = 0; break;
            case Sign.Bars: Bars = false; break;
            case Sign.Large: Large = false; break;
        }
    }

    /// <summary>One notch of the wheel, or one push of the cross.</summary>
    private void Change(Sign sign, int way)
    {
        if (Slides(sign)) SetPart(sign, Mathf.Clamp(PartOf(sign) + way * (sign == Sign.Tilt ? 1 / 60f : 0.04f), 0, 1));
        else if (sign == Sign.Weather) SetWeather(Skies[Math.Clamp(Array.IndexOf(Skies, Weather) - way, 0, Skies.Length - 1)]);
        else if (sign == Sign.Look) SetLook(Math.Clamp(LookNow - way, 0, PhotoLooks.Names.Length - 1));
    }

    private void Slide(Vector2 at)
    {
        if (_open is not { } sign) return;
        float part = Mathf.Clamp((at.X - _bar.Position.X) / Math.Max(1, _bar.Size.X), 0, 1);
        if (sign == Sign.Tilt && Math.Abs(part - 0.5f) < 0.018f) part = 0.5f; // easy to find with the mouse
        SetPart(sign, Language.Rtl && sign != Sign.Tilt ? 1 - part : part); // a horizon tips to the side to which one pulls
    }

    /// <summary>Where the handle of a slider stands, 0 to 1.</summary>
    internal float PartOf(Sign sign) => sign switch
    {
        Sign.Lens => Mathf.Log(Mathf.Tan(Mathf.DegToRad(Eye.Lens / 2)) / Mathf.Tan(Mathf.DegToRad(Widest / 2))) / Mathf.Log(Mathf.Tan(Mathf.DegToRad(Longest / 2)) / Mathf.Tan(Mathf.DegToRad(Widest / 2))),
        Sign.Soft => Eye.Soft,
        Sign.Tilt => 0.5f + Mathf.RadToDeg(Eye.Tilt) / 60,
        Sign.Hour => ((Hour ?? MatchHour) - First) / (Last - First),
        Sign.Edges => Edges,
        _ => 0,
    };

    private void SetPart(Sign sign, float part)
    {
        switch (sign)
        {
            case Sign.Lens:
                float wide = Mathf.Tan(Mathf.DegToRad(Widest / 2)), narrow = Mathf.Tan(Mathf.DegToRad(Longest / 2));
                Eye.Lens = Mathf.RadToDeg(2 * Mathf.Atan(wide * Mathf.Pow(narrow / wide, part)));
                break;
            case Sign.Soft: (Eye.Soft, _softened) = (part, true); break;
            case Sign.Tilt: Eye.Tilt = Math.Abs(part - 0.5f) < 0.001f ? 0 : Mathf.DegToRad((part - 0.5f) * 60); break;
            case Sign.Hour: SetHour(Mathf.Lerp(First, Last, part)); break;
            case Sign.Edges: Edges = part; break;
        }
    }

    /// <summary>The hour that the match has, for the handle before anybody has pulled it.</summary>
    private float MatchHour => Battle.Night is { } night && Hour == null ? night.Dark switch { > 0.72f => 21, > 0.05f => 18.3f + night.Dark * 2.2f, _ => 14 } : 14;

    private void SetHour(float? hour) { Hour = hour; Battle.PhotoHour(hour); }
    private void SetWeather(WeatherKind? kind) { Weather = kind; Battle.PhotoWeather(kind); }
    private void SetLook(int look) { LookNow = look; Battle.PhotoLook(PhotoLooks.Cube(look)); }

    // The cross goes along the row, and up and down it turns what stands there.
    private void Cross(PadKey key)
    {
        Sign[] all = [.. Groups.SelectMany(g => g)];
        bool sleeps = _shown < 0.5f;
        Touch();
        if (_padSign == null || sleeps) { _padSign ??= Sign.Lens; return; }
        int way = key switch { PadKey.Group2 => 1, PadKey.Group4 => -1, _ => 0 } * (Language.Rtl ? -1 : 1);
        if (way != 0)
        {
            _padSign = all[Math.Clamp(Array.IndexOf(all, _padSign.Value) + way, 0, all.Length - 1)];
            _open = Slides(_padSign.Value) || _padSign is Sign.Weather or Sign.Look ? _padSign : null;
            if (_open == Sign.Look) TakeSmall();
            return;
        }
        if (_open == _padSign && _open != null) Change(_padSign.Value, key == PadKey.Group1 ? 1 : -1);
        else { Main.Click(); Do(_padSign.Value); }
    }

    // ---- The small pictures of the looks ----

    private readonly Texture2D?[] _looks = new Texture2D?[PhotoLooks.Names.Length];
    private bool _takes;

    /// <summary>What the camera sees now, small, in each look.</summary>
    private async void TakeSmall()
    {
        if (_takes) return;
        _takes = true;
        try
        {
            int look = LookNow;
            using Image? image = await _film.Take(Battle.Camera, _paint, new Vector2I(264, 156));
            if (image == null || !IsInstanceValid(this) || !IsInsideTree()) return;
            image.Convert(Image.Format.Rgb8);
            if (look != 0) return; // the picture has a look already. The ones from before are still right enough
            byte[] points = image.GetData();
            for (int n = 0; n < _looks.Length; n++) _looks[n] = PhotoLooks.Small(points, image.GetWidth(), image.GetHeight(), n);
        }
        finally { _takes = false; }
    }

    // ---- Painting ----

    private static string IconOf(Sign sign) => sign switch
    {
        Sign.Back => "p-back", Sign.Slow => "p-slow", Sign.Forward => "p-on", Sign.Lens => "p-lens", Sign.Soft => "p-soft", Sign.Tilt => "p-tilt", Sign.Hour => "sun", Sign.Weather => "w-rain",
        Sign.Look => "p-look", Sign.Edges => "p-edge", Sign.Bars => "p-bars", Sign.Shoot => "camera", _ => "cross",
    };

    private string NameOf(Sign sign) => sign switch
    {
        Sign.Back => T("One second back"), Sign.Slow => Eye.Pace > 0 ? T("Stop", "time") : T("Slow motion"), Sign.Forward => T("A little on"), Sign.Lens => T("Lens"), Sign.Soft => T("Blur"), Sign.Tilt => T("Tilt"),
        Sign.Hour => T("Hour"), Sign.Weather => T("Weather"), Sign.Look => T("Colours"), Sign.Edges => T("Dark edges"), Sign.Bars => T("Cinema bars"), Sign.Large => T("Picture size"), Sign.Shoot => T("Take a photo"), _ => T("Back"),
    };

    private static string KeyOf(Sign sign) => sign switch
    {
        Sign.Back => Keys.Typed(Act.Slower), Sign.Forward => Keys.Typed(Act.Faster), Sign.Slow => Keys.Typed(Act.Freeze), Sign.Shoot => new Combo(Key.Space).ToString(), Sign.Close => T("Esc"), _ => "",
    };

    private bool Changed(Sign sign) => sign switch
    {
        Sign.Slow => Eye.Pace > 0, Sign.Lens => Math.Abs(Eye.Lens - PhotoEye.Normal) > 0.5f, Sign.Soft => Eye.Soft > 0.01f, Sign.Tilt => Eye.Tilt != 0, Sign.Hour => Hour != null, Sign.Weather => Weather != null,
        Sign.Look => LookNow != 0, Sign.Edges => Edges > 0.01f, Sign.Bars => Bars, Sign.Large => Large, _ => false,
    };

    public override void _Draw()
    {
        PaintMark();
        PaintCopy();
        if (_shown > 0.01f) PaintRow();
        if (_showsHands && _shown > 0.01f && !Pad.InUse) PaintHands();
        Straight(this);
        if (_flash <= 0) return;
        _flash = Math.Max(0, _flash - (float)GetProcessDeltaTime() / 0.38f);
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(1, 1, 1, _flash * _flash * (Settings.Has(Habit.BrightFlashes) ? 0.92f : 0.30f)));
    }

    /// <summary>Four corners close around what is sharp now.</summary>
    private void PaintMark()
    {
        float age = (float)(_clock - _mark);
        if (age is < 0 or > 0.9f || Battle.Camera.IsPositionBehind(_sharpWish)) return;
        Vector2 at = Battle.Camera.UnprojectPosition(_sharpWish);
        float half = Mathf.Lerp(46, 24, Mathf.SmoothStep(0, 0.22f, age)), alpha = Mathf.SmoothStep(0.9f, 0.5f, age);
        foreach (Vector2 way in (ReadOnlySpan<Vector2>)[new(-1, -1), new(1, -1), new(1, 1), new(-1, 1)])
        {
            Vector2 corner = at + way * half;
            Vector2[] line = [corner - new Vector2(way.X * 11, 0), corner, corner - new Vector2(0, way.Y * 11)];
            DrawPolyline(line, new Color(0, 0, 0, 0.5f * alpha), 4, true);
            DrawPolyline(line, new Color(Gold, alpha), 2, true);
        }
    }

    private void PaintRow()
    {
        Modulated(_shown);
        float wide = Groups.Sum(g => g.Length * (KeySide + Gap) - Gap) + (Groups.Length - 1) * Between + 2 * 14 + 22; // the shutter is wider
        float scale = Math.Min(1, (Size.X - 16) / wide);
        var row = new Rect2((Size.X - wide * scale) / 2, Size.Y - (KeySide * scale + 20) - 18 + (1 - _shown) * 14, wide * scale, KeySide * scale + 20);
        Plate(row);
        Look.Turn(this, row);
        float x = row.Position.X + 14 * scale, y = row.Position.Y + 10;
        Vector2 mouse = Pad.InUse ? new Vector2(-1, -1) : GetViewport().GetMousePosition();
        Sign? hovered = null;
        _signs.Clear();
        for (int g = 0; g < Groups.Length; g++)
        {
            foreach (Sign sign in Groups[g])
            {
                var box = new Rect2(x, y, (KeySide + (sign == Sign.Shoot ? 22 : 0)) * scale, KeySide * scale);
                Rect2 seen = _signs[sign] = Seen(box);
                bool works = Works(sign), hot = seen.HasPoint(mouse) || Pad.InUse && _padSign == sign, lit = _open == sign || sign == Sign.Slow && Eye.Pace > 0 || sign == Sign.Bars && Bars || sign == Sign.Shoot;
                if (hot) hovered = sign;
                KeyBox(this, box, hot, lit, works);
                Color ink = Tinted(lit ? Dark : Changed(sign) ? Gold : Ink, works ? 1 : 0.35f);
                Vector2 middle = box.GetCenter();
                if (sign == Sign.Large) Plain(this, middle + new Vector2(0, 7), Large ? "2x" : "1x", (int)(20 * scale), ink, HorizontalAlignment.Center, Strong); // no text
                else if (sign == Sign.Slow && Eye.Pace > 0) Icon(this, "pause", middle, 22 * scale, ink);
                else if (sign is Sign.Back && Busy) DrawArc(middle, 11 * scale, (float)_clock * 5, (float)_clock * 5 + 4.2f, 20, Tinted(Gold, 1), 2.6f, true);
                else Icon(this, sign == Sign.Hour && (Hour ?? MatchHour) is < 5.4f or > 19.8f ? "moon" : sign == Sign.Weather && Weather is { } sky and not WeatherKind.Clear ? WeatherSign.IconOf(sky) : IconOf(sign), middle, (sign == Sign.Shoot ? 28 : 24) * scale, ink);
                if (Pad.InUse && _padSign == sign) DrawRect(box.Grow(3), Tinted(Gold, 1), false, 2.5f);
                x += box.Size.X + Gap * scale;
            }
            x += (Between - Gap) * scale;
            if (g < Groups.Length - 1) DrawRect(new Rect2(x - (Between + Gap) / 2 * scale, y + 7, 1, KeySide * scale - 14), Tinted(Line, 1));
        }
        PaintTime(row);
        Straight(this);
        _row = row;
        if (_open is { } open) PaintPanel(open, _signs[open].GetCenter().X, row.Position.Y - 10);
        else if (hovered is { } name) PaintName(name, _signs[name].GetCenter().X, row.Position.Y - 10);
    }

    /// <summary>How far one has gone back: a thin line under the three signs of the time.</summary>
    private void PaintTime(Rect2 row)
    {
        if (Moments.Last - Moments.First < 2) return;
        Rect2 first = _signs[Sign.Back], last = _signs[Sign.Forward];
        if (Turned(this)) (first, last) = (Seen(first), Seen(last));
        var line = new Rect2(first.Position.X, row.End.Y - 7, last.End.X - first.Position.X, 3);
        float at = (float)Math.Clamp(((_wanted ?? Battle.TickNow) - Moments.First) / (Moments.Last - Moments.First), 0, 1), ready = (float)Math.Clamp((Moments.Reached - Moments.First) / (Moments.Last - Moments.First), 0, 1);
        DrawRect(line, Tinted(new Color(0, 0, 0), 0.55f));
        DrawRect(line with { Size = new Vector2(line.Size.X * ready, 3) }, Tinted(Colors.White, 0.22f));
        DrawRect(line with { Size = new Vector2(line.Size.X * at, 3) }, Tinted(Gold, 0.9f));
        DrawCircle(new Vector2(line.Position.X + line.Size.X * at, line.GetCenter().Y), 4, Tinted(Gold, 1), true, -1, true);
    }

    private void PaintName(Sign sign, float middle, float foot)
    {
        string name = NameOf(sign), key = Pad.InUse ? "" : KeyOf(sign);
        float cap = key == "" ? 0 : CapWide(key, 15) + 10, wide = Wide(Shown(name), 19, Strong) + cap + 28;
        var box = new Rect2(Mathf.Clamp(middle - wide / 2, 8, Size.X - wide - 8), foot - 36, wide, 36);
        Plate(box);
        Look.Turn(this, box);
        Plain(this, new Vector2(box.Position.X + 14, box.Position.Y + 25), name, 19, Tinted(Ink, 1), font: Strong);
        if (key != "") Cap(this, new Vector2(box.End.X - cap - 4, box.Position.Y + 6), key, 15);
        Straight(this);
    }

    private void PaintPanel(Sign sign, float middle, float foot)
    {
        _choices.Clear();
        if (sign == Sign.Look) { PaintLooks(middle, foot); return; }
        if (sign == Sign.Weather) { PaintSkies(middle, foot); return; }
        const float wide = 380, high = 62;
        _panel = new Rect2(Mathf.Clamp(middle - wide / 2, 8, Size.X - wide - 8), foot - high, wide, high);
        Plate(_panel);
        if (sign != Sign.Tilt) Look.Turn(this, _panel);
        string says = sign switch { Sign.Lens => $"{12 / Mathf.Tan(Mathf.DegToRad(Eye.Lens / 2)):0} mm", Sign.Tilt => $"{Mathf.RadToDeg(Eye.Tilt):0}°", Sign.Hour => $"{(int)(Hour ?? MatchHour)}:{(int)((Hour ?? MatchHour) % 1 * 6) * 10:00}", Sign.Soft => $"{Eye.Soft * 100:0}%", _ => $"{Edges * 100:0}%" }; // no text
        var bar = new Rect2(_panel.Position.X + 22, _panel.GetCenter().Y - 4, wide - 44 - 76, 8);
        float part = PartOf(sign), x = bar.Position.X + bar.Size.X * part;
        if (sign == Sign.Hour) PaintDay(bar);
        else
        {
            DrawRect(bar, Tinted(new Color(0, 0, 0), 0.6f));
            float zero = sign == Sign.Tilt ? bar.GetCenter().X : bar.Position.X;
            DrawRect(new Rect2(Math.Min(zero, x), bar.Position.Y, Math.Abs(x - zero), bar.Size.Y), Tinted(Menu.Sea, 0.8f));
            if (sign == Sign.Lens) zero = bar.Position.X + bar.Size.X * NormalLens;
            if (sign is Sign.Tilt or Sign.Lens) DrawRect(new Rect2(zero - 1, bar.Position.Y - 5, 2, bar.Size.Y + 10), Tinted(Quiet, 0.8f));
        }
        DrawRect(bar, Tinted(Line, 1), false, 1);
        var handle = new Vector2(x, bar.GetCenter().Y);
        DrawCircle(handle, 13, Tinted(Dark, 1), true, -1, true);
        DrawCircle(handle, 10, Tinted(_pull == Pull.Slider ? Gold : Ink, 1), true, -1, true);
        Plain(this, new Vector2(_panel.End.X - 16, _panel.GetCenter().Y + 8), says, 21, Tinted(Changed(sign) ? Gold : Ink, 1), HorizontalAlignment.Right, Strong);
        _bar = Seen(bar);
        Straight(this);
    }

    private static readonly float NormalLens = Mathf.Log(Mathf.Tan(Mathf.DegToRad(20)) / Mathf.Tan(Mathf.DegToRad(Widest / 2))) / Mathf.Log(Mathf.Tan(Mathf.DegToRad(Longest / 2)) / Mathf.Tan(Mathf.DegToRad(Widest / 2)));

    /// <summary>The bar of the hours has the colours of the sky.</summary>
    private void PaintDay(Rect2 bar)
    {
        bar = new Rect2(bar.Position - new Vector2(0, 5), bar.Size + new Vector2(0, 10));
        (float Hour, Color Sky)[] day = [(First, new("141d3a")), (5.2f, new("4a4672")), (6.0f, new("f08a55")), (7.5f, new("f4cf95")), (10, new("8fc4ea")), (15, new("7db7e6")), (17.3f, new("f0cf92")), (18.8f, new("f0874a")), (19.7f, new("7a4a72")), (20.8f, new("1b2547")), (Last, new("10172f"))];
        for (int n = 1; n < day.Length; n++)
        {
            float a = bar.Position.X + bar.Size.X * (day[n - 1].Hour - First) / (Last - First), b = bar.Position.X + bar.Size.X * (day[n].Hour - First) / (Last - First);
            Color from = Tinted(day[n - 1].Sky, 1), to = Tinted(day[n].Sky, 1);
            DrawPolygon([new(a, bar.Position.Y), new(b, bar.Position.Y), new(b, bar.End.Y), new(a, bar.End.Y)], [from, to, to, from]);
        }
    }

    private void PaintSkies(float middle, float foot)
    {
        const float side = 52;
        float wide = Skies.Length * (side + 6) - 6 + 24;
        _panel = new Rect2(Mathf.Clamp(middle - wide / 2, 8, Size.X - wide - 8), foot - side - 22, wide, side + 22);
        Plate(_panel);
        Look.Turn(this, _panel);
        Vector2 mouse = GetViewport().GetMousePosition();
        string? name = null;
        for (int n = 0; n < Skies.Length; n++)
        {
            WeatherKind? kind = Skies[n];
            var box = new Rect2(_panel.Position.X + 12 + n * (side + 6), _panel.Position.Y + 11, side, side);
            bool lit = Weather == kind, hot = Seen(box).HasPoint(mouse) && !Pad.InUse;
            KeyBox(this, box, hot, lit);
            Icon(this, kind switch { null => "again", WeatherKind.Clear => "sun", { } sky => WeatherSign.IconOf(sky) }, box.GetCenter(), 30, Tinted(lit ? Dark : Ink, 1));
            if (hot || Pad.InUse && lit) name = kind switch { null => T("As in the match"), WeatherKind.Clear => T("Clear", "weather"), { } sky => WeatherSign.NameOf(sky) };
            _choices.Add((Seen(box), () => SetWeather(kind)));
        }
        Straight(this);
        if (name != null) PaintLabel(name, _panel.GetCenter().X, _panel.Position.Y - 8);
    }

    private void PaintLooks(float middle, float foot)
    {
        const float wide = 132, high = 78;
        float all = _looks.Length * (wide + 8) - 8 + 24;
        _panel = new Rect2(Mathf.Clamp(middle - all / 2, 8, Math.Max(8, Size.X - all - 8)), foot - high - 24, all, high + 24);
        Plate(_panel);
        Look.Turn(this, _panel);
        Vector2 mouse = GetViewport().GetMousePosition();
        string? name = null;
        for (int n = 0; n < _looks.Length; n++)
        {
            int look = n;
            var box = new Rect2(_panel.Position.X + 12 + n * (wide + 8), _panel.Position.Y + 12, wide, high);
            bool lit = LookNow == n, hot = Seen(box).HasPoint(mouse) && !Pad.InUse;
            DrawRect(box, Tinted(new Color("123243"), 1));
            if (_looks[n] is { } picture) Unmirrored(this, picture, box, Tinted(Colors.White, 1));
            DrawRect(box, Tinted(lit ? Gold : hot ? Ink : Line, 1), false, lit ? 3 : hot ? 2 : 1);
            if (hot || Pad.InUse && lit) name = T(PhotoLooks.Names[n]);
            _choices.Add((Seen(box), () => SetLook(look)));
        }
        Straight(this);
        if (name != null) PaintLabel(name, _panel.GetCenter().X, _panel.Position.Y - 8);
    }

    private void PaintLabel(string name, float middle, float foot)
    {
        float wide = Wide(Shown(name), 19, Strong) + 28;
        var box = new Rect2(Mathf.Clamp(middle - wide / 2, 8, Size.X - wide - 8), foot - 34, wide, 34);
        Plate(box);
        Plain(this, new Vector2(box.GetCenter().X, box.Position.Y + 24), name, 19, Tinted(Ink, 1), HorizontalAlignment.Center, Strong);
    }

    /// <summary>The photo flies into the corner, stays for a while, and leads to its folder.</summary>
    private void PaintCopy()
    {
        _copy = default;
        if (_shoots) _smallSince = Math.Max(_smallSince, _clock - 1); // as long as it is being written
        float age = (float)(_clock - _smallSince);
        if (_small == null || age > 7.5f) { if (_failed) Plain(this, new Vector2(Size.X - 24, 40), T("The photo could not be saved"), 22, Danger, HorizontalAlignment.Right, Strong); return; }
        float part = 1 - Mathf.Pow(1 - Mathf.Clamp((age - 0.10f) / 0.55f, 0, 1), 3), gone = Mathf.SmoothStep(6.8f, 7.5f, age);
        float wide = Math.Min(300, Size.X * 0.22f), high = wide * _small.GetHeight() / _small.GetWidth();
        var corner = new Rect2(Size.X - wide - 26, 26, wide, high);
        var box = new Rect2(Vector2.Zero.Lerp(corner.Position, part), Size.Lerp(corner.Size, part));
        float alpha = 1 - gone, edge = 5 * part;
        bool hot = part >= 1 && corner.HasPoint(GetViewport().GetMousePosition()) && _file != null;
        DrawSetTransform(box.GetCenter(), -0.025f * part, Vector2.One);
        box.Position = -box.Size / 2;
        DrawRect(box.Grow(edge + 3), new Color(0, 0, 0, 0.35f * alpha * part));
        DrawRect(box.Grow(edge), new Color(hot ? Gold : new Color("f6f3ea"), alpha));
        DrawTextureRect(_small, box, false, new Color(1, 1, 1, alpha));
        if (hot) { DrawRect(box, new Color(0, 0, 0, 0.35f)); Icon(this, "folder", Vector2.Zero, 54, Ink); }
        DrawSetTransform(Vector2.Zero);
        if (part < 1) return;
        _copy = corner;
        if (hot) _smallSince = Math.Max(_smallSince, _clock - 5); // it stays while the mouse is on it
        if (_failed) Plain(this, new Vector2(corner.End.X, corner.End.Y + 34), T("The photo could not be saved"), 22, Danger, HorizontalAlignment.Right, Strong);
    }

    /// <summary>How one flies, in keys and without a word. It is gone as soon as somebody flies.</summary>
    private void PaintHands()
    {
        Modulated(_shown);
        var at = new Vector2(30, Size.Y - 128);
        var box = new Rect2(at, 322, 110);
        Plate(box);
        void One(Key key, float x, float y) => Cap(this, at + new Vector2(x, y), new Combo(key).Short, 17);
        One(Key.W, 52, 18);
        One(Key.A, 20, 54);
        One(Key.S, 52, 54);
        One(Key.D, 84, 54);
        One(Key.E, 134, 18);
        One(Key.Q, 134, 54);
        Icon(this, "rise", at + new Vector2(182, 31), 22, Tinted(Quiet, 1));
        Icon(this, "fall", at + new Vector2(182, 67), 22, Tinted(Quiet, 1));
        Mouse(at + new Vector2(230, 55), true, "again");
        Mouse(at + new Vector2(284, 55), false, "eye");

        // A mouse with the button that is held, and what it does then: around a place, or only the head.
        void Mouse(Vector2 middle, bool left, string sign)
        {
            var body = new Rect2(middle + new Vector2(-14, -8), 28, 40);
            Part(this, body, Tinted(new Color(Dark, 0.7f), 1), Tinted(Quiet, 1), 2);
            DrawRect(new Rect2(body.Position + new Vector2(left ? 2 : 14, 2), 12, 14), Tinted(Gold, 1));
            DrawLine(body.Position + new Vector2(14, 2), body.Position + new Vector2(14, 17), Tinted(Quiet, 1), 1.5f);
            Icon(this, sign, middle + new Vector2(0, -26), 24, Tinted(Quiet, 1));
        }
    }

    // The row fades as one piece. What the shared painters draw with colours of their own takes it from the control.
    private float _fade = 1;
    private void Modulated(float alpha) => _fade = alpha;
    private Color Tinted(Color colour, float alpha) => colour with { A = colour.A * alpha * _fade };
    private void Plate(Rect2 box) => Part(this, box, new Color(0.02f, 0.05f, 0.07f, 0.74f * _fade), new Color(Brass, 0.55f * _fade), 1);
}
