using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The great events of the land: WildView.cs draws them.
public partial class Battle
{
    private WildView? _wild;
    private float _stirred = -10;

    /// <summary>What the land is about to do or does now, as everybody knows it. Null: nothing.</summary>
    public Upheaval? Upheaval => Match.Wild.Known(Now.Tick);

    private void SetUpWild()
    {
        if (!Match.HasWild) return;
        AddChild(_wild = new WildView(Match.Wild, Map, _terrain, _effects));
        _salvage?.Buried = _wild.Buries;
        _wild.Heard += (name, place) => _sounds.PlayAt(name, place);
        _wild.Foams += (place, wide, lasts) => WaterMarks.Foam(place, wide, lasts);
        _wild.Grounded += () => { _gold?.Reground(); _salvage?.Reground(Map); };
    }

    /// <summary>How many trees lie on the ground, for the self-test.</summary>
    internal int TreesDown => _terrain.Scenery?.Harmed().Fallen ?? 0;

    /// <summary>Before the next battle is made: the land is shared by all matches on a map.</summary>
    internal void GiveBackLand() => _wild?.GiveBack();

    /// <summary>Development only, before the first tick: the land wakes at one place at one moment.</summary>
    internal void WakeLand(int place, int from) { Match.WakeAt(place, from); GiveBackLand(); _wild?.QueueFree(); _gold?.QueueFree(); SetUpGold(); SetUpWild(); }

    private void DrawWild(float tick, float level, float delta)
    {
        if (_wild == null) return;
        _wild.Draw(tick, level, Camera, _focus, delta);
        _sounds.Mountain(_wild.Loud, _wild.Howl);
        // Birds fly up and people run home, first near the mountain and then further away.
        float now = tick / Tide.TicksPerSecond;
        if (Upheaval is not { } one || now - _stirred < 4 || tick < one.Told + 6 * Tide.TicksPerSecond || tick > one.WorstUntil) return;
        _stirred = now;
        float part = Mathf.Clamp((tick - one.Told) / (one.From - one.Told), 0, 1);
        _life?.Frighten(new Vector3(one.X / 1000f, 0, one.Y / 1000f), one.Reach / 1000f * (0.7f + 1.9f * part), now);
        if (tick > one.From) for (int n = 0; n < one.Line.Length; n += 2) _life?.Frighten(new Vector3(one.Line[n] / 1000f, 0, one.Line[n + 1] / 1000f), one.Beside * 0.0016f, now);
    }

    private void ReactToWild(Event happened, Vector3 place)
    {
        switch (happened.Kind)
        {
            case EventKind.LandWakes:
                if (Match.Wild.All[happened.Unit].Kind == WildKind.Volcano) Shock.Send(place, 0.8f);
                if (Match.Wild.All[happened.Unit].Kind is WildKind.Volcano or WildKind.Slide) _sounds.PlayAt("eruption", place);
                break;
            case EventKind.RockFell:
                bool wet = _terrain.Land.HeightAt(place.X, place.Z) < WaterLevel - 0.3f;
                place.Y = Math.Max(_terrain.Land.HeightAt(place.X, place.Z), WaterLevel);
                if (wet) { _effects.Splash(place, 2.2f); WaterMarks.Ring(place, 5); WaterMarks.Foam(place, 5, 5); }
                else
                {
                    _effects.Explode(place, 1.15f);
                    _terrain.Scenery?.Fell(place, 6, true, 0.3f);
                    if (Holds(place)) { Scars.Burn(place, 5.5f, 60); Scars.Crater(place, 2.6f); }
                }
                Jolt(place, 1.5f);
                _sounds.PlayAt("blast", place);
                break;
        }
    }
}
