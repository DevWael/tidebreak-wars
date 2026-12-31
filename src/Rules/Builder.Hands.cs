namespace TidebreakWars.Rules;

// With money without end the factories finish more buildings than one look at the base can place: PlaceReady puts down one at a time and
// begins at the middle each time, so in a full base a battery waited for minutes while the bombs fell. This looks for all of them at once
// and remembers which ground it has tried.
// On a map with more than two starts it does so with money that has an end too: one building without ground held up all others for up to three minutes. docs/clever.md.
public sealed partial class Builder
{
    private const int Looks = 420;                  // pieces of ground that it looks at each time, for all buildings together
    private readonly Dictionary<int, int> _spots = []; // for a type and a middle: how far out it has looked
    private const int PowerSpare = 80;              // so much more than it uses: bombs fall on power plants too, and without power every battery is silent
    private const int Full = int.MaxValue;
    private int _spotsFrom;
    private readonly Dictionary<int, int> _fullBases = []; // other bases without room, and until when they are left alone
    private readonly int[] _groundless;             // for each type of building: until when it builds none, because there was no ground for it

    private bool HasManyHands => Has(Thought.Hands) && Spreads;
    private bool PlacesMany => HasManyHands || Has(Thought.Places) && _many && _grows && !_match.UnlimitedMoney;

    /// <summary>Whether power is what keeps it from more batteries while aircraft are over it. Then a plant comes before one more factory.</summary>
    private bool NeedsPowerForGuns => HasManyHands && WantsFlak && PowerToCome < PowerSpare / 2 && Queued(_plant) < 2 && !HasNoPlace(_plant) && _match.WhyNot(_player, _plant) == Lack.None;

    private void PlaceAll()
    {
        // After a while it begins again: something may have fallen since.
        if (_world.Tick - _spotsFrom > 60 * Second) { _spots.Clear(); _spotsFrom = _world.Tick; }
        Job[] ready = [.. Me.Queue.Where(j => j.Ready).OrderBy(j => j.Type == _command || j.Type == _extractor ? 0 : j.Type == _plant ? 1 : WantsFlak && HitsJets(_world.Types[j.Type]) ? 2 : 3)];
        var placed = new List<int>();
        int looks = Looks;
        foreach (Job job in ready)
        {
            UnitType type = _world.Types[job.Type];
            if (job.Type == _extractor)
            {
                if (FreeVent() is >= 0 and var vent) TryPlace(job.Type, Map.Vents[vent].Cell);
                else _match.Give(new Command(_player, OrderKind.Cancel, -1, -1, [job.Maker], Type: job.Type)); // somebody has taken it
                continue;
            }
            int middle = MiddleFor(job.Type, out int other);
            // Aircraft come for everything and from everywhere: every second battery stands in the middle of the base and not at its front.
            // And where the front is full, everything does.
            bool front = other < 0 && type.Tab == Tab.Defences && !type.OnWater && middle != Turn(Base);
            if (front && (HitsJets(type) && Count(job.Type) % 2 == 1 || _spots.GetValueOrDefault(KeyOf(middle)) == Full)) (middle, front) = (Turn(Base), false);
            int key = KeyOf(middle), at = _spots.GetValueOrDefault(key);
            int most = other >= 0 && Spreads ? Tries : type.Role == Role.Defence ? 1000 : 3000, until = Math.Min(most, at + Math.Max(60, looks / 2));
            bool done = false;
            for (; at < until && !done; at++, looks--)
            {
                (int x, int y) = Around(at);
                x = middle % Map.Width + 2 * x;
                y = middle / Map.Width + 2 * y;
                if (!OnMap(x, y) || placed.Exists(p => Far(p, y * Map.Width + x) < 24_000L * 24_000)) continue; // the next one may stand too near to be sure
                int cell = TurnFor(type, y * Map.Width + x);
                if (Map.IsBuiltOn(type, cell)) continue;
                if (done = TryPlace(job.Type, cell)) placed.Add(y * Map.Width + x);
            }
            _spots[key] = at;
            if (!done && at >= most && front) _spots[key] = Full;
            else if (!done && at >= most)
            {
                _spots[key] = 0;
                if (other >= 0 && Spreads) _fullBases[other] = _world.Tick + 2 * Minute;
                else if (!GivesUpDock(job) && job.Type != _command)
                {
                    // What has no place would keep the builders from everything else.
                    _match.Give(new Command(_player, OrderKind.Cancel, -1, -1, [job.Maker], Type: job.Type));
                    _groundless[job.Type] = _world.Tick + 2 * Minute;
                    if (job.Type == _yard && _match.Players.Length > 2) _landlocked = true; // the harbour is too far from the base
                }
            }
            if (looks <= 0) return;

            int KeyOf(int cell) => cell * _world.Types.Count + job.Type;
        }
    }
}
