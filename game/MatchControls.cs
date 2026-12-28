using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Time of the match, standing still, slower and faster.</summary>
public sealed partial class MatchControls(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.1;
    private const int Side = 34;
    public const int High = Side + 10;

    public Rect2 FreezeBox { get; private set; }

    protected override void Paint(Snapshot now)
    {
        Rect2 map = Hud.MapRoom;
        var box = new Rect2(map.Position.X - 5, map.Position.Y - 5 - High, map.Size.X + 10, High);
        Area(box);
        Plain(this, box.Position + new Vector2(14, 29), Minutes(now.Tick), 23, Ink, font: Title);
        float x = box.End.X - 5 - Side;
        Key(ref x, "plus", Act.Faster, Battle.SpeedStep < Battle.Speeds.Length - 1);
        x -= 46;
        Plain(this, new Vector2(x + Side + 25, box.Position.Y + 28), $"{Battle.Speed:0.##}x", 19, Battle.Speed == 1 ? Ink : Gold, HorizontalAlignment.Center, Strong);
        Key(ref x, "minus", Act.Slower, Battle.SpeedStep > 0);
        x -= 6;
        FreezeBox = new Rect2(x, box.Position.Y + 5, Side, Side);
        Key(ref x, Battle.Frozen ? "play" : "pause", Act.Freeze, true);

        void Key(ref float x, string icon, Act act, bool works)
        {
            var key = new Rect2(x, box.Position.Y + 5, Side, Side);
            bool lit = icon == "play";
            KeyBox(this, key, Hovers(key), lit, works);
            Icon(this, icon, key.GetCenter(), 18, lit ? Dark : new Color(Ink, works ? 1 : 0.3f));
            Button(key, _ => { if (works) Battle.Do(act); }, new Tip(Keys.Of(act).Name, "", act));
            x -= Side + 5;
        }
    }
}
