using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the challenge of a day is, to be seen at once: the map, who plays against whom, and the special rules.</summary>
internal static class DailyFace
{
    public static string NameOf(Twist twist) => twist switch
    {
        Twist.Harbour => T("King of the harbour"), Twist.Vents => T("Vents only"),
        Twist.FastSea => T("Fast sea"), Twist.LowWater => T("Low water, no tide"), Twist.HighWater => T("High water, no tide"),
        Twist.UnlimitedMoney => T("Unlimited money"), Twist.LittleMoney => T("Little money"), Twist.NoBigWeapons => T("No big weapons"),
        Twist.NoAircraft => T("No aircraft"), Twist.NoShips => T("No ships"), Twist.NoTowers => T("No turrets"), Twist.MapOpen => T("Map open"),
        Twist.Allies => T("Two against two"), _ => T("Four teams"),
    };

    private static string IconOf(Twist twist) => twist switch
    {
        Twist.Harbour => "anchor", Twist.Vents => "vent", Twist.FastSea => "faster", Twist.LowWater => "fall", Twist.HighWater => "rise", Twist.UnlimitedMoney or Twist.LittleMoney => "vent",
        Twist.NoBigWeapons => "nuclear", Twist.NoAircraft => "plane", Twist.NoShips => "ship", Twist.NoTowers => "shield", Twist.MapOpen => "eye", Twist.Allies => "link", _ => "flag",
    };

    /// <summary>The special rules of a match of a day, or nothing for every other match.</summary>
    public static string TwistsOf(MatchSetup setup) => Daily.DateOf(setup.Day) is { } date ? Menu.Facts([.. Daily.Of(date).Twists.Select(NameOf)]) : "";

    private static readonly Dictionary<string, Texture2D> _maps = [];

    /// <param name="wide">Of the picture of the map.</param>
    /// <param name="large">The picture stands above the words, not beside them.</param>
    public static void Add(VBoxContainer into, Daily day, float wide, bool large = false)
    {
        MapPlan plan = MapFile.Plan(day.Setup.Map);
        if (!_maps.TryGetValue(plan.Title, out Texture2D? picture)) _maps[plan.Title] = picture = ImageTexture.CreateFromImage(MapCard.Paint(plan.Id, 1.5f));
        Container both = large ? into : Menu.Row(into, 20);
        TextureRect map = Menu.Picture(both, picture, wide, large ? 200 : wide * 0.72f, true);
        map.SizeFlagsVertical = large ? Control.SizeFlags.ExpandFill : Control.SizeFlags.ShrinkBegin;
        VBoxContainer right = Menu.Column(both, large ? 10 : 8, true);
        Menu.Heading(right, day.Setup.Map, 28);

        // The own side first, and then everybody else.
        HBoxContainer sides = Menu.Row(right, 8);
        foreach (var side in day.Setup.Players.GroupBy(p => p.Side))
        {
            if (side.Key > 0) Menu.Heading(sides, side.Key == 1 ? T("vs") : "+", 22, Menu.Gold); // no text
            foreach (PlayerSetup player in side) sides.AddChild(new PauseScreen.FlagFrame(Nation.Find(player.Country)!) { CustomMinimumSize = new Vector2(62, 40) });
        }
        PlayerSetup[] all = day.Setup.Players;
        Menu.Words(right, all.Length == 2 ? Menu.Facts(T($"{Nation.Find(all[0].Country)!.Name} against {Nation.Find(all[1].Country)!.Name}"), MatchChoice.NameOf(day.Level)) : Menu.Facts(Nation.Find(all[0].Country)!.Name, MatchChoice.NameOf(day.Level)), 20);
        foreach (Twist twist in day.Twists)
        {
            HBoxContainer line = Menu.Row(right, 10);
            Menu.Sign(line, IconOf(twist), 24, Menu.Sea);
            Menu.Words(line, NameOf(twist), 21, Menu.Gold, Look.Strong);
        }
    }

