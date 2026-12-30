using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Commanders;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Whoever leads the enemies in the last battle of a war has lost his main building.</summary>
/// <param name="Reach">Of the building, in m.</param>
public sealed record Downfall(int Player, Vector3 Place, float Reach)
{
    public const double Lasts = 5;
    /// <summary>Seconds of the player since then.</summary>
    public double For { get; set; }
    public double Left => Lasts - For;
    /// <summary>So many explosions have followed.</summary>
    public int Blasts { get; set; }
}

// The greatest blow of a whole war (docs/whole-war.md) is no line among others: the time nearly stands still, the place goes up in one
// explosion after the other, he says something, and large over the field stands what is still left of his base.
public partial class Battle
{
    /// <summary>What has just fallen, or null.</summary>
    public Downfall? Fell { get; private set; }
    private const int Blasts = 9;
    private const double Dream = 0.28, Dreams = 1.5, Wakes = 2.4; // the pace, and the seconds in which it stays and until it is over

    /// <summary>A main building is gone. True: it was the one with which it all ends, and nobody has to write about it.</summary>
    private bool TellDownfall(int unit, UnitType type, Vector3 place)
    {
        if (Match.Setup.Leader is not (>= 0 and var leader) || Now.Player[unit] != leader || !IsEnemy(unit) || Watching || Replay != null || Now.Winner >= 0) return false;
        for (int i = 0; i < Match.World.Count; i++) if (Match.World.Alive[i] && Match.World.Player[i] == leader && Match.World.TypeOf(i).Role == Role.Command) return false; // he has another one
        Fell = new Downfall(leader, place, Math.Max(type.Wide, type.Deep));
        _sounds.Play("drums0"); // no text
        _sounds.Excite(1);
        QuakeFar(place, 1);
        if (Settings.CommanderTalk != CommanderTalk.Off && Commander.Lines.Where(l => l.Country == Match.Setup.Players[leader].Country && l.On == Occasion.Losing && l.Needs.Length == 0).ToArray() is { Length: > 0 } lines)
        {
            Commanders.Stop();
            Speak(new Said(leader, lines[Now.Tick % lines.Length]));
        }
        return true;
    }

    /// <summary>How fast the match goes in this moment. With friends the time belongs to all, and it goes on.</summary>
    private double PaceOfDownfall => Fell is not { For: < Wakes } fell || Together != null ? 1 : fell.For < 0.2 ? Mathf.Lerp(1, Dream, fell.For / 0.2) : fell.For < Dreams ? Dream : Mathf.Lerp(Dream, 1, (fell.For - Dreams) / (Wakes - Dreams));

    /// <summary>Once for each picture, in the time of the player.</summary>
    private void PassDownfall(double delta)
    {
        if (Fell is not { } fell || Paused || Frozen) return;
        fell.For += Math.Min(delta, 0.1);
        if (fell.Left <= 0) { Fell = null; return; }
        if (fell.Blasts < Blasts && fell.For > 0.12 + 0.24 * fell.Blasts) BlowUp(fell.Place, fell.Reach, fell.Blasts++, Blasts);
    }

    /// <summary>The flag of the last battle is up and the soldiers cheer: a picture for the last page of the war. Once.</summary>
    internal void TakeTriumph()
    {
        if (_finale is not { WholeWar: true, Pictured: false } end) return;
        end.Pictured = true;
        WarPicture.Take(this, Camera);
    }

    /// <summary>One explosion of many at a place that falls. The last one is the greatest.</summary>
    private void BlowUp(Vector3 place, float reach, int number, int of)
    {
        bool last = number == of - 1;
        float turn = number * 2.4f, off = last ? 0 : reach * (0.25f + 0.35f * (number % 3) / 2);
        Vector3 at = place + new Vector3(Mathf.Sin(turn) * off, last ? 2 : 1 + number % 3 * 2, Mathf.Cos(turn) * off);
        _effects.Explode(at, last ? 2.2f : 0.9f); // small ones: in slow time their light adds up, and a white screen shows nothing
        if (last) _effects.Hammer(place, 1, false);
        _sounds.PlayAt(last ? "blast0" : $"explode{number % 5}", at, Weight.Big, again: true); // no text
        QuakeFar(place, last ? 1 : 0.45f);
    }
}

/// <summary>The word for it over the field, and how much of his base still stands. It covers nothing that can be clicked.</summary>
public sealed partial class DownfallMoment(Hud hud) : HudPart(hud)
{
    protected override double Rests => Battle.Fell == null ? 0.1 : 0;

    /// <summary>For the self-test.</summary>
    public string Said { get; private set; } = "";
    internal Rect2 Words { get; private set; }

    protected override void Paint(Snapshot now)
    {
        Said = "";
        if (Battle.Fell is not { } fell || Battle.HudHidden) return;
        float comes = Mathf.SmoothStep(0, 1, (float)Math.Min(1, fell.For / 0.3)), strength = comes * (float)Math.Min(1, fell.Left / 0.6);
        Said = T("Main building destroyed").Caps();
        // Between the panels at the left and the small map at the right.
        float room = Size.X - 2 * 470, middle = Size.X / 2, top = Size.Y * 0.19f, grows = 1.25f - 0.25f * comes;
        int tall = 92;
        while (tall > 36 && Wide(Said, tall, Title) > room) tall--;
        float line = top + tall, foot = line + 66, half = room / 2;
        Color veil = new(0.01f, 0.03f, 0.05f, 0.62f * strength), clear = new(veil, 0);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            DrawPolygon([new(middle, top - 14), new(middle + side * half, top - 14), new(middle + side * half, foot), new(middle, foot)], [veil, clear, clear, veil]);
        Words = new Rect2(middle - Wide(Said, tall, Title) / 2, top, Wide(Said, tall, Title), foot - top);
        DrawSetTransform(new Vector2(middle, line) * (1 - grows), 0, new Vector2(grows, grows));
        Plain(this, new Vector2(middle, line - 4), Said, tall, new Color(0, 0, 0, 0.6f * strength), HorizontalAlignment.Center, Title);
        Plain(this, new Vector2(middle, line - 8), Said, tall, new Color(Gold, strength), HorizontalAlignment.Center, Title);
        DrawSetTransform(Vector2.Zero);
        // The star that stands on the small map, and what still keeps him alive.
        if (now.LeaderLeft == 0) return; // the last one is gone too: the result is about to come
        string left = P(now.LeaderLeft, $"{now.LeaderLeft} building left", $"{now.LeaderLeft} buildings left");
        float wide = Wide(left, Kit.Page, Strong) + 40, from = middle - wide / 2;
        Icon(this, "best", new Vector2(Language.Rtl ? from + wide - 14 : from + 14, line + 34), 28, new Color(Gold, strength)); // no text
        Plain(this, new Vector2(Language.Rtl ? from : from + 40, line + 44), left, Kit.Page, new Color(Ink, strength), font: Strong);
    }
}
