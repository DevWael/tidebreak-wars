using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=transports: one click loads a ship or a helicopter, the number stands over it, one key lets everybody out.
public partial class SelfTest
{
    private async Task CheckTransports()
    {
        Battle battle = main.StartMatch(MatchSetup.Teams(Seed, "Wadden Sea", "1v1", BotLevel.Easy, true) with { Sea = SeaSpeed.HighWater });
        await Frames(6);
        HideWorld(battle);
        World world = battle.Match.World;
        Map map = world.Map;
        TransportLabels signs = main.Hud!.Part<TransportLabels>();
        PointerAdvice advice = main.Hud!.Part<PointerAdvice>();
        int home = map.Home(0, Mover.Land), harbour = map.Harbour(0);
        int Put(string type, byte player, int cell) => world.Add(world.Types.Find(type), player, cell);
        void Choose(params int[] units) { battle.Selected.Clear(); battle.Selected.UnionWith(units); battle.Lead(world.Type[units[0]]); }
        async Task Skip(double seconds) { battle.SkipTo(battle.Now.Tick + (int)(seconds * Tide.TicksPerSecond)); await Frames(4); }
        Vector2 On(int unit) => battle.Camera.UnprojectPosition(battle.Now.Place[unit]);
        void Look(int unit, float far) => battle.LookFrom(new Vector2(world.X[unit] / 1000f, world.Y[unit] / 1000f), far, 0);

        // A ship.
        int beach = Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.CanPark(Mover.Land, c) && map.NeverCloses(Mover.Land, c) && map.Region(Mover.Land, c) == map.Region(Mover.Land, home)).MinBy(c => map.Between(c, harbour));
        int ship = Put("drawbridge", Battle.Player, harbour);
        int[] party = [.. Enumerable.Range(0, 2).Select(n => Put("halberd", Battle.Player, beach + n * 4)), .. Enumerable.Range(0, 4).Select(n => Put("riflemen", Battle.Player, beach + 4 * map.Width + n * 3))];
        await Skip(0.5);
        Look(ship, 110);
        await Frames(4);
        Choose(party);
        await Over(On(ship));
        Check("the mouse says that they can go in, and for how many there is room", advice.Said == "Go in: room for 8" && signs.Signs.ContainsKey(ship), $"'{advice.Said}' {signs.Signs.Count}");
        await Click(On(ship), MouseButton.Right);
        await Frames(3);
        Check("one right-click sends them in", party.All(i => world.Order[i] == OrderKind.Enter), string.Join(" ", party.Select(i => world.Order[i])));
        Check("on their way the mouse still says the same", advice.Said == "Go in: room for 8", $"'{advice.Said}'");
        await Tap(Key.Key5, ctrl: true);
        bool told = false, others = false;
        Look(party[2], 60);
        for (int n = 0; n < 30 && !party.Any(world.IsAboard); n++)
        {
            await Skip(1);
            if (told || signs.Waiting.Count == 0) continue;
            told = signs.Waiting.All(i => party.Contains(i) && !battle.Now.Moving[i]);
            Shoot("transports-waiting");
            battle.Selected.Clear();
            await Frames(2);
            others = signs.Waiting.Count > 0;
            Choose(party);
        }
        Check("who stands and waits for the ship has a sign, only while he is selected", told && !others, $"{told} {others}");
        Look(ship, 80);
        await Frames(6);
        Shoot("transports-loading");
        for (int n = 0; n < 60 && !party.All(world.IsAboard); n++) await Skip(1);
        await Frames(6);
        Check("all are inside, nobody stands on the water, and the number is over the ship", party.All(i => world.IsAboard(i) && !battle.Now.Alive[i] && battle.Now.Aboard[i]) && signs.Signs.TryGetValue(ship, out var sign) && sign.Text == "8", $"{party.Count(world.IsAboard)} inside, signs {string.Join(" ", signs.Signs.Values)}");
        battle.Selected.Clear();
        await Tap(Key.Key5);
        Check("the number of their group takes the ship", battle.Selected.SetEquals([ship]), string.Join(" ", battle.Selected));
        Shoot("transports-full");
        int extra = Put("riflemen", Battle.Player, beach + 6 * map.Width);
        await Skip(0.3);
        Choose(extra);
        await Over(On(ship));
        await Click(On(ship), MouseButton.Right);
        await Frames(2);
        Check("a full one takes nobody, and the mouse says so", advice.Said == "Full" && world.Order[extra] == OrderKind.None, $"'{advice.Said}' {world.Order[extra]}");
        Choose(ship);
        Check("the button says that somebody is inside", battle.AnyoneInside);
        await Tap(Key.X);
        await Frames(2);
        await Skip(2.2);
        Look(ship, 80);
        await Frames(4);
        Shoot("transports-out");
        await Skip(9);
        Check("one key lets everybody out", party.All(i => world.Alive[i] && !world.IsAboard(i) && battle.Now.Alive[i]) && !battle.AnyoneInside, $"{party.Count(world.IsAboard)} inside");
        await Tap(Key.Key5);
        Check("and the group has them again", battle.Selected.IsSupersetOf(party), string.Join(" ", battle.Selected));

        // A helicopter comes down to them.
        int heli = Put("haversack", Battle.Player, home + 24);
        int[] men = [.. Enumerable.Range(0, 4).Select(n => Put("riflemen", Battle.Player, home + 30 * map.Width + n * 3))];
        await Skip(2.5);
        float high = battle.Now.Place[heli].Y, low = high;
        Look(heli, 100);
        await Frames(4);
        Choose(men);
        await Click(On(heli), MouseButton.Right);
        await Frames(3);
        for (int n = 0; n < 200 && !men.All(world.IsAboard); n++)
        {
            await Skip(0.2);
            low = Math.Min(low, battle.Now.Place[heli].Y);
            if (men.Count(world.IsAboard) is 1 or 2) { Look(heli, 70); await Frames(4); Shoot("transports-helicopter"); }
        }
        await Skip(3);
        Check("the helicopter comes, goes down, takes them in and rises", men.All(world.IsAboard) && low < high - 4 && battle.Now.Place[heli].Y > high - 1, $"{men.Count(world.IsAboard)} inside, {high:F1} {low:F1} {battle.Now.Place[heli].Y:F1}");
        Choose(heli);
        await Frames(4);
        Shoot("transports-card");
        await Tap(Key.Z, ctrl: true);
        await Tap(Key.X);
        Check("while planning, out is a step of the plan", battle.Planning && battle.LastOrder is { Kind: OrderKind.Leave, Queue: true } && men.All(world.IsAboard), $"{battle.LastOrder}");
        await Tap(Key.Z, ctrl: true);
        await Skip(6);
        Check("and lets them out again", !men.Any(world.IsAboard) && men.All(i => world.Alive[i]), $"{men.Count(world.IsAboard)} inside");

        async Task Over(Vector2 to)
        {
            Input.WarpMouse(Window(to));
            await Frames(1);
            Input.ParseInputEvent(new InputEventMouseMotion { Position = Window(to), GlobalPosition = Window(to) });
            await Frames(4);
        }
    }
}
