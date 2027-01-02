using Godot;

namespace TidebreakWars.Game;

// Torches of the forts that belong to the land: on every second piece of wall, inside and outside, beside the gates and on the towers. One sees at night where
// a fort stands, how long its walls are and where one gets in. They are painted by NightView like all lamps, so they cost no shader anything.
public partial class Battle
{
    private (Vector3 Flame, Vector3 Ground, float Reach, float Bright)[] _torches = [];

    private void SetUpTorches()
    {
        var found = new List<(Vector3, Vector3, float, float)>();
        int walls = 0;
        foreach (Landscape.Thing thing in _terrain.Land.Things)
        {
            string name = thing.Name;
            if (name == "rampart" || name.EndsWith("-wall")) { if (walls++ % 2 == 0) { Hang(0, 3.4f, 4.4f, 12, 0.62f); Hang(0, -3.4f, 4.4f, 12, 0.62f); } }
            else if (name == "gatehouse" || name.EndsWith("-gate")) foreach (int side in (ReadOnlySpan<int>)[-1, 1]) { Hang(side * 6.4f, 5.4f, 4.6f, 17, 0.95f); Hang(side * 6.4f, -5.4f, 4.6f, 17, 0.95f); }
            else if (name == "tower" || name.EndsWith("-tower") || name.EndsWith("-bastion")) Hang(0, 0, 10.4f, 15, 0.55f);

            void Hang(float right, float ahead, float high, float reach, float bright)
            {
                Vector3 at = new Vector3(thing.X, 0, thing.Z) + new Vector3(right, 0, ahead).Rotated(Vector3.Up, thing.Turn) * thing.Size;
                float ground = _terrain.Land.HeightAt(at.X, at.Z), foot = Math.Max(ground, _terrain.Land.HeightAt(thing.X, thing.Z) - thing.Sink);
                found.Add((at with { Y = foot + high * thing.Size }, at with { Y = ground }, reach, bright));
            }
        }
        _torches = [.. found];
    }

    private void LightTorches(NightView night, float now)
    {
        for (int n = 0; n < _torches.Length; n++)
        {
            (Vector3 flame, Vector3 ground, float reach, float bright) = _torches[n];
            if (!night.HasRoom) break;
            if (!night.Shows(ground, reach) || Fog != null && !Fog.Bares(ground) || !night.Turn(NightView.LuckOf(ground))) continue;
            float burns = bright * (0.92f + 0.08f * Mathf.Sin(now * 6.1f + n * 2.4f) * Mathf.Sin(now * 2.7f + n));
            night.Glow(ground, reach, _terrain.Palette.Lamp * burns);
            if (_zoom < 330) _lamps!.Halo(flame, 1.5f, Warm with { A = 0.75f * burns * night.Part });
        }
        night.TurnsEnd();
    }
}
