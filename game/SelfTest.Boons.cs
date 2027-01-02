using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=boons: powers of a commander, earned, chosen and used with the mouse.
public partial class SelfTest
{
    private async Task CheckBoons()
    {
        // The switch of the set-up.
        MatchChoice.SetBases(true);
        MatchChoice.SetBoons(false);
        Check("without the switch a match has no powers", !MatchChoice.Setup(3).Boons);
        MatchChoice.SetBoons(true);
        Check("with it a match with bases has them", MatchChoice.Setup(3).Boons);
        main.ShowStart();
        await Frames(4);
        await Press("Rules");
        await Frames(3);
        Check("the rules fit with the switch for powers", Fits());
        Shoot("boons-rules");
        await Turn("RulePowersSwitch");
        await Frames(3);
        Check("a click there switches them off", !MatchChoice.Boons && MatchChoice.Places);
        await Turn("RulePowersSwitch");
        await Frames(3);
        Check("and on again", MatchChoice.Boons);
        await Press("Done");
        await Frames(3);
        MatchChoice.SetBases(false);
        Check("a match for the vents never has them", !MatchChoice.Setup(3).Boons);
        MatchChoice.SetBases(true);

        Battle battle = main.StartMatch(MatchSetup.Teams(4, "Storm Coast", "1v1", BotLevel.Easy, person: true).With("france", "china") with { Boons = true });
        await Done(() => !battle.Paused);
        if (!OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--shots"))) HideWorld(battle);
        await Frames(4);
        Match match = battle.Match;
        World world = match.World;
        Map map = world.Map;
        BoonBar bar = main.Hud!.Part<BoonBar>();
        BoonState mine = match.BoonsOf(0)!;
        Vector2 At(int cell) => battle.Camera.UnprojectPosition(battle.GroundOf(cell));
        async Task Skip(int ticks) { for (int n = 0; n < ticks && match.Winner < 0; n += 10) { battle.SkipTo(world.Tick + 10); await Frames(2); } }
        async Task Pick(BoonKind kind) { await Click(bar.Pictures[kind].GetCenter(), MouseButton.Left); await Frames(2); }

        Check("at the start there is nothing to choose and nothing to use", bar.Offers.Count == 0 && bar.Pictures.Count == 0);
        match.GiveBoons(0, Boon.Opens[0]);
        await Skip(10);
        Check("the first points light the star, and nothing else opens", bar.Offers.Count == 0 && bar.Star.Size.X > 40 && !battle.PowersOpen);
        Shoot("boons-star");
        await Click(bar.Star.GetCenter(), MouseButton.Left);
        await Frames(2);
        Check("a press on it opens a choice of three", bar.Offers.Count == 3, $"{bar.Offers.Count}");
        Check("the match goes on while one chooses", !battle.Paused);
        Shoot("boons-choice");
        await Click(bar.Offers[BoonKind.Smoke].GetCenter(), MouseButton.Left);
        await Skip(10);
        Check("one click takes one and the choice is gone", mine.Chosen is [BoonKind.Smoke] && bar.Offers.Count == 0 && bar.Pictures.ContainsKey(BoonKind.Smoke));
        Check("the click goes to nobody on the map", battle.BoonAim == null);

        await Click(bar.Star.GetCenter(), MouseButton.Left);
        await Frames(2);
        Check("a second press closes the column: what cannot be paid is not seen", !battle.PowersOpen && bar.Pictures.Count == 0);
        await Tap(Key.O, alt: true);
        await Frames(2);
        Check("the key opens it too", battle.PowersOpen && bar.Pictures.ContainsKey(BoonKind.Smoke));

        // Too few points: it says why.
        await Pick(BoonKind.Smoke);
        Check("with too few points a click only says so", battle.BoonAim == null && match.UsedBoons.Count == 0);
        match.GiveBoons(0, 60, BoonKind.Repair, BoonKind.Photo, BoonKind.Drop, BoonKind.Dark, BoonKind.Rush);
        await Skip(10);

        int home = map.Home(world.StartOf(0), Mover.Land);
        battle.LookFrom(Flat(battle.GroundOf(home)), 110, 0);
        await Frames(4);
        await Pick(BoonKind.Smoke);
        Check("a click on the picture takes it into the hand", battle.BoonAim == BoonKind.Smoke);
        await Click(At(home), MouseButton.Right);
        Check("a right-click puts it away", battle.BoonAim == null && match.UsedBoons.Count == 0);
        await Pick(BoonKind.Smoke);
        await Tap(Key.Escape);
        await Frames(2);
        Check("Esc too, and opens no menu", battle.BoonAim == null && !battle.Paused);
        await Pick(BoonKind.Smoke);
        await Click(At(home), MouseButton.Left);
        await Skip(30);
        Check("a click on the map uses it there", world.Smokes.Count == 1 && map.Between(map.CellAt(world.Smokes[0].X, world.Smokes[0].Y), home) < 6_000L * 6_000 && battle.BoonAim == null, $"{world.Smokes.Count}");
        Shoot("boons-smoke");
        await Pick(BoonKind.Smoke);
        Check("then it rests", battle.BoonAim == null);
        await Tap(Key.O, alt: true);
        await Frames(2);
        bool closed = !battle.PowersOpen && bar.Pictures.Count == 0 && bar.Star.Size.X > 40;
        await Click(bar.Star.GetCenter(), MouseButton.Left);
        await Frames(2);
        Check("the closed column is only the star, and one press brings what is ready and what rests", closed && battle.Now.Boons!.Own.Where(o => o.Wait > 0 || o.Lack == BoonLack.None).All(o => bar.Pictures.ContainsKey(o.Kind)) && bar.Pictures.ContainsKey(BoonKind.Smoke), string.Join(" ", bar.Pictures.Keys));
        Shoot("boons-rest");
        await Click(bar.Star.GetCenter(), MouseButton.Left);
        await Frames(2);
        // While the key is held a number takes a power.
        foreach (Key held in (Key[])[Key.Alt, Key.O]) Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = held, Keycode = held, AltPressed = true, Pressed = true });
        await Frames(3);
        BoonKind[] order = battle.Now.Boons!.InOrder;
        BoonKind top = battle.Now.Boons.Own.First(o => o.Lack == BoonLack.None).Kind;
        Key number = Key.Key1 + Array.IndexOf(order, top);
        Check("what waits keeps its place above what is ready", order[0] == BoonKind.Smoke && top != BoonKind.Smoke && bar.Pictures[BoonKind.Smoke].Size == bar.Pictures[top].Size, string.Join(" ", order));
        bool all = battle.Now.Boons.InOrder.All(bar.Pictures.ContainsKey);
        Shoot("boons-numbers");
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = number, Keycode = number, AltPressed = true, Pressed = true });
        await Frames(2);
        BoonKind? taken = battle.BoonAim;
        foreach (Key up in (Key[])[number, Key.O, Key.Alt]) Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = up, Keycode = up, Pressed = false });
        await Tap(Key.Escape);
        Check("a number takes a power while the key is held", all && taken == top && battle.BoonAim == null, $"{all} {taken} {top}");
        if (!battle.PowersOpen) await Tap(Key.O, alt: true);
        await Frames(2);

        // A place that does not work.
        int far = map.Home(world.StartOf(1), Mover.Land);
        battle.LookFrom(Flat(battle.GroundOf(far)), 110, 0);
        await Frames(4);
        await Pick(BoonKind.Drop);
        await Click(At(far), MouseButton.Left);
        await Skip(10);
        Check("nobody jumps to a place that was never seen, and the power stays in the hand", battle.BoonAim == BoonKind.Drop && match.UsedBoons.All(u => u.Kind != BoonKind.Drop), $"{battle.BoonAim}");
        await Pick(BoonKind.Photo);
        Check("another picture changes the power in the hand", battle.BoonAim == BoonKind.Photo);
        battle.LookFrom(Flat(battle.GroundOf(home)), 110, 0);
        await Frames(4);
        Vector3 seen = battle.Camera.Position;
        Minimap small = main.Hud!.Part<Minimap>();
        await Click(small.MapBox.Position + new Vector2(map.CentreX(far), map.CentreY(far)) / 1000 / new Vector2(map.Wide, map.High) / 2 * small.MapBox.Size, MouseButton.Left);
        await Skip(40);
        Check("a press on the small map uses it there, and the view stays", battle.BoonAim == null && battle.Camera.Position.DistanceTo(seen) < 3, $"{battle.BoonAim}, {battle.Camera.Position.DistanceTo(seen):0.0} m");
        Check("a photo shows a place that was never seen", world.Views[match.Setup.Players[0].Side].Knows(far));

        // The sea.
        match.GiveBoons(0, 200, BoonKind.Hold);
        await Skip(10);
        battle.LookFrom(Flat(battle.GroundOf(home)), 130, 0);
        int before = map.Clock.HeldUntil(world.Tick);
        await Pick(BoonKind.Hold);
        Check("the sea needs no place", battle.BoonAim == null);
        await Skip(60);
        Check("one click holds it", map.Clock.HoldLeft(world.Tick) > 0 && battle.Tides.HoldLeft(battle.Now.Tick) > 0);
        Shoot("boons-held");
        await Skip(Boon.Of(BoonKind.Hold).Lasts);
        Check("after 30 seconds it moves again", map.Clock.HoldLeft(world.Tick) == 0 && map.Clock.HeldUntil(world.Tick) - before == Boon.Of(BoonKind.Hold).Lasts, $"{map.Clock.HeldUntil(world.Tick) - before}");
    }
}
