using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// A mission for two at the table: docs/missions-together.md. The host chooses the mission, its level and who is whom. The missions
// stand where the coasts stand in other matches.
public sealed partial class TogetherScreen
{
    private VBoxContainer? _tale;
    private Control[] _coast = [];
    private string _told = "";
    private static StorySide? _last; // what the host chose last, as long as the game runs

    /// <summary>What a host begins with: what was played last, and after a victory the next one.</summary>
    private static StorySide StoryNow() => _last ??= new StorySide(Campaign.NextForTwo.Id, Campaign.Level);

    /// <summary>A mission is over: this one lies on the table when all sit there again.</summary>
    internal static void GoOn(MissionPlan mission, BotLevel level, bool turned) => _last = new StorySide(mission.Id, level, turned);

    // The referee lays the same mission on the table again. The host knows how it went.
    private void ReturnToStory() { if (_session is { IsHost: true, Table.Story: { } old } && _last != null && _last != old) TakeStory(_last); }

    private void TakeStory(StorySide story)
    {
        if (_session is not { IsHost: true, Stage: Together.Stage.Table }) return;
        _last = story;
        Campaign.Level = story.Level;
        _session.SetStory(story);
    }

    private void BuildStory(VBoxContainer right)
    {
        _coast = [.. right.GetChildren().OfType<Control>()];
        _tale = Menu.Column(right, _tight ? 7 : 10);
        (_tale.Name, _tale.SizeFlagsVertical, _tale.Visible, _told) = ("Story", SizeFlags.ExpandFill, false, ""); // no text
    }

    /// <summary>The right half shows the land, or the mission.</summary>
    private void ShowStory()
    {
        StorySide? story = _shown!.Story;
        foreach (Control part in _coast) part.Visible = story == null;
        _tale!.Visible = story != null;
        if (FindChild("Rules", true, false) is Button rules) rules.Visible = story == null; // no text
        if (story == null || _told == $"{story}") return; // no text
        _told = $"{story}"; // no text
        foreach (Node old in _tale.GetChildren()) { _tale.RemoveChild(old); old.QueueFree(); }
        MissionPlan plan = story.Plan;

        HBoxContainer head = Menu.Row(_tale, 14);
        Label title = Menu.Heading(head, plan.Title, _tight ? 34 : 40);
        (title.SizeFlagsHorizontal, title.ClipText) = (SizeFlags.ExpandFill, true);
        HBoxContainer lasts = Menu.Row(head, 7);
        Menu.Sign(lasts, "clock", 24, Kit.Rest);
        Menu.Words(lasts, T($"About {plan.MinutesAt(story.Level)} minutes"), Kit.Text, Kit.Rest, Look.Strong);

        // The host has a picture of every mission below, his guest that of the chosen one.
        if (!IsHost)
        {
            TextureRect picture = Menu.Picture(_tale, GD.Load<Texture2D>($"res://assets/menu/{MissionScreen.PictureOf(plan)}.webp"), 0, 0, true);
            (picture.SizeFlagsHorizontal, picture.SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ExpandFill);
        }
        _tale.AddChild(new MissionMap(plan) { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill });
        if (!IsHost) return;
        foreach (IGrouping<string, MissionPlan> campaign in MissionPlan.Two.GroupBy(m => m.Campaign))
        {
            HBoxContainer row = Menu.Row(_tale, 6);
            foreach (MissionPlan mission in campaign)
            {
                var key = new TaleKey(mission, mission.Id == plan.Id) { Name = $"Tale-{mission.Of}", Disabled = !Campaign.IsOpenForTwo(mission), CustomMinimumSize = new Vector2(0, _tight ? 84 : 92), SizeFlagsHorizontal = SizeFlags.ExpandFill }; // no text
                key.Pressed += () => { Main.Click(); TakeStory(_shown!.Story! with { Mission = mission.Id }); };
                row.AddChild(key);
            }
        }
    }

    /// <summary>How hard it is, and a key that changes who is whom.</summary>
    private void AddTale(StorySide story)
    {
        HBoxContainer row = Menu.Row(_rows!, 8);
        BotLevel[] all = Enum.GetValues<BotLevel>();
        Button[] keys = Menu.Choice(row, [.. all.Select(MatchChoice.NameOf)], (int)story.Level, n => TakeStory(_session!.Table!.Story! with { Level = all[n] }), high: Kit.Low);
        for (int n = 0; n < keys.Length; n++) keys[n].Name = $"Level{all[n]}"; // no text
        Menu.Gap(row);
        Menu.Key(row, T("Swap"), () => TakeStory(_session!.Table!.Story! with { Turned = !_session.Table.Story!.Turned }), 0, Kit.Low, size: Kit.Small, icon: "again").Name = "Swap"; // no text
    }

    /// <summary>The three sentences of the story, under those who play.</summary>
    private void AddBriefing(StorySide story)
    {
        _rows!.AddChild(new Control { CustomMinimumSize = new Vector2(0, _tight ? 4 : 10) });
        VBoxContainer said = Menu.Column(_rows, _tight ? 6 : 12);
        foreach (MissionLine line in story.Plan.Briefing) said.AddChild(new MissionScreen.Speaks(line, "", 1, 0, 59) { Above = true });
    }

    /// <summary>In a mission a row says who somebody is in the story and what he does there.</summary>
    private void AddPart(HBoxContainer row, int at, float high)
    {
        StorySide story = _shown!.Story!;
        string part = T(story.Plan.Parts![story.PlayerOf(at) == 0 ? 0 : 1]);
        Label words = Menu.Words(row, part, Kit.Text, Kit.Quiet, Look.Strong);
        (words.CustomMinimumSize, words.VerticalAlignment, words.SizeFlagsHorizontal, words.SizeFlagsStretchRatio, words.ClipText) = (new Vector2(0, high), VerticalAlignment.Center, SizeFlags.ExpandFill, 1.5f, true);
        words.Resized += () => words.AddThemeFontSizeOverride("font_size", Menu.Letters(part, Kit.Text, words.Size.X - 4, Look.Strong, true));
    }

    /// <summary>A mission as its picture, with its name. One that is not open has a lock.</summary>
    internal sealed partial class TaleKey : SetupScreen.Tile
    {
        /// <summary>For the self-test: its name is not wider than itself.</summary>
        public bool Whole { get; private set; }
        private readonly MissionPlan _plan;
        private readonly Texture2D _picture;

        public TaleKey(MissionPlan plan, bool chosen) => (_plan, Chosen, _picture) = (plan, chosen, GD.Load<Texture2D>($"res://assets/menu/{MissionScreen.PictureOf(plan)}.webp"));

        protected override void Paint()
        {
            // A name that is too long for its tile stands in two lines.
            string name = T(_plan.Title);
            float wide = Size.X - 14;
            string[] lines = Look.Wide(name, Kit.Small, Look.Strong) > wide ? InTwo(name, wide) : [name];
            int letters = lines.Min(l => Menu.Letters(l, Kit.Small, wide, Look.Strong, true));
            Whole = lines.All(l => Look.Wide(l, letters, Look.Strong) <= wide);
            SetupScreen.ShoreKey.PaintPicture(this, new Rect2(Vector2.Zero, Size), _picture, "", lines, letters, Chosen);
            float above = Size.Y - lines.Length * (letters + 2) - 10;
            if (Disabled) Look.Icon(this, "lock", new Vector2(Size.X / 2, above / 2 + 2), Math.Min(24, above - 2), Kit.Quiet);
            else if (Campaign.WonTogether(_plan) != null) Look.Icon(this, "best", new Vector2(18, 18), 18, Menu.Gold);
        }
    }
}
