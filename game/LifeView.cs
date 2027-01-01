using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Lets the people of the land live: they go out and come home, sail with the tide, and hide when the war comes. Only for the eye. It
/// reads what the player knows and nothing more, and tells the rules nothing. What there is on a map: LifePlan.cs. How it works and why:
/// docs/life.md.
/// </summary>
public sealed partial class LifeView : Node3D
{
    /// <summary>What it has to know of the battle for one picture.</summary>
    /// <param name="Time">Seconds since the match began.</param>
    /// <param name="Dark">How dark it is, 0 to 1.</param>
    /// <param name="Wet">Rain, snow or a storm drives everybody in.</param>
    public readonly record struct Moment(Snapshot Now, float Time, float Level, float Dark, bool Wet, float Zoom, Vector3 Focus);

    /// <summary>So long it must be quiet before the first ones look out of their doors.</summary>
    public const float Calm = 110;
    private static readonly float[] Share = [0.35f, 0.7f, 1]; // of the setting Scenery

    private readonly Battle _battle;
    private readonly Map _map;
    private readonly Landscape _land;
    private readonly Effects _effects;
    private readonly LifeCrowd _crowd;
    private readonly LifeFear _fear, _fights; // what frightens the people of the land; only shots and hits, for the bases
    private bool _failed;
    private readonly Task<LifePlan> _planning;
    private LifePlan? _plan;
    private readonly Random _dice = new(77);
    private float _time = -1;
    private int _tick = -1, _pictures;
    private Moment _moment;

    /// <param name="Afraid">Everybody is at home, and no lamp is lit.</param>
    /// <param name="Ease">1 in peace, and slowly to 0 in fear.</param>
    private record struct VillageState(bool Afraid, float Ease, float Shown, float Calmed = -1000);
    private VillageState[] _villages = [];

    public LifePlan? Plan => _plan;
    public LifeCrowd Crowd => _crowd;
    /// <summary>For tests: seconds of the match that it has shown, and how long one picture takes, in ms, on average.</summary>
    internal float Shown => _time;
    internal double Cost { get; private set; }
    /// <summary>For --times: where the train is, and which villages hide.</summary>
    internal string Told => _plan == null ? "" : $", tick {_tick}" + (_plan.Rails is { } rails ? $", train at {rails.Way.At(_train, out _).X:F0}, {rails.Way.At(_train, out _).Z:F0}" : "") + string.Concat(_plan.Villages.Where(v => IsDark(v.Number) && v.Homes.Length > 3).Take(6).Select(v => $", fear at {v.Middle.X:F0}, {v.Middle.Z:F0}")) + Scenes; // no text
    /// <summary>Somewhere people run now: the place of a village whose bell rings.</summary>
    public event Action<Vector3>? Alarmed;
    /// <summary>For the light: the village at a place went dark or lit its lamps again.</summary>
    public event Action<Vector3, bool>? Dimmed;

    public LifeView(Battle battle, Landscape land, Effects effects)
    {
        (_battle, _map, _land, _effects, _near) = (battle, battle.Map, land, effects, new LifeNear(land.MapWide, land.MapHigh));
        AddChild(_crowd = new LifeCrowd(land));
        _posts = PostsFor(battle, land); // LifeView.Posts.cs
        (_fear, _fights) = (new LifeFear(land.MapWide, land.MapHigh), new LifeFear(land.MapWide, land.MapHigh));
        Map map = battle.Map;
        _planning = Beside.Run(() => WorkOut(map, land));
        _crowd.Dress(LifeStyle.Of(map.Plan.Id).Skins);
        foreach (string boat in land.Things.Where(BridgeView.Floats).Select(t => t.Name).Distinct()) Hull(boat); // from the disk now, not in the middle of the match
    }

    /// <summary>Whether anybody lives on a map: not on those for practice.</summary>
    public static bool Lives(Map map) => !map.Plan.Practice && !OS.GetCmdlineUserArgs().Contains("--bare") && !OS.GetCmdlineUserArgs().Contains("--no-life");

    /// <summary>Who lives on a map, and where. It takes about a second, so the menu does it for the map that is chosen.</summary>
    public static LifePlan WorkOut(Map map, Landscape land)
    {
        foreach (LifeKind kind in Enum.GetValues<LifeKind>()) LifeModels.Prepare(kind);
        return LifePlan.Of(map, land);
    }

    /// <summary>The same for this match, as soon as it is there.</summary>
    internal Task<LifePlan> Planning => _planning;

    /// <summary>For tests and pictures: waits until everybody is there.</summary>
    public void Settle() { _planning.Wait(); while (!_failed && !Wake()) { } }

    /// <summary>At the end of the loading: who lives here begins now and not in the first pictures of the match, if it is known who that is.</summary>
    public void WakeAll() { LifeModels.MakeAll(); while (_planning.IsCompleted && !_failed && !Wake()) { } }

