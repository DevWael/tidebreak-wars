using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The picture beside the settings. It shows what the setting under the mouse does with the value it has now: a picture of the game
/// taken with that value, the same picture with fewer lines, a small screen, the loudness of every channel or the keys on a keyboard.
/// </summary>
public sealed partial class Demo : Control
{
    private readonly TextureRect _picture = new() { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore };
    private readonly ShaderMaterial _look = new() { Shader = _shader ??= new Shader { Code = Code } };
    private readonly Marks _marks;
    private static Shader? _shader;
    private string _what = "all";
    private Setting? _setting;
    private double _clock;

    public Demo() => _marks = new Marks(this);

    private const string Code = """
        shader_type canvas_item;
        uniform vec4 part;
        uniform float lines = 0.0;
        uniform float soft = 0.0;
        uniform float light = 1.0;
        uniform float torn = 0.0;
        void fragment() {
            vec2 at = part.xy + UV * part.zw;
            // Without V-Sync the parts of two pictures stand beside each other.
            if (torn > 0.0) at.x += UV.y > 0.62 ? 0.045 * part.z : UV.y > 0.30 ? 0.02 * part.z : 0.0;
            vec3 c;
            if (lines > 0.0) {
                // As if the battle had only so many lines of points.
                vec2 grid = vec2(lines * 16.0 / 9.0, lines), cell = at * grid - 0.5, low = floor(cell), way = cell - low;
                way = mix(smoothstep(0.32, 0.68, way), way, soft);
                vec3 a = texture(TEXTURE, (low + vec2(0.5)) / grid).rgb, b = texture(TEXTURE, (low + vec2(1.5, 0.5)) / grid).rgb;
                vec3 d = texture(TEXTURE, (low + vec2(0.5, 1.5)) / grid).rgb, e = texture(TEXTURE, (low + vec2(1.5)) / grid).rgb;
                c = mix(mix(a, b, way.x), mix(d, e, way.x), way.y);
            } else c = texture(TEXTURE, at).rgb;
            COLOR = vec4(c * light, 1.0);
        }
        """;

    public override void _Ready()
    {
        (MouseFilter, ClipContents) = (MouseFilterEnum.Ignore, true);
        _picture.Material = _look;
        AddChild(_picture);
        AddChild(_marks);
        _marks.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        ItemRectChanged += Update;
    }

    /// <param name="what">The name of a setting, a habit, "sound" with the number of a channel, or "key" with an action.</param>
    public void Show(string what, Setting? setting)
    {
        (_what, _setting) = (what, setting);
        Update();
    }

    public override void _Process(double delta) { _clock += delta; if (IsVisibleInTree()) Update(); }

    private bool Is(Habit habit) => _what == habit.ToString();
    private bool OnScreen => _setting is Setting.Mode or Setting.WindowSize or Setting.Monitor;
    private bool Drawn => _what.StartsWith("key") || _what == "fixed" || _what.StartsWith("pad") || _what.StartsWith("mouse") || _what.StartsWith("sound") || OnScreen; // no text

