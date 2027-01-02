using Godot;
using TidebreakWars.Film;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The last minute. The rules have stopped: nothing here is a tick any more. First the time nearly stands still while the last building falls,
// seen from where a film would stand. Then the side of the winner: his flag goes up over the place, those who live raise their arms, guns fire
// into the air, ships sound their horns. Or, for who has lost, quiet: rain, smoke, the sea over the flats and the other flag. In the end the view
// turns slowly over the field as the match has left it, behind the table. What is decided and why: docs/first-last.md.
public partial class Battle
{
    public enum LastPart { Blow, Glory, Field }

    private sealed class Finale
    {
        public required bool Won, Falls;                 // whether there is a last building to look at
        public bool Hushed;                              // a nuclear weapon has decided it: nobody cheers and no gun fires (docs/countries.md, Respect)
        public required Vector3 Fell, Place;             // where it fell, and where the flag goes up
        public required float Reach, High;               // of what fell
        public Vector3? By;                              // who brought it down
        public Nation? Flag;
        public float Pole => Won ? 1.35f : 2.1f;                        // how large the flag is
        public int Side;                                 // of the winner
        public double Now, Began, Ends;             // seconds since the last tick, since the flag, and when the table comes
        public Task<(FilmShot? Blow, FilmShot? Glory)>? Search;
        public FilmShot? Blow, Glory;
        public bool Found, Told, Raised;         // the flag goes up
        public double CutAt = -1;
        public Vector3[] Drift = [];                     // how fast everybody was in the last tick, in m a second
        public int[] Guns = [], Hulls = [];              // slots: who fires, and which ships are near
        public double NextGun, NextHorn;
        public int Fired, Sounded;
        public float Turns;                              // the way round of the view over the field
        public Skyline? Sky;
        public (Nation Nation, Vector3 Place)[]? Beside; // the flags of allies
        public readonly float[] Back = [.. Enumerable.Repeat(-1f, Party)]; // of those who raise the flag: see StepsBack
        public bool Harbour, Dawns;                      // it was won there, or by surviving: Battle.Endings.cs
        public Parading? Ring;
        public bool WholeWar;                            // the last battle of a war for the coast: the flags stand there for longer before the table comes
        public bool Pictured;                            // for the last page of the war
        public int Blown;                                // explosions of the last building: Battle.Downfall.cs
        public double Lasts => WholeWar ? 11 : Glories;
        public string Horn = "horn"; // no text
        public (int Slot, Vector3 Way)[] Leavers = [];
    }

    private Finale? _finale;
    private float _lift;       // how much higher the sea is drawn than the rules have it, in m
    private double _after;     // ticks that the picture is ahead of the last one of the match

    public LastPart? Ending => _finale == null ? null : !_finale.Raised ? LastPart.Blow : _finale.Now < _finale.Ends ? LastPart.Glory : LastPart.Field;
    /// <summary>Seconds since the flag began to go up, or below 0.</summary>
    internal double GloryFor => _finale is { Raised: true } end ? end.Now - end.Began : -1;
    internal double EndedFor => _finale?.Now ?? 0;
    /// <summary>Whether soldiers raise their arms.</summary>
    internal bool Cheers => HasWon && _finale is not { Hushed: true };
    internal bool HasWon => _finale?.Won ?? Won;
    /// <summary>For pictures and tests, in words.</summary>
    internal string Finality => _finale is not { } end ? "" : $"{(end.Falls ? $"fell at {end.Fell}" : "nothing fell")}, blow {(end.Blow != null ? "from its place" : "as it is seen")}, flag at {end.Place} {(end.Glory != null ? "from its place" : "somehow")}, {end.Guns.Length} guns, {end.Hulls.Length} {(end.Horn == "horn" ? "ships" : "trucks")}{(end.Ring is { } ring ? $", {ring.Ships.Length} in a ring of {ring.Reach:F0} m, {Mathf.RadToDeg(ring.Turn):F0} degrees" : "")}{(end.Dawns ? $", {end.Leavers.Length} leave, dark {_night?.Dark:F2}" : "")}"; // no text
    /// <summary>The time has come for the table.</summary>
    public event Action? FieldSeen;
    private const double Slow = 0.26, Glories = 6.6; // the pace of the last blow, and the seconds between the flag and the table
    private const int Party = 9;                    // so many raise the flag, and fewer that of the enemy

