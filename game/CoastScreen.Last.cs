using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Conquest;

namespace TidebreakWars.Game;

// The last battle on the map: everybody who is left points at the player, and one card says who stands where. docs/whole-war.md
public sealed partial class CoastScreen
{
    private readonly List<CoastView.Arrow> _all = [];

    /// <summary>From each region of theirs an arrow to the coast of the player, and the card is open: there is nothing else to choose.</summary>
    private void RestAtLast()
    {
        foreach (CoastView.Arrow arrow in _all) arrow.QueueFree();
        _all.Clear();
        var to = new HashSet<int>();
        foreach (Region region in Coast.Regions.Where(r => _war.Posts[r.Number].Owner != War.Player))
        {
            int goal = region.Beside.Where(b => _war.Posts[b].Owner == War.Player).OrderBy(b => to.Contains(b) ? 1 : 0).ThenBy(b => b).DefaultIfEmpty(-1).First();
            if (goal < 0) continue;
            to.Add(goal);
            _all.Add(_view.Point(region.Number, goal, Sides.Colour(_war.Posts[region.Number].Owner)));
        }
        Choose(Coast.Regions.First(r => _war.CanAttack(r.Number)).Number);
    }

    /// <summary>Who stands there, all of them, and what it is about.</summary>
    private void ShowLast(Fight fight)
    {
        VBoxContainer body = Side(560);
        HBoxContainer head = Menu.Row(body, 12);
        Menu.Heading(head, T("The last battle"), 44, Menu.Gold).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Menu.Line(body);
        int friends = _friends?.Here.Length ?? 1;
        int[] bases = _war.Bases;
        for (int n = 0; n < bases.Length; n++)
        {
            if (Array.IndexOf(bases, bases[n]) != n) continue;
            if (n == 0) Menu.Tag(body, T("Your goal"), Menu.Gold, 20); // when he falls the others give up
            Stands(body, bases[n], MatchChoice.NameOf(_friends?.Alliance.LevelOfBase(n, friends) ?? _war.LevelOfBase(n)), n == 0);
        }
        if (friends == 1 && _war.Comrade is { } comrade)
        {
            Menu.Line(body);
            Menu.Tag(body, T("At your side"), Menu.Gold, 20);
            Stands(body, comrade, MatchChoice.NameOf(_war.LevelOfComrade), false);
        }
        Menu.Line(body);
        Menu.Tag(body, _friends != null ? T("If we win") : T("If you win"), Menu.Gold, 20);
        Menu.Heading(body, T("The whole coast"), 32, Menu.Gold);
        Menu.Tag(body, _friends != null ? T("If we lose") : T("If you lose"), Look.Bad, 20);
        Cost(body, _war.AtRisk(fight), false);
        if (_friends is { IsHost: false }) { AwaitHost(Menu.Row(body, 12)); return; }
        if (_war.Fight != null) (_giveUp = _steel.Small(T("Give up"), "lost", AskToGiveUp, ends: true)).Name = "GiveUp"; // no text
        Golden("Fight", _war.Fight != null ? Conquests.SaveOf(_war) != null ? T("Continue") : T("Start") : T("Attack"), Begin); // no text
        Callable.From(() => Squeeze(body)).CallDeferred();
    }

    private void Stands(Container into, int power, string level, bool leads)
    {
        Nation nation = Nation.Find(_war.Powers[power].Country)!;
        HBoxContainer row = Menu.Row(into, 14);
        row.Name = $"Stands{power}"; // no text
        row.AddChild(new CommanderFace(nation) { Look = MoodOf(power), CustomMinimumSize = Menu.Tight ? new Vector2(62, 70) : leads ? new Vector2(92, 104) : new Vector2(76, 86) });
        VBoxContainer about = Menu.Column(row, 0, true);
        about.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        HBoxContainer name = Menu.Row(about, 10);
        Menu.Heading(name, T(Commander.Of(nation.Id)!.Name), 25, Sides.Ink(Sides.Colour(power)));
        if (leads) Menu.Sign(name, "best", 26, Menu.Gold); // no text
        Menu.Words(name, level, 20, Menu.Quiet).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Menu.Words(about, T(Words.Of(nation.Id, _war.MemoryOf(power))), 21, Menu.Ink, wrap: 420);
    }

    /// <summary>It has come to it: the map goes dark, they all show their faces, and the drums begin.</summary>
    private void PlayStand()
    {
        Add(1.1, () =>
        {
            _view.Look(null, 0);
            _view.Dark = 0.75f;
            Sound("horn0", -2); // no text
            Sound("drums0", -1); // no text
            foreach (Region region in Coast.Regions) if (_war.Posts[region.Number].Owner != War.Player) { _view.Light(region.Number, 2); _view.Strike(region.Number, 2); }
            _view.Shake(0.25f);
        });
        Add(3.4, HeraldLast);
    }

    private void HeraldLast()
    {
        VBoxContainer body = AddHerald(3.0);
        Menu.Heading(body, T("The last battle"), 56, Menu.Gold).HorizontalAlignment = HorizontalAlignment.Center;
        HBoxContainer row = Menu.Row(body, 22);
        row.Alignment = BoxContainer.AlignmentMode.Center;
        foreach (int power in _war.Standing) row.AddChild(new CommanderFace(Nation.Find(_war.Powers[power].Country)!) { Look = MoodOf(power), CustomMinimumSize = new Vector2(120, 136) });
    }
}
