using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Record;

namespace TidebreakWars.Game;

/// <param name="over">The screen, for what he says.</param>
/// <summary>The commander of a side in the panel of his country on the loading screen, with the name at the foot. A rival speaks out of it, above the panel.</summary>
public sealed partial class CommanderPoster(Nation nation, Commander commander, Control over) : Control
{
    public const float Ratio = 0.8f;
    private const float Foot = 40;
    private float _voice;
    private RevengeStamp? _stamp;
    private SpeechBubble? _bubble;

    /// <summary>The matches between him and the player, or null when there is nothing to say about them.</summary>
    public Rivalry? Rivalry { get; init; }
    /// <summary>What he says about them.</summary>
    public string Says { get; init; } = "";

    /// <summary>The name as it was drawn, for the self-test.</summary>
    public string Shown { get; private set; } = "";

    public override void _Ready()
    {
        (MouseFilter, TextureFilter, ZIndex) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, 1);
        if (Rivalry?.WantsRevenge == true) AddChild(_stamp = new RevengeStamp());
        if (Says == "") return;
        Callable.From(() => { if (IsInsideTree()) over.AddChild(_bubble); }).CallDeferred(); // its words stand outside of the panel, so they do not belong to it
        _bubble = new SpeechBubble();
        _bubble.Say(Says);
        _voice = 0.7f + Says.Length * 0.035f;
    }

    public override void _Process(double delta)
    {
        _voice = Math.Max(0, _voice - (float)delta);
        _stamp?.Place(Size, Size.Y / 414);
        if (_bubble?.IsInsideTree() == true) _bubble.Above(GlobalPosition, Size, (FaceMap.Of(nation.Id)?.Eyes.X ?? 0.5f) * Size.X, Language.Rtl);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var box = new Rect2(Vector2.Zero, Size);
        CommanderFace.Draw(this, nation, box, look: new(Rivalry?.Last is { Won: false } ? FaceMood.Content : FaceMood.Calm, 1, _voice > 0));
        if (Rivalry != null) { Look.Turn(this); RivalScore.Draw(this, new Vector2(Size.X, 0), Size.Y / 414, Rivalry); Look.Straight(this); }
        // The name on a dark foot.
        DrawRect(new Rect2(0, Size.Y - Foot, Size.X, Foot), new Color(Kit.Ground, 0.86f));
        DrawRect(box, Look.Brass, false, 2);
        Shown = T(commander.Name);
        Look.Plain(this, new Vector2(Size.X / 2, Size.Y - 12), Shown, Menu.Letters(Shown, Kit.Text, Size.X - 16, Look.Strong, true), Kit.Rest, HorizontalAlignment.Center, Look.Strong);
    }
}
