using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// --only=under: the floor of the sea is in nobody's way, what sinks stays, and the camera goes down only where it may. See docs/under-sea.md.
public partial class SelfTest
{
    private async Task CheckUnderSea()
    {
        // The floor of every map, from its heights alone.
        var wrong = new List<string>();
        foreach (MapPlan map in MapFile.All)
        {
            Landscape land = Landscape.Of(map.Title);
            SeaFloor floor = await land.Floor.Value!;
            int tall = 0, high = 0, same = 0;
            foreach (SeaFloor.Item one in floor.All)
            {
                float stands = one.Size * SeaShapes.HeightOf(one.Kind);
                bool bends = SeaShapes.Bends(one.Kind);
                if (one.Place.Y > -1.3f && !bends && stands > 0.56f || one.Place.Y > -1.3f && one.Kind == SeaKind.Kelp) tall++;
                if (one.Place.Y <= -1.4f && !bends && one.Place.Y + stands > -0.3f) high++;
                if (!float.IsFinite(stands) || one.Place.X < 0 || one.Place.Z < 0 || one.Place.X > land.MapWide || one.Place.Z > land.MapHigh) same++;
            }
            if (tall + high + same > 0) wrong.Add($"{map.Id}: {tall} too tall for flats, {high} reach the hulls, {same} nowhere");
            if (floor.Count is < 300 or > 90_000) wrong.Add($"{map.Id}: {floor.Count} things");
            GD.Print($"     {map.Id}: {floor.Climate}, {floor.Count} things, {floor.Homes.Count} shoals");
        }
        Check("nothing on the floor of the sea is in anybody's way", wrong.Count == 0, string.Join("; ", wrong));

        Battle battle = main.StartMatch(MatchSetup.Bases(Seed) with { Map = "Coral Isles", Sea = SeaSpeed.HighWater }, open: true); // no text
        await Frames(8);
        World world = battle.Match.World;
        battle.Paused = true;
        Vector3 deep = new(1150, 0, 684);
        battle.LookAt(new Vector2(deep.X, deep.Z));
        await Frames(4);
        Check("the camera of a battle never goes under", battle.Diving == null);
        battle.Paused = false;
        int ship = world.Add(world.Types.Find("groundswell"), 1, world.Map.CellAt(1_150_000, 684_000), quietly: true);
        battle.ReadForShow();
        await Until(() => battle.ReadyToBreak(world.TypeOf(ship)), 600);
        battle.Wreck(ship);
        await Until(() => battle.SunkShips.Count == 1, 200);
        Check("a ship that sinks is remembered, where it was and how it lay", battle.SunkShips is [{ } sunk] && Math.Abs(sunk.X - 1_150_000) < 9000 && Math.Abs(sunk.Y - 684_000) < 9000 && sunk.Player == 1);
        await Until(() => battle.Breaking.Staying == 1, 200);
        Check("and it stays", battle.Breaking.Staying == 1, $"{battle.Breaking.Staying}");

        // A net of the night is no ship: it leaves no wreck.
        int net = world.Add(world.Types.Find("snare"), 1, world.Map.CellAt(1_170_000, 700_000), quietly: true); // no text
        battle.ReadForShow();
        await Until(() => battle.ReadyToBreak(world.TypeOf(net)), 300);
        battle.Wreck(net);
        await Until(() => !world.Alive[net], 100);
        await Frames(6);
        Check("a net that is cut is no sunken ship", net >= 0 && battle.SunkShips.Count == 1 && battle.Breaking.Staying == 1, $"{net} {battle.SunkShips.Count} {battle.Breaking.Staying}");
        Sunk[] known = [.. battle.SunkShips];
        Check("a replay that begins later knows what had sunk before", new SunkList(known).Until(world.Tick).SequenceEqual(known) && new SunkList(known).Until(known[0].Tick - 1).Length == 0);

        // Down with the camera of the photo mode, and up again.
        main.BeginPhoto();
        PhotoMode photo = main.Photo!;
        photo.Pose(new Vector3(1140, battle.WaterLevel - 4, 690), -1, 0, 60);
        await Frames(3);
        Check("the camera of a photo goes under, and sees no sea from above there", !battle.SeaShown && battle.Diving is { Near: true, Under: true } && photo.Eye.Place.Y < battle.WaterLevel - 2 && (battle.SeaFloor!.Drawn > 0 || Video.Get(Setting.Scenery) == 0), $"{photo.Eye.Place} {battle.Diving?.Near} {battle.Diving?.Under} {battle.SeaFloor?.Drawn}");
        photo.Pose(new Vector3(1140, battle.WaterLevel - 90, 690), -1, 0, 60);
        await Frames(3);
        Check("but never into the ground", photo.Eye.Place.Y > battle.FloorBelow(photo.Eye.Place) + 0.5f, $"{photo.Eye.Place}");
        main.EndPhoto();
        await Frames(3);
        Check("and nothing of it is left above", battle.SeaShown && battle.Diving is { Near: false, Visible: false } && battle.Camera.Far > 300, $"{battle.Camera.Far}");
    }
}