    /// <summary>The match is over. Call it in the moment in which it ends, while the events of its last tick are still there.</summary>
    internal void BeginFinale()
    {
        if (Replay != null || Now.Winner < 0) return;
        int winner = Now.Winner, last = -1;
        foreach (Event e in Now.Events)
            if (e.Kind is EventKind.Destroyed or EventKind.Drowned && _before.Kind[e.Unit] == Mover.Fixed && Match.World.Types[Now.Type[e.Unit]] is { IsOfPlace: false } type && Now.Team[e.Unit] != winner && (last < 0 || type.Cost > Match.World.Types[Now.Type[last]].Cost)) last = e.Unit;
        Vector3 fell = last >= 0 ? _before.Place[last] : default;
        int[] near = last >= 0 ? NearOf(winner, fell, 150) : [];
        // In a mission it goes up where the last goal was. Else where it was decided, when somebody of the winner is there. Otherwise where most of his army is, or his base.
        Vector3 place = winner == Side && PlaceOfLastDone(winner) is { } done ? done : last >= 0 && near.Length > 1 ? fell : Now.Harbour is { } harbour && Match.Harbour != null && harbour.Held[winner] >= Harbour.Goal && Array.IndexOf(Match.Harbour.Places, harbour.Cell) is >= 0 and var quay ? _harbours[quay].FlagPole
            : (Now.Wave != null || Now.Isle != null) && winner == Side && Base != null && (SquareOf(winner) ?? BaseOf(winner)) is { } held ? held // it is the base that was held
            : CrowdOf(winner, by: last >= 0 ? fell : null) ?? (last >= 0 ? fell : BesideRuin(GroundOf(Map.Home(Match.World.StartOf(Array.FindIndex(Match.Setup.Players, p => p.Side == winner)), Mover.Land)), 10, null));
        if (winner != Side && last >= 0) place = fell; // who has lost sees his own coast
        UnitType? building = last >= 0 ? Match.World.Types[Now.Type[last]] : null;
        float reach = building != null ? Math.Max(building.Wide, building.Deep) : 14;
        Vector3? by = near.Length > 0 ? near.Aggregate(Vector3.Zero, (sum, i) => sum + Now.Place[i]) / near.Length : null;
        if (building != null && place == fell) place = BesideRuin(fell, Math.Max(reach, 0.8f * FilmSet.HeightOf(building)) + (winner == Side ? 0 : 8), by); // a chimney falls further than its walls
        _finale = new Finale
        {
            Won = Won, Falls = last >= 0, Hushed = Now.Strikes.Any(s => s.Power.Nuclear && Now.Tick >= s.Start + s.Power.Warning), WholeWar = Won && Match.Setup.Leader >= 0, Fell = fell, Place = place, Reach = reach, High = building != null ? FilmSet.HeightOf(building) : 6, By = by, Side = winner, Flag = Sides.NationsOf(winner).FirstOrDefault(),
            Drift = [.. Enumerable.Range(0, Now.Count).Select(i => Now.Alive[i] && Now.Moving[i] && i < _before.Count && _before.Alive[i] && _before.Id[i] == Now.Id[i] && _before.Place[i].DistanceTo(Now.Place[i]) < 4 ? (Now.Place[i] - _before.Place[i]) * Tide.TicksPerSecond : default)],
        };
        if (_finale is { Won: true, Hushed: false } glad)
        {
            // Where the flag of the harbour stands, and nowhere else: a last building may have fallen in the same tick.
            if (_harbours.FirstOrDefault(h => h.FlagPole == place) is { } pier) (glad.Harbour, glad.Ring) = (true, RingOf(winner, pier.Position));
            glad.Dawns = Now.Wave != null || Now.Isle != null; // and the night is over
        }
        Prepare(_finale);
        (HudHidden, _ringDraw.Visible) = (true, false);
        Dress(false);
        Selected.Clear();
        for (int i = 0; i < Now.Count; i++) _before.Place[i] = Now.Place[i];
    }

    /// <summary>Beside the goal of the mission that was done last, when somebody of the winner is there and the ground is dry.</summary>
    private Vector3? PlaceOfLastDone(int winner)
    {
        if (Match.SpotOfLastDone() is not (>= 0 and var cell)) return null;
        Vector3 goal = GroundOf(cell);
        int[] near = NearOf(winner, goal, 60);
        if (near.Length == 0) return null;
        Vector3 place = BesideRuin(goal, 0, near.Aggregate(Vector3.Zero, (sum, i) => sum + Now.Place[i]) / near.Length);
        return HeightAt(place.X, place.Z) < WaterLevel + 0.3f ? null : place;
    }

    /// <summary>The slots of a side around a place, without its buildings.</summary>
    private int[] NearOf(int side, Vector3 place, float within) => [.. Enumerable.Range(0, Now.Count).Where(i => Now.Alive[i] && Now.Team[i] == side && Now.Kind[i] != Mover.Fixed && Now.Within[i] < 0 && Now.Place[i].DistanceTo(place) < within)];

