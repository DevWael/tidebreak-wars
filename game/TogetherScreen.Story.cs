using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// A mission for two at the table: docs/missions-together.md. The host chooses the mission, its level and who is whom. Its map
// stands where the coast stands in other matches, and its name opens the others.
public sealed partial class TogetherScreen
{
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

    private void AddSwap(HBoxContainer head)
    {
        if (!IsHost) return;
        Button key = Menu.Key(head, T("Swap"), () => TakeStory(_session!.Table!.Story! with { Turned = !_session.Table.Story!.Turned }), 0, Kit.Low, size: Kit.Small, icon: "again");
        (key.Name, key.SizeFlagsVertical) = ("Swap", SizeFlags.ShrinkCenter); // no text
    }

    /// <summary>In place of enemies the picture of the mission and what is said before it, and above its map how hard it is.</summary>
    private void AddTale(StorySide story)
    {
        Heading(false, T("Mission"), true, P(story.Plan.MinutesAt(story.Level), $"About {story.Plan.MinutesAt(story.Level)} minute", $"About {story.Plan.MinutesAt(story.Level)} minutes"));
        AddBand(false, new Band { Name = "Tale", Disabled = true, Picture = Handed.Picture(MissionScreen.PictureOf(story.Plan)) }); // no text
        VBoxContainer said = Column(false, 12);
        foreach (MissionLine line in story.Plan.Briefing) said.AddChild(new Spoken(line, Room - 48));
        LevelField(story.Level, l => TakeStory(_session!.Table!.Story! with { Level = l }), IsHost);
    }

    /// <summary>One sentence of it: the face of who says it, and his words in as many lines as they need.</summary>
    private sealed partial class Spoken : HBoxContainer
    {
        public Spoken(MissionLine line, float wide)
        {
            MouseFilter = MouseFilterEnum.Ignore;
            AddThemeConstantOverride("separation", 12); // no text
            AddChild(new Speaker(line.Who) { CustomMinimumSize = new Vector2(56, 60), SizeFlagsVertical = SizeFlags.ShrinkBegin });
            Label words = Menu.Words(this, T(line.Text), Kit.Small, Kit.Rest, Look.Strong, wrap: (int)wide - 68);
            words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        }

        private sealed partial class Speaker(string who) : Control
        {
            public override void _Draw() { Look.Turn(this); CommanderFace.Draw(this, Nation.Find(who), new Rect2(Vector2.Zero, Size), young: who == "ten"); Look.Straight(this); } // no text
        }
    }

    /// <summary>All missions for two.</summary>
    private void OpenTales()
    {
        VBoxContainer body = OpenPictures(T("Missions"));
        foreach (IGrouping<string, MissionPlan> campaign in MissionPlan.Two.GroupBy(m => m.Campaign))
        {
            HBoxContainer row = Menu.Row(body, 8);
            foreach (MissionPlan mission in campaign) AddPicture(row, $"Tale-{mission.Of}", mission, mission.Id == _shown!.Story!.Mission, !Campaign.IsOpenForTwo(mission), () => TakeStory(_shown!.Story! with { Mission = mission.Id })); // no text
        }
        Reach(_window!);
    }

    private VBoxContainer OpenPictures(string title)
    {
        Shut();
        NoteOpener();
        _leave = null;
        (_window, VBoxContainer body) = Menu.Window(this, title, _tight ? 1320 : 1440, Close);
        return body;
    }

    private void AddPicture(Container into, string id, MissionPlan plan, bool now, bool locked, Action take)
    {
        var key = new TaleKey(plan, now) { Name = id, Disabled = locked, CustomMinimumSize = new Vector2(0, _tight ? 150 : 176), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        key.Pressed += () => { Main.Click(); take(); Close(); };
        into.AddChild(key);
    }

    /// <summary>A mission as its picture, with its name. One that is not open has a lock.</summary>
    internal sealed partial class TaleKey : SetupScreen.Tile
    {
        /// <summary>For the self-test: its name is not wider than itself.</summary>
        public bool Whole { get; private set; }
        private readonly MissionPlan _plan;
        private readonly Texture2D _picture;

        public TaleKey(MissionPlan plan, bool chosen) => (_plan, Chosen, _picture) = (plan, chosen, Handed.Picture(MissionScreen.PictureOf(plan)));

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
