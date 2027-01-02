using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The match set-up: the page with the two sides (SidesScreen), against computers. Who plays: SetupScreen.Players.cs. Every choice is saved at once.</summary>
public sealed partial class SetupScreen : SidesScreen
{
    public event Action? Start, Back;

    public override void _Ready()
    {
        MatchChoice.Load();
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Rebuild();
        Resized += () => { if (_tight != Menu.Tight) Callable.From(Rebuild).CallDeferred(); else { Arrange(); Callable.From(Fill).CallDeferred(); } };
    }

    public override void _Process(double delta) => MoveSea(delta);

    // Again when the window or the size of the text changes so much that everything has to move closer together.
    private protected override void Rebuild()
    {
        string focused = Focused;
        LeaveCoasts();
        foreach (Node old in GetChildren()) { RemoveChild(old); old.QueueFree(); }
        (_window, _leave, _list) = (null, null, null);
        _tight = Menu.Tight;
        _short = Newcomer.HasShortSetup;
        AddPage();
        _foot.Begin(T("START"), () => Start?.Invoke()).Name = "Go"; // no text
        Refresh();
        Fill();
        FocusOn(focused);
    }

    private protected override void FillFoot()
    {
        ClearFoot();
        _foot.Small(T("Back"), "back", () => Back?.Invoke());
        if (_short) { _foot.Small(T("More"), "plus", () => { Newcomer.OpenSetup(); Callable.From(Rebuild).CallDeferred(); }).Name = "More"; return; } // no text
        AddRules(true);
    }

    private protected override Kind[] KindsNow =>
    [
        Of("KindBases", T("With bases"), MatchChoice.Bases && !MatchChoice.Survival && !MatchChoice.Harbour && !MatchChoice.Isle, () => MatchChoice.SetBases(true)), Of("KindHarbour", T("King of the harbour"), MatchChoice.Harbour, MatchChoice.SetHarbour), Of("Survival", T("Survival"), MatchChoice.Survival, () => MatchChoice.SetSurvival(true)), // no text
        Of("KindIsle", T("The walking island"), MatchChoice.Isle, MatchChoice.SetIsle), Of("KindVents", T("Vents only"), !MatchChoice.Bases, () => MatchChoice.SetBases(false)), // no text
    ];

    private Kind Of(string id, string name, bool now, Action take) => new(id, name, now, () =>
    {
        take();
        _note = "";
        Callable.From(() => { Refresh(); RenewRules(); }).CallDeferred();
    });

    // ---- What the page asks ----

    private protected override MatchSetup Frame => MatchChoice.Setup(1);
    private protected override string MapNow => MatchChoice.Map;
    private protected override SeaSpeed SeaNow => MatchChoice.Sea;
    private protected override bool Many => MatchChoice.Many;
    private protected override int? OwnColour => MatchChoice.Colour;
    private protected override ChalkBoard Board() => new(() => MatchChoice.Map, () => Metres, () => CoastWork.IsReady(MatchChoice.Map) && MatchChoice.HasAlly, () => 0, _ => ShadeOf(MatchChoice.Colour)) { Name = "Chalk" }; // no text
    private protected override int? EnemyColour => Array.FindIndex(MatchChoice.Seats, s => s.Level != null) is >= 0 and var only && !MatchChoice.Many && !MatchChoice.Survival && !MatchChoice.Isle ? MatchChoice.ColourOf(only + 1) : null;
    private protected override Holder? HolderOf(int start) => MatchChoice.HolderOfStart(start) is >= 0 and var who ? new Holder(MatchChoice.NameOf(who), MatchChoice.ColourOf(who), who == 0, who == 0 || MatchChoice.Seats[who - 1].Team == 0) : null;
    private protected override void TakePlace(int start) => Change(() => MatchChoice.SetStart(0, MatchChoice.Start == start ? null : start));

    private protected override void Refresh()
    {
        Ahead.Want(MatchChoice.Map, MatchChoice.Sea, race: !MatchChoice.Bases);
        base.Refresh();
    }

    // ---- The countries ----

