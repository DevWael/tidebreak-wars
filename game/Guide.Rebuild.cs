using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The last command structure is gone. Nothing in a match is graver, so it stands in the middle below the clock: large with one golden key as long as the player has to act, and only a low bar while the new one is being built.
public sealed partial class Guide
{
    /// <summary>The button for a new command structure while there is none, for the self-test.</summary>
    public Rect2? Rebuild { get; private set; }
    /// <summary>Where it ends on the screen, or 0. The news begins below it.</summary>
    public float LossEnds { get; private set; }

    private void PaintRebuild(BaseView own)
    {
        UnitType command = Battle.Match.World.Types[own.Command];
        JobView job = own.Jobs.FirstOrDefault(j => j.Type == own.Command, new JobView(-1, -1, default, 0, 0));
        bool ordered = job.Type >= 0 || Battle.Waiting(own.Command) > 0, ready = job.Type >= 0 && job.State == JobState.Ready, placing = Battle.Placing == own.Command, poor = job.Type >= 0 && job.State == JobState.NoMoney;
        bool waits = ordered && !ready;
        // Only what stops him has words: that there is nothing to build without it he sees at the locks.
        string why = poor ? T("Not enough money. Sell something, or collect wrecks.")
            : waits && job.Type >= 0 && job.State == JobState.Waiting ? Battle.Now.Hacks.Any(h => h.Building == job.Maker && h.Done) ? T("Stopped by a hacker.") : T("Stopped. It needs power and dry ground.")
            : !ordered && own.Money < own.Price[own.Command] ? T("You need more money.") : "";
        float y = Math.Max(Hud.Part<PowerPanel>().Bottom, Hud.Part<HarbourPanel>().Bottom + Hud.Part<TideClock>().HitTakes) + 8;
        bool low = placing || waits && why == ""; // while he looks for a place the ground belongs to him
        const float wide = 600;
        float high = low ? 64 : 132, picture = low ? 84 : 176;
        var box = new Rect2(Size.X / 2 - wide / 2, y, wide, high);
        LossEnds = box.End.Y;
        Box(this, box);
        Turn(this, box);
        Area(box);
        Photo(this, command, new Rect2(box.Position + new Vector2(6, 6), new Vector2(picture, high - 12)), Colors.White);
        float x = box.Position.X + picture + 22, room = box.End.X - 16 - x;
        string state = placing ? T("FIND A PLACE") : !waits ? "" : job.Type < 0 ? T("ORDERED") : BuildMenu.StateOf(job);
        Rect2 key;
        if (low)
        {
            string name = T(command.Name).Caps();
            int small = Shrunk(state, Kit.Text, room / 3, Title);
            Plain(this, new Vector2(x, y + 30), name, Shrunk(name, Kit.Text, room - Wide(state, small, Title) - 12, Title), Ink, font: Title);
            Plain(this, new Vector2(box.End.X - 16, y + 30), state, small, placing ? Good : Ink, HorizontalAlignment.Right, Title);
            Bar(this, new Rect2(x, y + 41, room, 9), placing ? 1 : Math.Max(0, job.Share), placing ? Good : Sea);
            key = box;
        }
        else
        {
            string lost = T($"{command.Name} lost").Caps();
            Plain(this, new Vector2(x, y + 38), lost, Menu.Letters(lost, Kit.Title, room, Title, true), Bad, font: Title);
            key = new Rect2(x, box.End.Y - 72, room, 58);
            if (waits) Lines(this, new Vector2(x, y + 70), why, room, Kit.Small, Gold, 2);
            if (!waits) PaintKey(key, own, ready, why);
            else { Bar(this, new Rect2(x, box.End.Y - 22, room, 9), Math.Max(0, job.Share), Gold); key = box; }
        }
        Button(key, press => { if (press.ButtonIndex == MouseButton.Right) Battle.CancelJob(own.Command); else if (ready || !ordered) Battle.Build(own.Command); }, new Tip(command.Name, waits ? T("A right-click cancels it and pays back.") : ""));
        Rebuild = key;
    }

    /// <summary>The one golden key of the battle: what comes next, and what it costs or why it has to wait.</summary>
    private void PaintKey(Rect2 key, BaseView own, bool ready, string why)
    {
        float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 6);
        Color ground = why != "" ? Kit.Steel : ready ? Good.Darkened(0.25f).Lerp(Good, beat) : Gold.Darkened(0.12f).Lerp(Gold, beat), ink = why != "" ? Ink : Kit.Ground;
        Part(this, key, Hovers(key) ? ground.Lightened(0.2f) : ground, why != "" ? Kit.Corner : ready ? Good : Gold, 2);
        string call = ready ? T("PLACE IT") : T("BUILD A NEW ONE");
        string cost = ready ? "" : why != "" ? why : $"{own.Price[own.Command]:N0}   {Minutes(Math.Max(0, own.Ticks[own.Command]) + Tide.TicksPerSecond - 1)}"; // no text
        float side = 18, room = key.Size.X - 2 * side, right = cost == "" ? 0 : Math.Min(room * 0.45f, Wide(cost, Kit.Text, Strong));
        Plain(this, new Vector2(key.Position.X + side, key.GetCenter().Y + 10), call, Menu.Letters(call, Kit.Title, room - right - 12, Title, true), ink, font: Title);
        if (cost != "") Plain(this, new Vector2(key.End.X - side, key.GetCenter().Y + 8), cost, Menu.Letters(cost, Kit.Text, right + 1, Strong, true), ink, HorizontalAlignment.Right, Strong);
    }
}
