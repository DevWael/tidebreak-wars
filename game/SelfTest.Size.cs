using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=size: a match on the largest map there can be, and one on a small map after it.
public partial class SelfTest
{
    private async Task CheckSize()
    {
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed) with { Map = Map.PracticeEight });
        await Frames(6);
        HideWorld(battle);
        Rect2 box = main.Hud!.MapBox;
        Check("a square map stays square on the minimap", Math.Abs(box.Size.X - box.Size.Y) < 1 && Fits(), box.ToString());
        Vector3 start = battle.Focus;
        Shoot("size-start");
        await Tap(Key.Q);
        int tanks = battle.Selected.Count;
        await Click(box.Position + box.Size * new Vector2(0.9f, 0.66f), MouseButton.Left);
        await Frames(2);
        Vector3 far = battle.Focus;
        Check("a click on the minimap goes to the other end of a map of 2 km", Math.Abs(far.X - 0.9f * 2048) < 25 && Math.Abs(far.Z - 0.66f * 2048) < 25, $"{start} {far}");
        await Click(box.Position + box.Size * new Vector2(0.88f, 0.66f), MouseButton.Right);
        await Frames(3);
        World world = battle.Match.World;
        int[] sent = [.. battle.Selected.Where(i => battle.Now.Team[i] == Battle.Player && world.GoalOf(i) >= 0)];
        Check("a right-click there sends the army across the whole map", tanks > 0 && sent.Length > 0 && sent.All(i => world.Map.CentreX(world.GoalOf(i)) is > 1_700_000 and < 1_900_000), $"{tanks} chosen, {sent.Length} sent");
        Vector3 before = battle.Now.Place[sent[0]];
        battle.SkipTo(battle.Now.Tick + 400);
        await Until(() => battle.Now.Place[sent[0]].DistanceTo(before) > 60, 60);
        Check("and it is under way", battle.Now.Place[sent[0]].DistanceTo(before) > 60, $"{battle.Now.Place[sent[0]].DistanceTo(before):F0} m");
        await Click(box.End - new Vector2(2, 2), MouseButton.Left);
        await Frames(3);
        Check("the view ends at the border", battle.Focus.X is > 2000 and <= 2038 && battle.Focus.Z is > 2000 and <= 2038, battle.Focus.ToString());
        Shoot("size-corner");

        string strange = "";
        foreach (UnitType type in Enumerable.Range(0, world.Types.Count).Select(t => world.Types[t]))
            for (int wide = 40; wide < 900; wide += 7)
                try { _ = Look.PartOf(type, new Vector2(512, 384), new Vector2(wide / 1.3f, 97)); } catch (ArgumentException) { strange = $"{type.Id} {wide}"; }
        Check("a tile of every width shows its unit", strange == "", strange);

        Viewport view = main.GetViewport();
        Graphics.Pretended = (0, 2, 2);
        Graphics.Set(Quality.Low, 0.8f);
        await Until(() => view.Scaling3DScale > 0.79f, 120);
        float sharp = view.Scaling3DScale;
        Graphics.Pretended = (1, 1, 2); // and nobody tells
        await Until(() => view.Scaling3DScale < 0.5f, 240);
        float coarse = view.Scaling3DScale;
        Graphics.Pretended = (0, 2, 2);
        await Until(() => view.Scaling3DScale > 0.79f, 240);
        Check("a window that goes over to another screen and back is as sharp as each of them", Mathf.IsEqualApprox(sharp, 0.8f) && Mathf.IsEqualApprox(coarse, 0.4f) && Mathf.IsEqualApprox(view.Scaling3DScale, 0.8f), $"{sharp} {coarse} {view.Scaling3DScale}");
        Graphics.Pretended = null;
        Graphics.Set(Quality.Low, 0.1f);

        battle = main.StartMatch(MatchSetup.Bases(Seed));
        await Frames(6);
        HideWorld(battle);
        box = main.Hud!.MapBox;
        await Click(box.End - new Vector2(2, 2), MouseButton.Left);
        await Frames(3);
        Check("after it a small map has its own size again", battle.Focus.X is > 590 and <= 630 && battle.Focus.Z is > 530 and <= 566 && box.Size.X > box.Size.Y, battle.Focus.ToString());
        Shoot("size-small");
    }
}