    // Which picture, which part of it, and how it is changed.
    private void Update()
    {
        _marks.QueueRedraw();
        QueueRedraw();
        _picture.Visible = !Drawn;
        if (Drawn || Size.Y <= 0) return;
        string file = "home";
        var at = new Vector3(1190, 640, 860); // the middle of the part in points of the picture, and how high the part is
        if (_setting is { } setting && (Video.Of(setting).Levels != null || setting == Setting.Weather) && setting is not (Setting.Resolution or Setting.Upscaling)) (file, at) = ($"set-{setting.ToString().ToLower()}-{Video.Get(setting)}", new Vector3(480, 270, 540));
        else if (_setting is Setting.Resolution or Setting.Upscaling && _what != "all") at = new Vector3(1215, 660, 330);
        else if (_what == "all") at = new Vector3(1190, 640, 860);
        else if (Is(Habit.EdgeScroll)) at.X += Settings.Has(Habit.EdgeScroll) ? 210 * Mathf.PosMod((float)_clock * 0.4f, 1) : 0;
        else if (_what == "pace0") at.X += 210 * Mathf.PosMod((float)_clock * 0.4f * Settings.ScrollSpeed, 1);
        else if (_what == "pace1") at.Z = 860 - 420 * Mathf.PosMod((float)_clock * 0.4f * Settings.ZoomSpeed, 1);
        else if (Is(Habit.ZoomToMouse))
        {
            float near = Mathf.PosMod((float)_clock * 0.35f, 1);
            Vector2 to = Settings.Has(Habit.ZoomToMouse) ? new Vector2(790, 450) : new Vector2(1190, 640);
            Vector2 now = new Vector2(1190, 640).Lerp(to, near);
            at = new Vector3(now.X, now.Y, 860 - 500 * near);
        }
        else if (Is(Habit.LowView) && !Settings.Has(Habit.LowView)) (file, at) = ("above", new Vector3(480, 270, 540));
        string path = $"res://assets/menu/{file}.webp";
        if (_picture.Texture?.ResourcePath != path) _picture.Texture = Handed.PictureSoon(ResourceLoader.Exists(path) ? file : "home") ?? _picture.Texture;
        if (_picture.Texture == null) return; // it is still on its way
        _picture.Size = Size;
        Vector2 whole = _picture.Texture!.GetSize(), part = new(at.Z * Size.X / Size.Y, at.Z);
        part *= Math.Min(1, Math.Min(whole.X / part.X, whole.Y / part.Y) * 0.999f);
        Vector2 from = (new Vector2(at.X, at.Y) - part / 2).Clamp(Vector2.Zero, whole - part);
        _look.SetShaderParameter("part", new Vector4(from.X / whole.X, from.Y / whole.Y, part.X / whole.X, part.Y / whole.Y));
        bool lines = _setting is Setting.Resolution or Setting.Upscaling;
        _look.SetShaderParameter("lines", _setting == Setting.Upscaling ? 540 : lines && Video.Lines[Video.Get(Setting.Resolution)] < 1080 ? Video.Lines[Video.Get(Setting.Resolution)] : 0);
        _look.SetShaderParameter("soft", Video.Has(Setting.Upscaling) ? 0 : 1);
        _look.SetShaderParameter("light", _setting == Setting.Brightness ? 0.8f + 0.1f * Video.Get(Setting.Brightness) : 1);
        _look.SetShaderParameter("torn", _setting == Setting.VSync && !Video.Has(Setting.VSync) ? 1 : 0);
    }

    /// <summary>What is drawn over the picture, or instead of it.</summary>
    private sealed partial class Marks(Demo demo) : Control
    {
        public override void _Ready() => (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);

        public override void _Draw()
        {
            if (demo._what.StartsWith("key") || demo._what == "fixed") Board();
            else if (demo._what.StartsWith("pad@")) PadPicture.Paint(this, new Rect2(Vector2.Zero, Size).Grow(-6), Enum.TryParse(demo._what[4..], out PadKey named) ? Pad.Get(named) : -1); // no text. The names stand beside it
            else if (demo._what.StartsWith("pad!")) OnWheel(Enum.Parse<Act>(demo._what[4..])); // no text
            else if (demo._what.StartsWith("pad")) { Ground(); PadPicture.PaintNamed(this, new Rect2(Vector2.Zero, Size).Grow(-18), demo._what is ['p', 'a', 'd', '#', ..] ? demo._what[4..].ToInt() : Enum.TryParse(demo._what[3..], out PadKey pad) ? Pad.Get(pad) : -1); }
            else if (demo._what.StartsWith("mouse")) { Ground(); MousePicture.Paint(this, new Rect2(Vector2.Zero, Size).Grow(-20), demo._what[5..], demo._clock); }
            else if (demo._what.StartsWith("sound")) Loudness();
            else if (demo.OnScreen) Monitor();
            else Over();
            DrawRect(new Rect2(Vector2.One, Size - Vector2.One * 2), Kit.Corner, false, 2);
        }

        private void Ground() => DrawRect(new Rect2(Vector2.Zero, Size), Kit.Ground);

