using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=upgrades: an upgrade is bought with one click like a unit, only once, leaves the page with the last of them, and stands in the card under the mouse of the units that have it.
public partial class SelfTest
{
    private async Task CheckUpgrades()
    {
        await Press("Easy");
        MatchChoice.SetCountry("usa");
        MatchChoice.SetEnemy("russia");
        await Press("START");
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused));
        Battle battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        HideWorld(battle);
        await Frames(4);
        World world = battle.Match.World;
        Match match = battle.Match;
        BuildMenu menu = main.Hud!.Part<BuildMenu>();
        SelectionPanel panel = main.Hud!.Part<SelectionPanel>();
        BaseView own = battle.Base!;
        int home = world.Map.Home(0, Mover.Land);
        Upgrade Of(string id) => world.Types.Upgrades.First(u => u.Id == id);
        Upgrade arc = Of("arc-rounds"), pack = Of("shield-packs");
        int Jobs(Upgrade upgrade) => own.Jobs.Count(j => j.Type == upgrade.Type.Index);
        async Task<int> Put(string id, int player, int cell)
        {
            battle.Paused = true;
            await Frames(3);
            battle.Rest().Wait(); // the last tick may still be on its way
            int unit = world.Add(world.Types.Find(id), (byte)player, cell);
            world.Stances[unit] = Stance.HoldFire;
            battle.Paused = false;
            await Until(() => battle.Now.Count > unit && battle.Now.Alive[unit], 60);
            return unit;
        }
        void Keep() { for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Kind[i] == Mover.Fixed) world.Health[i] = world.TypeOf(i).Health * 100; } // or the match could end before the test
        async Task<bool> Goes(Func<bool> done, int seconds)
        {
            for (int n = 0; n < seconds * 5 && !done() && match.Winner < 0; n++) { Keep(); battle.SkipTo(world.Tick + 4); await Frames(1); }
            await Frames(4);
            return done();
        }

        // Where they stand.
        await Click(menu.PageBox(Tab.Vehicles).GetCenter(), MouseButton.Left);
        await Frames(3);
        int[] offers = own.Offers(Tab.Vehicles);
        Check("the upgrade stands on the page of the units that get it, after all of them", battle.OpenTab == Tab.Vehicles && offers.Length > 0 && offers[^1] == arc.Type.Index && menu.Pictures.ContainsKey(arc.Type.Index), string.Join(' ', offers));
        Check("nobody is offered what belongs to others", !Enum.GetValues<Tab>().SelectMany(own.Offers).Any(t => world.Types[t].Upgrade is { } u && u.Army is not ("nato" or "usa")));
        Check("without the technology building it only says what it needs", own.Lack[arc.Type.Index] != Lack.None && own.Why(arc.Type.Index).Length > 0);
        foreach ((string id, int right) in new[] { ("fusion-plant", -14), ("fusion-plant", -28), ("radar-uplink", 14), ("barracks", 28) }) await Put(id, 0, home + 24 * Map.Width + right);
        match.Players[0].Money = 20_000;
        await Goes(() => own.Lack[arc.Type.Index] == Lack.None, 5);

        // The mouse says what it does, and one click buys.
        Vector2 at = menu.Pictures[arc.Type.Index].GetCenter();
        Check("the mouse says what it does in one sentence", menu.TipAt(at)?.Tip is { } tip && tip.Title == arc.Name && tip.Text == arc.Text);
        await Click(at, MouseButton.Left);
        await Until(() => Jobs(arc) > 0, 90);
        await Click(at, MouseButton.Left);
        await Click(at, MouseButton.Left, shift: true);
        await Goes(() => false, 1);
        Check("one click buys it, and more clicks change nothing", Jobs(arc) == 1, $"{Jobs(arc)}");
        Shoot("upgrade-ordered");
        await Click(at, MouseButton.Right);
        await Goes(() => Jobs(arc) == 0, 2);
        Check("a right-click takes it back", Jobs(arc) == 0 && !own.Has(arc.Type.Index));
        Dictionary<int, Rect2> stood = new(menu.Pictures);
        await Click(at, MouseButton.Left);
        await Goes(() => own.Has(arc.Type.Index), 60);
        Check("then it is there", own.Has(arc.Type.Index) && world.HasUpgrade(0, arc) && Jobs(arc) == 0);
        await Frames(3);
        Check("the last upgrade of a page leaves it, and nothing else has moved", own.Offers(Tab.Vehicles).SequenceEqual(offers[..^1]) && menu.Pictures.Count == offers.Length - 1 && menu.Pictures.All(p => p.Value.IsEqualApprox(stood[p.Key])));
        int given = battle.OrdersGiven;
        await Click(at, MouseButton.Left);
        await Click(at, MouseButton.Right);
        Check("a click where it stood orders nothing", battle.OrdersGiven == given && Jobs(arc) == 0);
        Shoot("upgrade-bought");

        // The same with keys.
        await Click(menu.PageBox(Tab.Infantry).GetCenter(), MouseButton.Left);
        await Frames(3);
        int place = Array.IndexOf(own.Offers(Tab.Infantry), pack.Type.Index);
        Check("the key of the page and a number buy it too", BuildMenu.NumberOf(place) != null, $"{place}");
        Key page = Keys.Get(Act.Infantry).Code;
        Hold(page, true);
        await Frames(3);
        await Tap(Key.Key0 + (place + 1) % 10, shift: place >= 10);
        Hold(page, false);
        await Until(() => Jobs(pack) > 0, 90);
        Check("it is ordered", Jobs(pack) == 1, own.Why(pack.Type.Index));
        await Goes(() => own.Has(pack.Type.Index), 60);

        // The card.
        int front = world.Map.Front(0), tank = await Put("halberd", 0, front), squad = await Put("riflemen", 0, front + 8), enemy = await Put("bulwark", 1, front + 24 * Map.Width);
        battle.SelectOnly(tank);
        await Frames(4);
        string[] Has() => [.. (panel.TipAt(panel.PictureBox.GetCenter())?.Tip.Card?.Lines ?? []).Select(l => l.Name).Where(n => world.Types.Upgrades.Any(u => u.Name == n))];
        Check("the card of a tank says under the mouse what it has been given", Has().SequenceEqual([arc.Name]), string.Join(' ', Has()));
        Shoot("upgrade-card");
        battle.SelectOnly(squad);
        await Frames(4);
        Check("soldiers have another one", Has().SequenceEqual([pack.Name]), string.Join(' ', Has()));
        Check("the shield is full", battle.Now.Guard[squad] > 0.99f && battle.Now.Guard[tank] < 0);
        Check("an enemy without upgrades shows none", battle.Now.Upgrades[enemy] == 0);

        // All the others on the units of both sides, in a fight, so that every look is drawn once.
        battle.Paused = true;
        await Frames(3);
        foreach (Upgrade upgrade in world.Types.Upgrades) world.Grant(upgrade.Army is "nato" || Country.Find(upgrade.Army)?.Union == Union.Nato ? 0 : 1, upgrade);
        battle.Paused = false;
        foreach ((string id, int n) in new[] { "steppe-raider", "skiff-lancer", "kestrel", "panther" }.Select((id, n) => (id, n))) world.Stances[await Put(id, 0, front + 10 * (n + 2))] = Stance.Guard;
        foreach ((string id, int n) in new[] { "conscripts", "mule", "bulwark" }.Select((id, n) => (id, n))) world.Stances[await Put(id, 1, front + 24 * Map.Width + 10 * (n + 1))] = Stance.Guard;
        battle.LookFrom(new Vector2(world.X[tank] / 1000f, world.Y[tank] / 1000f), 90, 0);
        await Frames(30);
        for (int n = 0; n < 6 && match.Winner < 0; n++) { Keep(); battle.SkipTo(world.Tick + 20); await Frames(6); }
        Check("both sides show what they have", Enumerable.Range(0, battle.Now.Count).Any(i => battle.Now.Alive[i] && battle.Now.Player[i] == 0 && battle.Now.Upgrades[i] != 0));
        Shoot("upgrade-fight");
    }
}
