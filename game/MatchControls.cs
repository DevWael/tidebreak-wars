using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Time of the match, standing still, slower and faster.</summary>
public sealed partial class MatchControls(Hud hud) : HudPart(hud)
{
    private const int Side = 34;
    public const int High = Side + 10;

    public Rect2 FreezeBox { get; private set; }

    protected override void Paint(Snapshot now)
    {
        Rect2 map = Hud.MapBox;
        var box = new Rect2(map.Position.X - 5, map.Position.Y - 5 - High, map.Size.X + 10, High);
        Box(this, box);
        Area(box);
        Plain(this, box.Position + new Vector2(14, 29), Minutes(now.Tick), 23, Ink, font: Title);
        float x = box.End.X - 5 - Side;
        Key(ref x, "faster", () => Battle.ChangeSpeed(1), Battle.SpeedStep < Battle.Speeds.Length - 1);
        x -= 46;
        Plain(this, new Vector2(x + Side + 25, box.Position.Y + 28), $"{Battle.Speed:0.##}x", 19, Battle.Speed == 1 ? Ink : Gold, HorizontalAlignment.Center, Strong);
        Key(ref x, "slower", () => Battle.ChangeSpeed(-1), Battle.SpeedStep > 0);
        x -= 6;
        FreezeBox = new Rect2(x, box.Position.Y + 5, Side, Side);
        Key(ref x, Battle.Frozen ? "play" : "pause", Battle.Freeze, true);

        void Key(ref float x, string icon, Action press, bool works)
        {
            var key = new Rect2(x, box.Position.Y + 5, Side, Side);
            bool lit = icon == "play";
            Part(this, key, lit ? Gold : new Color(1, 1, 1, Hovers(key) && works ? 0.18f : 0.07f), new Color(Line, 0.4f));
            Icon(this, icon, key.GetCenter(), 18, lit ? Dark : new Color(Ink, works ? 1 : 0.3f));
            Button(key, _ => { if (works) press(); });
            x -= Side + 5;
        }
    }
}