        /// <summary>An action of the wheel: the button that opens it, and the page with its place lit. A sign and a number alone were a riddle.</summary>
        private void OnWheel(Act act)
        {
            Ground();
            float outer = Math.Min(Size.Y / 2 - 14, Size.X / 4 - 14);
            bool rtl = Game.Language.Rtl;
            var pad = new Rect2(rtl ? Size.X / 2 : 0, 0, Size.X / 2, Size.Y);
            PadPicture.Paint(this, pad.Grow(-24), Pad.Get(PadKey.Orders));
            PadBoard.PaintWheel(this, new Vector2(Size.X * (rtl ? 0.25f : 0.75f), Size.Y / 2), outer, PadWheel.Find(PadWheel.IndexOf(act)).Page, act, -1);
        }

        private void Pointer(Vector2 at)
        {
            Vector2[] arrow = [at, at + new Vector2(0, 30), at + new Vector2(7, 23), at + new Vector2(12, 34), at + new Vector2(17, 32), at + new Vector2(12, 21), at + new Vector2(21, 21)];
            DrawColoredPolygon(arrow, Colors.White);
            DrawPolyline([.. arrow, at], Kit.Ground, 2.5f, true);
        }

        private void Over()
        {
            Vector2 middle = Size / 2;
            if (demo._setting is { } setting)
            {
                switch (setting)
                {
                    case Setting.InterfaceSize: Panel(new Vector2(28, 28), Video.InterfaceScale); return;
                    case Setting.ShowRate:
                        if (Video.Has(setting)) { DrawRect(new Rect2(Size.X - 104, 14, 90, 34), new Color(Kit.Ground, 0.7f)); Look.Plain(this, new Vector2(Size.X - 59, 39), T($"{60} fps"), Kit.Text, Kit.Ally, HorizontalAlignment.Center, Look.Strong); }
                        return;
                    case Setting.FrameLimit: Rates(); return;
                    case Setting.KeepSmooth: Smooth(); return;
                    default: return;
                }
            }
            if (!Enum.TryParse(demo._what, out Habit habit)) return;
            bool on = Settings.Has(habit);
            switch (habit)
            {
                case Habit.EdgeScroll:
                    Pointer(new Vector2(Size.X - 24, middle.Y - 20));
                    if (on) for (int n = 0; n < 3; n++)
                    {
                        var tip = new Vector2(Size.X - 60 - n * 26, middle.Y - 4);
                        DrawPolyline([tip + new Vector2(-14, -18), tip, tip + new Vector2(-14, 18)], new Color(Kit.Chosen, 1 - n * 0.28f), 7, true);
                    }
                    break;
                case Habit.ZoomToMouse: Pointer(new Vector2(Size.X * 0.24f, Size.Y * 0.28f)); break;
            }
        }

        /// <summary>A panel as it lies over a battle, in the size that is set.</summary>
        private void Panel(Vector2 at, float size)
        {
            var box = new Rect2(at, new Vector2(330, 132) * size);
            Look.Part(this, box, new Color(Kit.Ground, 0.94f), Kit.Corner, 2);
            Look.Plain(this, at + new Vector2(20, 40) * size, T("Halberd").Caps(), (int)(30 * size), Kit.Rest, font: Look.Title);
            Look.Plain(this, at + new Vector2(20, 70) * size, T("Tank. Crosses at low water."), (int)(19 * size), Kit.Quiet);
            for (int n = 0; n < 4; n++) Look.Part(this, new Rect2(at + new Vector2(20 + n * 74, 86) * size, new Vector2(66, 32) * size), new Color(Kit.Chosen, 0.14f), new Color(Kit.Chosen, 0.45f), 1);
            foreach ((int n, string icon) in (ReadOnlySpan<(int, string)>)[(0, "attack"), (1, "move"), (2, "stop"), (3, "shield")]) Look.Icon(this, icon, at + new Vector2(53 + n * 74, 102) * size, 22 * size, Kit.Quiet);
        }