    /// <summary>Beside the main building of a side.</summary>
    private Vector3? BaseOf(int side)
    {
        int main;
        for (main = 0; main < Now.Count && !(Now.Alive[main] && Now.Team[main] == side && Now.Kind[main] == Mover.Fixed && Match.World.Types[Now.Type[main]].Role == Role.Command); main++) { }
        return main == Now.Count ? null : BesideRuin(Now.Place[main], Math.Max(Match.World.Types[Now.Type[main]].Wide, Match.World.Types[Now.Type[main]].Deep), null);
    }

    /// <summary>Where a side has most of its army on the ground, or else beside its main building.</summary>
    private Vector3? CrowdOf(int side, Vector3? by)
    {
        int best = -1;
        double most = 0;
        // After the last battle of a war it is his own army that he sees, and not that of whoever stood beside him.
        bool own = Match.Setup.Leader >= 0 && side == Side && !Watching && Enumerable.Range(0, Now.Count).Any(i => Now.Alive[i] && Now.Player[i] == Player && Now.Kind[i] is not (Mover.Air or Mover.Ship) && !Match.World.Types[Now.Type[i]].IsOfPlace);
        for (int i = 0; i < Now.Count; i++)
        {
            if (!Now.Alive[i] || Now.Team[i] != side || Now.Kind[i] is Mover.Air or Mover.Ship || Match.World.Types[Now.Type[i]].IsOfPlace || own && Now.Player[i] != Player) continue;
            double worth = Now.Kind[i] == Mover.Fixed ? Match.World.Types[Now.Type[i]].Role == Role.Command ? 900 : 0 : 0;
            for (int n = 0; n < Now.Count; n++) if (Now.Alive[n] && Now.Team[n] == side && Now.Kind[n] is not (Mover.Fixed or Mover.Air) && Now.Place[n].DistanceTo(Now.Place[i]) < 45) worth += Math.Sqrt(Math.Max(100, Match.World.Types[Now.Type[n]].Cost));
            if (worth > most) (most, best) = (worth, i);
        }
        if (best < 0) return null;
        UnitType type = Match.World.Types[Now.Type[best]];
        if (!IsGiant(type)) return BesideRuin(Now.Place[best], Now.Kind[best] == Mover.Fixed ? Math.Max(type.Wide, type.Deep) : 0, by);
        // A giant is seen whole behind the flag: between its legs there is only its feet. In the sea the flag stands on the side of the ships.
        Vector3 giant = Now.Place[best], flag = BesideRuin(giant, type.Radius / 1000f + 12, by);
        if (flag != giant) return flag;
        int[] near = [.. NearOf(side, giant, 260).Where(i => i != best && Now.Kind[i] != Mover.Air)];
        Vector3 way = near.Length > 0 ? near.Aggregate(Vector3.Zero, (sum, i) => sum + Now.Place[i]) / near.Length - giant : Vector3.Back;
        way.Y = 0;
        return giant + (way.Length() > 1 ? way.Normalized() : Vector3.Back) * 48;
    }

    /// <summary>Dry and level ground beside the rubble, on the next shore when it lies in the sea, on the side of those who have won.</summary>
    private Vector3 BesideRuin(Vector3 fell, float reach, Vector3? by)
    {
        float round = by is { } victor && victor.DistanceTo(fell) > 3 ? Mathf.Atan2(victor.X - fell.X, victor.Z - fell.Z) : 0;
        (Vector3 Place, float Half)[] rubble = Rubble(null, 0);
        foreach (float far in (float[])[reach + 6, reach + 10, reach + 15, reach + 24, reach + 36, reach + 50, reach + 66])
            foreach (float turn in (float[])[0.5f, -0.5f, 1, -1, 1.6f, -1.6f, 2.4f, -2.4f, 3.1f])
            {
                Vector3 at = fell + new Vector3(Mathf.Sin(round + turn), 0, Mathf.Cos(round + turn)) * far;
                at.Y = HeightAt(at.X, at.Z);
                if (IsHouseAround(at)) continue;
                if (at.Y < WaterLevel + 0.3f || Math.Abs(HeightAt(at.X + 3, at.Z) - HeightAt(at.X - 3, at.Z)) > 1.6f || Math.Abs(HeightAt(at.X, at.Z + 3) - HeightAt(at.X, at.Z - 3)) > 1.6f) continue;
                if (rubble.Any(r => r.Place != fell && new Vector2(r.Place.X - at.X, r.Place.Z - at.Z).Length() < r.Half + 4)) continue; // a flag never stands on what burns
                if (Enumerable.Range(0, Now.Count).Any(i => Now.Alive[i] && Now.Kind[i] != Mover.Air && Now.Place[i].DistanceTo(at) < 4 + Match.World.Types[Now.Type[i]].Reach / 1000f)) continue;
                return at;
            }
        return fell;
    }

