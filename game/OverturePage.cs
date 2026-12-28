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
        battle.HurryScene();
    }

    public override void _Draw()
    {
        if (battle.Flown is not { } flight || _enemies.Length == 0 || Settings.CommanderTalk == CommanderTalk.Off) return;
        double from = flight.Arrives * 0.14, until = flight.Arrives * 1.02;
        int count = _enemies.Length;
        float wide = count == 1 ? 250 : Math.Min(196, (Size.X * 0.86f) / count - 22), high = wide * 1.16f, edge = Size.X * 0.055f;
        for (int n = 0; n < count; n++)
        {
            // From the side and with some weight, one after the other. All leave together, the way they came.
            float age = (float)(battle.Opened - from) - n * 0.13f, goes = Math.Clamp((float)(until - battle.Opened) / 0.3f, 0, 1), strength = Math.Clamp(age / 0.2f, 0, 1) * goes;
            if (strength <= 0) continue;
            float part = Math.Clamp(age / 0.5f, 0, 1) - 1, comes = 1 + 2.4f * part * part * part + 1.4f * part * part, x = edge + n * (wide + 22) - (1 - comes) * (edge + wide) - (1 - goes) * 60;
            (int player, Nation nation, Commander commander) = _enemies[n];
            var box = new Rect2(Language.Rtl ? Size.X - x - wide : x, Size.Y - high - (count == 1 ? 70 : 96), wide, high);
            Color colour = Sides.ColourOf(player), ink = new(colour.Lightened(0.45f), strength);
            DrawRect(box.Grow(4), new Color(0, 0, 0, 0.5f * strength));
            CommanderFace.Draw(this, nation, box, strength, look: new(FaceMood.Calm, Mathf.SmoothStep(0.3f, 1, age), false));
            DrawRect(box.Grow(2), new Color(colour, strength), false, 4);
            string name = Sides.PersonOf(player) ?? T(commander.Name); // a friend has his own name
            // One stands alone with his flag and his name beside him, several have them below.
            float tall = count == 1 ? 46 : 22, flag = tall * nation.Flag.GetWidth() / nation.Flag.GetHeight();
            int letters = count == 1 ? Menu.Letters(name, 46, Size.X * 0.4f, Title) : Menu.Letters(name, 24, wide - flag - 6, Title);
            float words = Wide(name, letters, Title), start = count == 1 ? wide + 24 : (wide - flag - 8 - words) / 2;
            var cloth = new Vector2(count == 1 ? start : start, count == 1 ? high - 104 : high + 10);
            var text = new Vector2(count == 1 ? start : start + flag + 8, count == 1 ? high - 8 : high + 30);
            float Across(float left, float size) => Language.Rtl ? box.End.X - left - size : box.Position.X + left;
            DrawTextureRect(nation.Flag, new Rect2(Across(cloth.X, flag), box.Position.Y + cloth.Y, flag, tall), false, new Color(1, 1, 1, strength));
            var line = new Vector2(Across(text.X, words), box.Position.Y + text.Y);
            Plain(this, line + new Vector2(0, 3), name, letters, new Color(0, 0, 0, 0.8f * strength), HorizontalAlignment.Left, Title);
            Plain(this, line, name, letters, ink, HorizontalAlignment.Left, Title);
        }
    }
}
