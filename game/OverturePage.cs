using Godot;
using TidebreakWars.Commanders;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// What lies over the first seconds: the faces of those one will fight, once and without a frame. Any key, click or button of the
/// controller ends the flight at once, and the match begins.
/// </summary>
public sealed partial class OverturePage(Battle battle) : Control
{
    private readonly (int Player, Nation Nation, Commander Commander)[] _enemies = [.. battle.Match.Setup.Players.Select((p, n) => (n, p))
        .Where(e => battle.Match.World.SideOf(e.n) != battle.Side && Nation.Find(e.p.Country) != null && Commander.Of(e.p.Country!) != null)
        .Select(e => (e.n, Nation.Find(e.p.Country)!, Commander.Of(e.p.Country!)!))];

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (MouseFilter, TextureFilter) = (MouseFilterEnum.Stop, TextureFilterEnum.LinearWithMipmaps);
        battle.Landed += Leave;
    }

    public override void _ExitTree() => battle.Landed -= Leave;
    private void Leave(bool seen) => QueueFree();

    public override void _Process(double delta) => QueueRedraw();

    public override void _Input(InputEvent input)
    {
        if (battle.Paused || !battle.Opening || input is not (InputEventKey { Pressed: true, Echo: false } or InputEventMouseButton { Pressed: true } or InputEventJoypadButton { Pressed: true } or InputEventScreenTouch { Pressed: true })) return;
        GetViewport().SetInputAsHandled();
        battle.EndOverture();
    }

    public override void _Draw()
    {
        if (battle.Flown is not { } flight || _enemies.Length == 0 || Settings.CommanderTalk == CommanderTalk.Off) return;
        double from = flight.Arrives * 0.14, until = flight.Arrives * 1.02;
        int count = _enemies.Length;
        float wide = Math.Min(172, (Size.X - 120) / count - 22), high = wide * 1.16f, x = (Size.X - count * (wide + 22) + 22) / 2;
        for (int n = 0; n < count; n++, x += wide + 22)
        {
            // One after the other, and all go together.
            float age = (float)(battle.Opened - from) - n * 0.16f, strength = Math.Clamp(age / 0.35f, 0, 1) * Math.Clamp((float)(until - battle.Opened) / 0.45f, 0, 1);
            if (strength <= 0) continue;
            float rise = 18 * (1 - Mathf.SmoothStep(0, 0.45f, age));
            (int player, Nation nation, Commander commander) = _enemies[Language.Rtl ? count - 1 - n : n];
            var box = new Rect2(x, Size.Y - high - 74 + rise, wide, high);
            Color colour = Sides.ColourOf(player);
            DrawRect(box.Grow(3), new Color(0, 0, 0, 0.5f * strength));
            CommanderFace.Draw(this, nation, box, strength, look: new(FaceMood.Calm, Mathf.SmoothStep(0.3f, 1, age), false));
            DrawRect(box.Grow(2), new Color(colour, strength), false, 3);
            string name = T(commander.Name);
            int letters = Menu.Letters(name, 24, wide + 16, Title);
            Plain(this, new Vector2(box.GetCenter().X, box.End.Y + 31), name, letters, new Color(0, 0, 0, 0.8f * strength), HorizontalAlignment.Center, Title);
            Plain(this, new Vector2(box.GetCenter().X, box.End.Y + 29), name, letters, new Color(colour.Lightened(0.45f), strength), HorizontalAlignment.Center, Title);
        }
    }
}