    /// <summary>What lies around of buildings that fell not long ago.</summary>
    private (Vector3 Place, float Half)[] Rubble(Vector3? last, float reach) => [.. _ruins.Select(r => (r.Item2, (float)Math.Max(r.Item1.Wide, r.Item1.Deep))), .. last is { } place ? ((Vector3, float)[])[(place, reach)] : []];

    /// <summary>Looks for the places of the camera, beside the drawing. Until it has them the time slows down where the player looks.</summary>
    private void Prepare(Finale end)
    {
        Landscape land = _terrain.Land;
        FilmSet.Measure(land);
        Match match = Match;
        bool dark = _night is { Dark: > 0.7f };
        Vector3? sun = dark ? null : Basis.FromEuler(new Vector3(Mathf.DegToRad(-20), Mathf.DegToRad(land.Air.Sun?[1] ?? -92), 0)).Z;
        var size = new Vector2(land.MapWide, land.MapHigh);
        var buildings = Enumerable.Range(0, Now.Count).Where(i => Now.Alive[i] && Now.Kind[i] == Mover.Fixed).Select(i => (Now.Place[i], (float)Math.Max(Match.World.Types[Now.Type[i]].Wide, Match.World.Types[Now.Type[i]].Deep), Now.Place[i].Y + FilmSet.HeightOf(Match.World.Types[Now.Type[i]]))).ToArray();
        float level = WaterLevel;
        Parading? ring = end.Ring;
        (Vector3, float)[] rubble = Rubble(end.Falls ? end.Fell : null, end.Reach);
        Vector3[] air = [.. Enumerable.Range(0, Now.Count).Where(i => Now.Alive[i] && Now.Kind[i] == Mover.Air && !Now.Landed[i]).Select(i => Now.Place[i] + end.Drift[i] * 0.7f)];
        // Behind the flag is the army, or the base that was held.
        Vector3[] crowd = [.. Enumerable.Range(0, Now.Count).Where(i => Now.Alive[i] && Now.Team[i] == end.Side && Now.Kind[i] == Mover.Fixed == end.Dawns && Now.Within[i] < 0).Select(i => Now.Place[i])];
        end.Search = Beside.Run(() =>
        {
            // The rules have stopped, so nobody writes while this reads.
            FilmDirector With(Vector3 middle) { var take = new Take(match, _ => { }, 0, middle, -1); return new(take, new FilmSet(land, take), sun, size); }
            FilmShot? blow = end.Falls ? With(end.Fell).Falls(end.Fell, end.Reach, end.High, 5.5, end.By, air) : null;
            FilmShot? glory = ring != null && With(end.Place).Ring(end.Place, 9 * end.Pole, end.Lasts + 1.5, ring.Reach, ring.Whole ? null : ring.Side) is { } past ? past : end.Won ? With(end.Place).Among(end.Place, 9 * end.Pole, end.Lasts + 1.5, crowd, rubble) : With(end.Place).Rises(end.Place, 9 * end.Pole, end.Lasts + 1.5, rubble);
            end.Sky = new Skyline(land, level, buildings);
            return (blow, glory);
        });
    }

    /// <summary>A scene has the screen, at the start or at the end.</summary>
    internal bool InScene => Opening || Ending is LastPart.Blow or LastPart.Glory;

    /// <summary>Any key, click or button: the scene is over. In the first second of the end that was still meant for the battle.</summary>
    internal void HurryScene()
    {
        if (Paused) return;
        if (Opening) EndOverture(); else if (EndedFor > 1.2) HurryFinale();
    }

    /// <summary>Somebody has seen enough of the scene: the table comes now.</summary>
    public void HurryFinale()
    {
        if (_finale is not { } end || Ending == LastPart.Field) return;
        end.Found = true; // nobody waits for a better place any more
        if (!end.Raised) Raise(end);
        end.Ends = end.Now;
        // What would have been seen by now is there.
        end.Began = Math.Min(end.Began, end.Now - 4);
    }

    /// <summary>The battle goes: nobody may still read it, and the weather is that of the next match again.</summary>
    private void LeaveFinale()
    {
        if (_finale is not { } end) return;
        WeatherView.Forced = null;
        if (end.Search != null) Task.WaitAny(end.Search);
    }