    private int _woken; // how much of the land is awake: one part with each picture, because all together would hold one up

    private bool Wake()
    {
        if (_woken > 7) return true;
        if (_failed || !_planning.IsCompleted) return false;
        if (_planning.IsFaulted)
        {
            // A battle can do without them.
            _failed = true;
            GD.PushError(_planning.Exception);
            return false;
        }
        if (_plan == null)
        {
            _plan = _planning.Result;
            _villages = [.. _plan.Villages.Select(_ => new VillageState(false, 1, 1))];
        }
        switch (_woken++)
        {
            case 0: BeginPeople(); break;
            case 1: BeginBoats(); break;
            case 2: BeginTrips(); break;
            case 3: BeginHerds(); break;
            case 4: BeginBirds(); break;
            case 5: BeginThings(); break;
            case 6: BeginRails(); break;
            default: BeginScenes(); break;
        }
        return false;
    }

    private float Any(float from, float to) => from + (to - from) * _dice.NextSingle();

    /// <summary>One picture. Everything moves by the time of the match, so it stands still with it.</summary>
    public void Show(in Moment moment)
    {
        if (!Wake()) return;
        long began = System.Diagnostics.Stopwatch.GetTimestamp();
        _moment = moment;
        TellHour();
        float delta = moment.Time - _time;
        if (_time < 0 || delta is < -0.5f or > 20) Begin(moment);
        delta = _time < 0 ? 0 : Math.Clamp(moment.Time - _time, 0, 1.5f);
        _time = moment.Time;
        if (moment.Now.Tick != _tick) { bool look = moment.Now.Tick / 10 != _tick / 10; _tick = moment.Now.Tick; Listen(moment.Now, look); }
        ShowVillages(delta);
        _crowd.Begin(_battle.Camera, moment.Zoom);
        BeginPosts(); // LifeView.Posts.cs
        float share = Easing.Scenery(Share);
        _pictures++;
        ShowPeople(delta, share);
        ShowBoats(delta, share);
        ShowTrips(delta, share);
        ShowHerds(delta, share);
        ShowBirds(delta, share);
        _smoking = delta;
        ShowThings(share);
        ShowStreets(delta); // LifeView.Village.cs
        ShowRails(delta);
        ShowScenes(delta);
        ShowBases(delta);
        ShowLorries(delta); // LifeView.Trucks.cs
        _crowd.End();
        _posts.End();
        double took = System.Diagnostics.Stopwatch.GetElapsedTime(began).TotalMilliseconds;
        Cost = Cost == 0 ? took : Cost + (took - Cost) * 0.05;
    }

    /// <summary>Whom nobody sees lives in steps of four pictures: nobody can tell, and there are hundreds. Not when the match runs so fast that a step would be long.</summary>
    private bool Waits(int number, bool seen, float delta) => !seen && delta < 0.05f && (number + _pictures) % 4 != 0;

    /// <summary>A match begins, was loaded, or a replay jumped: everybody is where he would be now.</summary>
    private void Begin(in Moment moment)
    {
        _fear.Forget();
        _fights.Forget();
        _lorries.Clear();
        _gates.Clear();
        _time = moment.Time;
        _tick = moment.Now.Tick;
        Listen(moment.Now, true);
        for (int v = 0; v < _villages.Length; v++) if (IsAfraid(v)) _villages[v] = _villages[v] with { Afraid = true, Ease = 0 };
        PlacePeople();
        PlaceBoats();
        PlaceTrips();
    }

