using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The power as an upright bar at the side of the small map, one instrument with it: how much is made (the mark), how much of it is used (the light), and pale what
/// the building at the mouse or in work will change. A shader paints it, so it moves in every picture and costs only a few numbers. docs/power-bar.md
/// </summary>
public sealed partial class PowerBar(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.1;
    /// <summary>The housing, the point outside of it, and all of it: as in power_bar.gdshader.</summary>
    private const float House = 21, Point = 7, Whole = Point + House + 1;
    /// <summary>What it takes of the frame of the small map, with the rim of the map.</summary>
    public const float Room = 26;
    private const float Rim = 4, Lamp = 30;
    private const int Plant = 60; // the largest plant always has room above

    private readonly ShaderMaterial _paint = new() { Shader = GD.Load<Shader>("res://power_bar.gdshader") };
    private readonly ColorRect _bar = new() { MouseFilter = MouseFilterEnum.Ignore };
    private float _made, _used, _madeThen, _usedThen, _gone, _madeWork, _usedWork, _near, _low, _dark, _scale = 100;
    private bool _begun;

    /// <summary>Whether there is a bar: in every match with bases that one plays.</summary>
    public static bool In(Battle battle) => battle.Base != null && battle.Replay == null && !battle.OnlyWatches;

    /// <summary>Where it stands: its glass is as high as the small map, its lamp is above it, beside the clock.</summary>
    public Rect2 Box
    {
        get
        {
            Rect2 map = Hud.MapRoom;
            return new Rect2(Language.Rtl ? map.End.X + Rim : map.Position.X - Rim - House, map.Position.Y - Lamp, House, map.Size.Y + Lamp + Rim);
        }
    }

    /// <summary>The same with the point outside of it.</summary>
    public Rect2 Reach => Box is var box ? new Rect2(box.Position.X - (Language.Rtl ? 1 : Point), box.Position.Y, Whole, box.Size.Y) : default;

    public override void _Ready()
    {
        base._Ready();
        (_bar.Material, _bar.Visible) = (_paint, false);
        AddChild(_bar);
    }

    /// <summary>What the bar shows now: made, used, and both with what comes.</summary>
    public (int Made, int Used, int MadeThen, int UsedThen) Shown { get; private set; }

    private static readonly int[] _steps = [100, 150, 200, 250, 300, 400, 500, 600, 800, 1000, 1200, 1600, 2000, 2500, 3000, 4000, 5000, 6000, 8000, 10000, 12000];

    public override void _Process(double delta)
    {
        base._Process(delta);
        using Spent.Block _ = Spent.Of(Spent.Part.Panels);
        using Spent.Panel longest = Spent.OfPanel(this);
        Move(delta);
    }

    /// <summary>Where the light ends at least when there is too little: clearly above the mark of what is made, and never above the glass. It once was, and then every picture ended in an error as long as the power was low.</summary>
    internal static float Least(float low, float made, float glass) => Math.Min(1, low * (made + 28 / glass));

    /// <summary>For the self-test.</summary>
    internal bool IsSeen => _bar.IsVisibleInTree();

    /// <summary>One picture further.</summary>
    internal void Move(double delta)
    {
        bool there = In(Battle) && !Battle.HudHidden;
        if (_bar.Visible != there) _bar.Visible = there;
        if (!there) return;
        BaseView own = Battle.Base!;
        int at = Hud.Part<BuildMenu>().At(Hud.Mouse), more = 0, less = 0;
        if (at < 0) at = Battle.Placing;
        bool counted = false;
        foreach (JobView job in own.Jobs) { Count(job.Type); counted |= job.Type == at; }
        int madeWork = own.PowerMade + more, usedWork = own.PowerUsed + less;
        if (counted) (madeWork, usedWork) = (own.PowerMade, own.PowerUsed); // the mouse shows it already
        if (at >= 0 && !counted) Count(at);
        Shown = (own.PowerMade, own.PowerUsed, own.PowerMade + more, own.PowerUsed + less);

        int most = Math.Max(own.PowerMade + own.PowerGone, own.PowerUsed) + Plant;
        float scale = _steps.FirstOrDefault(s => s >= most, most), go = _begun ? 1 - Mathf.Exp(-7 * (float)Math.Min(delta, 0.1)) : 1;
        bool low = own.LowPower, near = !low && own.PowerUsed > 0 && (own.PowerMade - own.PowerUsed) * 8 < own.PowerMade;
        _begun = true;
        To(ref _scale, scale);
        To(ref _made, own.PowerMade); To(ref _used, own.PowerUsed); To(ref _madeThen, Shown.MadeThen); To(ref _usedThen, Shown.UsedThen); To(ref _gone, own.PowerGone);
        To(ref _madeWork, madeWork); To(ref _usedWork, usedWork); To(ref _near, near ? 1 : 0, 0.01f); To(ref _low, low ? 1 : 0, 0.01f); To(ref _dark, own.DarkFor > 0 ? 1 : 0, 0.01f);
        Rect2 box = Reach;
        if (_bar.Position != box.Position) _bar.Position = box.Position;
        if (_bar.Size != box.Size) _bar.Size = box.Size;
        // However little is missing, one sees it: the light stands clearly above the mark. And however small a building is, one sees what it takes.
        float glass = box.Size.Y - Lamp - 9, least = Least(_low, _made / _scale, glass), used = Math.Clamp(_used / _scale, least, 1), then = Math.Clamp(_usedThen / _scale, least, 1);
        if (_usedThen > _used + 0.5f) then = Math.Min(1, Math.Max(then, used + 5 / glass));
        Tell("size", box.Size); Tell("fine", GetViewport().GetScreenTransform().Scale.X); Tell("turned", Language.Rtl ? 1f : 0f);
        Share("made", _made); Share("made_work", _madeWork); Share("made_then", _madeThen); Share("gone", _gone);
        Tell("used", used); Tell("used_work", Math.Clamp(_usedWork / _scale, least, 1)); Tell("used_then", then);
        Tell("near", _near); Tell("low", _low); Tell("dark", _dark); Tell("back", 1 - Math.Min(1, own.DarkFor / (float)Match.DarkTicks));
        float jump = (float)(Hud.Clock % 2.7) / 0.35f; // one soft spark, and then rest
        Tell("spark", _dark > 0 && jump < 1 ? Mathf.Sin(jump * Mathf.Pi) : 0);
        Tell("beat", 0.5f + 0.5f * Mathf.Sin((float)Hud.Clock * 3.6f));
        Tell("step_", Mark(scale) / _scale);

        // At most eight marks, or they are a pattern and no measure.
        static float Mark(float scale) { float mark = 25; while (scale / mark > 8.01f) mark *= 2; return mark; }
        void Share(string what, float power) => Tell(what, Math.Min(1, power / _scale));
        void Tell(string what, Variant value) => _paint.Tell(what, value);
        void Count(int type) { int power = Battle.Match.World.Types[type].Power; if (power > 0) more += power; else less -= power; }
        void To(ref float now, float goal, float close = 0.05f) => now = Math.Abs(goal - now) < close ? goal : Mathf.Lerp(now, goal, go);
    }

    /// <summary>The one sign for what is slow or stands still without power: over a defence, on its page and on the card of a work.</summary>
    internal static void Starved(Control on, Vector2 at, float radius)
    {
        Disc(on, at, radius, Bad);
        Disc(on, at, radius * 13 / 15, new Color(Dark, 1));
        Icon(on, "ability", at, radius * 1.4f, Bad);
    }

    protected override void Paint(Snapshot now)
    {
        if (!In(Battle)) return;
        Rect2 box = Box;
        Area(box);
        // One rim of steel holds the map, and the housing of the bar is a part of it.
        Rect2 map = Hud.MapRoom;
        DrawRect(map.Grow(Rim / 2), new Color(Dark, 0.95f), false, Rim);
        DrawRect(map.Grow(Rim / 2), Kit.Corner, false, 2);
        Button(box, _ => { }, Hud.Part<ResourcePanel>().OfPower(Battle.Base!));
    }
}