        /// <summary>A screen, and on it the game in the size that is set.</summary>
        private void Monitor()
        {
            Ground();
            float high = Math.Min(Size.Y - 120, (Size.X - 120) * 9 / 16);
            var screen = new Rect2(Size.X / 2 - high * 8 / 9, (Size.Y - 24 - high) / 2, high * 16 / 9, high);
            DrawRect(screen.Grow(12), new Color("2a3b46"));
            DrawRect(screen.Grow(12), new Color("587382"), false, 2);
            DrawRect(new Rect2(Size.X / 2 - 60, screen.End.Y + 12, 120, 16), new Color("22313b"));
            DrawRect(new Rect2(Size.X / 2 - 110, screen.End.Y + 28, 220, 8), new Color("2a3b46"));
            DrawRect(screen, new Color("16384c"));
            for (int n = 0; n < 3; n++) DrawRect(new Rect2(screen.Position + new Vector2(16, 16 + n * 44), new Vector2(28, 28)), new Color("3f7391"));
            int mode = Video.Get(Setting.Mode);
            float part = mode == 0 ? 1 : mode == 1 ? 1 : Mathf.Clamp(Video.WindowSize.Y / 2160f, 0.33f, 0.9f);
            var game = new Rect2(screen.GetCenter() - screen.Size * part / 2, screen.Size * part);
            if (mode != 0)
            {
                const float bar = 20;
                if (mode == 1) game = new Rect2(screen.Position, screen.Size - new Vector2(0, 24));
                DrawRect(new Rect2(game.Position, new Vector2(game.Size.X, bar)), new Color("dfe9ee"));
                for (int n = 0; n < 3; n++) DrawCircle(new Vector2(game.End.X - 14 - n * 18, game.Position.Y + bar / 2), 5, new Color(n == 0 ? "d96a55" : "8fa3ae"), true, -1, true);
                game = new Rect2(game.Position + new Vector2(0, bar), game.Size - new Vector2(0, bar));
            }
            DrawTextureRectRegion(Handed.Picture("home"), game, new Rect2(0, 0, 1920, 1920 * game.Size.Y / game.Size.X));
            DrawRect(game, Kit.Chosen, false, 2);
        }

        /// <summary>The same boat at 30, 60 and 120 frames a second. The line of the limit that is set is blue.</summary>
        private void Rates()
        {
            Ground();
            int limit = Video.FrameLimit;
            int[] rates = [30, 60, 120];
            for (int n = 0; n < rates.Length; n++)
            {
                float y = Size.Y * (0.2f + 0.24f * n);
                bool mine = limit == rates[n] || limit == 0 && n == 2 || limit == 90 && n == 1 || limit == 144 && n == 2;
                Color colour = mine ? Kit.Chosen : Kit.Quiet;
                DrawRect(new Rect2(110, y + 18, Size.X - 140, 2), new Color(colour, 0.5f));
                Look.Plain(this, new Vector2(28, y + 10), $"{rates[n]}", Kit.Title, colour, font: Look.Title);
                double time = Math.Floor(demo._clock * rates[n] / 8) * 8 / rates[n]; // eight times slower, so that the steps can be seen
                Look.Icon(this, "ship", new Vector2(140 + (float)(time * 0.16 % 1) * (Size.X - 200), y), 40, colour);
            }
        }

        /// <summary>The frame rate in a large battle, with and without help.</summary>
        private void Smooth()
        {
            Ground();
            Look.Turn(this);
            bool on = Video.Has(Setting.KeepSmooth);
            float low = Size.Y * 0.66f, high = Size.Y * 0.24f;
            DrawRect(new Rect2(30, high, Size.X - 60, 1), new Color(Kit.Ally, 0.6f));
            Look.Plain(this, new Vector2(34, high - 10), T("Smooth"), Kit.Small, Kit.Ally);
            var line = new Vector2[81];
            for (int n = 0; n <= 80; n++)
            {
                float t = n / 80f, fight = Mathf.SmoothStep(0.28f, 0.42f, t), help = on ? Mathf.SmoothStep(0.46f, 0.6f, t) : 0;
                line[n] = new Vector2(30 + (Size.X - 60) * t, Mathf.Lerp(high + 14, low, fight * (1 - help)) + 5 * Mathf.Sin(n * 1.7f));
            }
            DrawPolyline(line, on ? Kit.Ally : Kit.Enemy, 4, true);
            Look.Plain(this, new Vector2(Size.X * 0.36f, low + 34), T("A large battle begins"), Kit.Small, Kit.Quiet, HorizontalAlignment.Center);
            Look.Straight(this);
        }