    /// <summary>Shots, hits, great weapons, and enemies in sight. An enemy whom the player does not see frightens nobody, or it would give him away.</summary>
    /// <param name="look">Also for armies in sight, which takes longer.</param>
    private void Listen(Snapshot now, bool look)
    {
        foreach (ShotView shot in now.Shots) { Hear(shot.From, 105); Hear(shot.To, 130); }
        foreach (StrikeState strike in now.Strikes) foreach (Vector3 place in strike.Places) Hear(place, 280);
        foreach (Event happened in now.Events)
            if (happened.Kind is EventKind.Impact or EventKind.Destroyed or EventKind.MineHit or EventKind.HouseBurns or EventKind.HouseFell or EventKind.ShotAtStrike)
                Hear(new Vector3(happened.X / 1000f, 0, happened.Y / 1000f), 110);
        if (!look) return;
        _near.Clear();
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] || now.Kind[i] == Mover.Air) continue;
            UnitType type = _battle.Match.World.Types[now.Type[i]];
            if (now.Kind[i] == Mover.Fixed) { if (!now.Remembered[i]) _near.Add(i, now.Place[i], type.Reach / 1000f + 1); continue; }
            _near.Add(i, now.Place[i], Math.Clamp(type.Reach / 1000f, 1, 6));
            // Whose war it is does not matter to them: an army of the other side in sight is reason enough to go in.
            if (now.Team[i] != now.Eyes && type.Guns.Length > 0) _fear.Stir(now.Place[i], 90, _time);
        }
        AlarmBases(now);

        void Hear(Vector3 place, float reach) { _fear.Stir(place, reach, _time); _fights.Stir(place, reach, _time); }
    }

    /// <summary>The land itself frightens them: the mountain wakes.</summary>
    public void Frighten(Vector3 place, float reach, float now) => _fear.Stir(place, reach, now);

    /// <summary>A light of theirs: only where the player sees them, and never in the place of one that the armies need.</summary>
    private bool CanShine(Vector3 place) => _battle.Night is { HasRoom: true } && IsSeen(place);
    private void Glow(Vector3 place, float reach, Color colour) { if (CanShine(place)) _battle.Night!.Glow(place, reach, colour); }
    private void Cone(Vector3 place, float heading, float length, float wide, Color colour) { if (CanShine(place)) _battle.Night!.Cone(place, heading, length, wide, colour); }
    private bool IsSeen(Vector3 place) => _battle.Fog is not { } fog || fog.SightAt(place) >= 0.5f;

    private bool IsWhole(LifeWay way)
    {
        foreach (int bridge in way.Bridges) if (bridge < _moment.Now.BridgeStands.Length && !_moment.Now.BridgeStands[bridge]) return false;
        return true;
    }

    // Units and buildings on the ground, for who has to step aside or waves: their slots and how large they are.
    private readonly LifeNear _near;

    private bool IsAfraid(int village)
    {
        LifePlan.Village v = _plan!.Villages[village];
        float reach = Math.Min(v.Reach * 0.7f, 60);
        foreach (Vector3 at in (ReadOnlySpan<Vector3>)[v.Middle, v.Middle + new Vector3(reach, 0, 0), v.Middle - new Vector3(reach, 0, 0), v.Middle + new Vector3(0, 0, reach), v.Middle - new Vector3(0, 0, reach)])
            if (_fear.Quiet(at, _time) < Calm) return true;
        return false;
    }

    /// <summary>Whether people at a place are hidden and their lamps dark.</summary>
    public bool IsDark(int village) => village >= 0 && village < _villages.Length && _villages[village].Afraid;

    private readonly HashSet<Vector2I> _dark = []; // the homes without light
    /// <summary>The same for the house at a place.</summary>
    public bool IsDarkAt(Vector3 place) => _dark.Contains(new Vector2I((int)place.X, (int)place.Z));

    private void ShowVillages(float delta)
    {
        for (int v = 0; v < _villages.Length; v++)
        {
            ref VillageState state = ref _villages[v];
            bool afraid = IsAfraid(v);
            if (afraid && !state.Afraid) Alarmed?.Invoke(_plan!.Villages[v].Middle);
            if (!afraid && state.Afraid) state.Calmed = _time;
            state.Afraid = afraid;
            state.Ease = Mathf.MoveToward(state.Ease, afraid ? 0 : 1, delta * (afraid ? 0.25f : 0.08f));
            if (state.Shown == state.Ease) continue;
            state.Shown = state.Ease;
            foreach (int home in _plan!.Villages[v].Homes)
            {
                // One house after the other puts out its lamps, and later one after the other lights them again.
                Vector3 place = _plan.Homes[home].Place;
                bool dark = state.Ease < 0.1f + 0.8f * (home * 0.618f % 1);
                if (dark ? !_dark.Add(new Vector2I((int)place.X, (int)place.Z)) : !_dark.Remove(new Vector2I((int)place.X, (int)place.Z))) continue;
                Dimmed?.Invoke(place, dark);
            }
        }
    }

    private static Basis Turned(float heading, float size = 1) => new Basis(Vector3.Up, heading).Scaled(Vector3.One * size);

    /// <summary>How something with wheels stands on a slope.</summary>
    private Basis OnSlope(Vector3 place, float heading, float half)
    {
        Vector3 ahead = new(Mathf.Sin(heading), 0, Mathf.Cos(heading)), side = new(ahead.Z, 0, -ahead.X);
        ahead.Y = Math.Clamp((_land.HeightAt(place.X + ahead.X * half, place.Z + ahead.Z * half) - _land.HeightAt(place.X - ahead.X * half, place.Z - ahead.Z * half)) / (2 * half), -0.5f, 0.5f);
        side.Y = Math.Clamp((_land.HeightAt(place.X + side.X, place.Z + side.Z) - _land.HeightAt(place.X - side.X, place.Z - side.Z)) / 2, -0.4f, 0.4f);
        ahead = ahead.Normalized();
        Vector3 up = ahead.Cross(side).Normalized();
        return new Basis(up.Cross(ahead).Normalized(), up, ahead);
    }
}
