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
        uniform float white = 0.0;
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
            COLOR = vec4(mix(c * light, vec3(1.0), white), 1.0);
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
    private bool Drawn => _what.StartsWith("key") || _what == "fixed" || _what.StartsWith("sound") || OnScreen || _what is "AtOnce" or "Tilt" or "Turn" or nameof(Habit.PauseAway); // no text

    // Which picture, which part of it, and how it is changed.
    private void Update()
    {
        _marks.QueueRedraw();
        QueueRedraw();
        _picture.Visible = !Drawn;
        if (Drawn || Size.Y <= 0) return;
        string file = "home";
        var at = new Vector3(1190, 640, 860); // the middle of the part in points of the picture, and how high the part is
        float wave = Mathf.Sin((float)_clock * 1.6f);
        if (_setting is { } setting && Video.Of(setting).Levels != null && setting is not (Setting.Resolution or Setting.Upscaling)) (file, at) = ($"set-{setting.ToString().ToLower()}-{Video.Get(setting)}", new Vector3(480, 270, 540));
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
        else if (_what == "GameSpeed") at.X += 210 * Mathf.PosMod((float)_clock * 0.16f * Mathf.Sqrt((float)Settings.GameSpeed), 1);
        else if (_what == "Zoom") at = new Vector3(1090, 600, Settings.Zoom * 2.95f); // no text
        else if (_what == "Record") (file, at) = ("victory", new Vector3(960, 540, 1080)); // no text
        else if (Is(Habit.LowView) && !Settings.Has(Habit.LowView)) (file, at) = ("above", new Vector3(480, 270, 540));
        string path = $"res://assets/menu/{file}.webp";
        if (_picture.Texture?.ResourcePath != path) _picture.Texture = GD.Load<Texture2D>(ResourceLoader.Exists(path) ? path : "res://assets/menu/home.webp");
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
        float flash = Mathf.Clamp(1.6f - 2 * Mathf.PosMod((float)_clock, 3), 0, 1);
        _look.SetShaderParameter("white", Is(Habit.BrightFlashes) ? flash * (Settings.Has(Habit.BrightFlashes) ? 0.92f : 0.22f) : 0);
    }

    /// <summary>What is drawn over the picture, or instead of it.</summary>
    private sealed partial class Marks(Demo demo) : Control
    {
        public override void _Ready() => (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);

        public override void _Draw()
        {
            if (demo._what.StartsWith("key") || demo._what == "fixed") Board();
            else if (demo._what.StartsWith("sound")) Loudness();
            else if (demo.OnScreen) Monitor();
            else if (demo._what == "GameSpeed") Fast();
            else if (demo._what == "Sea") Tides(); // no text
            else if (demo._what == "AtOnce") Yard();
            else if (demo._what == "Tilt") Lookout(); // no text
            else if (demo._what == "Turn") Compass(); // no text
            else if (demo.Is(Habit.PauseAway)) Away();
            else Over();
            DrawRect(new Rect2(Vector2.One, Size - Vector2.One * 2), new Color("8c7440"), false, 2);
        }

        private void Ground() => DrawRect(new Rect2(Vector2.Zero, Size), new Color("07151e"));

        /// <summary>A line of words on a dark ground in the lower left corner: which value the picture shows.</summary>
        private void Says(string text, Color? colour = null)
        {
            int letters = Menu.Letters(text, 20, Size.X - 36, Look.Strong);
            float wide = Look.Wide(text, letters, Look.Strong) + 32;
            DrawRect(new Rect2(2, Size.Y - 42, wide, 40), new Color(Menu.Dark, 0.82f));
            Look.Plain(this, new Vector2(18, Size.Y - 15), text, letters, colour ?? Menu.Ink, font: Look.Strong);
        }

        private void Pointer(Vector2 at)
        {
            Vector2[] arrow = [at, at + new Vector2(0, 30), at + new Vector2(7, 23), at + new Vector2(12, 34), at + new Vector2(17, 32), at + new Vector2(12, 21), at + new Vector2(21, 21)];
            DrawColoredPolygon(arrow, Colors.White);
            DrawPolyline([.. arrow, at], Menu.Dark, 2.5f, true);
        }

        private void Over()
        {
            Vector2 middle = Size / 2;
            if (demo._setting is { } setting)
            {
                string value = Video.NameOf(Video.Of(setting).Values[Video.Get(setting)]);
                switch (setting)
                {
                    case Setting.InterfaceSize: Panel(new Vector2(28, 28), Video.InterfaceScale); Says(T($"Text and panels at {value}")); return;
                    case Setting.ShowRate:
                        if (Video.Has(setting)) { DrawRect(new Rect2(Size.X - 104, 14, 90, 34), new Color(Menu.Dark, 0.7f)); Look.Plain(this, new Vector2(Size.X - 59, 39), T($"{60} fps"), 21, Look.Good, HorizontalAlignment.Center, Look.Strong); }
                        Says(Video.Has(setting) ? T("On: the number stands in the corner") : T("Off: no number in the corner")); return;
                    case Setting.FrameLimit: Rates(); return;
                    case Setting.KeepSmooth: Smooth(); return;
                    case Setting.VSync: Says(Video.Has(setting) ? T("On: one whole picture") : T("Off: the picture can tear")); return;
                    default: Says(demo._what == "all" ? T($"The battle at {value}") : setting is Setting.Smoothing or Setting.Filtering ? T($"{Video.Of(setting).Name}: {value} (enlarged)") : $"{Shown(Video.Of(setting).Name)}: {value}"); return;
                }
            }
            if (demo._what == "Zoom") { Says($"{Settings.Zooms.First(z => z.Value == Settings.Zoom).Name}"); return; } // no text
            if (demo._what == "NewStance") { Stances(); return; }
            if (demo._what == "Record") { Kept(); return; } // no text
            if (demo._what == "Commanders") { Speaks(); return; } // no text
            if (demo._what == "pace0") { Says(T($"Scrolling at {Settings.ScrollSpeed * 100:F0}%")); return; }
            if (demo._what == "pace1") { Says(T($"Zooming at {Settings.ZoomSpeed * 100:F0}%")); return; }
            if (!Enum.TryParse(demo._what, out Habit habit)) return;
            bool on = Settings.Has(habit);
            switch (habit)
            {
                case Habit.EdgeScroll:
                    Pointer(new Vector2(Size.X - 24, middle.Y - 20));
                    if (on) for (int n = 0; n < 3; n++)
                    {
                        var tip = new Vector2(Size.X - 60 - n * 26, middle.Y - 4);
                        DrawPolyline([tip + new Vector2(-14, -18), tip, tip + new Vector2(-14, 18)], new Color(Menu.Gold, 1 - n * 0.28f), 7, true);
                    }
                    Says(on ? T("On: the view moves") : T("Off: the view stays"));
                    break;
                case Habit.ZoomToMouse: Pointer(new Vector2(Size.X * 0.24f, Size.Y * 0.28f)); Says(on ? T("On: towards the mouse") : T("Off: towards the middle")); break;
                case Habit.LowView: Says(on ? T("On: from lower down") : T("Off: always from above")); break;
                case Habit.HealthBars:
                    foreach ((float x, float y, float wide, float full) in (ReadOnlySpan<(float, float, float, float)>)[(0.53f, 0.24f, 150, 1), (0.21f, 0.045f, 90, 1), (0.90f, 0.20f, 70, 0.45f)])
                        if (on || full < 1)
                        {
                            var bar = new Rect2(Size.X * x - wide / 2, Size.Y * y, wide, 11);
                            DrawRect(bar.Grow(2), new Color(Menu.Dark, 0.9f));
                            DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * full, bar.Size.Y)), full < 0.5f ? Menu.Gold : Look.Good);
                        }
                    Says(on ? T("On: over every unit") : T("Off: only over hurt units"));
                    break;
                case Habit.Hints:
                    if (on)
                    {
                        var hint = new Rect2(middle.X - 210, 34, 420, 84);
                        Look.Part(this, hint, new Color("0b1d28", 0.94f), Menu.Gold, 2);
                        Look.Plain(this, hint.Position + new Vector2(20, 34), T("NEXT: BUILD A POWER PLANT"), 22, Menu.Gold, font: Look.Title);
                        Look.Plain(this, hint.Position + new Vector2(20, 64), T("Everything else needs its power."), 19, Menu.Ink);
                    }
                    Says(on ? T("On: a hint for each first step") : T("Off: no hints"));
                    break;
                case Habit.AllAbilities:
                    var plate = new Rect2(middle.X - 130, 34, 260, 66);
                    Look.Part(this, plate, on ? Menu.Gold : new Color("0b1d28", 0.94f), Menu.Gold, 2);
                    Look.Icon(this, "ability", plate.Position + new Vector2(34, 33), 30, on ? Menu.Dark : Menu.Gold);
                    Look.Plain(this, plate.Position + new Vector2(62, 43), T("Lock Down").Caps(), 28, on ? Menu.Dark : Menu.Ink, font: Look.Title);
                    Says(on ? T("On: units use it when they see fit") : T("Off: units wait for your order"));
                    break;
                case Habit.GoHome:
                    // A hurt one on its way to the workshop.
                    var life = new Rect2(middle.X - 130, 44, 260, 22);
                    Look.Part(this, life, new Color("0b1d28", 0.94f), on ? Menu.Gold : Menu.Quiet, 2);
                    DrawRect(new Rect2(life.Position + new Vector2(3, 3), new Vector2(on ? 254 : 96, 16)), on ? new Color("5fd07a") : new Color("e0583f"));
                    Look.Icon(this, "repair", new Vector2(middle.X, 92), 34, on ? Menu.Gold : Menu.Quiet);
                    Says(on ? T("On: badly hurt units drive home") : T("Off: they stay"));
                    break;
                case Habit.AutoSave:
                    for (int n = 0; n < 5; n++)
                    {
                        // The five that are kept, the newest at the right.
                        var one = new Rect2(middle.X - 240 + n * 98, 40, 88, 56);
                        Look.Part(this, one, new Color("0b1d28", 0.94f), on ? Menu.Gold : Menu.Quiet, 2);
                        Look.Plain(this, one.Position + new Vector2(44, 37), $"{3 + n * 3}:00", 24, on ? Menu.Gold : Menu.Quiet, HorizontalAlignment.Center, Look.Title);
                    }
                    Says(on ? T("On: every three minutes of play") : T("Off: only when you leave the match"));
                    break;
                case Habit.PlainSides:
                    // You, an ally and two enemies: in the colours that they chose, or in blue, green and red.
                    foreach ((int n, string who, Sign sign, int chosen, int plain) in (ReadOnlySpan<(int, string, Sign, int, int)>)[(0, T("You"), Sign.Circle, 2, 0), (1, T("Ally"), Sign.Circle, 6, Sides.Colours), (2, T("Enemy"), Sign.Diamond, 4, 1), (3, T("Enemy"), Sign.Triangle, 7, 1)])
                    {
                        var one = new Rect2(middle.X - 262 + n * 134, 34, 122, 60);
                        Look.Part(this, one, new Color("0b1d28", 0.94f), Menu.Gold, 2);
                        Sides.Draw(this, one.Position + new Vector2(26, 30), 13, sign, Sides.Shade(on ? plain : chosen), Menu.Dark);
                        Look.Plain(this, one.Position + new Vector2(50, 37), who, 20, Menu.Ink, font: Look.Strong);
                    }
                    Says(on ? T("On: blue, green and red") : T("Off: everybody has the colour that was chosen"));
                    break;
                case Habit.BrightFlashes: Says(on ? T("On: a white screen") : T("Off: a faint flash")); break;
            }
        }

        /// <summary>The end of a match: what is said about it, and what is written down.</summary>
        private void Kept()
        {
            if (Settings.Recording == Recording.On)
            {
                var plate = new Rect2(Size.X / 2 - 160, 34, 320, 58);
                Look.Part(this, plate, new Color("2b1f07", 0.94f), Menu.Gold, 2);
                Look.Icon(this, "best", plate.Position + new Vector2(36, 29), 30, Menu.Gold);
                Look.Plain(this, plate.Position + new Vector2(64, 39), T("NEW BEST"), 28, Menu.Gold, font: Look.Title);
                Look.Plain(this, plate.Position + new Vector2(plate.Size.X - 20, 37), "12:34", 24, Menu.Ink, HorizontalAlignment.Right, Look.Strong);
            }
            Says(Settings.Recording switch { Recording.On => T("On: saved, and praised for medals and a new best"), Recording.Quiet => T("Saved, without a word about it"), _ => T("Off: not saved, and no medals") });
        }

        /// <summary>The enemy commander on a card, with a voice or without.</summary>
        private void Speaks()
        {
            CommanderTalk talk = Settings.CommanderTalk;
            Nation nation = Nation.Find(MatchChoice.Enemy) ?? Nation.Find(Country.Find(MatchChoice.Country)?.Union == Union.Nato ? "russia" : "france")!;
            if (talk != CommanderTalk.Off && Commander.Of(nation.Id) is { } commander)
            {
                Line line = Commander.Lines.First(l => l.Country == nation.Id && l.On == Occasion.Greeting);
                CommanderCard.Show(this, new Rect2(24, 24, CommanderCard.WideCard, CommanderCard.HighOf(CommanderCard.Words(line))), new Battle.Speech(1, nation, commander, line, 0, 0), Look.TeamColour[1], 1, talk == CommanderTalk.Voice ? (float)demo._clock : null);
            }
            Says(talk switch { CommanderTalk.Voice => T("They write and speak to you"), CommanderTalk.Text => T("They only write to you"), _ => T("Off: nobody writes or speaks") });
        }

        /// <summary>The clock of a match, as fast as it will run.</summary>
        private void Fast()
        {
            var plate = new Rect2(24, 24, 330, 132);
            Look.Part(this, plate, new Color("0b1d28", 0.94f), Look.Brass, 2);
            var middle = new Vector2(plate.Position.X + 66, plate.GetCenter().Y);
            float r = 42, turn = (float)(demo._clock * Settings.GameSpeed * 0.25 % 1) * Mathf.Tau - Mathf.Pi / 2;
            DrawCircle(middle, r + 5, Look.Brass, true, -1, true);
            DrawCircle(middle, r, new Color("0e2b3b"), true, -1, true);
            for (int n = 0; n < 12; n++) { Vector2 way = Vector2.FromAngle(n * Mathf.Tau / 12); DrawLine(middle + way * r * 0.84f, middle + way * r * 0.95f, Menu.Ink, 2, true); }
            DrawLine(middle, middle + Vector2.FromAngle(turn) * r * 0.76f, Menu.Gold, 4, true);
            DrawCircle(middle, 5, Menu.Gold, true, -1, true);
            float x = middle.X + r + 26;
            Look.Plain(this, new Vector2(x, middle.Y + 8), $"{Settings.GameSpeed:0.##}x", 52, Menu.Gold, font: Look.Title);
            Look.Plain(this, new Vector2(x, middle.Y + 38), new SeaClock(MatchChoice.Sea) is { Still: false } sea && sea.Cycle / Rules.Tide.TicksPerSecond / Settings.GameSpeed / 60 is var minutes ? P((int)Math.Ceiling(minutes), $"A tide in {minutes:0.#} minutes", $"A tide in {minutes:0.#} minutes") : T("The sea stands still"), 19, new Color("d3e2ea"));
            Says(Settings.GameSpeed == 1 ? T("Normal speed") : Settings.GameSpeed < 1 ? T("Slower: more time to think") : T("Faster"));
        }

        /// <summary>How high the sea stands in the first half hour of a match.</summary>
        private void Tides()
        {
            Ground();
            const int minutes = 32;
            var sea = new SeaClock(MatchChoice.Sea);
            var box = new Rect2(30, 44, Size.X - 60, Size.Y - 142);
            float now = (float)(demo._clock / 12 % 1);
            Look.Plain(this, new Vector2(box.Position.X, 31), T("High water"), 18, Menu.Sea);
            var line = new Vector2[321];
            for (int n = 0; n < line.Length; n++) line[n] = new Vector2(box.Position.X + box.Size.X * n / 320, Mathf.Lerp(box.End.Y - 12, box.Position.Y + 4, sea.Level(minutes * 60 * Rules.Tide.TicksPerSecond * n / 320) / (float)Rules.Tide.FloodLevel));
            DrawColoredPolygon([.. line, box.End, new Vector2(box.Position.X, box.End.Y)], new Color("2583b8", 0.75f));
            DrawPolyline(line, Menu.Sea, 3, true);
            DrawRect(new Rect2(box.Position.X, box.End.Y, box.Size.X, 3), new Color("8c7440"));
            for (int minute = 0; minute <= minutes; minute += 8)
                Look.Plain(this, new Vector2(box.Position.X + box.Size.X * minute / minutes, box.End.Y + 25), minute == 0 ? "0" : T($"{minute} min"), 18, new Color("d3e2ea"), minute == 0 ? HorizontalAlignment.Left : minute == minutes ? HorizontalAlignment.Right : HorizontalAlignment.Center);
            Vector2 at = line[(int)(now * 320)];
            DrawRect(new Rect2(at.X - 1.5f, box.Position.Y, 3, box.Size.Y), Menu.Gold);
            DrawCircle(at, 7, Menu.Gold, true, -1, true);
            int whole = sea.Cycle / Rules.Tide.TicksPerSecond / 60;
            Says(sea.Speed switch { SeaSpeed.LowWater => T("Tanks everywhere, ships only in deep channels"), SeaSpeed.HighWater => T("Ships everywhere, tanks only on high ground"), _ => P(whole, $"A whole tide in {whole} minutes", $"A whole tide in {whole} minutes") });
        }

        /// <summary>What waits in a factory, and how many of them are worked on together.</summary>
        private void Yard()
        {
            Ground();
            const int all = 5;
            float wide = Math.Min(84, (Size.X - 60) / all - 10), left = Size.X / 2 - (wide + 10) * all / 2 + 5, y = (Size.Y - 44) / 2 - wide / 2;
            for (int n = 0; n < all; n++)
            {
                bool works = n < Settings.AtOnce;
                var tile = new Rect2(left + n * (wide + 10), y, wide, wide);
                Look.Part(this, tile, works ? new Color("1d4a68") : new Color("12252f"), works ? Menu.Sea : new Color("587382"), works ? 2 : 1);
                Look.Icon(this, "tank", tile.GetCenter() - new Vector2(0, 6), wide * 0.5f, works ? Menu.Ink : new Color("7f97a4"));
                DrawRect(new Rect2(tile.Position.X + 6, tile.End.Y - 13, wide - 12, 7), new Color(1, 1, 1, 0.12f));
                if (works) DrawRect(new Rect2(tile.Position.X + 6, tile.End.Y - 13, (wide - 12) * (float)((demo._clock * 0.18 + n * 0.23) % 1), 7), Menu.Sea);
            }
            Says(Settings.AtOnce == 1 ? T("One by one: the others wait") : Settings.AtOnce >= all ? T("All at the same time") : P(Settings.AtOnce, $"{Settings.AtOnce} at the same time: the others wait", $"{Settings.AtOnce} at the same time: the others wait"));
        }

        /// <summary>From the side: how steeply the camera looks down on the shore.</summary>
        private void Lookout()
        {
            Ground();
            var ground = new Vector2(Size.X * 0.68f, Size.Y - 78);
            float far = Math.Min(Size.Y - 130, Size.X * 0.62f), angle = Mathf.DegToRad(Settings.Tilt);
            Vector2 way = new(-Mathf.Cos(angle), -Mathf.Sin(angle)), eye = ground + way * far;
            DrawRect(new Rect2(0, ground.Y, Size.X, 3), new Color("4d8aa8"));
            foreach ((float side, float share) in (ReadOnlySpan<(float, float)>)[(-0.22f, 0.8f), (0.22f, 0.8f)]) DrawLine(eye, eye - way.Rotated(side) * far * (1 / Math.Max(0.35f, Mathf.Abs(Mathf.Sin(angle + side))) * Mathf.Sin(angle)), new Color(Menu.Sea, 0.45f), 2, true);
            DrawLine(eye, ground, Menu.Gold, 3, true);
            DrawArc(ground, 62, Mathf.Pi, Mathf.Pi + angle, 24, Menu.Gold, 3, true);
            Look.Plain(this, ground + new Vector2(-70, -10) + Vector2.FromAngle(Mathf.Pi + angle / 2) * 34, $"{Settings.Tilt:0}°", 24, Menu.Gold, HorizontalAlignment.Right, Look.Title);
            Look.Icon(this, "tank", ground + new Vector2(0, -17), 38, Menu.Ink);
            DrawCircle(eye, 24, new Color("1d4a68"), true, -1, true);
            DrawArc(eye, 24, 0, Mathf.Tau, 32, Menu.Sea, 2.5f, true);
            Look.Icon(this, "eye", eye, 30, Menu.Ink);
            Says(Settings.Tilts.First(t => t.Value == Settings.Tilt).Name);
        }

        /// <summary>From above: which way the view is turned.</summary>
        private void Compass()
        {
            Ground();
            Vector2 middle = new(Size.X / 2, (Size.Y - 44) / 2);
            float r = Math.Min(middle.Y - 26, 130), turn = Mathf.DegToRad(Settings.Turn);
            DrawCircle(middle, r, new Color("0e2b3b"), true, -1, true);
            DrawArc(middle, r, 0, Mathf.Tau, 64, Look.Brass, 4, true);
            for (int n = 0; n < 8; n++) { Vector2 way = Vector2.FromAngle(n * Mathf.Tau / 8); DrawLine(middle + way * r * 0.86f, middle + way * r * 0.96f, new Color("9fb6c2"), 3, true); }
            // The part of the shore that the screen shows, and the way it looks.
            Vector2 on = new Vector2(0, -1).Rotated(turn), across = on.Rotated(Mathf.Pi / 2);
            Vector2[] view = [middle - on * r * 0.42f - across * r * 0.26f, middle + on * r * 0.55f - across * r * 0.55f, middle + on * r * 0.55f + across * r * 0.55f, middle - on * r * 0.42f + across * r * 0.26f];
            DrawColoredPolygon(view, new Color(Menu.Sea, 0.25f));
            DrawPolyline([.. view, view[0]], Menu.Sea, 2.5f, true);
            Vector2 tip = middle + on * r * 0.44f;
            DrawLine(middle - on * r * 0.3f, tip, Menu.Gold, 6, true);
            DrawPolyline([tip - on.Rotated(0.6f) * 24, tip, tip - on.Rotated(-0.6f) * 24], Menu.Gold, 6, true);
            Says(Settings.Turns.First(t => t.Value == Settings.Turn).Name);
        }

        /// <summary>Another window lies over the match.</summary>
        private void Away()
        {
            bool on = Settings.Has(Habit.PauseAway);
            DrawTextureRectRegion(GD.Load<Texture2D>("res://assets/menu/home.webp"), new Rect2(Vector2.Zero, Size), new Rect2(760, 330, 720 * Size.X / Size.Y, 720), on ? new Color(0.45f, 0.5f, 0.55f) : Colors.White);
            if (on) Look.Plain(this, new Vector2(Size.X * 0.24f, Size.Y * 0.34f), T("PAUSED"), 40, Menu.Ink, HorizontalAlignment.Center, Look.Title);
            var other = new Rect2(Size.X * 0.46f, Size.Y * 0.16f, Size.X * 0.46f, Size.Y * 0.58f);
            DrawRect(other, new Color("e9eff2"));
            DrawRect(other with { Size = new Vector2(other.Size.X, 24) }, new Color("b9c8d0"));
            for (int n = 0; n < 3; n++) DrawCircle(new Vector2(other.End.X - 16 - n * 20, other.Position.Y + 12), 6, new Color(n == 0 ? "d96a55" : "8fa3ae"), true, -1, true);
            for (int n = 0; n < 5 && 56 + n * 22 < other.Size.Y; n++) DrawRect(new Rect2(other.Position + new Vector2(18, 42 + n * 22), new Vector2((other.Size.X - 36) * (n % 3 == 2 ? 0.6f : 0.95f), 8)), new Color("b4c2ca"));
            Says(on ? T("On: the match waits for you") : T("Off: the match goes on"));
        }

        /// <summary>The stances of new units side by side, with the chosen one lit.</summary>
        private void Stances()
        {
            string[] icons = ["s-guard", "s-chase", "s-hold"];
            float each = Math.Min(120, (Size.X - 60) / 3), left = Size.X / 2 - each * 1.5f;
            for (int n = 0; n < 3; n++)
            {
                bool on = Settings.Stances[n].Stance == Settings.NewStance;
                var key = new Rect2(left + n * each + 5, 30, each - 10, 82);
                Look.Part(this, key, on ? Menu.Gold : new Color("0b1d28", 0.94f), on ? Colors.White : Look.Brass, 2);
                Look.Icon(this, icons[n], new Vector2(key.GetCenter().X, key.Position.Y + 30), 34, on ? Menu.Dark : Menu.Ink);
                string name = Shown(Settings.Stances[n].Name).Caps();
                Look.Plain(this, new Vector2(key.GetCenter().X, key.End.Y - 12), name, Menu.Letters(name, 17, key.Size.X - 8, Look.Title), on ? Menu.Dark : Menu.Ink, HorizontalAlignment.Center, Look.Title);
            }
            Says(Settings.NewStance switch { Rules.Stance.Guard => T("They fight, then return"), Rules.Stance.Aggressive => T("They chase what they see"), _ => T("They never leave their place") });
        }

        /// <summary>A panel as it lies over a battle, in the size that is set.</summary>
        private void Panel(Vector2 at, float size)
        {
            var box = new Rect2(at, new Vector2(330, 132) * size);
            Look.Part(this, box, new Color("0b1d28", 0.94f), Look.Brass, 2);
            Look.Plain(this, at + new Vector2(20, 40) * size, T("Halberd").Caps(), (int)(30 * size), Menu.Ink, font: Look.Title);
            Look.Plain(this, at + new Vector2(20, 70) * size, T("Tank. Crosses at low water."), (int)(19 * size), new Color("d3e2ea"));
            for (int n = 0; n < 4; n++) Look.Part(this, new Rect2(at + new Vector2(20 + n * 74, 86) * size, new Vector2(66, 32) * size), new Color("1b3240"), new Color("587382"), 1);
            foreach ((int n, string icon) in (ReadOnlySpan<(int, string)>)[(0, "attack"), (1, "move"), (2, "stop"), (3, "shield")]) Look.Icon(this, icon, at + new Vector2(53 + n * 74, 102) * size, 22 * size, Menu.Sea);
        }

        /// <summary>A screen, and on it the game in the size that is set.</summary>
        private void Monitor()
        {
            Ground();
            float high = Math.Min(Size.Y - 120, (Size.X - 120) * 9 / 16);
            var screen = new Rect2(Size.X / 2 - high * 8 / 9, (Size.Y - 84 - high) / 2, high * 16 / 9, high);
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
            DrawTextureRectRegion(GD.Load<Texture2D>("res://assets/menu/home.webp"), game, new Rect2(0, 0, 1920, 1920 * game.Size.Y / game.Size.X));
            DrawRect(game, Menu.Sea, false, 2);
            string size = Video.Of(Setting.WindowSize).Values[Video.Get(Setting.WindowSize)];
            Look.Plain(this, new Vector2(Size.X / 2, Size.Y - 16), demo._setting == Setting.WindowSize && mode != 2 ? T($"Not used now: the display mode is {Video.Of(Setting.Mode).Values[mode]}") : mode == 2 ? T($"A window of {size}") : mode == 1 ? T("A window as large as the screen") : T("Full screen: nothing beside the game"), 20, Menu.Ink, HorizontalAlignment.Center, Look.Strong);
        }

        /// <summary>The same boat at 30, 60 and 120 frames a second. The line of the limit that is set is gold.</summary>
        private void Rates()
        {
            Ground();
            int limit = Video.FrameLimit;
            int[] rates = [30, 60, 120];
            for (int n = 0; n < rates.Length; n++)
            {
                float y = Size.Y * (0.2f + 0.24f * n);
                bool mine = limit == rates[n] || limit == 0 && n == 2 || limit == 90 && n == 1 || limit == 144 && n == 2;
                Color colour = mine ? Menu.Gold : new Color("9fb6c2");
                DrawRect(new Rect2(110, y + 18, Size.X - 140, 2), new Color(colour, 0.5f));
                Look.Plain(this, new Vector2(28, y + 10), $"{rates[n]}", 28, colour, font: Look.Title);
                double time = Math.Floor(demo._clock * rates[n] / 8) * 8 / rates[n]; // eight times slower, so that the steps can be seen
                Look.Icon(this, "ship", new Vector2(140 + (float)(time * 0.16 % 1) * (Size.X - 200), y), 40, colour);
            }
            Says(limit == 0 ? T("No limit: as many frames as the computer can") : P(limit, $"At most {limit} frames a second", $"At most {limit} frames a second"));
        }

        /// <summary>The frame rate in a large battle, with and without help.</summary>
        private void Smooth()
        {
            Ground();
            bool on = Video.Has(Setting.KeepSmooth);
            float low = Size.Y * 0.66f, high = Size.Y * 0.24f;
            DrawRect(new Rect2(30, high, Size.X - 60, 1), new Color(Look.Good, 0.6f));
            Look.Plain(this, new Vector2(34, high - 10), T("Smooth"), 18, Look.Good);
            var line = new Vector2[81];
            for (int n = 0; n <= 80; n++)
            {
                float t = n / 80f, fight = Mathf.SmoothStep(0.28f, 0.42f, t), help = on ? Mathf.SmoothStep(0.46f, 0.6f, t) : 0;
                line[n] = new Vector2(30 + (Size.X - 60) * t, Mathf.Lerp(high + 14, low, fight * (1 - help)) + 5 * Mathf.Sin(n * 1.7f));
            }
            DrawPolyline(line, on ? Look.Good : Look.Bad, 4, true);
            Look.Plain(this, new Vector2(Size.X * 0.36f, low + 34), T("A large battle begins"), 18, new Color("d3e2ea"), HorizontalAlignment.Center);
            Says(on ? T("On: the picture gets simpler, and stays smooth") : T("Off: the picture stays as it is, and stutters"));
        }

        /// <summary>How loud each channel is now, after the slider for everything.</summary>
        private void Loudness()
        {
            Ground();
            int chosen = demo._what.Length > 5 ? demo._what[5] - '0' : -1;
            string[] icons = ["speaker", "note", "attack", "person", "wave", "flag"], names = [T("All"), T("Music"), T("Battle"), T("Voices"), T("Sea"), T("Enemy")];
            float each = (Size.X - 60) / names.Length, foot = Size.Y - 92, tall = foot - 36;
            for (int n = 0; n < names.Length; n++)
            {
                float loud = Settings.Volume(n) * (n == 0 ? 1 : Settings.Volume(0)), x = 30 + each * (n + 0.5f);
                bool on = n == chosen || chosen < 0;
                const int steps = 24;
                float now = loud * (0.98f + 0.02f * Mathf.Sin((float)demo._clock * (5 + n * 1.3f) + n * 2) * Mathf.Sin((float)demo._clock * 2.1f + n));
                for (int step = 0; step < steps; step++)
                {
                    float share = (step + 0.5f) / steps;
                    Color colour = n == chosen ? new Color("d98a1f").Lerp(new Color("ffd98a"), share) : new Color("1f6f9c").Lerp(Menu.Sea, share);
                    DrawRect(new Rect2(x - each * 0.22f, foot - tall * (step + 1) / steps, each * 0.44f, tall / steps - 4), share < now ? new Color(colour, on ? 1 : 0.5f) : new Color(1, 1, 1, 0.07f));
                }
                Look.Icon(this, icons[n], new Vector2(x, foot + 26), 30, on ? Menu.Ink : new Color("9fb6c2"));
                Look.Plain(this, new Vector2(x, foot + 64), names[n], 20, on ? Menu.Ink : new Color("b4c7d1"), HorizontalAlignment.Center, Look.Strong);
            }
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

        /// <summary>A keyboard. Blue is what the keys on this page use, gold what the line under the mouse uses.</summary>
        private void Board()
        {
            Ground();
            var used = new HashSet<Key>();
            var gold = new HashSet<Key>();
            bool mouse = demo._what == "fixed", pad = false;
            if (mouse) for (Key key = Key.Key0; key <= Key.Key9; key++) used.Add(key);
            else if (Enum.TryParse(demo._what[3..], out Act act) && Enum.IsDefined(act) && !char.IsDigit(demo._what[3]))
            {
                Group(Array.FindLastIndex(Keys.Parts, p => p.First <= act));
                for (int which = 0; which < 2; which++) Take(gold, Keys.Get(act, which));
            }
            else Group(demo._what.Length > 3 && char.IsDigit(demo._what[^1]) ? demo._what[^1] - '0' : 0);

            float unit = Math.Min((Size.X - 48) / 15, (Size.Y - 100) / 6.2f), left = (Size.X - unit * 15) / 2, top = (Size.Y - 44 - unit * 6.2f) / 2;
            for (int row = 0; row < Rows.Length; row++)
            {
                float x = left + Rows[row].From * unit, y = top + row * unit + (row > 0 ? unit * 0.2f : 0);
                foreach ((Key key, float wide, string name) in Rows[row].Keys)
                {
                    var box = new Rect2(x + 2, y + 2, unit * wide - 4, unit - 4);
                    x += unit * wide;
                    if (key == Key.None) continue;
                    bool lit = gold.Contains(key), blue = used.Contains(key);
                    Look.Part(this, box, lit ? new Color("e2931f") : blue ? new Color("1f6f9c") : new Color("14242e"), lit ? new Color("fff0c4") : blue ? Menu.Sea : new Color("33485a"), lit || blue ? 2 : 1);
                    // The letters of the player's own keyboard.
                    string says = name.Length == 1 && key is not (Key.Quoteleft or Key.Backslash) ? new Combo(key).ToString() : AsIs(key == Key.Alt ? Game.Keys.AltName : key == Key.Backspace ? "Back" : name); // no text
                    int size = name.Length > 3 && wide < 1.5f ? 14 : 18;
                    if (says == "Option") (says, size) = Look.Fit(box.Size.X - 6, size, says, "Opt"); // no text
                    Look.Plain(this, box.GetCenter() + new Vector2(0, 7), says, size, lit ? new Color("1d1200") : blue ? Colors.White : new Color("8fa6b3"), HorizontalAlignment.Center, Look.Strong);
                }
            }
            string text = mouse ? T("The numbers are for groups. The mouse stays as it is") : gold.Count > 0 ? pad ? T("Gold: the key for this, or on the number pad") : T("Gold: the key for this") : T("Blue: the keys on this page");
            Look.Plain(this, new Vector2(Size.X / 2, Size.Y - 18), text, Menu.Letters(text, 20, Size.X - 20, Look.Strong), gold.Count > 0 ? Menu.Gold : Menu.Ink, HorizontalAlignment.Center, Look.Strong);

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
                if (into == gold && combo.Code is >= Key.Kp0 and <= Key.Kp9) pad = true;
                if (combo.Ctrl) into.Add(Key.Ctrl);
                if (combo.Alt) into.Add(Key.Alt);
                if (combo.Shift) into.Add(Key.Shift);
            }
        }
    }
}
