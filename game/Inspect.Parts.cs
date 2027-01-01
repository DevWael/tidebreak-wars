using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// --parts=fire,shot,lamp,stores: only these of the pictures of a piece, for whoever works on them (docs/light-and-fire.md). fire: half broken and nearly gone, from two sides.
/// shot: eight moments from the barrel to the hit. stores: a jet from below with all its shots, half of them and none. lamp: at night from near, from the side and from 205 m. tools/light_fire.py puts two states of the game side by side.
/// </summary>
public partial class Inspect
{
    private async Task Parts(UnitType type, int one, byte player, Func<Vector3> at, Action<float, float, float, float, float> see, Action above, Func<Vector3> ahead, float size, float front, float heads, Func<string, int> foe)
    {
        string[] wanted = Option("parts", "").Split(',');
        bool still = type.IsBuilding;
        async Task Shot(string name) => await Take($"{type.Id}-{name}");
        while (still && World.Tick - World.Born[one] < (BuildingModels.SpanOf(type) + 6) * Tide.TicksPerSecond) await Frame();
        await Wait(1.2f);
        if (wanted.Contains("fire"))
            foreach ((string name, int left) in new[] { ("fire-1", 42), ("fire-2", 18) })
            {
                World.Health[one] = type.Health * left;
                see(front, 20, 1.15f, 0, 0);
                await Wait(still ? 5 : 2.5f); await Shot(name);
                see(front + 115, 20, 1.15f, 0, 0);
                await Wait(0.6f); await Shot(name + "-side");
            }
        World.Health[one] = type.Health * 100;
        if (wanted.Contains("fire")) { await Wait(1.5f); Clean(); }
        if (wanted.Contains("shot") && type.Guns.Length > 0)
        {
            Weapon gun = type.Guns[0];
            string prey = Option("prey", type.Mover == Mover.Ship || type.OnWater ? "pike" : gun.Prefers[(int)Armour.Air] > 0 && gun.Prefers[(int)Armour.Heavy] == 0 ? "boar" : gun.Prefers[(int)Armour.Infantry] > gun.Prefers[(int)Armour.Heavy] + 30 ? "conscripts" : "bulwark");
            // A jet flies on while one waits, so its target comes last, before its nose: otherwise the missile leaves the picture backwards.
            bool flies = type.Mover == Mover.Air;
            int whom = flies ? -1 : foe(prey);
            float away = Math.Clamp(gun.Range / 1000f * 0.9f, 3 + size / 2, 34 + size / 2);
            see(heads - 118, 22, 1.9f, flies ? 16 : 10, flies ? away * 0.30f : Math.Max(5, size * 0.5f));
            await Wait(0.6f);
            if (flies) { see(heads - 118, 22, type.Mover == Mover.Air ? Math.Max(2.2f, 42 / size) : 2, 16, away * 0.30f); whom = foe(prey); while (whom >= _battle.Now.Count || !_battle.Now.Alive[whom]) await Frame(); }
            World.Health[whom] = World.TypeOf(whom).Health * 100;
            if (flies && type.Ammo > 0) { World.Ammo[one] = type.Ammo - 1; while (_battle.Now.Ammo[one] != type.Ammo - 1) await Frame(); } // as the rules do with a shot
            _battle.FireForShow(gun, one, whom);
            float age = 0;
            int part = 0;
            foreach (float moment in new[] { 0.05f, 0.15f, 0.27f, 0.4f, 0.55f, 0.75f, 1.0f, 1.4f })
            {
                for (; age < moment - 0.01f; age += 1f / Fps) await Frame();
                _fresh = part == 0;
                await Shot($"shot-{++part}");
            }
            await Remove(whom);
        }
        if (wanted.Contains("stores"))
            foreach ((string name, int left) in new[] { ("stores-1", type.Ammo), ("stores-2", type.Ammo / 2), ("stores-3", 0) })
            {
                World.Ammo[one] = left;
                see(front + 20, -14, 1.05f, 0, 0);
                await Wait(0.3f); await Shot(name);
            }
        if (!wanted.Contains("lamp")) return;
        _battle.ForceNight(true);
        if (still) GD.Print($"lamps of {type.Id}: lit {_battle.Now.Lamps[one]}, asleep {_battle.Now.Asleep[one]}, rising {_battle.Buildings.IsRising(one)}");
        see(front, 16, 1.5f, 0, size * 0.3f); await Wait(1.5f); await Shot("lamp-1");
        see(front + 80, 30, 1.9f, 4, size * 0.5f); await Wait(0.3f); await Shot("lamp-2");
        above(); await Wait(0.3f); await Shot("lamp-3");
        _battle.ForceNight(false);
    }
}
