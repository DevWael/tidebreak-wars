using Godot;

namespace TidebreakWars.Game;

public partial class Effects
{
    /// <summary>In the dark every shot, blast and fire lights the ground around it. Call it after Draw.</summary>
    public void Shine(NightView night)
    {
        foreach (Puff puff in _puffs)
        {
            float age = (float)(_clock - puff.Born), part = age / puff.Life;
            if (age < 0 || part > 1) continue;
            switch (puff.Kind)
            {
                case Kind.Light:
                    // Small ones are lamps and sparks, which light nothing but themselves.
                    if (puff.Size >= 1.4f && puff.Way == Vector3.Zero) night.Glow(puff.Place, Math.Min(70, 5 + puff.Size * 3.4f), puff.Colour * (1.5f * (1 - part * part)));
                    break;
                case Kind.Fire:
                    night.Glow(puff.Place, 5 + puff.Size * 5, new Color(1f, 0.44f, 0.13f) * (0.34f * (1 - part)));
                    break;
                case Kind.Bolt or Kind.Tracer when puff.Grow < 0 && puff.Size > 0.15f:
                    // A laser lights the ground all along.
                    float length = puff.Way.Length();
                    for (int n = 0; n < 6; n++) night.Glow(puff.Place + puff.Way * (n + 0.5f) / 6, 4 + length / 9, puff.Colour * (0.30f * (1 - part)));
                    break;
            }
        }
    }

    /// <summary>The lamp at the wing or the mast of something: a short flash.</summary>
    public void Blink(Vector3 place, Color colour) => Add(Kind.Light, place, Vector3.Zero, 0.9f, 0, 0.16f, colour);
}