        /// <summary>How loud each channel is now, after the slider for everything.</summary>
        private void Loudness()
        {
            Ground();
            Look.Turn(this);
            int chosen = demo._what.Length > 5 ? demo._what[5] - '0' : -1;
            string[] icons = ["speaker", "note", "attack", "person", "wave", "flag"], names = [T("All", "sound"), T("Music"), T("Battle"), T("Voices"), T("Sea"), T("Enemy")];
            float each = (Size.X - 60) / names.Length, foot = Size.Y - 92, tall = foot - 36;
            int letters = names.Min(n => Menu.Letters(n, Kit.Text, each - 8, Look.Strong));
            for (int n = 0; n < names.Length; n++)
            {
                float loud = Settings.Volume(n) * (n == 0 ? 1 : Settings.Volume(0)), x = 30 + each * (n + 0.5f);
                bool on = n == chosen || chosen < 0;
                const int steps = 24;
                float now = loud * (0.98f + 0.02f * Mathf.Sin((float)demo._clock * (5 + n * 1.3f) + n * 2) * Mathf.Sin((float)demo._clock * 2.1f + n));
                for (int step = 0; step < steps; step++)
                {
                    float share = (step + 0.5f) / steps;
                    Color colour = n == chosen ? Kit.Chosen : Kit.Chosen.Darkened(0.45f);
                    DrawRect(new Rect2(x - each * 0.22f, foot - tall * (step + 1) / steps, each * 0.44f, tall / steps - 4), share < now ? colour : new Color(1, 1, 1, 0.07f));
                }
                Look.Icon(this, icons[n], new Vector2(x, foot + 26), 30, on ? Kit.Rest : Kit.Quiet);
                Look.Plain(this, new Vector2(x, foot + 64), names[n], letters, on ? Kit.Rest : Kit.Quiet, HorizontalAlignment.Center, Look.Strong);
            }
            Look.Straight(this);
        }

        // The keys of a keyboard, row by row: where a row starts, and each key with its width when it is not 1.
        private static readonly (float From, (Key Key, float Wide, string Name)[] Keys)[] Rows =
        [
            (0, [(Key.Escape, 1, N("Esc")), (Key.None, 1, ""), (Key.F1, 1, "F1"), (Key.F2, 1, "F2"), (Key.F3, 1, "F3"), (Key.F4, 1, "F4"), (Key.F5, 1, "F5"), (Key.F6, 1, "F6"), (Key.F7, 1, "F7"), (Key.F8, 1, "F8"), (Key.F9, 1, "F9"), (Key.F10, 1, "F10"), (Key.F11, 1, "F11"), (Key.F12, 1, "F12"), (Key.Pause, 1, N("Pause"))]),
            (0, [(Key.Quoteleft, 1, "`"), (Key.Key1, 1, "1"), (Key.Key2, 1, "2"), (Key.Key3, 1, "3"), (Key.Key4, 1, "4"), (Key.Key5, 1, "5"), (Key.Key6, 1, "6"), (Key.Key7, 1, "7"), (Key.Key8, 1, "8"), (Key.Key9, 1, "9"), (Key.Key0, 1, "0"), (Key.Minus, 1, "-"), (Key.Equal, 1, "="), (Key.Backspace, 2, N("Back"))]),
            (0, [(Key.Tab, 1.5f, N("Tab")), (Key.Q, 1, "Q"), (Key.W, 1, "W"), (Key.E, 1, "E"), (Key.R, 1, "R"), (Key.T, 1, "T"), (Key.Y, 1, "Y"), (Key.U, 1, "U"), (Key.I, 1, "I"), (Key.O, 1, "O"), (Key.P, 1, "P"), (Key.Bracketleft, 1, "["), (Key.Bracketright, 1, "]"), (Key.Backslash, 1.5f, "\\")]),
            (1.75f, [(Key.A, 1, "A"), (Key.S, 1, "S"), (Key.D, 1, "D"), (Key.F, 1, "F"), (Key.G, 1, "G"), (Key.H, 1, "H"), (Key.J, 1, "J"), (Key.K, 1, "K"), (Key.L, 1, "L"), (Key.Semicolon, 1, ";"), (Key.Apostrophe, 1, "'"), (Key.Enter, 2.25f, N("Enter"))]),
            (0, [(Key.Shift, 2.25f, N("Shift")), (Key.Z, 1, "Z"), (Key.X, 1, "X"), (Key.C, 1, "C"), (Key.V, 1, "V"), (Key.B, 1, "B"), (Key.N, 1, "N"), (Key.M, 1, "M"), (Key.Comma, 1, ","), (Key.Period, 1, "."), (Key.Slash, 1, "/"), (Key.Up, 1, N("Up")), (Key.End, 1.75f, N("End"))]),
            (0, [(Key.Ctrl, 1.75f, N("Ctrl")), (Key.Alt, 1.5f, N("Alt")), (Key.Space, 7, N("Space")), (Key.None, 1, ""), (Key.Left, 1, N("Left")), (Key.Down, 1, N("Down")), (Key.Right, 1.75f, N("Right"))]),
        ];

