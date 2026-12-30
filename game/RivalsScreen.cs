using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The ten commanders and how it stands between each of them and the player. One press on a portrait starts the match of that rival. See docs/rivals.md.
/// </summary>
public sealed partial class RivalsScreen : Control
{
    public event Action? Closed;
    public event Action<RivalMatch>? Start;

    private readonly List<RivalCard> _cards = [];
    private RivalCard? _speaks, _first;
    private bool _tight;

    /// <summary>For the self-test.</summary>
    internal IReadOnlyList<RivalCard> Cards => _cards;

    /// <summary>Of all who want a revenge the one who lost last. Only this one shows it: ten people cannot all shout. The own commander wants nothing from himself.</summary>
    internal static Rivalry? MostAngry(IEnumerable<Rivalry> all) => all.Where(r => r.WantsRevenge && r.Country != MatchChoice.Country).MaxBy(r => r.Last!.Match.Ended);

    /// <summary>In words, for the first screen.</summary>
    internal static string RevengeOf(Rivalry rivalry) => Commanders.Commander.Of(rivalry.Country) is not { } who ? "" : who.Woman ? T($"Revenge: {who.Name}", "woman") : T($"Revenge: {who.Name}");

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Records.Book.Retry();
        Build();
        Resized += () => { if (_tight != Menu.Tight) Callable.From(Build).CallDeferred(); };
    }

    private void Build()
    {
        foreach (Node old in GetChildren()) { RemoveChild(old); old.QueueFree(); }
        _cards.Clear();
        _tight = Menu.Tight;
        (Control root, VBoxContainer body) = Menu.Screen("defeat", T("Rivals"), dark: 0.66f); // no text
        AddChild(root);
        IReadOnlyList<Rivalry> all = Rivalry.All(Records.Book.Matches);

        // The small choices stand at the edge: how good they are, and who the player is.
        // Beside them what it is about: the cup of this level.
        var cup = new RivalCup(MatchChoice.RivalLevel, MatchChoice.Country) { Name = "Cup", SizeFlagsVertical = SizeFlags.ShrinkCenter }; // no text
        Menu.Head(body).AddChild(cup);
        Menu.Tabs(body, MatchChoice.LevelNames, (int)MatchChoice.RivalLevel, n => { MatchChoice.SetRivalLevel((BotLevel)n); Callable.From(Build).CallDeferred(); }, 132);

        // Whoever lost last speaks first, before anybody is asked.
        Rivalry? angry = MostAngry(all);
        VBoxContainer rows = Menu.Column(body, _tight ? 12 : 18);
        rows.SizeFlagsVertical = SizeFlags.ExpandFill;
        for (int row = 0; row < 2; row++)
        {
            HBoxContainer line = Menu.Row(rows, _tight ? 12 : 18);
            line.SizeFlagsVertical = SizeFlags.ExpandFill;
            foreach (Rivalry rivalry in all.Skip(row * 5).Take(5))
            {
                if (Nation.Find(rivalry.Country) is not { } nation || RivalMatch.Of(rivalry.Country) is not { } match || Commanders.Commander.Of(rivalry.Country) is not { } who) continue;
                var card = new RivalCard(rivalry, nation, who, match, rivalry == angry, rivalry.Country == MatchChoice.Country) { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill, Name = nation.Id };
                card.Pressed += () => Start?.Invoke(match);
                if (!card.Mine) card.MouseEntered += () => { Speak(card); Ahead.Want(match.Map, match.Sea); };
                card.MouseExited += () => { if (_speaks == card) Speak(_first); };
                line.AddChild(card);
                _cards.Add(card);
                if (rivalry == angry) _first = card;
            }
        }
        _first?.SetMeta(PadMenus.Main, true);
        Speak(_first);

        HBoxContainer foot = SlabFoot.Under(body, () => Closed?.Invoke()).Keys;
        Menu.Gap(foot);
        HBoxContainer flags = Menu.Row(foot, 5);
        flags.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Menu.Tag(flags, T("You"), Kit.Rest, Kit.Text);
        var group = new ButtonGroup();
        foreach (Nation nation in Nation.All)
        {
            Button key = Menu.Key(flags, "", () => { if (nation.Id == MatchChoice.Country) return; MatchChoice.SetCountry(nation.Id); Callable.From(Build).CallDeferred(); }, 66, Kit.Low, option: true);
            (key.ButtonGroup, key.TooltipText, key.Name) = (group, Shown(nation.Name), "Own-" + nation.Id); // no text
            key.SetPressedNoSignal(nation.Id == MatchChoice.Country);
            key.AddChild(new Flag(key, nation));
        }
    }

    private void Speak(RivalCard? card)
    {
        _speaks = card;
        foreach (RivalCard one in _cards) one.Speak(one == card);
    }

    /// <summary>For pictures: as if the mouse were on this one.</summary>
    internal void Point(string country)
    {
        _first = _cards.First(c => c.Rivalry.Country == country);
        _first.Held = true;
        Speak(_first);
    }

    private sealed partial class Flag(Button key, Nation nation) : Control
    {
        public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); key.Toggled += _ => QueueRedraw(); }
        public override void _Draw()
        {
            Vector2 size = nation.Flag.GetSize();
            size *= Math.Min(52 / size.X, 32 / size.Y);
            DrawTextureRect(nation.Flag, new Rect2((Size - size) / 2, size), false);
            if (key.ButtonPressed) DrawRect(new Rect2(Vector2.Zero, Size).Grow(-1.5f), Kit.Chosen, false, 3);
        }
    }
}
