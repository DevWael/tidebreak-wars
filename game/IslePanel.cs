using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The walking island at a glance, seen from above and turned as on the small map: each part with a ring that is its health, and one line that says
/// when it stops or goes on. A click on a part shows the place; a right click sends the selected units against it.
/// </summary>
public sealed partial class IslePanel(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.05;
    private float Top => Battle.Mission != null ? 78 : 12; // in a mission the goal stands above it
    private const float Wide_ = 372, Head = 46, Picture = 246, Metre = 1;

    /// <summary>Where it ends, or 0 when there is no island.</summary>
    public float Bottom => Battle.Now.Isle is null || Sleeps(Battle.Now.Isle) ? 0 : Top + Head + Picture;
    /// <summary>What the line says, and where the parts are, for the self-test.</summary>
    public string Said { get; private set; } = "";
    public IReadOnlyDictionary<int, Rect2> Keys_ => _keys;
    private readonly Dictionary<int, Rect2> _keys = [];

    /// <summary>In a mission it has sat down for good. Nobody has to shoot at it any more, and it will not stand up.</summary>
    private static bool Sleeps(IsleView isle) => isle is { State: IsleState.Sits, Next: < 0, FellAt: 0, Act: < 3 };

    private static string IconOf(IslePart part) => part switch { IslePart.Gun => "attack", IslePart.Hangar => "plane", IslePart.Yard => "gear", IslePart.Shield => "shield", IslePart.Leg => "legs", _ => "heart" };

    protected override void Paint(Snapshot now)
    {
        _keys.Clear();
        if (now.Isle is not { } isle || Sleeps(isle)) { Said = ""; return; }
        var box = new Rect2(16, Top, Wide_, Bottom - Top);
        Box(this, box);
        Turn(this, box);
        Area(box);
        (string line, string time, Color colour) = Line(isle);
        Said = $"{line} {time}".Trim();
        float x = box.Position.X + 18, right = box.End.X - 18;
        Plain(this, new Vector2(x, box.Position.Y + 34), line, Shrunk(line, 25, right - x - (time == "" ? 0 : 74), Title), colour, font: Title);
        if (time != "") Plain(this, new Vector2(right, box.Position.Y + 34), time, 28, isle.FellAt == 0 && isle.Next < 10 * Tide.TicksPerSecond && Clock % 1 < 0.5 ? Gold : Ink, HorizontalAlignment.Right, Title);

        // The map is never mirrored, so this is not either.
        Vector2 middle = Look.Seen(new Rect2(box.Position.X, box.Position.Y + Head - 8, box.Size.X, Picture)).GetCenter();
        Straight(this);
        Vector2 ahead = isle.Face.Normalized(), side = new(ahead.Y, -ahead.X);
        Vector2 At(float left, float front) => middle + (side * left + ahead * front) * Metre;
        Color rock = new("3d5660"), edge = new(Sides.Colour(isle.Team), 0.95f);
        // Legs first: they come out from under it.
        for (int n = 0; n < 6; n++)
        {
            bool stands = isle.Lost[IslePlan.FirstLeg + n] == 0;
            DrawLine(At(IslePlan.Hips[n].Side / 1000f, IslePlan.Hips[n].Ahead / 1000f), Foot(n), stands ? new Color("5d7782") : new Color("5d7782", 0.25f), stands ? 7 : 3, true);
        }
        Vector2 Foot(int n) => At(IslePlan.Feet[n].Side * 0.88f / 1000f, IslePlan.Feet[n].Ahead * 0.88f / 1000f);
        // Its rock has broken off: the outline has lost a corner.
        Vector2[] rim = [.. Enumerable.Range(0, 48).Select(n => n * Mathf.Tau / 48).Select(a => At(Mathf.Cos(a) * IslePlan.Wide / 1000f * 0.94f, Mathf.Sin(a) * IslePlan.Long / 1000f * (isle.Broke > 0 && Mathf.Sin(a) < -0.45f ? 0.72f : 0.94f)))];
        DrawColoredPolygon(rim, rock);
        DrawPolyline([.. rim, rim[0]], edge, 2.2f, true);
        // The way it goes.
        Vector2 nose = At(0, IslePlan.Long / 1000f + 21);
        if (isle.State is IsleState.Walks or IsleState.Tramples) DrawColoredPolygon([nose, nose - ahead * 13 + side * 10, nose - ahead * 13 - side * 10], new Color(Danger, 0.6f + 0.4f * Mathf.Sin((float)Clock * 4)));
        _aim = ToHit(isle);
        for (int n = 0; n < IslePlan.Parts.Length; n++)
        {
            IslePart kind = IslePlan.Parts[n].Kind;
            Vector2 at = kind == IslePart.Leg ? Foot(n - IslePlan.FirstLeg) : At(IslePlan.Parts[n].Side / 1000f, IslePlan.Parts[n].Ahead / 1000f);
            Part(isle, n, kind, at);
        }
        Turn(this, box);
    }

    private int _aim = -1;

    /// <summary>The one part to hit now: the open heart, or the shield while it kneels and has none, or what is nearly done, or a gun. One thing stands out, so nobody has to choose among fourteen.</summary>
    internal static int ToHit(IsleView isle)
    {
        if (isle.State == IsleState.Sleeps || isle.FellAt != 0) return -1;
        if (isle.Act == 3) return IslePlan.Heart;
        bool down = isle.State is not (IsleState.Walks or IsleState.Tramples);
        int best = -1;
        float least = float.MaxValue;
        for (int n = 0; n < IslePlan.Parts.Length; n++)
        {
            IslePart kind = IslePlan.Parts[n].Kind;
            if (kind == IslePart.Heart || isle.Lost[n] != 0) continue;
            float worth = isle.Health[n] + kind switch { IslePart.Shield => down ? -2 : 1, IslePart.Gun => 0, IslePart.Leg => down ? 0.4f : 0.1f, _ => 0.2f };
            if (worth < least) (least, best) = (worth, n);
        }
        return best;
    }

    private void Part(IsleView isle, int n, IslePart kind, Vector2 at)
    {
        bool heart = kind == IslePart.Heart, gone = isle.Lost[n] != 0 || heart && isle.FellAt != 0, safe = heart && isle.Act < 3;
        float half = heart ? 20 : kind == IslePart.Leg ? 15 : 16.5f;
        if (gone)
        {
            DrawCircle(at, half * 0.72f, new Color(Dark, 0.75f), true, -1, true);
            Icon(this, "cross", at, half * 0.9f, new Color(Quiet, 0.7f));
            return;
        }
        var key = new Rect2(at - Vector2.One * (half + 2), Vector2.One * (half + 2) * 2);
        bool hot = key.HasPoint(Hud.Mouse), chosen = isle.Slots[n] >= 0 && Battle.HoverUnit == isle.Slots[n];
        bool aim = n == _aim;
        float beat = aim ? 0.5f + 0.5f * Mathf.Sin((float)Clock * 6) : 0, health = isle.Health[n], dim = aim || hot || chosen ? 1 : 0.5f;
        if (aim && !heart) half += 2;
        DrawCircle(at, half + (hot || chosen ? 3 : 1.5f) + beat * 3, heart && !safe ? new Color("ff7a4d") : aim ? Gold : new Color(Dark, 0.9f), true, -1, true);
        DrawCircle(at, half, hot || chosen ? Dark.Lerp(Ink, 0.25f) : Dark, true, -1, true);
        // What is left, from the top round. The heart in its rock has none: nothing can hurt it yet.
        if (!safe && (health < 0.99f || aim)) DrawArc(at, half - 2, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * Math.Clamp(health, 0.03f, 1), 32, OfHealth(health), 3.4f, true);
        Icon(this, safe ? "lock" : IconOf(kind), at, half * 1.15f, safe ? new Color(Quiet, 0.5f) : heart ? new Color("ff9d78") : new Color(Ink, dim));
        _keys[n] = key;
        string name = T(Battle.Match.World.Types.Find(IslePlan.Parts[n].Type) is var type ? Battle.Match.World.Types[type].Name : "");
        int slot = isle.Slots[n];
        Button(key, press =>
        {
            if (press.ButtonIndex == MouseButton.Right) Battle.AttackPart(slot);
            else Battle.LookAt(Battle.Raised(isle.SpotOf(n), kind == IslePart.Leg ? 0 : Battle.DeckOfIsle));
        }, new Tip(name, ""));
    }

    private static (string, string, Color) Line(IsleView isle)
    {
        if (isle.FellAt != 0) return (T("IT FALLS"), "", Good);
        if (isle.Act == 3) return (T("ITS HEART IS OPEN"), "", new Color("ff9d78"));
        if (isle.State == IsleState.Tramples || isle.Ashore && isle.State == IsleState.Walks) return (T("IT IS ASHORE"), "", Danger);
        string time = isle.Next > 0 ? Minutes(isle.Next + Tide.TicksPerSecond - 1) : "";
        return isle.State switch
        {
            IsleState.Sleeps => (T("IT WAKES"), time, Quiet),
            IsleState.Sits or IsleState.Shakes or IsleState.Rises or IsleState.Kneels => (T("IT STANDS UP"), time, Gold),
            _ => (T("IT KNEELS DOWN"), time, Good),
        };
    }
}