    /// <summary>A tick and the best time of a day that is won, or that it is not. Nothing when nobody has played it.</summary>
    public static void AddResult(Container into, DayResult? result, int size)
    {
        if (result == null) return;
        HBoxContainer line = Menu.Row(into, 8);
        Menu.Sign(line, result.Won ? "check" : "lost", size + 4, result.Won ? Menu.Gold : DailyScreen.Lost);
        if (!result.Won) Menu.Words(line, T("Lost", "match"), size, DailyScreen.Lost, Look.Strong);
        else if (result.Seconds is { } seconds) Menu.Words(line, Records.Time(seconds), size, Menu.Gold, Look.Strong);
    }

    public static void AddRow(Container into, int row)
    {
        if (row > 0) Menu.Words(into, P(row, $"{row} day in a row", $"{row} days in a row"), 20, Menu.Gold, Look.Strong);
    }
}

/// <summary>Today's challenge on the first screen: one click plays it.</summary>
public sealed partial class DailyCard(Action<Daily> play, Action calendar) : PanelContainer
{
    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Menu.Frame(24, Menu.Tight ? 14 : 18));
        VBoxContainer all = Menu.Column(this, Menu.Tight ? 8 : 12);
        Dictionary<int, DayResult> days = Days.Of(Records.Book.Matches);
        Daily today = Daily.Of(Daily.Today);
        HBoxContainer head = Menu.Row(all, 14);
        Menu.Heading(head, T("Daily challenge"), 28, Menu.Gold).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        DailyFace.AddResult(head, days.GetValueOrDefault(Daily.NumberOf(today.Date)), 22);
        DailyFace.Add(all, today, 220);
        HBoxContainer foot = Menu.Row(all, 14);
        Menu.Key(foot, T("Calendar"), calendar, 180, 56, size: 22);
        DailyFace.AddRow(foot, Days.Row(days, today.Date));
        Menu.Gap(foot);
        Menu.Key(foot, T("Play today"), () => play(today), 230, 56, size: 25, icon: "play");
    }
}

/// <summary>The calendar of the daily challenge: a month with the best of each day, and beside it the day that is chosen.</summary>
/// <param name="chosen">The day that is open at first.</param>
public sealed partial class DailyScreen(DateOnly chosen) : Control
{
    public event Action? Closed;
    public event Action<Daily>? Play;
    internal static readonly Color Lost = new("ff9a86");
    private DateOnly _chosen = chosen, _month = new(chosen.Year, chosen.Month, 1);
    private bool _tight;