    /// <summary>One picture after the end.</summary>
    private bool Conclude(double delta)
    {
        if (_finale is not { } end) return false;
        if (Paused) return true;
        end.Now += delta;
        if (!end.Found && end.Search is { IsCompleted: true } search)
        {
            end.Found = true;
            if (search.IsFaulted) GD.PushWarning($"No place for the last picture: {search.Exception}"); else (end.Blow, end.Glory) = search.Result;
            end.CutAt = end.Now;
        }
        // It slows down at once, and runs again when everything lies on the ground.
        double blows = end.Falls ? end.Blow != null ? 5.2 : 2.2 : 0.8, since = end.Found ? end.Now - Math.Max(0.5, end.CutAt) : 0;
        if (!end.Raised && end.Found && since >= blows) Raise(end);
        double pace = end.Raised || !end.Falls ? 1 : end.Now < 0.3 ? Mathf.Lerp(1, Slow, end.Now / 0.3) : since > blows - 1.6 ? Mathf.Lerp(Slow, 1, Math.Min(1, (since - blows + 1.6) / 0.9)) : Slow, played = delta * pace;
        _time += delta;
        _clock += played;
        _began += (float)played;
        _after += played * Tide.TicksPerSecond;
        RollOut(end, (float)played);
        if (end is { WholeWar: true, Falls: true, Hushed: false, Raised: false } && end.Blown < Blasts && since > 0.2 + 0.3 * end.Blown) BlowUp(end.Fell, end.Reach, end.Blown++, Blasts); // the last building of a whole war
        if (end.Raised)
        {
            if (end.Ring is { } ring) SailAround(ring, (float)(end.Now - end.Began));
            Leave(end.Leavers, (float)played);
            if (end.Dawns || end.WholeWar) EndNight(end.Now - end.Began);
        }
        if (end.Raised) if (!end.Won) Mourn(end, (float)delta); else if (!end.Hushed) Salute(end);
        FollowFinale(end, (float)delta);
        (_sounds.Weather, _sounds.Dark) = (_weather.Now, _night?.Dark ?? 0);
        _sounds.Follow(Tides, _focus, _yaw, _zoom, Now, true, false, (float)delta);
        FollowCommanders((float)delta);
        Draw((float)played);
        if (GloryFor > 9) TakeTriumph(); // by then it is morning
        if (!end.Told && Ending == LastPart.Field) { end.Told = true; FieldSeen?.Invoke(); }
        return true;
    }

    /// <summary>The second part begins: another place, another light.</summary>
    private void Raise(Finale end)
    {
        end.Raised = true;
        (end.Began, end.Ends) = (end.Now, end.Now + end.Lasts + (end.Won ? 0 : 1.2));
        int[] near = NearOf(end.Side, end.Place, 320);
        end.Guns = [.. near.Where(i => Match.World.Types[Now.Type[i]] is { Guns.Length: > 0, IsGiant: false } type && Now.Kind[i] is Mover.Tank or Mover.Hover or Mover.Ship && Salutes(type)).OrderBy(i => Now.Place[i].DistanceTo(end.Place)).Take(12)];
        end.Hulls = [.. Enumerable.Range(0, Now.Count).Where(i => Now.Alive[i] && Now.Team[i] == end.Side && HasWater(i)).OrderBy(i => Now.Place[i].DistanceTo(end.Place)).Take(4)];
        if (end.Ring is { } ring) end.Hulls = ring.Ships; else if (end.Harbour && !end.Hulls.Any(i => Now.Place[i].DistanceTo(end.Place) < 330)) (end.Hulls, end.Horn) = (TrucksNear(end.Side, end.Place), "truck_horn"); // no text
        if (end.Dawns || end.WholeWar || end.Won && Mission != null) end.Leavers = LeaversFrom(end.Place); // nobody cheers among enemies who stand there unhurt
        (end.NextGun, end.NextHorn) = (end.Now + 1.5, end.Now + 1.0);
        for (int i = 0; i < Now.Count; i++) (Now.Aim[i], Now.Active[i]) = (-1, false);
        if (end.Won) _seaLife.Gather(end.Place + Vector3.Up * 4, 5);
        else WeatherView.Forced = (_terrain.Land.Air.Snow > 0.3f ? WeatherKind.Snow : WeatherKind.Rain, 22, false);
    }

    /// <summary>Guns that make a flash and a bang. No beams, no missiles: those would hit something.</summary>
    private static bool Salutes(UnitType type) => type.Guns[0].Flight is Flight.Shell or Flight.Lob or Flight.Bolt or Flight.Instant;

