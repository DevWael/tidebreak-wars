using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A wave of which nothing is left. Left: how many seconds of its moment are still to come.</summary>
public sealed record WaveJoy(int Wave, int Reward, bool Great, bool Last)
{
    public double Lasts => Last ? 4.2 : Great ? 3.4 : 2.6;
    public double For { get; set; }
    public double Left => Lasts - For;
}

// A beaten wave has a moment of its own: everybody who stands idle raises his arms, and after a great one the ships sound their horns.
public partial class Battle
{
    /// <summary>The wave that was beaten just now, or null.</summary>
    public WaveJoy? Joy { get; private set; }
    private int _horns;

    private const int Few = 3;
    private int _next;

    /// <summary>The last ones of a wave, also behind the clouds: one hidden boat shall not keep everybody waiting.</summary>
    internal IEnumerable<int> LastOfWave => Now.Wave is { Fights: true, Left: > 0 and <= Few } && Replay == null ? Enumerable.Range(0, Now.Count).Where(i => Now.Alive[i] && Now.Within[i] < 0 && Match.IsRaider(Now.Player[i])) : [];

    /// <summary>Looks at one of them after the other.</summary>
    internal void LookAtTheLast()
    {
        int[] last = [.. LastOfWave];
        if (last.Length > 0) { Vector3 at = Now.Place[last[_next++ % last.Length]]; LookAt(new Vector2(at.X, at.Z)); }
    }

    private void Rejoice(int wave)
    {
        Joy = new WaveJoy(wave, Match.UnlimitedMoney ? 0 : Match.RewardForWave(wave), Match.IsGreat(wave), wave == Survival.Goal);
        _horns = Joy.Last ? 3 : Joy.Great ? 1 : 0;
        if (Joy.Last) _sounds.Voices.Announce("victory");
    }

    /// <summary>Once for each picture, in the time of the player: at a fast pace it can still be read.</summary>
    private void PassJoy(double delta)
    {
        if (Joy is not { Left: > 0 } joy || Paused) return;
        joy.For += Math.Min(delta, 0.1); // a picture that took long must not swallow it
        if (_horns == 0 || joy.For < (joy.Last ? 3 - _horns : 0) * 1.1 + 0.25) return;
        _horns--;
        _sounds.PlayAt("horn", HomePlace with { Y = WaterLevel + 4 }, Weight.Big); // no text
    }
}

/// <summary>The way to the victory in survival: a part for each of the twenty waves, a taller one for each great one.</summary>
public static class WaveBar
{
    /// <param name="full">How many are beaten. The last one may still be filling.</param>
    public static void Draw(CanvasItem on, Rect2 box, float full, float strength = 1)
    {
        float each = box.Size.X / Survival.Goal;
        for (int n = 0; n < Survival.Goal; n++)
        {
            bool great = Match.IsGreat(n + 1);
            float high = great ? box.Size.Y : box.Size.Y * 0.55f, part = Mathf.Clamp(full - n, 0, 1);
            bool back = Language.Now.RightToLeft; // the way runs like the words above it
            var cell = new Rect2(back ? box.End.X - (n + 1) * each + 5 : box.Position.X + n * each, box.End.Y - high, each - 5, high);
            on.DrawRect(cell.Grow(2), new Color(Dark, 0.7f * strength));
            on.DrawRect(cell, new Color(1, 1, 1, 0.20f * strength));
            if (part > 0) on.DrawRect(new Rect2(cell.Position + new Vector2(back ? cell.Size.X * (1 - part) : 0, 0), new Vector2(cell.Size.X * part, high)), new Color(Kit.Changed, strength));
        }
    }
}

/// <summary>The word for it over the field, the twenty parts of the way, and what it brought. It covers nothing that can be clicked.</summary>
public sealed partial class WaveMoment(Hud hud) : HudPart(hud)
{
    protected override double Rests => Battle.Joy is { Left: > 0 } ? 0 : 0.1;

    /// <summary>For the self-test.</summary>
    public string Said { get; private set; } = "";
    internal Rect2 Words { get; private set; }
    internal int Tall { get; private set; }

    protected override void Paint(Snapshot now)
    {
        Said = "";
        if (Battle.Joy is not { Left: > 0 } joy || Battle.HudHidden) return;
        float comes = Mathf.SmoothStep(0, 1, (float)Math.Min(1, joy.For / 0.25)), strength = comes * (float)Math.Min(1, joy.Left / 0.5);
        Said = joy.Last ? T("Victory").Caps() : joy.Great ? T($"GREAT WAVE {joy.Wave} BEATEN") : T($"WAVE {joy.Wave} BEATEN");
        // Between the panels at the left and the small map at the right.
        float room = Size.X - 2 * 470, middle = Size.X / 2, top = Size.Y * 0.19f;
        int tall = joy.Last ? 120 : joy.Great ? 84 : 64;
        while (tall > 36 && Wide(Said, tall, Title) > room) tall--; // in English too: the largest letters leave little room
        float line = top + tall, wide = Math.Min(room, 560);
        Color veil = new(0.01f, 0.03f, 0.05f, 0.55f * strength), clear = new(veil, 0);
        float foot = line + 74, half = room / 2;
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            DrawPolygon([new(middle, top - 10), new(middle + side * half, top - 10), new(middle + side * half, foot), new(middle, foot)], [veil, clear, clear, veil]);
        (Tall, Words) = (tall, new Rect2(middle - Wide(Said, tall, Title) / 2, top, Wide(Said, tall, Title), foot - top));
        float drop = (1 - comes) * -18;
        Plain(this, new Vector2(middle, line - 8 + drop + 4), Said, tall, new Color(0, 0, 0, 0.6f * strength), HorizontalAlignment.Center, Title);
        Plain(this, new Vector2(middle, line - 8 + drop), Said, tall, new Color(Gold, strength), HorizontalAlignment.Center, Title);
        if (joy.Wave <= Survival.Goal) WaveBar.Draw(this, new Rect2(middle - wide / 2, line + 10, wide, 20), joy.Wave - 1 + Mathf.SmoothStep(0.3f, 1.1f, (float)joy.For), strength);
        if (joy.Reward > 0) Plain(this, new Vector2(middle, line + 60), T($"+{joy.Reward:N0} money"), Kit.Title, new Color(Ink, strength), HorizontalAlignment.Center, Strong);
    }
}