    /// <summary>For the self-test.</summary>
    internal DateOnly Chosen => _chosen;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Records.Book.Retry();
        Build();
        Resized += () => { if (_tight != Menu.Tight) Callable.From(Build).CallDeferred(); };
    }

    private void Build()
    {
        foreach (Node old in GetChildren()) { RemoveChild(old); old.QueueFree(); }
        _tight = Menu.Tight;
        Dictionary<int, DayResult> days = Days.Of(Records.Book.Matches);
        DateOnly today = Daily.Today;
        (Control root, VBoxContainer body) = Menu.Screen("above", T("Daily challenge"), dark: 0.58f);
        AddChild(root);
        HBoxContainer head = body.GetChild<HBoxContainer>(0);
        Menu.Gap(head);
        DailyFace.AddRow(head, Days.Row(days, today));
        HBoxContainer both = Menu.Row(body, 18);
        both.SizeFlagsVertical = SizeFlags.ExpandFill;
        AddMonth(both, days, today);

        VBoxContainer side = Menu.Panel(both, 16, 620, sides: 28, above: 22);
        HBoxContainer name = Menu.Row(side, 14);
        Menu.Heading(name, Records.Day(_chosen.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Local)), 32, Menu.Gold).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        DailyFace.AddResult(name, days.GetValueOrDefault(Daily.NumberOf(_chosen)), 26);
        Daily day = Daily.Of(_chosen);
        DailyFace.Add(side, day, 560, true);
        side.AddChild(new Control { CustomMinimumSize = new Vector2(0, 6), MouseFilter = MouseFilterEnum.Ignore });
        Menu.Key(side, T("Play"), () => Play?.Invoke(day), 0, 76, Menu.Kind.Main, 34, "play");

        Menu.Key(Menu.Row(body, 18), T("Back"), () => Closed?.Invoke(), 170, 56, size: 22, icon: "back");
    }

    private void AddMonth(HBoxContainer into, Dictionary<int, DayResult> days, DateOnly today)
    {
        VBoxContainer panel = Menu.Panel(into, _tight ? 8 : 12, 0, true, 24, _tight ? 14 : 20);
        HBoxContainer head = Menu.Row(panel, 12);
        Turn("Before", "left", -1, _month > Daily.First); // no text
        Label name = Menu.Heading(head, Records.MonthOf(_month), 30);
        (name.SizeFlagsHorizontal, name.HorizontalAlignment) = (SizeFlags.ExpandFill, HorizontalAlignment.Center);
        Turn("After", "right", 1, _month.AddMonths(1) <= today); // no text

        var grid = new GridContainer { Columns = 7, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) grid.AddThemeConstantOverride(gap, _tight ? 6 : 8);
        panel.AddChild(grid);
        string[] names = [T("Mon", "short"), T("Tue", "short"), T("Wed", "short"), T("Thu", "short"), T("Fri", "short"), T("Sat", "short"), T("Sun", "short")];
        int first = Language.Rtl ? 5 : 0; // an Arab week begins with Saturday
        for (int n = 0; n < 7; n++)
        {
            Label day = Menu.Tag(grid, names[(first + n) % 7]);
            (day.SizeFlagsHorizontal, day.HorizontalAlignment) = (SizeFlags.ExpandFill, HorizontalAlignment.Center);
        }
        int before = (((int)_month.DayOfWeek + 6) % 7 - first + 7) % 7; // Monday is 0 here
        for (int n = 0; n < before; n++) grid.AddChild(new Control { MouseFilter = MouseFilterEnum.Ignore });
        // Always six weeks, so that the page does not jump from month to month.
        for (int n = 0; n < 42 - before; n++)
        {
            DateOnly date = _month.AddDays(n);
            if (date.Month != _month.Month) { grid.AddChild(new Control { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ExpandFill }); continue; }
            var key = new DayKey(date.Day, days.GetValueOrDefault(Daily.NumberOf(date)), date == _chosen, date == today) { Name = $"Day{date.Day}", Disabled = date > today || date < Daily.First }; // no text
            (key.SizeFlagsHorizontal, key.SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ExpandFill);
            key.Pressed += () => { Main.Click(); _chosen = date; Callable.From(Build).CallDeferred(); };
            grid.AddChild(key);
        }

        void Turn(string called, string icon, int months, bool there)
        {
            Button key = Menu.Key(head, "", () => { _month = _month.AddMonths(months); Callable.From(Build).CallDeferred(); }, 64, 48, icon: Icons.Way(icon));
            (key.Name, key.Disabled) = (called, !there);
        }
    }

    /// <summary>One day of the month: its number, and what became of it.</summary>
    private sealed partial class DayKey(int day, DayResult? result, bool chosen, bool today) : Button
    {
        public override void _Ready()
        {
            Menu.Dress(this, option: true);
            (ToggleMode, ButtonPressed) = (chosen, chosen);
            CustomMinimumSize = new Vector2(70, 48);
            TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        }

        public override void _Draw()
        {
            var middle = Size / 2;
            bool played = result != null;
            if (result is { Won: true }) DrawRect(new Rect2(Vector2.Zero, Size).Grow(-4), new Color(Menu.Gold, 0.22f));
            Look.Plain(this, new Vector2(12, 26), $"{day}", 22, Disabled ? new Color(Menu.Quiet, 0.45f) : Menu.Ink, font: Look.Strong);
            if (today) DrawRect(new Rect2(Vector2.Zero, Size).Grow(-2), Menu.Gold, false, 3);
            if (!played) return;
            Color ink = result!.Won ? Menu.Gold : Lost;
            Look.Icon(this, result.Won ? "check" : "lost", new Vector2(Size.X - 20, 19), 24, ink);
            if (result.Won && result.Seconds is { } seconds) Look.Plain(this, new Vector2(middle.X, Size.Y - 11), Records.Time(seconds), 18, ink, HorizontalAlignment.Center, Look.Strong);
        }
    }
}
