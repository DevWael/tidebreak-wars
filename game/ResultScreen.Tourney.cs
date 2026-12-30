using Godot;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// The last match of a tournament is over: the page of that match shows the cup too, with the name of who has won it all.
public sealed partial class ResultScreen
{
    private void AddChampion(VBoxContainer into)
    {
        if (battle.Together is { } session && battle.Replay == null) into.AddChild(new Champion(() => session.Evening is { Games: [.., { Way: Way.Tournament, Won: [var best, ..] } last] } evening && last.Seed == battle.Match.Setup.Seed ? evening.Find(best)?.Name : null) { Name = "Champion" }); // no text
    }

    /// <summary>It is counted beside this page, perhaps a moment after it stands.</summary>
    private sealed partial class Champion(Func<string?> name) : HBoxContainer
    {
        public override void _Ready() => (Visible, Alignment, MouseFilter) = (false, AlignmentMode.Center, MouseFilterEnum.Ignore);

        public override void _Process(double delta)
        {
            if (name() is not { } best) return;
            SetProcess(false);
            AddThemeConstantOverride("separation", 14);
            AddChild(new Cup { CustomMinimumSize = new Vector2(48, 52), MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps });
            Menu.Heading(this, best, Kit.Title, Menu.Gold);
            Visible = true;
        }
    }

    private sealed partial class Cup : Control { public override void _Draw() => Cups.Draw(this, Size / 2, 44, Menu.Gold); }
}
