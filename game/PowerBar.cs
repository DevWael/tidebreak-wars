using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The power as an upright bar at the edge of the build menu: how much is made (the mark), how much of it is used (the light), and pale what the building
/// at the mouse or in work will change. A shader paints it, so it moves in every picture and costs only a few numbers. docs/power-bar.md
/// </summary>
public sealed partial class PowerBar(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.1;
    /// <summary>The housing, the point outside of it, and all of it: as in power_bar.gdshader.</summary>
    private const float House = 21, Point = 7, Whole = Point + House + 1;
    /// <summary>By how much the panel is wider for it. The housing stands out over its edge a little; at the edge of the screen it cannot.</summary>
    public static float Wider => Language.Rtl ? Most : 10;
    public const float Most = 14;
    private const int Plant = 60; // the largest plant always has room above

    private readonly ShaderMaterial _paint = new() { Shader = GD.Load<Shader>("res://power_bar.gdshader") };
    private readonly ColorRect _bar = new() { MouseFilter = MouseFilterEnum.Ignore };
    private float _made, _used, _madeThen, _usedThen, _gone, _madeWork, _usedWork, _near, _low, _dark, _scale = 100;
    private bool _begun;

    /// <summary>Whether there is a bar: in every match with bases that one plays.</summary>
    public static bool In(Battle battle) => battle.Base != null && battle.Replay == null;

    /// <summary>Where it stands: from the money down to the second row of cards. It has one length on every page, so that the eye learns it.</summary>
    public Rect2 Box
    {
        get
        {
            Rect2 cards = Hud.Part<ResourcePanel>().Frame;
            float top = cards.Position.Y + 2;
            return new Rect2(Language.Rtl ? cards.End.X - 7 : cards.Position.X + 7 - House, top, House, Foot - 6 - top);
        }
    }

    /// <summary>The same with the point outside of it.</summary>
    public Rect2 Reach => Box is var box ? new Rect2(box.Position.X - (Language.Rtl ? 1 : Point), box.Position.Y, Whole, box.Size.Y) : default;

    /// <summary>The steel goes at least so far.</summary>
    public float Foot => Math.Min(Size.Y, Hud.Part<ResourcePanel>().Frame.End.Y + 380);

    public override void _Ready()
    {
        base._Ready();
        (_bar.Material, _bar.Visible) = (_paint, false);
        AddChild(_bar);
    }

    /// <summary>What the bar shows now: made, used, and both with what comes.</summary>
    public (int Made, int Used, int MadeThen, int UsedThen) Shown { get; private set; }

    private static readonly int[] _steps = [100, 150, 200, 300, 400, 600, 800, 1200, 1600, 2400, 3200, 4800, 6400, 9600, 12800];

    public override void _Process(double delta)
    {
        base._Process(delta);
        using Spent.Block _ = Spent.Of(Spent.Part.Panels);
        using Spent.Panel longest = Spent.OfPanel(this);
        Move(delta);
    }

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
        // However little is missing, one sees it: the light stands clearly above the mark.
        float least = _low * (_made / _scale + 32 / box.Size.Y);
        Tell("size", box.Size); Tell("fine", GetViewport().GetScreenTransform().Scale.X); Tell("turned", Language.Rtl ? 1f : 0f);
        Share("made", _made); Share("made_work", _madeWork); Share("made_then", _madeThen); Share("gone", _gone);
        Tell("used", Math.Clamp(_used / _scale, least, 1)); Tell("used_work", Math.Clamp(_usedWork / _scale, least, 1)); Tell("used_then", Math.Clamp(_usedThen / _scale, least, 1));
        Tell("near", _near); Tell("low", _low); Tell("dark", _dark); Tell("back", 1 - Math.Min(1, own.DarkFor / (float)Match.DarkTicks));
        float jump = (float)(Hud.Clock % 2.7) / 0.35f; // one soft spark, and then rest
        Tell("spark", _dark > 0 && jump < 1 ? Mathf.Sin(jump * Mathf.Pi) : 0);
        Tell("beat", 0.5f + 0.5f * Mathf.Sin((float)Hud.Clock * 3.6f));
        Tell("step_", (scale <= 200 ? 25 : scale <= 600 ? 50 : scale <= 1600 ? 200 : 800) / _scale);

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
        Button(box, _ => { }, Hud.Part<ResourcePanel>().OfPower(Battle.Base!));
    }
}
