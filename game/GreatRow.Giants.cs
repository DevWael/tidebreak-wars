using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// A giant on its way, for tools/great.sh: walk goes over land to the enemy, wade goes through deep water, fires is its first shot of the great weapon at a base,
// loses takes one part from it after the other. The view goes with it.
public sealed partial class GreatRow
{
    private int _follows = -1;
    private Vector2 _ahead;
    private Vector2 Seen(Vector2 middle) => _follows >= 0 && World.Alive[_follows] ? Of(_follows) + _ahead : middle;

    private Action Strides(string kind, string id, ref Vector2 middle, ref int blow)
    {
        Vector2 home = Of(MainOf(0)), foe = Of(MainOf(1)), way = (foe - home).Normalized();
        Vector2 from = kind switch { "walk" => foe + new Vector2(-105, 20), "wade" => Deep(home), _ => foe - way * (id == "domna" ? 78 : 104) };
        int unit = kind == "wade" ? World.Add(Type(id), 0, CellAt(from)) : Put(id, 0, from, 2);
        typeof(Giant).GetProperty("WakesAt")!.SetValue(World.GiantOf(unit), 0); // no text
        World.Health[unit] = World.TypeOf(unit).Health * 100;
        Vector2 goal = kind == "wade" ? _deepEnd : kind == "walk" ? foe + new Vector2(-20, 52) : foe;
        _battle.Match.Give(new Command(0, kind is "walk" or "wade" ? OrderKind.Move : OrderKind.AttackMove, CellAt(goal), -1, [World.IdOf(unit)]));
        int start = World.Tick;
        if (kind != "fires") (_follows, blow) = (unit, start + 200);
        else { blow = -1; middle = Of(unit) + way * 30; }
        string gun = id == "domna" ? "ladle-slag" : "lantern-ray";
        var lose = typeof(World).GetMethod("LosePart", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!; // no text
        int hits = blow, lost = 0;
        bool fired = false;
        return () =>
        {
            if (kind == "fires" && !fired && _battle.Now.Shots.Any(s => World.Types.Weapons[s.Gun].Id == gun) | World.Tick > start + 900) (fired, _fired) = (true, World.Tick);
            if (kind != "loses" || lost == 4 || World.Tick < hits + 60 * lost || !World.Alive[unit]) return;
            Giant giant = World.GiantOf(unit);
            giant.Parts[lost] = 0;
            lose.Invoke(World, [unit, giant, (GiantPart)lost, MainOf(1)]);
            lost++;
        };
    }

    private int _fired = -1;
    private Vector2 _deepEnd;

    /// <summary>A stretch of deep water of 90 m as near to a place as there is one.</summary>
    private Vector2 Deep(Vector2 near)
    {
        int level = _battle.Tides.Level(World.Tick + 300);
        for (float far = 30; far < 700; far += 15)
            for (int turn = 0; turn < 24; turn++)
            {
                Vector2 at = near + Vector2.FromAngle(turn * Mathf.Tau / 24) * far;
                for (int on = 0; on < 8; on++)
                {
                    Vector2 to = at + Vector2.FromAngle(on * Mathf.Tau / 8) * 90;
                    if (Enumerable.Range(0, 10).All(n => at.Lerp(to, n / 9f) is var p && p.X > 40 && p.Y > 40 && p.X < Map.Wide * 2 - 40 && p.Y < Map.High * 2 - 40 && Snapshot.GroundAt(Map, (int)(p.X * 1000), (int)(p.Y * 1000)) * 1000 < level - 4000)) { _deepEnd = to; return at; }
                }
            }
        throw new InvalidOperationException("no deep water"); // no text
    }
}