    /// <summary>All ten countries in two rows, one for each union.</summary>
    internal static void AddFlags(VBoxContainer into, Dictionary<string, FlagKey> keys, Action<string> choose, float high, int gap)
    {
        foreach (Union union in Enum.GetValues<Union>())
        {
            VBoxContainer part = Menu.Column(into, 2);
            Menu.Tag(part, Nation.NameOf(union), size: 17);
            HBoxContainer row = Menu.Row(part, gap);
            foreach (Nation nation in Nation.All.Where(n => n.Union == union))
            {
                var key = keys[nation.Id] = new FlagKey(nation) { Name = $"Flag-{nation.Id}", CustomMinimumSize = new Vector2(70, high), SizeFlagsHorizontal = SizeFlags.ExpandFill };
                key.Pressed += () => { Main.Click(); choose(nation.Id); };
                row.AddChild(key);
            }
        }
    }

    /// <summary>The button of a country in what is open, for the self-test.</summary>
    public Button KeyOf(string country) => _other[country];

    /// <summary>Who plays with whom, for the self-test.</summary>
    public string OpponentAbout => MatchChoice.Many ? MatchChoice.Line : "";

    // ---- Building blocks ----

    /// <summary>A tile of which one is chosen: the same frame and light for flags, for chance and for shores.</summary>
    internal abstract partial class Tile : Button
    {
        protected bool Chosen { get; set; }
        protected Tile() => (FocusMode, MouseDefaultCursorShape, TextureFilter) = (FocusModeEnum.None, CursorShape.PointingHand, TextureFilterEnum.LinearWithMipmaps);

        public override void _Ready()
        {
            foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed"]) AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        }

        public override void _Draw()
        {
            Look.Turn(this);
            bool hot = IsHovered() && !Disabled;
            var box = new Rect2(Vector2.Zero, Size);
            if (!Bare || hot) Look.Part(this, box, Chosen ? Lit : new Color(0.55f, 0.78f, 0.90f, hot ? 0.26f : Disabled ? 0.04f : 0.08f), Chosen ? Kit.Chosen : new Color(0.55f, 0.75f, 0.84f, Disabled ? 0.12f : 0.24f), Chosen ? 3 : 1);
            Paint();
            Look.Straight(this);
        }

        /// <summary>It stands on a ground already: only what the mouse is on has one of its own.</summary>
        protected virtual bool Bare => false;

        /// <summary>The ground of what is chosen.</summary>
        internal static readonly Color Lit = new("1f5f86");

        protected abstract void Paint();

        /// <summary>Two lines as equally long as the words allow. Japanese and Chinese have no spaces: there the line ends after "of", or in the middle.</summary>
        internal static string[] InTwo(string name, float room)
        {
            float Wide(string line) => Look.Wide(line, Look.Least, Look.Strong);
            int[] gaps = [.. Enumerable.Range(1, Math.Max(0, name.Length - 2)).Where(n => name[n] == ' ')];
            if (gaps.Length > 0) return gaps.Select(n => new[] { name[..n], name[(n + 1)..] }).MinBy(l => l.Max(Wide))!;
            if (name.Length < 4 || name[0] < 0x2E80 || Wide(name) <= room) return [name];
            int cut = name.IndexOf('の') is > 0 and var of && of < name.Length - 1 ? of + 1 : name.Length / 2; // no text
            return [name[..cut], name[cut..]];
        }
    }

    /// <summary>A flag and the name of the country, or an outline for "anybody".</summary>
    /// <param name="alone">Without the name: it stands above all of them.</param>
    internal sealed partial class FlagKey(Nation? nation, bool alone = false) : Tile
    {
        public void Mark(bool chosen) { Chosen = chosen; QueueRedraw(); }
        /// <summary>Its own unit stands large below the flag.</summary>
        public UnitType? Stands { get; init; }
        /// <summary>And in its corner what the country is best at.</summary>
        public string Sign { get; init; } = "";