    /// <summary>Who drove in the last tick comes to rest, and jets fly on in a wide circle.</summary>
    private void RollOut(Finale end, float played)
    {
        float age = (float)(_after / Tide.TicksPerSecond), rolls = Mathf.SmoothStep(1.3f, 0, age);
        for (int i = 0; i < end.Drift.Length; i++)
        {
            if (!Now.Alive[i]) continue;
            UnitType type = Match.World.Types[Now.Type[i]];
            if (Now.Kind[i] == Mover.Air && type.Jet && !Now.Landed[i])
            {
                float speed = Math.Max(16, end.Drift[i].Length());
                Now.Heading[i] += 0.26f * played;
                Now.Place[i] += new Vector3(Mathf.Sin(Now.Heading[i]), 0, Mathf.Cos(Now.Heading[i])) * speed * played;
                _before.Heading[i] = Now.Heading[i] - 0.26f / Tide.TicksPerSecond;
            }
            else if (rolls > 0 && end.Drift[i] != default && Now.Kind[i] != Mover.Fixed)
            {
                Vector3 next = Now.Place[i] + end.Drift[i] * rolls * played;
                bool free = Now.Kind[i] == Mover.Air || !Map.IsBlocked(CellOf(next)) && Math.Abs(HeightAt(next.X, next.Z) - HeightAt(Now.Place[i].X, Now.Place[i].Z)) < 0.5f;
                if (free) Now.Place[i] = Now.Kind[i] is Mover.Tank or Mover.Foot ? next with { Y = Now.Place[i].Y + HeightAt(next.X, next.Z) - HeightAt(Now.Place[i].X, Now.Place[i].Z) } : next;
            }
            else if (Now.Kind[i] != Mover.Air) Now.Moving[i] = false;
            _before.Place[i] = Now.Place[i];
        }
    }

    /// <summary>Three volleys, one gun after the other, and the horns of the ships.</summary>
    private void Salute(Finale end)
    {
        if (end.Guns.Length > 0 && end.Now >= end.NextGun && end.Fired < Math.Min(3 * end.Guns.Length, 30))
        {
            int gun = end.Guns[end.Fired % end.Guns.Length];
            end.Fired++;
            end.NextGun += end.Fired % end.Guns.Length == 0 ? Math.Max(0.9, 2.1 - 0.11 * end.Guns.Length) : 0.11;
            if (Now.Alive[gun])
            {
                UnitType type = Match.World.Types[Now.Type[gun]];
                Vector3 up = Now.Place[gun] + new Vector3(Mathf.Sin(Now.Heading[gun]), 1.1f, Mathf.Cos(Now.Heading[gun])) * 90, muzzle = _units.Fire(gun, type, Now.Place[gun], Now.Heading[gun], up, end.Fired % 2 == 0);
                _effects.Shot(type.Guns[0], DressOf(type.Army), muzzle, up, [new Effects.Round(up, 0, 0.9f)]);
                _sounds.PlayAt(_sounds.ShotOf(type.Guns[0]), Now.Place[gun], softer: 3);
                _seaLife.Scare(Now.Place[gun]);
            }
        }
        if (end.Hulls.Length > 0 && end.Now >= end.NextHorn && end.Now - end.Began < 12)
        {
            // Many follow each other sooner, so that all of them are heard before the table comes.
            double pause = end.Horn != "horn" ? 0.62 : end.Hulls.Length > 4 ? 1.0 : 1.9; // no text
            Vector3 spot = Now.Place[end.Hulls[end.Sounded++ % end.Hulls.Length]];
            _sounds.PlayAt(end.Horn, spot with { Y = Math.Max(spot.Y, WaterLevel) + 4 }, Weight.Big);
            end.NextHorn += pause;
        }
    }

    /// <summary>The sea comes over the flats, slowly, as high as it ever is.</summary>
    private void Mourn(Finale end, float delta)
    {
        if (Tides.Still) return;
        float most = Math.Max(0, Landscape.FloodLine - Tides.Level(Now.Tick) / 1000f), before = _lift;
        _lift = most * Mathf.SmoothStep(0, 26, (float)(end.Now - end.Began));
        for (int i = 0; i < Now.Count; i++)
            if (Now.Alive[i] && (Now.Kind[i] == Mover.Ship || Now.Kind[i] == Mover.Hover && Now.Afloat[i]) && Now.Place[i].Y + 1.2f >= WaterLevel - (_lift - before) - 0.4f) { Now.Place[i].Y += _lift - before; _before.Place[i] = Now.Place[i]; }
    }