        // What stands beside the Latin letters on a keyboard from Cairo.
        private static readonly Dictionary<Key, string> Cairo = "QضWصEثRقTفYغUعIهOخPح[ج]دAشSسDيFبGلHاJتKنLم;ك'طZئXءCؤVرBلاNىMة,و.ز/ظ`ذ"
            .Aggregate(new List<string>(), (all, c) => { if (Language.IsRight(c)) all[^1] += c; else all.Add($"{c}"); return all; })
            .ToDictionary(pair => pair[0] switch { '[' => Key.Bracketleft, ']' => Key.Bracketright, ';' => Key.Semicolon, '\'' => Key.Apostrophe, ',' => Key.Comma, '.' => Key.Period, '/' => Key.Slash, '`' => Key.Quoteleft, char letter => Key.A + (letter - 'A') }, pair => pair[1..]);

        /// <summary>A keyboard. Blue is what the keys on this page use, light what the line under the mouse uses.</summary>
        private void Board()
        {
            Ground();
            var used = new HashSet<Key>();
            var hot = new HashSet<Key>();
            bool mouse = demo._what == "fixed";
            if (mouse) foreach (Key key in (ReadOnlySpan<Key>)[Key.Shift, Key.Ctrl, .. Enumerable.Range((int)Key.Key0, 10).Select(k => (Key)k)]) used.Add(key);
            else if (Enum.TryParse(demo._what[3..], out Act act) && Enum.IsDefined(act) && !char.IsDigit(demo._what[3]))
            {
                Group(Array.FindLastIndex(Keys.Parts, p => p.First <= act));
                for (int which = 0; which < 2; which++) Take(hot, Keys.Get(act, which));
            }
            else Group(demo._what.Length > 3 && char.IsDigit(demo._what[^1]) ? demo._what[^1] - '0' : 0);

            float unit = Math.Min((Size.X - 48) / 15, (Size.Y - 24) / 6.2f), left = (Size.X - unit * 15) / 2, top = (Size.Y - unit * 6.2f) / 2;
            for (int row = 0; row < Rows.Length; row++)
            {
                float x = left + Rows[row].From * unit, y = top + row * unit + (row > 0 ? unit * 0.2f : 0);
                foreach ((Key key, float wide, string name) in Rows[row].Keys)
                {
                    var box = new Rect2(x + 2, y + 2, unit * wide - 4, unit - 4);
                    x += unit * wide;
                    if (key == Key.None) continue;
                    bool lit = hot.Contains(key), blue = used.Contains(key);
                    Color ink = lit ? Kit.Ground : blue ? Kit.Rest : Kit.Quiet;
                    Look.Part(this, box, lit ? Kit.Chosen : new Color(Kit.Chosen, blue ? 0.35f : 0.06f), lit ? Kit.Rest : new Color(Kit.Chosen, blue ? 0.9f : 0.25f), lit || blue ? 2 : 1);
                    // These keys carry a sign and no word, on every keyboard.
                    if (key is Key.Left or Key.Right or Key.Up or Key.Down)
                    {
                        Vector2 way = (key == Key.Left ? Vector2.Left : key == Key.Right ? Vector2.Right : key == Key.Up ? Vector2.Up : Vector2.Down) * unit * 0.17f, across = way.Orthogonal(), tip = box.GetCenter() + way;
                        DrawPolyline([tip - way + across, tip, tip - way - across], ink, 2, true);
                        DrawLine(tip, tip - way * 2.2f, ink, 2, true);
                        continue;
                    }
                    // The letters of the player's own keyboard.
                    string says = key is Key.Space or Key.End or Key.Enter || name.Length == 1 && key is not (Key.Quoteleft or Key.Backslash) ? new Combo(key).ToString() : AsIs(key == Key.Alt ? Game.Keys.AltName : key == Key.Backspace ? "Back" : key == Key.Ctrl ? Game.Keys.CtrlName : name); // no text
                    if (key == Key.Pause && Look.Wide(says, 14, Look.Strong) > box.Size.X - 4)
                    {
                        foreach (int side in (ReadOnlySpan<int>)[-1, 1]) DrawRect(new Rect2(box.GetCenter() + new Vector2(side * unit * 0.12f - unit * 0.05f, -unit * 0.18f), new Vector2(unit * 0.1f, unit * 0.36f)), ink);
                        continue;
                    }
                    int size = unit < 40 ? 14 : name.Length > 3 && wide < 1.5f ? 14 : Math.Max(Kit.Small, (int)(unit * 0.38f)); // as large as on a real one
                    size = Menu.Letters(says, size, box.Size.X - 8, Look.Strong, true);
                    if (says == "Option") (says, size) = Look.Fit(box.Size.X - 6, size, says, "Opt"); // no text
                    string own = Language.Now.Id == "ar" ? Cairo.GetValueOrDefault(key, "") : ""; // no text
                    // Two letters share a key as they do on the real one: the Latin one at the upper left, the own one at the lower right.
                    Look.Plain(this, box.GetCenter() + (own == "" ? new Vector2(0, size * 0.38f) : new Vector2(-box.Size.X * (unit < 40 ? 0.25f : 0.2f), size * 0.38f - box.Size.Y * (unit < 40 ? 0.21f : 0.16f))), says, size, ink, HorizontalAlignment.Center, Look.Strong);
                    if (own != "") Look.Plain(this, box.End - box.Size * (unit < 40 ? new Vector2(0.2f, 0.16f) : new Vector2(0.24f, 0.2f)), own, unit < 40 ? 12 : 16, lit ? Kit.Ground : new Color(blue ? Kit.Rest : Kit.Quiet, 0.8f), HorizontalAlignment.Center, Look.Letters);
                }
            }

            void Group(int part)
            {
                part = Math.Clamp(part, 0, Keys.Parts.Length - 1);
                int end = part + 1 < Keys.Parts.Length ? (int)Keys.Parts[part + 1].First : Enum.GetValues<Act>().Length;
                for (int n = (int)Keys.Parts[part].First; n < end; n++) for (int which = 0; which < 2; which++) Take(used, Keys.Get((Act)n, which));
            }

            void Take(HashSet<Key> into, Combo combo)
            {
                if (combo.Code == Key.None) return;
                into.Add(combo.Code);
                if (combo.Ctrl) into.Add(Key.Ctrl);
                if (combo.Alt) into.Add(Key.Alt);
                if (combo.Shift) into.Add(Key.Shift);
            }
        }
    }
}
