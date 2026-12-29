using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Record;

namespace TidebreakWars.Game;

/// <summary>The commander of the enemy as large as a poster, with the name at its foot. It stands on the upper corner of the card it belongs to.</summary>
public sealed partial class CommanderPoster(Nation nation, Commander commander, Color colour, Control card) : Control
{
    private const float Ratio = 0.8f, Most = 460, Gap = 14, Plate = 74;
    private float _seen, _voice;
    private RevengeStamp? _stamp;
    private readonly SpeechBubble _bubble = new();

    /// <summary>The matches between him and the player, or null when there is nothing to say about them.</summary>
    public Rivalry? Rivalry { get; init; }
    /// <summary>What he says about them.</summary>
    public string Says { get; init; } = "";

    /// <summary>The name as it was drawn, for the self-test.</summary>
    public string Shown { get; private set; } = "";

    /// <summary>The words above the name as they were drawn, for the self-test.</summary>
    public string Titled { get; private set; } = "";

    /// <summary>What stands above the name. Many languages have a word of their own for a woman.</summary>
    public static string Title(Commander commander) => commander.Woman ? T("Enemy commander", "woman") : T("Enemy commander");

    public override void _Ready()
    {
        (MouseFilter, TextureFilter, TopLevel) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, true);
        if (Rivalry?.WantsRevenge == true) AddChild(_stamp = new RevengeStamp());
        AddChild(_bubble);
        _bubble.Say(Says);
        _voice = Says == "" ? 0 : 0.7f + Says.Length * 0.035f;
    }

    public override void _Process(double delta)
    {
        _seen = Math.Min(1, _seen + (float)delta * 3);
        Rect2 under = card.GetGlobalRect();
        float high = Math.Min(Most, under.Position.Y - Gap - 24), wide = high * Ratio;
        Visible = high > 120;
        Size = new Vector2(wide, high);
        GlobalPosition = new Vector2(Language.Rtl ? under.Position.X : under.End.X - wide, under.Position.Y - Gap - high);
        _voice = Math.Max(0, _voice - (float)delta);
        _stamp?.Place(Size, high / 414);
        float mouth = (FaceMap.Of(nation.Id)?.Chin ?? 0.55f) - 0.07f, eyes = FaceMap.Of(nation.Id)?.Eyes.X ?? 0.5f;
        _bubble.Beside(new Vector2(wide * eyes, high * mouth), Language.Rtl ? wide : 0, 520, Visible && Says != "");
        QueueRedraw();
    }

    public override void _Draw()
    {
        var box = new Rect2(Vector2.Zero, Size);
        DrawRect(box.Grow(5), new Color(0.02f, 0.05f, 0.08f, 0.75f * _seen));
        CommanderFace.Draw(this, nation, box, _seen, look: new(Rivalry?.Last is { Won: false } ? FaceMood.Content : FaceMood.Calm, 1, _voice > 0));
        if (Rivalry != null) { Look.Turn(this); RivalScore.Draw(this, new Vector2(Size.X - 2, 2), Size.Y / 414, Rivalry); Look.Straight(this); }
        // The name on a dark foot.
        float top = box.End.Y - Plate * 1.6f;
        Color none = new(0.02f, 0.05f, 0.08f, 0), dark = new(0.02f, 0.05f, 0.08f, 0.92f * _seen);
        DrawPolygon([new(2, top), new(Size.X - 2, top), new(Size.X - 2, top + Plate * 0.7f), new(2, top + Plate * 0.7f)], [none, none, dark, dark]);
        DrawRect(new Rect2(2, top + Plate * 0.7f, Size.X - 4, box.End.Y - 2 - top - Plate * 0.7f), dark);
        DrawRect(new Rect2(2, box.End.Y - 6, Size.X - 4, 4), new Color(colour, _seen));
        string name = T(commander.Name), title = Title(commander).Caps();
        Look.Plain(this, new Vector2(Size.X / 2, box.End.Y - 52), title, Menu.Letters(title, 18, Size.X - 24, Look.Title), new Color(colour, _seen), HorizontalAlignment.Center, Look.Title);
        Look.Plain(this, new Vector2(Size.X / 2, box.End.Y - 19), name.Caps(), Menu.Letters(name.Caps(), 31, Size.X - 24, Look.Title), new Color(Look.Ink, _seen), HorizontalAlignment.Center, Look.Title);
        (Shown, Titled) = (name, title);
    }
}
