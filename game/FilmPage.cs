using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Film;
using Script = TidebreakWars.Film.Script;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>What lies over the picture of a film: the black bars, the black between two scenes, the name of the battle, one line of the enemy, and the end.</summary>
public sealed partial class FilmPage(FilmWork work) : Control
{
    /// <summary>The shape of the picture between the bars, and how much of the height of a usual screen it leaves.</summary>
    public const float Shape = 2.39f, Open = 16f / 9 / Shape;

    /// <summary>How black the picture is, 0 to 1.</summary>
    public float Black { get; set; } = 1;
    /// <summary>Seconds of the film.</summary>
    public double Now { get; set; }
    /// <summary>What the enemy says at the beginning, and until when it stands there.</summary>
    public (Commander Who, Line Line, double From, double Until)? Says { get; set; }

    private readonly Showing _show = work.Show;
    private static readonly Font _wide = new FontVariation { BaseFont = Look.Title, SpacingGlyph = 7 };
    // The corners are a little darker, as in a lens.
    private static readonly Texture2D _lens = new GradientTexture2D
    {
        Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1.08f, 0.5f), Width = 512, Height = 256,
        Gradient = new Gradient { InterpolationMode = Gradient.InterpolationModeEnum.Cubic, Offsets = [0.45f, 0.75f, 1], Colors = [new Color(0, 0, 0, 0), new Color(0, 0, 0, 0.08f), new Color(0, 0, 0, 0.30f)] },
    };
    internal static Font Wide => Language.Rtl ? Look.Title : _wide; // Arabic letters hold on to each other

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);
    }

    public override void _Process(double delta) => QueueRedraw();

    private float Bar => Math.Max(0, (Size.Y - Size.X / Shape) / 2);

    public override void _Draw()
    {
        DrawTextureRect(_lens, new Rect2(0, Bar, Size.X, Size.Y - 2 * Bar), false);
        if (Black > 0) DrawRect(new Rect2(Vector2.Zero, Size), new Color(0, 0, 0, Black));
        DrawRect(new Rect2(0, 0, Size.X, Bar), Colors.Black);
        DrawRect(new Rect2(0, Size.Y - Bar, Size.X, Bar), Colors.Black);
        if (Says is { } said && Now > said.From && Now < said.Until) Speak(said.Who, said.Line, Ease(said.From, 0.4) * (1 - Ease(said.Until - 0.4, 0.4)));
        if (work.Score == null) return;
        if (Now >= work.MusicAt && Now < work.TitleUntil) Title(Ease(work.MusicAt, 0.12) * (1 - Ease(work.TitleUntil - 0.35, 0.3)), (float)(Now - work.MusicAt));
        if (Now > work.LastBlow + 1) Result(Ease(work.LastBlow + 1.1, 0.9) * (1 - Ease(work.Over - 0.9, 0.8)));
    }

    private float Ease(double from, double lasts) => Mathf.SmoothStep(0, 1, (float)Math.Clamp((Now - from) / lasts, 0, 1));

    /// <summary>What kind of battle it was, for the small line over the name of the place. Two lines and not one sentence, so that it is right in every language.</summary>
    public static string NameOf(BattleName name) => name switch
    {
        BattleName.Night => T("The night battle"),
        BattleName.Dusk => T("The last light"),
        BattleName.Fire => T("Fire from the sky"),
        BattleName.Tide => T("The sea takes all"),
        BattleName.Fleet => T("The sea battle"),
        BattleName.Siege => T("The long siege"),
        BattleName.Storm => T("The quick storm"),
        BattleName.Turn => T("The turn of the tide"),
        BattleName.LastStand => T("The last stand"),
        BattleName.Harbour => T("The battle for the harbour"),
        BattleName.Alliance => T("The great battle"),
        BattleName.Skirmish => T("The first shots"),
        BattleName.Isle => T("The walking island"),
        BattleName.Giant => T("The fall of the giant"),
        BattleName.Quiet => T("Before the storm"),
        _ => T("The battle"),
    };

    // A mission has its own name, and the place stands over it.
    private (string Over, string Name) Names => Rules.MissionPlan.Find(_show.Tape.Setup.Mission) is { } mission ? (Shown(mission.Map), T(mission.Title)) : (NameOf(work.Script!.Name), Shown(_show.Tape.Setup.Map));

    private void Title(float strength, float age)
    {
        (string over, string name) = (Names.Over.Caps(), Names.Name.Caps());
        float middle = Size.X / 2, at = Size.Y / 2;
        // It comes slowly nearer.
        int size = Menu.Letters(name, 124, Size.X * 0.84f, Wide);
        float near = 1 + age * 0.012f;
        DrawSetTransform(new Vector2(middle, at) * (1 - near), 0, Vector2.One * near);
        Put(new Vector2(middle, at - size * 0.86f), over, 34, new Color(Menu.Gold, strength * Mathf.SmoothStep(0.25f, 0.8f, age)), Wide);
        Put(new Vector2(middle, at + size * 0.20f), name, size, new Color(Menu.Ink, strength), Wide);
        float half = Mathf.Lerp(40, Math.Min(Size.X * 0.36f, Look.Wide(name, size, Wide) / 2), Mathf.SmoothStep(0, 1.1f, age)), low = at + size * 0.52f;
        DrawRect(new Rect2(middle - half, low, half * 2, 2), new Color(Menu.Gold, strength * 0.9f));
        Sidelines(new Vector2(middle, low + 46), strength);
        DrawSetTransform(Vector2.Zero);
    }

    /// <summary>The flags of both sides, or of all.</summary>
    private void Sidelines(Vector2 at, float strength)
    {
        int[] players = [.. Enumerable.Range(0, _show.Tape.Setup.Players.Length).Where(p => Sides.NationOf(p) != null).OrderBy(p => Sides.SideOf(p) != Sides.Own).ThenBy(Sides.SideOf)];
        if (Language.Rtl) Array.Reverse(players);
        const float wide = 57, high = 37, gap = 12;
        // Below the flag of a person stands his name, as long as few play.
        string?[] names = [.. players.Select(p => players.Length > 4 ? null : Persons.Of(p)?.Caps())];
        float between = names.Any(n => n != null) ? Math.Max(34, names.Max(n => n == null ? 0 : Look.Wide(n, 30, Look.Title)) - wide + 40) : 34;
        float all = players.Length * (wide + gap) - gap + players.Zip(players.Skip(1)).Count(p => Sides.SideOf(p.First) != Sides.SideOf(p.Second)) * between, x = at.X - all / 2;
        for (int n = 0; n < players.Length; n++)
        {
            if (n > 0 && Sides.SideOf(players[n]) != Sides.SideOf(players[n - 1])) x += between;
            Flag(Sides.NationOf(players[n])!, new Rect2(x, at.Y - high / 2, wide, high), strength);
            DrawRect(new Rect2(x, at.Y + high / 2 + 7, wide, 5), new Color(Sides.Colour(Sides.SideOf(players[n])), strength)); // so that one knows them in the pictures
            if (names[n] is { } called) Put(new Vector2(x + wide / 2, at.Y + high / 2 + 46), called, 30, new Color(Menu.Ink, strength), Look.Title);
            x += wide + gap;
        }
    }

    // With a thin edge, or the dark ones have no end on the black.
    private void Flag(Nation nation, Rect2 at, float strength)
    {
        DrawTextureRect(nation.Flag, at, false, new Color(1, 1, 1, strength));
        DrawRect(at, new Color(1, 1, 1, 0.35f * strength), false, 1.5f);
    }

    private void Speak(Commander who, Line line, float strength)
    {
        string text = Shown(T(line.Text));
        float low = Size.Y - Math.Max(Bar, 60) - 34;
        int size = Menu.Letters(text, 30, Size.X * 0.8f, Look.Strong);
        Put(new Vector2(Size.X / 2, low), text, size, new Color(Menu.Ink, strength), Look.Strong, true);
        Put(new Vector2(Size.X / 2, low - size - 12), Shown(T(who.Name)), 21, new Color(Menu.Gold, strength), Look.Title, true);
    }

    private void Result(float strength)
    {
        ReplayResult result = _show.Head.Result;
        float middle = Size.X / 2, at = Size.Y / 2;
        if (result == ReplayResult.Left)
        {
            string name = Names.Name.Caps();
            Put(new Vector2(middle, at + 22), name, Menu.Letters(name, 64, Size.X * 0.8f, Wide), new Color(Menu.Ink, strength), Wide, true);
            Put(new Vector2(middle, at + (Language.Rtl ? 104 : 82)), Shown(Menu.Facts(T("Not finished"), Look.Minutes(_show.Tape.Ticks))), 32, new Color(Menu.Ink, strength), Look.Strong, true);
            return;
        }
        bool won = result == ReplayResult.Won;
        string word = Shown(won ? T("Victory") : T("Defeat")).Caps();
        DrawRect(new Rect2(0, Bar, Size.X, Size.Y - 2 * Bar), new Color(0, 0, 0, 0.30f * strength));
        Put(new Vector2(middle, at + 26), word, 148, new Color(won ? Menu.Gold : new Color("ff8a75"), strength), Wide, true);
        // Who won, with his flag, and how long it took.
        int side = work.Script!.Winner >= 0 ? work.Script.Winner : won ? Sides.Own : Enumerable.Range(0, Sides.Count).First(s => s != Sides.Own);
        string who = Shown(Menu.Facts(T($"Winner: {Sides.FullName(side)}"), Look.Minutes(_show.Tape.Ticks)));
        Nation? nation = Sides.NationsOf(side).FirstOrDefault();
        float wide = Look.Wide(who, 32, Look.Strong), left = middle - (wide + (nation == null ? 0 : 72)) / 2, low = at + (Language.Rtl ? 118 : 92);
        if (nation != null) Flag(nation, new Rect2(Language.Rtl ? left + wide + 18 : left, low - 27, 54, 35), strength);
        Put(new Vector2(left + (nation == null || Language.Rtl ? 0 : 72) + wide / 2, low), who, 32, new Color(Menu.Ink, strength), Look.Strong, true);
    }

    private void Put(Vector2 at, string text, int size, Color colour, Font font, bool shade = false)
    {
        Vector2 left = at with { X = at.X - font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X / 2 };
        if (shade) DrawStringOutline(font, left, text, HorizontalAlignment.Left, -1, size, size / 5, new Color(0, 0, 0, 0.35f * colour.A));
        DrawString(font, left, text, HorizontalAlignment.Left, -1, size, colour);
    }
}
