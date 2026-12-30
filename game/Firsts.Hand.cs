using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What a hand does to a big army: all of it is selected and has a long row of orders, and the view flies over it, near and far, and turns.
// What is painted over the battle then costs most, and a line that runs past the eye can be millions of points long.
//   godot --headless --path game -- --firsts=hand --from=8 --map="New Coast 1.81025" --teams=4v4
public partial class Firsts
{
    private async Task Hand()
    {
        bool plain = Option("view", "") == "plain"; // --view=plain: as most play, from the usual height and without turning // no text
        _counts = false;
        _battle.State.MakeReady(); // as while a match loads
        _battle.Match.StandIn(Battle.Player, BotLevel.Admiral); // it leads the army until the hand takes it
        _battle.SkipTo((int)(Option("from", "8").ToFloat() * 60 * Tide.TicksPerSecond)); // no text
        _battle.Match.StandAside(Battle.Player);
        await Wait(3);
        foreach (string who in Option("who", "nobody,army,patrol,factories").Split(',')) // no text
        {
            Snapshot now = _battle.Now;
            _battle.SelectOnly(_ => false);
            int[] own = [.. Enumerable.Range(0, now.Count).Where(i => now.Alive[i] && now.Player[i] == Battle.Player && (now.Kind[i] == Mover.Fixed) == (who == "factories"))]; // no text
            Vector2 from = Thickest();
            Map map = _battle.Match.World.Map;
            var middle = new Vector2(map.Wide, map.High);
            Vector2[] goals = [.. Enumerable.Range(0, 5).Select(n => middle + Vector2.FromAngle(n * 2.4f) * middle.Length() * 0.35f)];
            if (who != "nobody") // no text
            {
                foreach (int unit in own) _battle.Selected.Add(unit);
                bool first = true;
                foreach (Vector2 goal in goals)
                {
                    int cell = map.CellAt((int)(goal.X * 1000), (int)(goal.Y * 1000));
                    if (who == "factories") foreach (int unit in own) _battle.Submit(new Command(Battle.Player, OrderKind.SetRally, cell, -1, [unit])); // no text
                    else _battle.Give(who == "army" ? OrderKind.AttackMove : OrderKind.Patrol, cell, -1, queue: !first); // no text
                    first = false;
                }
            }
            await Wait(2);
            Spent.EachPanel = [];
            _what = who;
            _all.Clear();
            _counts = true;
            const int pictures = 1800;
            for (int n = 0; n < pictures && _battle.Match.Winner < 0; n++)
            {
                float way = n / (float)pictures * goals.Length;
                int leg = Math.Min((int)way, goals.Length - 1);
                Vector2 at = (leg == 0 ? from : goals[leg - 1]).Lerp(goals[leg], way - leg);
                if (plain) _battle.LookFrom(at, Battle.NormalZoom, 0); else _battle.LookFrom(at, 55 + 137 * (1 + Mathf.Sin(n * 0.05f)), n * 0.013f);
                await Frames(1);
                if (_all.Count > 0 && _all[^1] > 100) GD.Print($"HAND {who}: picture {n} took {_all[^1]:F0} ms"); // no text
            }
            _counts = false;
            double[] order = [.. _all.Order()];
            var each = Spent.EachPanel;
            Spent.EachPanel = null;
            GD.Print($"HAND {who}: {_battle.Selected.Count} selected, {_battle.OrdersGiven} orders, {main.Hud!.Part<OrderLines>().StepsShown} signs, minute {_battle.Now.Tick / 1200}: {order.Length} pictures, middle {order[order.Length / 2]:F1} ms, 99% {order[order.Length * 99 / 100]:F1}, most {order[^1]:F1}, over 16 ms {order.Count(t => t > 16.7)}, over 33 ms {order.Count(t => t > 33.4)}"); // no text
            GD.Print("   average and most ms: " + string.Join(", ", each.OrderByDescending(e => e.Value.Most).Take(12).Select(e => $"{e.Key} {e.Value.All / order.Length:F2} {e.Value.Most:F1}"))); // no text
        }
    }
}