    // ---- The camera ----

    private void FollowFinale(Finale end, float delta)
    {
        if (!end.Raised && end.Blow == null) { MoveCamera(delta); return; }
        Eye eye;
        if (!end.Raised) eye = end.Blow!.At(end.Now - end.CutAt);
        else
        {
            double since = end.Now - end.Began;
            Vector3 heart = end.Place + Vector3.Up * 9;
            eye = end.Glory?.At(since) ?? new Eye(heart + new Vector3(0.3f, 0.5f, 1).Normalized() * 80, heart, 44, 80);
            // From there it rises and turns over the field, for as long as somebody reads the table.
            double field = end.Now - end.Ends;
            if (end.Glory is { } glory) { Eye rest = glory.At(Glories); Vector3 from = rest.Place - rest.Target; end.Turns = Mathf.Atan2(from.X, from.Z); } else end.Turns = 0.3f;
            if (field > 0)
            {
                Vector3 off = eye.Place - eye.Target;
                float part = Mathf.SmoothStep(0, 1, (float)Math.Min(1, field / 4.5)), far = Mathf.Lerp(off.Length(), 150, part), up = Mathf.Lerp(Mathf.Asin(off.Y / off.Length()), 0.42f, part), round = Mathf.Atan2(off.X, off.Z) + 0.022f * (float)field * Mathf.SmoothStep(0, 5, (float)field);
                // The table takes the lower half of the screen, so the place itself moves up.
                Vector3 look = eye.Target.Lerp(end.Place + Vector3.Down * 14, part), place = look + new Vector3(Mathf.Sin(round) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(round) * Mathf.Cos(up)) * far;
                if (end.Sky is { } sky) place.Y = Math.Max(place.Y, sky.TopAt(place.X, place.Z) + Mathf.Lerp(0.8f, 6, part));
                eye = new Eye(place, look, Mathf.Lerp(eye.Fov, 42, part), far);
            }
        }
        float away = eye.Place.DistanceTo(eye.Target);
        (_focus, _zoom) = (eye.Target with { Y = 0 }, Mathf.Clamp(away / 1.232f, 95, 330));
        Vector3 ahead = (eye.Target - eye.Place) with { Y = 0 };
        _yaw = Mathf.Atan2(-ahead.X, -ahead.Z);
        Camera.KeepAspect = Camera3D.KeepAspectEnum.Width;
        Camera.Fov = Mathf.RadToDeg(2 * Mathf.Atan(Mathf.Tan(Mathf.DegToRad(eye.Fov / 2)) * 16 / 9));
        Camera.LookAtFromPosition(eye.Place, eye.Target);
        Camera.Position += Shaking * Math.Min(1, away / 160);
        _terrain.Curtain(1, end.Won ? !end.Raised ? 0.35f : 1 : 0, end.Dawns && end.Raised ? Mathf.SmoothStep(1.5f, (float)Glories, (float)(end.Now - end.Began)) : 0);
        if (Fog != null) RenderingServer.GlobalShaderParameterSet(Telling.Name("fog_on"), 0f);
    }

    // ---- What is drawn on top ----

    /// <summary>The flag of the winner, and those who raise it.</summary>
    private void DrawFinale(float delta)
    {
        DrawLowered();
        if (_finale is not { Raised: true } end) return;
        float since = (float)(end.Now - end.Began), hoist = Mathf.SmoothStep(0, 1, (since - 0.3f) / (end.Won ? 2.0f : 4.5f));
        _flags.Draw(end.Flag, end.Place, end.Pole, hoist);
        // Allies have won together: theirs go up a moment later, a little behind and smaller.
        end.Beside ??= [.. BesideFlag(end)];
        for (int n = 0; n < end.Beside.Length; n++) _flags.Draw(end.Beside[n].Nation, end.Beside[n].Place, end.Pole * 0.82f, Mathf.SmoothStep(0, 1, (since - 0.8f - 0.4f * n) / (end.Won ? 2.0f : 4.5f)));
        int player = Array.FindIndex(Match.Setup.Players, p => p.Side == end.Side);
        if (player < 0 || Match.Own(player, Role.Rifles) is not (>= 0 and var rifles)) return;
        UnitType type = Match.World.Types[rifles];
        // Won: a loose crowd before the flag. They salute it while it goes up, then they turn round to us and raise their arms. Lost: a few in a half ring, and quiet.
        for (int n = 0; n < (end.Won ? Party : 6); n++)
        {
            float row = n % 3, angle = end.Won ? end.Turns + (n - (Party - 1) / 2f) * 0.19f : end.Turns + (n - 2.5f) * 0.42f, far = end.Won ? 7.4f + 1.5f * row : 6.2f + 0.5f * (n % 2);
            Vector3 post = end.Place + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * (far + StepsBack(end, n, angle, far));
            post.Y = HeightAt(post.X, post.Z);
            if (post.Y < WaterLevel - 0.6f || IsHouseAround(post)) continue;
            float joy = end.Won && !end.Hushed ? since - 2.2f - 0.11f * ((n * 4) % Party) : -1;
            float heading = Mathf.LerpAngle(angle + Mathf.Pi, end.Turns + 0.25f * (row - 1), Mathf.SmoothStep(0, 0.4f, joy));
            _units.Say(Parade + 20 + n, joy > 0.3f ? Deed.Cheers : Deed.Salutes);
            _units.Draw(Parade + 20 + n, type, end.Side, player, post, new Basis(Vector3.Up, heading), heading, null, 0, 0, 1, FootBeside);
        }
    }

