using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Gold, its trucks and the fire of an oil refinery, as the player sees and orders them.
public partial class Battle
{
    private GoldModels? _gold;
    private readonly List<(Vector3 Place, float Reach, double Until)> _oilFires = [];

    private bool IsTruck(int unit) => Match.World.Types[Now.Type[unit]].Role == Role.GoldTruck;

    private void SetUpGold()
    {
        if (Match.Gold.Length > 0) AddChild(_gold = new GoldModels(Match.Gold, _terrain.Land));
    }

    /// <summary>Whether gold is drawn in a field. For the self-test.</summary>
    public bool ShowsGold(int field) => _gold?.IsDrawn(field) == true;

    /// <summary>The number of the gold field at a cell that the player knows of, or -1.</summary>
    public int GoldAt(int cell) => cell >= 0 && _gold != null && Now.Knows(cell) ? Match.GoldAt(cell) : -1;

    /// <summary>The selected trucks that would work here: over gold, or over a gold refinery of his own.</summary>
    private int[] Fetchers(int cell, int unit) => _gold == null || !(unit >= 0 ? Now.Player[unit] == Player && Match.World.Types[Now.Type[unit]].Role == Role.GoldRefinery : GoldAt(cell) >= 0) ? [] : [.. Selected.Where(IsTruck).Order()];

    /// <summary>A right-click with trucks on gold or on a refinery. Others that are selected drive along.</summary>
    private bool FetchAt(int cell, int unit, bool queue)
    {
        if (queue || Fetchers(cell, unit) is not { Length: > 0 } trucks) return false;
        Submit(new Command(Player, OrderKind.Harvest, unit >= 0 ? -1 : cell, -1, trucks));
        int[] others = [.. Selected.Except(trucks).Order()];
        if (others.Length > 0) Submit(new Command(Player, OrderKind.Move, cell, -1, others));
        Mark(unit >= 0 ? Now.Place[unit] : _gold!.PlaceOf(GoldAt(cell)), Gold);
        return true;
    }

    /// <summary>Goes from truck to truck: those that do nothing first.</summary>
    private void NextTruck()
    {
        int[] trucks = [.. Enumerable.Range(0, Now.Count).Where(i => Now.Alive[i] && Now.Player[i] == Player && IsTruck(i)).OrderBy(i => Now.Hauls[i] is TruckJob.Rests or TruckJob.Idle ? 0 : 1).ThenBy(i => i)];
        if (trucks.Length == 0) { Say(Match.HasFields ? T("You have no gold truck") : T("No gold in this match")); return; }
        int next = trucks[(Array.FindIndex(trucks, Selected.Contains) + 1) % trucks.Length];
        SelectOnly(next);
        LookAt(new Vector2(Now.Place[next].X, Now.Place[next].Z));
    }

    private void ShowGold(float level, float delta)
    {
        _gold?.Show(Now.Gold, place => Now.Knows(place) && Fog?.Bares(place) != false);
        _oilFires.RemoveAll(f => _clock > f.Until);
        foreach ((Vector3 place, float reach, double until) in _oilFires)
            for (int n = 0; n < 5; n++)
            {
                float angle = Random.Shared.NextSingle() * Mathf.Tau, far = reach * Mathf.Sqrt(Random.Shared.NextSingle()) * 0.85f, x = place.X + far * Mathf.Sin(angle), z = place.Z + far * Mathf.Cos(angle);
                _effects.Burn(new Vector3(x, Math.Max(level, HeightAt(x, z)) + 0.4f, z), Mathf.Clamp((float)(until - _clock) / 3, 0.25f, 1), delta);
            }
    }

    private void ReactToGold(Event happened, Vector3 place)
    {
        switch (happened.Kind)
        {
            case EventKind.GoldBrought when happened.Unit == Player: Floats.Add((place, $"+{happened.Other}", _clock)); break;
            case EventKind.TruckHit when happened.Unit == Player:
                // Only a ring on the small map: the truck knows by itself what to do.
                Alerts.Add(AlertKind.TruckHit, place, happened.Other, Now.Type[happened.Other]);
                break;
            case EventKind.OilBurst:
                UnitType fallen = Match.World.Types[happened.Unit];
                for (int n = 0; n < 7; n++) _effects.Explode(place + new Vector3((Random.Shared.NextSingle() - 0.5f) * fallen.Wide * 2.6f, 1 + 5 * Random.Shared.NextSingle(), (Random.Shared.NextSingle() - 0.5f) * fallen.Deep * 2.6f), 2.2f);
                _oilFires.Add((place, Match.BlazeReachOf(fallen) / 1000f, _clock + Match.BlazeTicks / (double)Tide.TicksPerSecond));
                _terrain.Trails.Stain(place, Match.BlazeReachOf(fallen) / 1000f, false, 255);
                _sounds.PlayAt("explode", place);
                _sounds.Excite(0.35f);
                break;
        }
    }
}
