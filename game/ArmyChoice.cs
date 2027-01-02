using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>
/// A friend comes into a match that runs and takes the army of a computer: the coast with all of them, and one press on one. Nothing of the battle is seen behind it,
/// because he has not chosen yet whose eyes he gets. docs/far-friends.md
/// </summary>
internal sealed partial class ArmyChoice(Battle battle, Session session) : Control
{
    /// <summary>Somebody only wants to watch, or has chosen.</summary>
    public event Action? Closed;
    /// <summary>He goes, because here nobody only looks on.</summary>
    public event Action? Left;
    private int[] _free = [];
    private int _asked = -1;
    private double _askedFor;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = Menu.Theme;
        AddChild(new ColorRect { Color = Kit.Ground, AnchorRight = 1, AnchorBottom = 1 });
        var centre = new CenterContainer { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(centre);
        VBoxContainer all = Menu.Panel(centre, 16, sides: 32, above: 24);
        Menu.Heading(all, T("Choose your army"), Kit.Great).Name = "Title"; // no text
        HBoxContainer both = Menu.Row(all, 32);
        both.AddChild(new Chart(this, battle) { CustomMinimumSize = new Vector2(560, Menu.Tight ? 420 : 500), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        VBoxContainer list = Menu.Column(both, 10);
        list.CustomMinimumSize = new Vector2(460, 0);
        _free = [.. session.FreeArmies];
        long[] worth = Worth(battle.Match);
        double middle = worth.Where((_, p) => !battle.Match.Players[p].Out).DefaultIfEmpty(1).Average(w => w);
        for (int p = 0; p < worth.Length; p++)
        {
            int army = p;
            Nation? nation = Nation.Find(battle.Match.Setup.Players[p].Country);
            string strong = worth[p] > middle * 1.3 ? T("Large army") : worth[p] < middle * 0.7 ? T("Small army") : T("Middle army");
            string who = session.PersonOf(p) is { Presence: not Presence.Led } person ? person.Name : strong;
            Button key = Menu.Key(list, "", () => { Main.Click(); Ask(army); }, 460, Kit.Tall);
            (key.Name, key.Disabled) = ($"Army{p}", !_free.Contains(p)); // no text
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 10);
            row.AddThemeConstantOverride("separation", 14); // no text
            key.AddChild(row);
            row.AddChild(new ColorRect { Color = Sides.ColourOf(p), CustomMinimumSize = new Vector2(8, 0), MouseFilter = MouseFilterEnum.Ignore });
            if (nation != null) row.AddChild(new TextureRect { Texture = nation.Flag, CustomMinimumSize = new Vector2(66, 44), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore });
            Label name = Menu.Words(row, nation != null ? T(nation.Name) : Sides.PlayerName(p), Kit.Title, key.Disabled ? Kit.Quiet : Kit.Rest, Look.Title);
            (name.SizeFlagsHorizontal, name.ClipText, name.TextOverrunBehavior) = (SizeFlags.ExpandFill, true, TextServer.OverrunBehavior.TrimEllipsis);
            string side = T($"Team {battle.Match.Setup.Players[p].Side + 1}");
            Menu.Words(row, battle.Match.Players[p].Out ? T("Out") : worth.Length > 2 ? Menu.Facts(side, who) : who, Kit.Small, Kit.Quiet, Look.Strong);
        }
        if (session.Open && !session.MayWatch) Menu.Key(all, T("Back"), () => { Main.Click(); Left?.Invoke(); }, 0, Kit.High, icon: "back").Name = "GoAway"; // no text
        else Menu.Key(all, T("Only watch"), () => { Main.Click(); Closed?.Invoke(); }, 0, Kit.High, icon: "eye").Name = "OnlyWatch"; // no text
    }

    // Among strangers somebody else may be quicker. Then the page stays, and another army is chosen.
    private void Ask(int army)
    {
        session.Ask(army);
        if (!session.Open) { Closed?.Invoke(); return; }
        (_asked, _askedFor) = (army, 2.5);
        foreach (Button key in FindChildren("Army*", "Button", true, false).OfType<Button>()) key.Disabled = true; // no text
    }

    // Who leaves or comes meanwhile: the list is always the true one.
    public override void _Process(double delta)
    {
        if (_asked >= 0 && (_askedFor -= delta) > 0) return;
        if (_asked >= 0) (_asked, _free) = (-1, []);
        if (_free.SequenceEqual(session.FreeArmies) || Input.IsMouseButtonPressed(MouseButton.Left)) return;
        _free = [.. session.FreeArmies];
        foreach (Button key in FindChildren("Army*", "Button", true, false).OfType<Button>()) key.Disabled = !_free.Contains(key.Name.ToString()[4..].ToInt()); // no text
    }

    /// <summary>What stands on the field of each player, by what it has cost.</summary>
    internal static long[] Worth(Match match)
    {
        var all = new long[match.Players.Length];
        World world = match.World;
        for (int i = 0; i < world.Count; i++) if (world.Player[i] < all.Length) all[world.Player[i]] += world.TypeOf(i).Cost;
        return all;
    }

    /// <summary>The coast from above, and the flag of each army at its base.</summary>
    private sealed partial class Chart(ArmyChoice page, Battle battle) : Control
    {
        private Texture2D? _picture;
        public override void _Ready() => _picture = Handed.Texture(MapCard.Paint(MapFile.Plan(battle.Match.Setup.Map).Id, 1.2f));

        public override void _Draw()
        {
            if (_picture == null) return;
            Vector2 full = _picture.GetSize(), size = full * Math.Min(Size.X / full.X, Size.Y / full.Y), from = (Size - size) / 2;
            DrawTextureRect(_picture, new Rect2(from, size), false);
            Map map = battle.Match.World.Map;
            for (int p = 0; p < battle.Match.Players.Length; p++)
            {
                if (battle.Match.Players[p].Out || Nation.Find(battle.Match.Setup.Players[p].Country) is not { } nation) continue;
                int home = map.Home(battle.Match.World.StartOf(p), Mover.Land);
                Vector2 at = from + new Vector2((home % map.Wide + 0.5f) / map.Wide, (home / map.Wide + 0.5f) / map.High) * size;
                var flag = new Rect2(at - new Vector2(24, 16), new Vector2(48, 32));
                Look.Unmirrored(this, nation.Flag, flag, new Color(1, 1, 1, page._free.Contains(p) ? 1 : 0.45f));
                DrawRect(flag.Grow(2), Sides.ColourOf(p), false, 4);
            }
        }
    }
}
