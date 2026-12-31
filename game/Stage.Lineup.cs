using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Development only: --strip=lineup puts every kind of --who on one field, in rows of --row, and takes them from the usual height, and with --near=METRES each of them from near too.
// --moves lets them walk. The order of the field is that of --who, from left to right and from behind to the front. tools/lineup.sh cuts them out.
public partial class Stage
{
    private async Task Lineup(Battle battle, int field, string[] who, Func<int, Task> frames)
    {
        World world = battle.Match.World;
        Map map = world.Map;
        int row = Option("row", "7").ToInt(), apart = Option("apart", "5").ToInt();
        int[] all = [.. who.Select((type, n) => world.Add(world.Types.Find(type), (byte)Option("side", "0").ToInt(), field + n % row * apart + (n / row - (who.Length - 1) / row / 2) * apart * map.Width))];
        foreach (int i in all) world.Give(new Command(world.Player[i], OrderKind.SetStance, (int)Stance.HoldFire, -1, [world.IdOf(i)]));
        await frames(3);
        Vector3 middle = all.Aggregate(Vector3.Zero, (sum, i) => sum + battle.PlaceOf(i)) / all.Length;
        UnitModels.Close = false;
        battle.LookFrom(new Vector2(middle.X, middle.Z), Option("high", "205").ToFloat(), 0);
        GetViewport().Disable3D = true; // what nobody saves is not drawn
        await frames(Option("after", "4").ToInt() * 15);
        if (OS.GetCmdlineUserArgs().Contains("--moves")) { foreach (int i in all) world.Give(new Command(world.Player[i], OrderKind.Move, world.CellOf(i) + 8 * map.Width, -1, [world.IdOf(i)])); await frames(25); }
        GetViewport().Disable3D = false;
        Vector2[] places = [];
        for (int n = 0; n < Option("count", "1").ToInt(); n++)
        {
            await frames(6);
            Camera3D eye = GetViewport().GetCamera3D();
            Vector2 centre = eye.UnprojectPosition(eye.GlobalPosition - eye.GlobalBasis.Z * 100); // whatever units it counts in: this is the middle of the picture
            places = [.. all.Select(i => eye.UnprojectPosition(battle.PlaceOf(i) + Vector3.Up * 1.5f) / (2 * centre) * GetViewport().GetTexture().GetSize())];
            GetViewport().GetTexture().GetImage().SavePng($"{folder}/above-{n:00}.png");
        }
        for (int n = 0; n < all.Length; n++)
        {
            Vector2 at = places[n];
            GD.Print($"PLACE {who[n]} {at.X:F0} {at.Y:F0}");
        }
        if (Option("near", "0").ToFloat() is not (> 0 and var near)) return;
        UnitModels.Close = true;
        foreach (int i in all)
        {
            _follow = (battle, () => battle.PlaceOf(i), near, Mathf.DegToRad(Option("turn", "25").ToFloat()), Mathf.DegToRad(Option("steep", "16").ToFloat()));
            battle.LookFrom(new Vector2(battle.PlaceOf(i).X, battle.PlaceOf(i).Z), 40, 0);
            GetViewport().Disable3D = true;
            await frames(8);
            GetViewport().Disable3D = false;
            await frames(3);
            GetViewport().GetTexture().GetImage().SavePng($"{folder}/near-{Array.IndexOf(all, i):00}-{who[Array.IndexOf(all, i)]}.png");
        }
    }
}