    /// <summary>Where the flags of two allies go up: on both sides, dry, and not over the ruin.</summary>
    private IEnumerable<(Nation, Vector3)> BesideFlag(Finale end)
    {
        var right = new Vector3(Mathf.Cos(end.Turns), 0, -Mathf.Sin(end.Turns)); // of the picture
        Nation[] allies = [.. Sides.NationsOf(end.Side).OfType<Nation>().Distinct().Where(n => n != end.Flag).Take(2)];
        int next = 0;
        foreach (float aside in (float[])[-10.5f, 10.5f, -19.5f, 19.5f])
        {
            if (next == allies.Length) yield break;
            Vector3 at = end.Place + right * aside * (end.Pole / 1.35f) - new Vector3(Mathf.Sin(end.Turns), 0, Mathf.Cos(end.Turns)) * 3.5f;
            at.Y = HeightAt(at.X, at.Z);
            bool free = at.Y > WaterLevel - 0.3f && Math.Abs(at.Y - end.Place.Y) < 3.5f && !Map.IsBlocked(CellOf(at)) && (!end.Falls || (at with { Y = 0 }).DistanceTo(end.Fell with { Y = 0 }) > end.Reach + 4);
            if (free) yield return (allies[next++], at);
        }
    }

    /// <summary>Whether a squad there would stand in a house: whoever celebrates stands on the ground, not in the air at the height of a roof.</summary>
    private bool IsHouseAround(Vector3 post) => IsFull(post.X, post.Z) || IsFull(post.X - 1.4f, post.Z) || IsFull(post.X + 1.4f, post.Z) || IsFull(post.X, post.Z - 1.4f) || IsFull(post.X, post.Z + 1.4f);

    /// <summary>Nobody stands in a tank that has stopped there: so far further from the flag he is, in m.</summary>
    private float StepsBack(Finale end, int number, float angle, float far)
    {
        if (end.Back[number] >= 0) return end.Back[number];
        for (float more = 0; more < 9; more += 0.8f)
        {
            Vector3 post = end.Place + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * (far + more);
            bool free = !IsHouseAround(post);
            for (int i = 0; i < Now.Count && free; i++) free = !Now.Alive[i] || Now.Kind[i] == Mover.Air || Now.Within[i] >= 0 || new Vector2(Now.Place[i].X - post.X, Now.Place[i].Z - post.Z).Length() > (Now.Kind[i] == Mover.Foot ? 0.9f : Match.World.Types[Now.Type[i]].Reach / 1000f + 0.7f);
            if (free) return end.Back[number] = more;
        }
        return end.Back[number] = 0;
    }

    // ---- A flag that comes down ----

    private readonly List<(int Player, Vector3 Place, double Born)> _lowered = [];

    /// <summary>A building is as good as lost: its flag comes down before it falls. One that goes at a single blow has none any more.</summary>
    private void LowerFlag(int slot, UnitType type, Vector3 spot) => _lowered.Add((Now.Player[slot], spot + new Basis(Vector3.Up, Now.Heading[slot]) * Flags.PlaceOn(type), _clock));
    private readonly HashSet<int> _flagged = []; // slots of the buildings with a flag

    private const double Lowers = 1.1;

    private void DrawLowered()
    {
        // Down its pole, whole and quickly: a flag is gone before its building falls (docs/countries.md, Respect).
        _lowered.RemoveAll(f => _clock - f.Born > Lowers);
        foreach ((int player, Vector3 place, double born) in _lowered) FlyFlag(player, place, 1 - Mathf.SmoothStep(0, 0.9f, (float)((_clock - born) / Lowers)));
    }
}
