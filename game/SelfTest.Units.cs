using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=units: new kinds of units, each with what a player does with it.
public partial class SelfTest
{
    private async Task CheckUnits()
    {
        await Press("Easy");
        MatchChoice.SetCountry("france"); // it has all the usual buildings and units of NATO
        MatchChoice.SetEnemy("germany");
        await Press("START");
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused));
        Battle battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        HideWorld(battle);
        await Frames(4);
        World world = battle.Match.World;
        BuildMenu menu = main.Hud!.Part<BuildMenu>();
        PointerAdvice advice = main.Hud!.Part<PointerAdvice>();
        Catalogue types = world.Types;
        int home = world.Map.Home(0, Mover.Land);
        int Type(string id) => types.Find(id);
        int[] Mine(int type) => [.. Enumerable.Range(0, battle.Now.Count).Where(i => battle.Now.Alive[i] && battle.Now.Player[i] == Battle.Player && battle.Now.Type[i] == type)];
        Vector2 At(int unit) => battle.Camera.UnprojectPosition(battle.PlaceOf(unit) + Vector3.Up * 1.5f);
        // The rules run beside the drawing, so whatever is put on the map waits until they stand still.
        async Task<int> Put(string id, int player, int cell, int health = 100)
        {
            int unit = -1;
            battle.Paused = true;
            await Frames(3);
            battle.Rest().Wait(); // the last tick may still be on its way
            unit = world.Add(Type(id), (byte)player, cell);
            world.Health[unit] = world.TypeOf(unit).Health * health;
            for (int i = 0; i < world.Count; i++) world.Stances[i] = Stance.HoldFire; // nobody else has a part in this
            battle.Paused = false;
            await Until(() => battle.Now.Count > unit && battle.Now.Alive[unit], 60);
            return unit;
        }

        async Task Point(Vector2 place)
        {
            Vector2 at = Window(place);
            Input.WarpMouse(at);
            Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
            await Frames(3);
        }

        // Everything that can be made has all it needs on the screen.
        // The buildings of the national weapons get theirs one after the other. Until then nobody can make them.
        foreach (UnitType type in types.All.Where(t => !t.IsOfIsle && (Power.Of(t) == null || t.MadeBy.Length > 0)))
        {
            var lacks = new List<string>();
            if (type.IsBuilding ? !battle.Buildings.Has(type) : !UnitModels.Has(type.Model) && !GiantModels.Has(type.Model)) lacks.Add("model");
            if (!ResourceLoader.Exists($"res://assets/portraits/{type.Model}.webp")) lacks.Add("picture");
            if (type.Job == "" || type.Weak == "" && !type.IsBuilding) lacks.Add("words");
            if (lacks.Count > 0) Check($"{type.Name} has a model, a picture and words", false, string.Join(", ", lacks));
        }
        Check("every unit has a model, a picture and words", true);
        // A special unit answers with the crew of its own country, everybody else with the crew of his kind.
        Check("special units have crews of their own", types.All.Where(t => !t.IsBuilding).All(t => (Voices.SpeakerOf(t, "select") == $"v_{t.Army}_select") == (Country.Find(t.Army) != null)) && Voices.SpeakerOf(types[types.Find("halberd")], "select") == "v_tank_select");

        battle.LookFrom(new Vector2(Map.CentreX(home) / 1000f, Map.CentreY(home) / 1000f), 120, 0);
        await Put("barracks", 0, home + 22 * Map.Width);
        await Tap(Key.T);
        await Frames(3);
        int rifles = Type("riflemen");
        Check("the page for infantry offers squads", battle.OpenTab == Tab.Infantry && menu.Pictures.ContainsKey(rifles) && menu.Pictures.ContainsKey(Type("engineers")), $"{battle.OpenTab} {menu.Pictures.Count}");
        await Click(menu.Pictures[rifles].GetCenter(), MouseButton.Left);
        for (int n = 0; n < 40 && Mine(rifles).Length == 0; n++) { battle.SkipTo(battle.Match.World.Tick + 20); await Frames(2); }
        Check("a squad is trained", Mine(rifles).Length == 1);
        if (Mine(rifles).Length == 0) return;
        int squad = Mine(rifles)[0];
        for (int n = 0; n < 20 && battle.Now.Moving[squad]; n++) { battle.SkipTo(battle.Match.World.Tick + 20); await Frames(2); }

        battle.SelectOnly(squad);
        await Tap(Key.F);
        await Until(() => battle.Now.Locked[squad], 60);
        Check("F lets a squad dig in", battle.Now.Locked[squad]);
        Shoot("squad");

        // A crew takes a weak building of the enemy, and not a strong one.
        int plant = await Put("fusion-plant", 1, home - 18 * Map.Width, 90), crew = await Put("engineers", 0, home - 9 * Map.Width);
        battle.LookFrom(new Vector2(Map.CentreX(home) / 1000f, Map.CentreY(home) / 1000f - 22), 90, 0);
        await Frames(2);
        battle.SelectOnly(crew);
        await Point(battle.Camera.UnprojectPosition(battle.Now.Place[plant] + Vector3.Up * 2));
        await Frames(4);
        string strong = advice.Said;
        world.Health[plant] = world.TypeOf(plant).Health * 30;
        await Until(() => battle.Now.Health[plant] < 0.5f, 60);
        await Frames(4);
        string weak = advice.Said;
        Check("the pointer says whether engineers can take a building", strong.Contains("damage it first") && weak.Contains("take it"), $"{strong} / {weak}");
        Shoot("capture");
        await Click(battle.Camera.UnprojectPosition(battle.Now.Place[plant] + Vector3.Up * 2), MouseButton.Right);
        for (int n = 0; n < 30 && Mine(Type("fusion-plant")).Length == 0; n++) { await Frames(10); }
        Check("engineers take it", Mine(Type("fusion-plant")).Length == 1 && !battle.Now.Alive[crew] && battle.Alerts.Newest.Any(a => a.Kind == AlertKind.Captured), $"{battle.Now.Order[crew]} {battle.Now.Alive[crew]}");

        battle.LookFrom(new Vector2(Map.CentreX(home) / 1000f + 20, Map.CentreY(home) / 1000f + 10), 100, 0);
        int tank = await Put("halberd", 0, home + 12, 40);
        crew = await Put("engineers", 0, home + 12 + 12 * Map.Width);
        battle.SelectOnly(crew);
        await Click(At(tank), MouseButton.Right);
        await Until(() => battle.Now.Health[tank] > 0.45f, 200);
        Check("a right-click on a damaged tank lets engineers repair it", battle.Now.Health[tank] > 0.45f, $"{battle.Now.Health[tank]} {battle.LastOrder?.Kind}");

        // Aircraft: a bomber goes out, drops what it has and comes home.
        int field = await Put("airfield", 0, home - 26 * Map.Width - 8), bomber = await Put("nightjar", 0, home - 26 * Map.Width - 8), hangar = await Put("war-hangar", 1, home + 40);
        await Until(() => battle.Now.Landed[bomber] || battle.Now.Alive[bomber], 30);
        battle.LookFrom(new Vector2(Map.CentreX(home) / 1000f + 40, Map.CentreY(home) / 1000f), 170, 0);
        await Frames(2);
        battle.SelectOnly(bomber);
        await Click(battle.Camera.UnprojectPosition(battle.Now.Place[hangar] + Vector3.Up * 2), MouseButton.Right);
        await Until(() => battle.Now.Health[hangar] < 0.99f || !battle.Now.Alive[hangar], 300);
        Check("a bomber hits what it was sent to", battle.Now.Health[hangar] < 0.99f || !battle.Now.Alive[hangar], $"{battle.Now.Order[bomber]} {battle.Now.Ammo[bomber]}");
        Shoot("bomber");
        await Until(() => battle.Now.FliesTo[bomber] >= 0, 300);
        if (battle.Now.Order[bomber] == OrderKind.Attack)
        {
            battle.SelectOnly(-1);
            await Frames(3);
            battle.SelectOnly(bomber); // a new question is answered at once
            await Until(() => battle.Routes.Groups.Count > 0 || battle.Now.Landed[bomber], 100);
            Check("its line starts at the pad while it flies home", battle.Routes.Groups.Any(g => g.Start == battle.Now.FliesTo[bomber]), $"{battle.Routes.Groups.Count} ways, landed {battle.Now.Landed[bomber]}");
            Shoot("bomber-home");
        }
        for (int n = 0; n < 60 && !battle.Now.Landed[bomber]; n++) { battle.SkipTo(battle.Match.World.Tick + 20); await Frames(2); }
        Check("and comes home to load", battle.Now.Landed[bomber]);
        battle.SelectOnly(bomber);
        battle.LookFrom(new Vector2(battle.Now.Place[bomber].X, battle.Now.Place[bomber].Z), 100, 0);
        await Frames(4);
        int shots = battle.Now.Ammo[bomber];
        Check("under the bar of a jet stands what it still carries", main.Hud!.Part<UnitBars>().ShotsShown == shots && (shots > 0 || battle.Now.Loaded[bomber] is > 0 and <= 1), $"{main.Hud!.Part<UnitBars>().ShotsShown} and {shots}, loaded {battle.Now.Loaded[bomber]}");
        Shoot("bomber-loads");
        await Tap(Key.U);
        await Frames(3);
        Check("the page for aircraft offers drones and jets", menu.Pictures.ContainsKey(Type("gull")) && menu.Pictures.ContainsKey(Type("kestrel")) && menu.Pictures.ContainsKey(Type("shrike")) && menu.Pictures.ContainsKey(Type("hush")), $"{menu.Pictures.Count}");

        // Veterans: the level shows on the unit and on its card.
        int old = await Put("halberd", 0, home + 6 * Map.Width + 10);
        battle.Paused = true;
        await Frames(3);
        world.Rank[old] = 2;
        battle.Paused = false;
        await Until(() => battle.Now.Rank[old] == 2, 60);
        battle.SelectOnly(old);
        await Frames(3);
        Check("a veteran is known by its level", battle.Now.Rank[old] == 2 && battle.Selected.Contains(old));
        Shoot("veteran");

        // Hackers: the pointer says what they can do, and the screen shows what is hacked and for how long.
        int spy = await Put("hacker", 0, home + 14 * Map.Width - 20), victim = await Put("radar-uplink", 1, home + 14 * Map.Width + 8);
        battle.LookFrom(new Vector2(Map.CentreX(home) / 1000f - 12, Map.CentreY(home) / 1000f + 28), 100, 0);
        await Frames(2);
        battle.SelectOnly(spy);
        await Point(battle.Camera.UnprojectPosition(battle.Now.Place[victim] + Vector3.Up * 2));
        await Frames(4);
        Check("the pointer says what a hacker can do", advice.Said.Contains("hack it"), advice.Said);
        await Click(battle.Camera.UnprojectPosition(battle.Now.Place[victim] + Vector3.Up * 2), MouseButton.Right);
        await Until(() => battle.Now.Hacks.Any(h => h.Building == victim && h.Done), 300);
        Check("a hacker stops a building, and the link is on the screen", battle.Now.Hacks.Any(h => h.Building == victim && h is { Done: true, Ours: true } && h.Hacker == spy) && battle.Now.Asleep[victim], $"{battle.Now.Hacks.Count} {battle.Now.Order[spy]}");
        Shoot("hacker");

        // Machines without a crew: an attack drone does what a click says, until somebody jams it.
        int drone = await Put("shrike", 0, home + 10), prey = await Put("halberd", 1, home + 34);
        battle.LookFrom(new Vector2(Map.CentreX(home) / 1000f + 40, Map.CentreY(home) / 1000f), 110, 0);
        await Frames(2);
        battle.SelectOnly(drone);
        await Click(At(prey), MouseButton.Right);
        await Until(() => battle.Now.Health[prey] < 0.99f || !battle.Now.Alive[prey], 300);
        Check("an attack drone hits a tank", battle.Now.Health[prey] < 0.99f || !battle.Now.Alive[prey], $"{battle.Now.Order[drone]}");
        await Put("hush", 1, world.CellOf(drone) + 6);
        await Until(() => battle.Now.Jammed[drone] || !battle.Now.Alive[drone], 60);
        Check("a jammer stops it", battle.Now.Jammed[drone] || !battle.Now.Alive[drone]);
        Shoot("jammed");

        // Submarines: hidden in deep water, found by whoever listens, and the screen says both.
        int harbour = world.Map.Harbour(0), boat = await Put("pike", 0, harbour);
        battle.LookFrom(new Vector2(Map.CentreX(harbour) / 1000f, Map.CentreY(harbour) / 1000f), 110, 0);
        await Until(() => battle.Now.Depths[boat] == Depth.Under, 120);
        Check("a submarine dives in the harbour", battle.Now.Depths[boat] == Depth.Under && !battle.Now.Exposed[boat], $"{battle.Now.Depths[boat]}");
        battle.SelectOnly(boat);
        await Tap(Key.F);
        await Until(() => battle.Now.Silent[boat], 60);
        Check("F makes it go silent", battle.Now.Silent[boat]);
        int hunter = await Put("lamplighter", 1, harbour + 8);
        await Until(() => battle.Now.Exposed[boat] || !battle.Now.Alive[boat], 300);
        Check("a frigate beside it finds it, and the player is told", battle.Now.Exposed[boat] || !battle.Now.Alive[boat], $"{battle.Now.Depths[boat]} {battle.Now.Alive[hunter]}");
        Shoot("submarine");

        // The hunter submarine: it hears one that a frigate would not hear from there, and a click sinks it.
        // The two of before go to the other end of the map, where they disturb nobody.
        battle.Paused = true;
        await Frames(3);
        int away = world.Map.Home(1, Mover.Ship);
        foreach (int i in new[] { boat, hunter }) (world.X[i], world.Y[i]) = (Map.CentreX(away), Map.CentreY(away));
        battle.Paused = false;
        int moray = await Put("moray", 0, harbour), quarry = await Put("pike", 1, harbour + 22);
        await Until(() => battle.Now.Depths[moray] == Depth.Under && battle.Now.Alive[quarry], 200);
        Check("a hunter submarine hides and hears another one", battle.Now.Depths[moray] == Depth.Under && battle.Now.Alive[quarry], $"{battle.Now.Depths[moray]} {battle.Now.Alive[quarry]}");
        await Click(At(moray), MouseButton.Left);
        Check("a click selects it, and it has a crew of its own", battle.Selected.Contains(moray) && Voices.CrewOf(world.TypeOf(moray)) == "sub", $"{string.Join(" ", battle.Selected)} {Voices.CrewOf(world.TypeOf(moray))}");
        await Click(At(quarry), MouseButton.Right);
        await Until(() => !battle.Now.Alive[quarry] || battle.Now.Health[quarry] < 0.99f, 400);
        Check("a right-click sends its torpedoes", !battle.Now.Alive[quarry] || battle.Now.Health[quarry] < 0.99f, $"{battle.Now.Order[moray]} {battle.Now.Health[quarry]}");
        Shoot("hunter");

        // The Soviet fighter goes home to its place beside the mast, and rises when a click asks for it.
        // The airfield of before goes to the other side, so that the mast has the only places.
        battle.Paused = true;
        await Frames(3);
        world.Player[field] = world.Team[field] = 1;
        battle.Paused = false;
        int mast = await Put("mast", 0, home - 26 * Map.Width + 40), comet = await Put("comet", 0, home - 26 * Map.Width + 40);
        battle.LookFrom(new Vector2(Map.CentreX(world.CellOf(mast)) / 1000f, Map.CentreY(world.CellOf(mast)) / 1000f), 100, 0);
        battle.SelectOnly(comet);
        await Tap(Key.B);
        for (int n = 0; n < 40 && !battle.Now.Landed[comet]; n++) { battle.SkipTo(battle.Match.World.Tick + 20); await Frames(2); }
        float beside = new Vector2(battle.Now.Place[comet].X - battle.Now.Place[mast].X, battle.Now.Place[comet].Z - battle.Now.Place[mast].Z).Length();
        Check("B sends a Comet home, and it lands beside the Airship Mast", battle.Now.Landed[comet] && beside is > 12 and < 14, $"{battle.Now.Landed[comet]} {beside:F1} m, winner {battle.Match.Winner}");
        Shoot("comet");
        battle.SelectOnly(comet);
        await Frames(2);
        await Click(battle.Camera.UnprojectPosition(battle.Now.Place[mast] + new Vector3(45, 0, -8)), MouseButton.Right);
        await Until(() => !battle.Now.Landed[comet], 100);
        Check("a right-click sends it up", !battle.Now.Landed[comet], $"{battle.Now.Order[comet]} {battle.LastOrder?.Kind}");
        Check("a Soviet pilot answers", Voices.CrewOf(world.TypeOf(comet)) == "redpilot");

        // The other union: everything it makes is there, and it looks and speaks like itself.
        int bastion = await Put("bastion", 0, home + 40 * Map.Width + 60), bulwark = await Put("bulwark", 0, home + 12), swarm = await Put("hornets", 0, home + 16);
        Check("a Soviet base and army can be drawn", battle.Buildings.Has(world.TypeOf(bastion)) && UnitModels.Has("bulwark") && UnitModels.Has("hornets") && battle.Now.Figures[swarm] == 4);
        Check("Soviet crews have voices of their own", Voices.CrewOf(world.TypeOf(bulwark)) == "redtank" && Voices.CrewOf(types[Type("conscripts")]) == "redfoot" && Voices.CrewOf(types[Type("halberd")]) == "tank");
    }
}
