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
    /// <summary>The steel for it, and by how much the panel is wider for it.</summary>
    public const float Wide = 24, Wider = 10, Out = 6, Middle = 15.5f;
    private const int Plant = 60; // the largest plant always has room above

    // DRAFTS
    public static int Form = int.TryParse(OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--power-form="))?[13..], out int form) ? form : 1; // no text

    private readonly ShaderMaterial _paint = new() { Shader = GD.Load<Shader>("res://power_bar.gdshader") };
    private readonly ColorRect _bar = new() { MouseFilter = MouseFilterEnum.Ignore };
    private float _made, _used, _madeThen, _usedThen, _gone, _pale, _near, _low, _dark, _scale = 100;
    private bool _begun;

    /// <summary>Whether there is a bar: in every match with bases that one plays.</summary>
    public static bool In(Battle battle) => battle.Base != null && battle.Replay == null;

    /// <summary>Where it stands. It has one length on every page, so that the eye learns it.</summary>
    public Rect2 Box
    {
        get
        {
            Rect2 frame = Hud.MapFrame, money = Hud.Part<ResourcePanel>().Frame;
            float x = Language.Rtl ? frame.End.X + Out - Wide : frame.Position.X - Out, top = Form == 1 ? money.Position.Y + 6 : 8, foot = Form == 2 ? frame.End.Y - 4 : Foot - 10;
            return new Rect2(x, top, Wide, foot - top);
        }
    }

    /// <summary>The steel goes at least so far: down to the second row of cards.</summary>
    public float Foot => Form == 2 ? 0 : Math.Min(Size.Y, Hud.Part<ResourcePanel>().Frame.End.Y + 380);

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
        bool there = In(Battle) && !Battle.HudHidden;
        if (_bar.Visible != there) _bar.Visible = there;
        if (!there) return;
        BaseView own = Battle.Base!;
        int at = Hud.Part<BuildMenu>().At(Hud.Mouse), more = 0, less = 0;
        if (at < 0) at = Battle.Placing;
        bool counted = false;
        foreach (JobView job in own.Jobs) { Count(job.Type); counted |= job.Type == at; }
        if (at >= 0 && !counted) Count(at);
        Shown = (own.PowerMade, own.PowerUsed, own.PowerMade + more, own.PowerUsed + less);

        int most = Math.Max(own.PowerMade + own.PowerGone, own.PowerUsed) + Plant;
        float scale = _steps.FirstOrDefault(s => s >= most, most), go = _begun ? 1 - Mathf.Exp(-7 * (float)Math.Min(delta, 0.1)) : 1;
        bool low = own.LowPower, near = !low && own.PowerUsed > 0 && (own.PowerMade - own.PowerUsed) * 8 < own.PowerMade;
        _begun = true;
        To(ref _scale, scale);
        To(ref _made, own.PowerMade); To(ref _used, own.PowerUsed); To(ref _madeThen, Shown.MadeThen); To(ref _usedThen, Shown.UsedThen); To(ref _gone, own.PowerGone);
        To(ref _pale, at >= 0 ? 0.95f : 0.5f, 0.01f); To(ref _near, near ? 1 : 0, 0.01f); To(ref _low, low ? 1 : 0, 0.01f); To(ref _dark, own.DarkFor > 0 ? 1 : 0, 0.01f);
        Rect2 box = Box;
        if (_bar.Position != box.Position) _bar.Position = box.Position;
        if (_bar.Size != box.Size) _bar.Size = box.Size;
        _paint.Tell("size", box.Size); _paint.Tell("form", Form); _paint.Tell("fine", GetViewport().GetScreenTransform().Scale.X); _paint.Tell("turned", Language.Rtl ? 1f : 0f);
        _paint.Tell("made", _made / _scale); _paint.Tell("used", Math.Min(1, _used / _scale)); _paint.Tell("made_then", _madeThen / _scale); _paint.Tell("used_then", Math.Min(1, _usedThen / _scale)); _paint.Tell("gone", _gone / _scale);
        _paint.Tell("pale", _pale); _paint.Tell("near", _near); _paint.Tell("low", _low); _paint.Tell("dark", _dark); _paint.Tell("back", 1 - Math.Min(1, own.DarkFor / (float)Match.DarkTicks)); _paint.Tell("beat", 0.5f + 0.5f * Mathf.Sin((float)Hud.Clock * 3.6f));
        _paint.Tell("step_", (scale <= 200 ? 25 : scale <= 600 ? 50 : scale <= 1600 ? 200 : 800) / _scale);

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
        if (Form != 2) Icon(this, "ability", new Vector2(Language.Rtl ? box.Position.X + Wide - Middle : box.Position.X + Middle, box.Position.Y + 6), 14, Battle.Base!.LowPower ? Bad : Quiet);
        Button(box, _ => { }, Hud.Part<ResourcePanel>().OfPower(Battle.Base!));
    }
}
