using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The parts of the battle for the page of the parts: each cut out of a real match, so that they are always what the player sees. --only=parts-battle</summary>
public sealed partial class Screens
{
    private async Task BattleParts()
    {
        if (!Wants("parts-battle")) return;
        Open(MatchSetup.Bases(5, BotLevel.Hard, BotLevel.Easy) with { Boons = true });
        Settings.Set(Habit.Hints, false);
        _battle.SkipTo(8400);
        await Pass(7);
        BuildMenu menu = main.Hud!.Part<BuildMenu>();
        SelectionPanel panel = main.Hud.Part<SelectionPanel>();
        TideClock clock = main.Hud.Part<TideClock>();
        World world = _battle.Match.World;
        var player = _battle.Match.Players[Battle.Player];
        player.Queue.Clear();
        player.Money = 900;
        List<Image> cards = [], tabs = [], orders = [], calls = [];

        // Cards of buildings: ready, one that stands and is the only one, and one that is locked.
        _battle.OpenPage(Tab.Structures);
        int command = Mine(i => world.Types[_battle.Now.Type[i]].Role == Role.Command);
        if (command >= 0) player.Queue.Add(new Job(Type("heat-plant"), world.IdOf(command), 650, 0, JobState.Ready));
        await Pass(1);
        BaseView own = _battle.Base!;
        await Cards(i => own.Jobs.Any(j => j.Type == i), i => own.Lack[i] == Lack.OnlyOne || own.Has(i), i => own.Lack[i] == Lack.NeedsBuilding);
        // Ready on another page, and that one in the hand.
        await Tabs(Tab.Vehicles);
        _battle.StartPlacing(Type("heat-plant"));
        await Cards(i => _battle.Placing == i);
        _battle.CancelJob(Type("heat-plant"));

        // Cards of vehicles: at rest, pointed at, at work, too dear.
        player.Money = 2400;
        _battle.OpenPage(Tab.Vehicles);
        foreach (string id in (string[])["bulwark", "mule", "bulwark"]) _battle.Build(Type(id));
        await Pass(2);
        own = _battle.Base!;
        player.Money = 900;
        await Pass(1);
        own = _battle.Base!;
        bool Rests(int i) => own.Lack[i] == Lack.None && !own.Jobs.Any(j => j.Type == i);
        await Cards(i => Rests(i) && own.Money >= own.Price[i], i => own.Jobs.Any(j => j.Type == i), i => Rests(i) && own.Money < own.Price[i]);
        int hot = menu.Pictures.Keys.FirstOrDefault(i => Rests(i) && own.Money >= own.Price[i], -1);
        if (hot >= 0) { await Mouse(menu.Pictures[hot].GetCenter()); cards.Add(await Cut(menu.Pictures[hot])); }
        await Tabs(Tab.Vehicles);
        await Tabs(Tab.Infantry);

        // The card of one unit, and of many, with their orders.
        await Mouse(new Vector2(960, 470));
        int unit = Mine(i => TypeName(i) is "halberd" or "bulwark");
        if (unit >= 0) { _battle.SelectOnly(unit); await Pass(1); orders.Add(await Cut(panel.Card)); }
        _battle.SelectAll(Mover.Land);
        await Pass(1);
        orders.Add(await Cut(panel.Card));
        Rect2 key = panel.Buttons.Values.FirstOrDefault();
        if (key.Size != Vector2.Zero) { await Mouse(key.GetCenter()); orders.Add(await Cut(key.Grow(4))); await Mouse(new Vector2(960, 470)); }

        // The clock at rest, and with an alarm: the weapon of the enemy is ready in less than a minute.
        calls.Add(await Cut(clock.Box));
        int theirs = world.Map.Home(1, Mover.Land);
        int Near(int type) => Enumerable.Range(0, Map.Cells).Where(c => world.CanPlace(type, c)).MinBy(c => world.Map.Between(c, theirs));
        foreach (string id in (string[])["fusion-plant", "fusion-plant", "missile-silo"]) world.Add(Type(id), 1, Near(Type(id)));
        _battle.SkipTo(_battle.Now.Tick + Power.FirstCharge - 25 * Tide.TicksPerSecond);
        await Pass(1);
        calls.Add(await Cut(clock.Box));
        main.Preview("parts"); // no text
        await Frames(2);
        GetTree().Root.FindChildren("*", "Control", true, false).OfType<PartsScreen>().Last().ShowBattle([cards, tabs, orders, calls]);
        await Save("parts-battle", 6);

        async Task Cards(params Func<int, bool>[] wanted)
        {
            foreach (Func<int, bool> which in wanted) if (menu.Pictures.Keys.Order().FirstOrDefault(which, -1) is >= 0 and var index) cards.Add(await Cut(menu.Pictures[index]));
        }
        async Task Tabs(Tab tab)
        {
            _battle.OpenPage(tab);
            await Pass(1);
            Rect2 row = menu.Buttons.Where(b => b.Key != Act.Wall && b.Key != Act.Repair && b.Key != Act.Sell).Select(b => b.Value).Aggregate((a, b) => a.Merge(b));
            tabs.Add(await Cut(row.Grow(4)));
        }
        async Task<Image> Cut(Rect2 box)
        {
            await Frames(3);
            Rect2 on = GetViewport().GetScreenTransform() * box;
            using Image all = GetViewport().GetTexture().GetImage();
            return all.GetRegion(new Rect2I((Vector2I)on.Position.Round(), (Vector2I)on.Size.Round()).Intersection(new Rect2I(Vector2I.Zero, all.GetSize())));
        }
        Task Mouse(Vector2 at) => this.Mouse(at.X, at.Y);
    }
}
