using Godot;

namespace TidebreakWars.Game;

/// <summary>The word over the last scene, where it stands over the table afterwards. Any key, click or button of the controller brings the table at once.</summary>
public sealed partial class FinalePage(Battle battle) : Control
{
    private const double Deaf = 1.2; // seconds: whoever was still giving orders does not want to miss it
    private readonly string _reason = ResultScreen.Reason(battle);

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
    }

    public override void _Process(double delta) => QueueRedraw();

    public override void _Input(InputEvent input)
    {
        if (input is not (InputEventKey { Pressed: true, Echo: false } or InputEventMouseButton { Pressed: true } or InputEventJoypadButton { Pressed: true } or InputEventScreenTouch { Pressed: true })) return;
        GetViewport().SetInputAsHandled();
        if (battle.EndedFor > Deaf) battle.HurryFinale();
    }

    public override void _Draw()
    {
        float since = (float)battle.GloryFor - 0.9f;
        if (since <= 0) return;
        float wide = Math.Min(ResultScreen.WideTable, Size.X), grows = 1.12f - 0.12f * Mathf.SmoothStep(0, 0.5f, since);
        var box = new Rect2((Size.X - wide) / 2, ResultScreen.Above, wide, Headline.High(Menu.Tight));
        // It lands with a little weight for who has won, and is just there for who has not.
        if (battle.HasWon) DrawSetTransform(box.GetCenter() * (1 - grows), 0, new Vector2(grows, grows));
        Headline.Write(this, box, battle.HasWon, _reason, Mathf.SmoothStep(0, battle.HasWon ? 0.35f : 1.4f, since));
    }
}