        protected override void Paint()
        {
            if (alone)
            {
                if (nation == null) { Unknown.Draw(this, new Rect2(3, 3, Size.X - 6, Size.Y - 6), 2, lit: true); return; }
                if (Stands != null && Look.Portrait(Stands) is { } unit)
                {
                    var room = new Rect2(4, 4, Size.X - 8, Size.Y - 8);
                    Look.Unmirrored(this, unit, room, Chosen || IsHovered() ? Colors.White : new Color(0.78f, 0.82f, 0.86f), Look.PartOf(Stands, unit.GetSize(), room.Size));
                    DrawFlag(this, nation.Flag, new Rect2(6, 6, 54, 36));
                    Color deep = new(0.008f, 0.028f, 0.045f, 0.92f), none = new(deep, 0);
                    DrawPolygon([new(4, Size.Y - 42), new(Size.X - 4, Size.Y - 42), new(Size.X - 4, Size.Y - 4), new(4, Size.Y - 4)], [none, none, deep, deep]);
                    string called = Shown(nation.Name);
                    Look.Plain(this, new Vector2(Size.X / 2, Size.Y - 10), called, Menu.Letters(called, Kit.Small, Size.X - 10, Look.Strong, true), Chosen || IsHovered() ? Colors.White : Kit.Rest, HorizontalAlignment.Center, Look.Strong);
                    var corner = new Vector2(Size.X - 23, 24);
                    DrawCircle(corner, 17, new Color(Kit.Ground, 0.92f), antialiased: true);
                    DrawArc(corner, 17, 0, Mathf.Tau, 40, Chosen ? Kit.Chosen : new Color(Kit.Chosen, 0.6f), 2, true);
                    Look.Icon(this, Sign, corner, 23, Colors.White);
                    return;
                }
                float tall = Math.Min(Size.Y - 14, (Size.X - 14) / 1.6f);
                DrawFlag(this, nation.Flag, new Rect2(Size / 2 - new Vector2(tall * 0.8f, tall / 2), new Vector2(tall * 1.6f, tall)));
                return;
            }
            if (nation != null)
            {
                string name = Shown(nation.Name);
                string[] lines = Look.Wide(name, Kit.Small, Look.Strong) > Size.X - 12 ? InTwo(name, Size.X - 12) : [name];
                float high = Size.Y - (lines.Length > 1 ? 52 : 38);
                DrawFlag(this, nation.Flag, new Rect2(Size.X / 2 - high * 0.8f, 8, high * 1.6f, high));
                for (int n = 0; n < lines.Length; n++) Look.Plain(this, new Vector2(Size.X / 2, Size.Y - 9 - (lines.Length - 1 - n) * Kit.Small), lines[n], Menu.Letters(lines[n], Kit.Small, Size.X - 12, Look.Strong, true), Kit.Rest, HorizontalAlignment.Center, Look.Strong);
                return;
            }
            Unknown.Draw(this, new Rect2(4, 4, 76, Size.Y - 8), 2, lit: true);
            Look.Plain(this, new Vector2(92, Size.Y / 2 + 10), T("SURPRISE ME"), Kit.Title, Kit.Rest, font: Look.Title);
        }
    }

    /// <summary>A shore, small and at half tide, with its name.</summary>
    /// <param name="plan">Nothing for the coast that the game draws.</param>
    internal sealed partial class ShoreKey(MapPlan? plan) : Tile
    {
        private Texture2D? _picture = plan == null ? null : MapCard.Tile(plan.Id);
        // The small picture is made beside the drawing, and the tile shows a chart until then.
        public override void _Process(double delta)
        {
            if (_picture != null) return;
            if (plan == null) { if (CoastWork.IsReady(NewCoast.Coast.TitleOf(MatchChoice.CoastNumber))) Mark(); }
            else if ((_picture = MapCard.Tile(plan.Id)) != null) QueueRedraw();
        }
        private string _of = "";

        public void Mark()
        {
            Chosen = plan == null ? MatchChoice.OnCoast : plan.Title == MatchChoice.Map;
            string coast = NewCoast.Coast.TitleOf(MatchChoice.CoastNumber);
            if (plan == null && _of != coast) (_of, _picture) = CoastWork.IsReady(coast) && MapCard.Tile(coast) is { } made ? (coast, made) : ("", null);
            QueueRedraw();
        }

