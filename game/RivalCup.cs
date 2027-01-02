using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The goal of the page RIVALS: a cup for each level, for beating all others there. The own commander is no rival. The flag of whoever is beaten is lit, the others wait. A win on a harder level counts on the easier ones too.
/// It is counted from the record, so nothing is saved for it.
/// </summary>
public sealed partial class RivalCup(BotLevel level, string own, string? fresh = null) : Control
{
    public const float Wide = 560, High = 56;
    private double _time;
    private IReadOnlyList<Rivalry> _all = []; // it goes through all matches that were ever played: once for a page, not for each picture
    /// <summary>The tenth has just been beaten: the cup stands large in the middle, five flags on each side.</summary>
    private bool _feast;
    internal bool Feast => _feast; // for the self-test

    internal static bool IsBeaten(Rivalry rivalry, BotLevel level) => rivalry.Best is { } best && best >= level;

    /// <summary>Whoever is still to be beaten at a level, after this one and then from the start, or null: the cup is won.</summary>
    internal static RivalMatch? Next(BotLevel level, string own, string? after = null)
    {
        IReadOnlyList<Rivalry> all = Against(own);
        int from = after == null ? 0 : all.TakeWhile(r => r.Country != after).Count() + 1;
        return Enumerable.Range(from, all.Count).Select(n => all[n % all.Count]).Where(r => r.Country != after && !IsBeaten(r, level)).Select(r => RivalMatch.Of(r.Country)).FirstOrDefault(m => m != null);
    }

    /// <summary>All commanders but the own one: nobody fights himself.</summary>
    private static IReadOnlyList<Rivalry> Against(string own) => [.. Rivalry.All(Records.Book.Matches).Where(r => r.Country != own)];

    public override void _Ready()
    {
        IReadOnlyList<Rivalry> all = _all = Against(own);
        // Only the first win against the last one, not every later match with the cup in hand.
        _feast = fresh != null && all.All(r => IsBeaten(r, level)) && all.First(r => r.Country == fresh).Met.Count(m => m.Won && m.Match.Sides == "1v1" && Enum.TryParse(m.Match.Level, out BotLevel at) && at >= level) == 1; // no text
        (MouseFilter, TextureFilter, CustomMinimumSize) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, _feast ? new Vector2(1000, 128) : new Vector2(Wide, High));
    }

    public override void _Process(double delta) { if (_time < 1.2 || fresh != null) { _time += delta; QueueRedraw(); } }

    public override void _Draw()
    {
        Look.Turn(this);
        IReadOnlyList<Rivalry> all = _all;
        int beaten = all.Count(r => IsBeaten(r, level));
        // "7 of 10" in words, as Arabic writes it, is wider than "7/10": cup and flags give it room.
        string sum = Language.Rtl ? Texts.Of(beaten, all.Count) : $"{beaten}/{all.Count}"; // no text
        float words = Mathf.Max(52, Look.Wide(sum, Kit.Title, Look.Strong) + 8);
        float each = (Size.X - (_feast ? 200 : 64 + words)) / all.Count, middle = Size.Y / 2;
        for (int n = 0; n < all.Count; n++)
        {
            bool won = IsBeaten(all[n], level);
            if (Nation.Find(all[n].Country) is not { } nation) continue;
            // The flag of this match comes in large.
            float grown = all[n].Country == fresh ? 1 + 0.7f * (1 - Mathf.SmoothStep(0.2f, 0.8f, (float)_time)) : 1;
            Vector2 size = nation.Flag.GetSize();
            size *= Math.Min((each - 10) / size.X, 30 / size.Y) * grown;
            var place = new Rect2(new Vector2((n + 0.5f) * each + (_feast && n >= all.Count / 2 ? 200 : 0), middle) - size / 2, size);
            // And it goes on shining: this one is new.
            if (all[n].Country == fresh && won) DrawRect(place.Grow(6), new Color(Kit.Changed, 0.35f + 0.25f * Mathf.Sin((float)_time * 4)));
            DrawRect(place.Grow(2), won ? Kit.Changed : new Color(Menu.Dark, 0.8f));
            Look.Unmirrored(this, nation.Flag, place, won ? Colors.White : new Color(0.62f, 0.66f, 0.70f, 0.75f));
        }
        bool full = beaten == all.Count;
        if (_feast)
        {
            Vector2 heart = Size / 2;
            float comes = Mathf.SmoothStep(0.3f, 1.1f, (float)_time);
            for (int n = 0; n < 16; n++)
            {
                Vector2 ray = Vector2.FromAngle(n * Mathf.Tau / 16 + (float)_time * 0.25f);
                DrawLine(heart + ray * 46, heart + ray * (n % 2 == 0 ? 66 : 58) * comes, new Color(Kit.Changed, 0.55f * comes), 4, true);
            }
            Cups.Draw(this, heart, 96 + 70 * (1 - comes), new Color(Kit.Changed, comes));
            return;
        }
        Cups.Draw(this, new Vector2(Size.X - 36 - words, middle), full ? Size.Y : Size.Y * 0.8f, full ? Kit.Changed : new Color("5d6b75"));
        Look.Plain(this, new Vector2(Size.X, middle + 9), sum, Kit.Title, full ? Kit.Changed : Kit.Quiet, HorizontalAlignment.Right, Look.Strong);
    }
}

public sealed partial class ResultScreen
{
    /// <summary>The next rival who is still to be beaten.</summary>
    public event Action<RivalMatch>? NextRival;

    private void AddCup(VBoxContainer into)
    {
        if (battle.Replay != null || battle.Together != null || battle.Match.Setup is { War: not 0 } or { Day: not 0 } || RivalMatch.Of(battle.Match.Setup) is not { } rival) return;
        HBoxContainer row = Menu.Row(into, 18);
        row.Alignment = BoxContainer.AlignmentMode.Center;
        Menu.Tag(row, T("Rivals"), Kit.Quiet, Kit.Title);
        row.AddChild(new RivalCup(battle.Level, Own, battle.Won ? rival.Country : null) { Name = "Cup" }); // no text
    }

    /// <summary>After a win the golden key leads on to the next one. With the cup in hand it is the next level again.</summary>
    private RivalMatch? Follows => !battle.Won || battle.Together != null || battle.Match.Setup is { War: not 0 } or { Day: not 0 } || NextRival == null || RivalMatch.Of(battle.Match.Setup) is not { } rival ? null : RivalCup.Next(battle.Level, Own, rival.Country);

    private string Own => battle.Match.Setup.Players[Battle.Player].Country ?? "";
}
