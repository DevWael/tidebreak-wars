using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Time of the match, standing still, slower and faster.</summary>
public sealed partial class MatchControls(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.1;
    private const int Side = 34;
    public const int High = Side + 8;

    public Rect2 FreezeBox { get; private set; }

    protected override void Paint(Snapshot now)
    {
        Rect2 map = Hud.MapRoom;
        var box = new Rect2(map.Position.X, map.Position.Y - High, map.Size.X, High);
        Area(box);
        Plain(this, box.Position + new Vector2(4, 29), Minutes(now.Tick), Kit.Text, Ink, font: Title);
        float x = box.End.X - Side;
        // More is where a line goes to: at the right, and at the left where people read from the right, as in the bar of a replay.
        Step(ref x, faster: !Language.Rtl);
        x -= 46;
        Plain(this, new Vector2(x + Side + 25, box.Position.Y + 28), $"×{Battle.Speed:0.##}", Kit.Small, Battle.Speed == 1 ? Ink : Sea, HorizontalAlignment.Center, Strong);
        Step(ref x, faster: Language.Rtl);
        x -= 6;
        FreezeBox = new Rect2(x, box.Position.Y + 4, Side, Side);
        Key(ref x, Battle.Frozen ? "play" : "pause", Act.Freeze, !Battle.IsGuestOfAll);

        void Step(ref float x, bool faster)
        {
            if (faster) Key(ref x, "plus", Act.Faster, Battle.SpeedStep < Battle.Speeds.Length - 1 && !Battle.IsGuestOfAll); // no text
            else Key(ref x, "minus", Act.Slower, Battle.SpeedStep > 0 && !Battle.IsGuestOfAll); // no text
        }

        void Key(ref float x, string icon, Act act, bool works)
        {
            var key = new Rect2(x, box.Position.Y + 4, Side, Side);
            bool lit = icon == "play";
            if (lit || Hovers(key)) KeyBox(this, key, Hovers(key), lit, works); // at rest only the signs
            Icon(this, icon, key.GetCenter(), 20, new Color(Ink, works ? 1 : 0.3f));
            Button(key, _ => { if (works) Battle.Do(act); }, new Tip(Keys.Of(act).Name, "", act));
            x -= Side + 5;
        }
    }
}