        private static string CalledOf(MapPlan? plan) => plan == null ? T("New coast") : plan.Practice ? T("Plain") : Game.Language.IsEnglish ? plan.Title.Replace("Strait of ", "").Replace("Bay of the ", "The ") : Shown(plan.Title); // no text
        /// <summary>For the self-test: the name of the coast when it is the chosen one, and whether the name stays inside the key.</summary>
        public string Told => Chosen ? CalledOf(plan) : "";
        public bool Fits => LinesOf(CalledOf(plan), Size.X).All(l => Look.Wide(l, LettersIn(Size.X), Look.Strong) <= Size.X - Edge);

        private const float Edge = 12;
        private static string[] LinesOf(string name, float wide) => Look.Wide(name, Kit.Small, Look.Strong) > wide - Edge ? InTwo(name, wide - Edge) : [name];

        /// <summary>One size for the names of all coasts, also when only one of them is too long for it.</summary>
        private static int LettersIn(float wide)
        {
            string[] lines = [.. MatchChoice.Open.Select(CalledOf).Append(T("New coast")).Append(T("Own coast")).SelectMany(name => LinesOf(name, wide))];
            int size = Kit.Small;
            while (size > Look.Least && lines.Any(l => Look.Wide(l, size, Look.Strong) > wide - Edge)) size--;
            return size;
        }

        /// <summary>A picture that fills its tile, and the name on the shade that rises from its foot.</summary>
        /// <param name="picture">Nothing for a chart with a sign on it.</param>
        internal static void PaintCoast(CanvasItem on, Rect2 box, Texture2D? picture, string sign, string name, bool lit)
        {
            string[] lines = LinesOf(name, box.Size.X);
            PaintPicture(on, box, picture, sign, lines, lines.Min(l => Menu.Letters(l, LettersIn(box.Size.X), box.Size.X - Edge, Look.Strong, true)), lit);
        }

        internal static void PaintPicture(CanvasItem on, Rect2 box, Texture2D? picture, string sign, string[] lines, int letters, bool lit)
        {
            bool locked = on is BaseButton { Disabled: true }, hot = !locked && on is BaseButton key && key.IsHovered();
            Rect2 room = box.Grow(lit ? -3 : -1);
            float line = letters + 2, words = lines.Length * line + 8, rise = Math.Min(24, room.Size.Y - words);
            float left = room.Position.X, right = room.End.X, top = room.End.Y - words;
            if (picture != null) Cover(on, picture, room, locked ? new Color(0.35f, 0.4f, 0.45f) : lit || hot ? Colors.White : new Color(0.84f, 0.86f, 0.88f));
            else CoastSign.Chart(on, room, null);
            Color ground = new(lit ? Lit : Kit.Ground, 0.88f), clear = new(ground, 0);
            on.DrawPolygon([new(left, top - rise), new(right, top - rise), new(right, top), new(left, top)], [clear, clear, ground, ground]);
            on.DrawRect(new Rect2(left, top, room.Size.X, words), ground);
            if (picture == null && sign != "") Look.Icon(on, sign, new Vector2(box.GetCenter().X, (top + 6) / 2), Math.Min(top - 4, 38), locked ? Kit.Quiet : Colors.White);
            for (int n = 0; n < lines.Length; n++) Look.Plain(on, new Vector2(box.GetCenter().X, box.End.Y - 9 - (lines.Length - 1 - n) * line), lines[n], letters, locked ? Kit.Quiet : Kit.Rest, HorizontalAlignment.Center, Look.Strong);
        }

        protected override void Paint() => PaintCoast(this, new Rect2(Vector2.Zero, Size), _picture, plan == null ? "again" : "", CalledOf(plan), Chosen);
    }

    /// <summary>Draws a flag as large as fits, in its own proportions, on a dark ground of one size: flags have many shapes, their frames have one.</summary>
    public static void DrawFlag(CanvasItem on, Texture2D flag, Rect2 frame)
    {
        on.DrawRect(frame, new Color(0.006f, 0.022f, 0.034f));
        on.DrawRect(frame, new Color(0.55f, 0.75f, 0.84f, 0.35f), false, 1);
        Rect2 room = frame.Grow(-3);
        Vector2 size = flag.GetSize();
        size *= Math.Min(room.Size.X / size.X, room.Size.Y / size.Y);
        Look.Unmirrored(on, flag, new Rect2(room.GetCenter() - size / 2, size), Colors.White);
    }
}
