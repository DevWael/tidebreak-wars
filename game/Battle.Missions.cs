using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The goal of a mission as the screen shows it: a copy, because the rules work beside the drawing.</summary>
/// <param name="Place">Where its mark stands, or null.</param>
/// <param name="Reach">How far the place goes, in m.</param>
/// <param name="Money">How much money it needs, or 0.</param>
/// <param name="Ward">Who has to get there, or -1.</param>
/// <param name="Foe">The enemy who has the mark, or -1.</param>
/// <param name="Well">How well whoever has to be protected or brought there is, from 0 to 1.</param>
/// <param name="Ticks">Until the sea is as the goal wants it, or 0.</param>
public sealed record GoalView(int Number, string Text, Vector3? Place, float Reach, int Money, int Have, int Ticks, int Since, int Need = 0, int There = 0, int Ward = -1, int Foe = -1, float Well = 1)
{
    /// <param name="player">Whose goal: in a mission for two each has his own.</param>
    public static GoalView? Of(Match match, int player)
    {
        if (match.Mission is not { } mission || match.GoalOf(player) is not (>= 0 and var number) || match.MissionPlan is not { } plan) return null;
        MissionGoal goal = plan.Goals[number];
        (Vector3? place, float reach) = (null, 0);
        if (goal.At is { } at && !match.IsHidden(goal) && match.SpotOfGoal(at) is >= 0 and var cell)
            (place, reach) = (Snapshot.OnGround(match.World.Map, cell), plan.Places.TryGetValue(at, out int[]? spot) ? spot[2] : 16);
        return new(number, goal.Text, place, reach, goal.Money?.At(match.MissionLevel) ?? 0, match.Players[Battle.Player].Money, IsOpen(match, goal) || plan.IsSharp && goal.Until != null ? 0 : match.TicksOfGoal(goal), player == plan.Friend && plan.IsTwo ? mission.SecondSince : mission.GoalSince, goal.Need?.At(match.MissionLevel) ?? 0, match.CountOfGoal(goal),
            goal.Carry is { } ward ? Array.Find(match.UnitsOf(ward), i => match.World.Player[i] == player) is var i && match.UnitsOf(ward).Contains(i) && match.World.Player[i] == player ? i : -1 : -1,
            place != null && match.SlotOfGoal(goal.At!) is >= 0 and var foe && match.World.Team[foe] != match.World.SideOf(player) ? foe : -1,
            WellOf(match, goal, player));
    }

    // Of several the one who is worst.
    private static float WellOf(Match match, MissionGoal goal, int player)
    {
        int[] wards = (goal.Escort ?? goal.Carry) is { } tag ? [.. match.UnitsOf(tag)] : goal.At is { } at && match.SlotOfGoal(at) is >= 0 and var one ? [one] : [];
        World world = match.World;
        return wards.Where(i => world.Alive[i] && world.Team[i] == world.SideOf(player)).Select(i => world.Health[i] / (world.TypeOf(i).Health * 100f)).DefaultIfEmpty(1).Min();
    }

    // In a sharp battle the clock of the sea stands above it: one number for the sea and not two.
    // The sea stands still until somebody moves it: then no number says anything.
    private static bool IsOpen(Match match, MissionGoal goal) => goal.Until != null && match.World.Map.Clock.HoldLeft(match.World.Tick) > TideClock.Open;
}

// Missions: what the player hears and sees of them. What happens is decided in Match.Missions.cs.
public partial class Battle
{
    /// <summary>The mission that is played, or null.</summary>
    public MissionPlan? Mission => Match.MissionPlan;
    /// <summary>The player has no base in this mission, so the screen has no build menu and no money.</summary>
    public bool Baseless => Match.IsRaider(Player);
    /// <summary>Why it was lost, or an empty text.</summary>
    public string WhyLost => Match.Mission is { LostBy: >= 0 } mission ? T(Mission!.Events[mission.LostBy].Do.First(d => d.End != null).Text!) : T(Baseless ? "All your units are lost." : "Your base is lost.");

    private readonly Dictionary<int, ParcelModel> _parcels = [];
    private readonly Dictionary<int, TentModel> _tents = [];
    private readonly Dictionary<int, LeverModel> _levers = [];
    private readonly Dictionary<int, LampModel> _lampPosts = [];

    /// <summary>What only stands there for the story. A building is drawn like a place, once it has been found, and sleeps when it is the player's.</summary>
    private void DrawThings(float delta)
    {
        for (int n = 0; n < Now.Things.Length; n++)
        {
            (int owner, int carrier) = Now.Things[n];
            MissionThing thing = Mission!.Things![n];
            if (thing.Type == MissionThing.Parcel)
            {
                if (thing.Tent)
                {
                    if (!_tents.TryGetValue(n, out TentModel? tent)) AddChild(_tents[n] = tent = new TentModel(n));
                    tent.Show(new Transform3D(new Basis(Vector3.Up, (n - 1) * 0.5f), Snapshot.OnGround(Map, Match.PlaceOf(thing.At!))), owner != 0, delta);
                    continue;
                }
                if (!_parcels.TryGetValue(n, out ParcelModel? parcel)) AddChild(_parcels[n] = parcel = new ParcelModel());
                parcel.Visible = thing.On == null || carrier >= 0;
                if (thing.On == null) parcel.Show(new Transform3D(new Basis(Vector3.Up, n * 1.3f + 0.4f), Snapshot.OnGround(Map, Match.PlaceOf(thing.At!))), owner != 0, delta);
                else if (carrier >= 0) parcel.Show(new Transform3D(_units.TurnOf(carrier), _units.PlaceOn(carrier, new Vector3(0, 2.2f, 1.2f))), false, delta);
                continue;
            }
            Vector3 foot = Snapshot.OnGround(Map, Match.PlaceOf(thing.At!));
            if (thing.Type == MissionThing.Lever)
            {
                if (!_levers.TryGetValue(n, out LeverModel? lever)) AddChild(_levers[n] = lever = new LeverModel { Position = foot, Rotation = new Vector3(0, -0.6f, 0) });
                lever.Show(owner != 0, delta, _clock);
                continue;
            }
            if (thing.Type == MissionThing.Lamp)
            {
                if (!_lampPosts.TryGetValue(n, out LampModel? lamp)) AddChild(_lampPosts[n] = lamp = new LampModel { Position = foot });
                lamp.Show(owner, delta);
                continue;
            }
            if (thing.Type == MissionThing.Chair) { DrawChair(n, owner, foot, delta); continue; }
            if (thing.Type == MissionThing.Tower) { RaiseTower(owner / 1000f, delta); continue; }
            if (thing.Type == MissionThing.Door) { DrawDoor(n, owner != 0, foot, delta); continue; }
            UnitType type = Match.World.Types[Match.World.Types.Find(thing.Type)];
            if (!_buildings.Has(type) || Fog != null && _clock != 0 && !Fog.Bares(foot)) continue;
            (float ground, float low) = Snapshot.BedOf(Map, type, (int)(foot.X * 1000), (int)(foot.Z * 1000));
            _buildings.Draw(Snapshot.Capacity - 1 - _places.Length - n, type, Match.Setup.Players[owner].Side, owner, foot with { Y = ground }, 0, ground, false, false, asleep: owner == 0, footing: ground - low);
        }
    }

    /// <summary>What is still to be said: 1000 for each event of the mission, and the number of the deed in it. Two never speak at once.</summary>
    private List<int> _words = [];
    private const double Between = 0.4; // seconds between two speakers

    private void ReactToMission(Event happened)
    {
        switch (happened.Kind)
        {
            case EventKind.MissionSaid: _words.Add(happened.Unit * 1000 + happened.Other); break;
            case EventKind.GoalGiven when IsForMe(happened.Other): _sounds.Play("ready"); break;
            case EventKind.GoalDone when IsForMe(happened.Other): _sounds.Play("taken"); break;
        }
    }

    // Of a mission for two: 1 is the first person, 2 the second, and 0 both.
    private bool IsForMe(int whom) => whom == 0 || Mission is not { IsTwo: true } plan || (whom == 1) == (Player != plan.Friend);

    /// <summary>Every frame: the next one speaks when the last one is done.</summary>
    private void FollowWords()
    {
        if (_words.Count == 0 || Spoken != null && _time < Spoken.Until + Between) return;
        int next = _words[0];
        _words.RemoveAt(0);
        Spoken = SpeechOf(next, _words.Count);
    }

    /// <param name="waiting">So many others want to say something: then the words do not stay as long.</param>
    private Speech SpeechOf(int word, int waiting)
    {
        MissionDeed deed = Mission!.Events[word / 1000].Do[word % 1000];
        var line = new Line(deed.Say!, Occasion.Free, 0, [], deed.Text!, VoiceOf(Mission, word));
        double voice = Settings.CommanderTalk == CommanderTalk.Voice ? Commanders.Say(line.File) : 0, reading = Math.Max(3, 2.4 + Letters(line) * 0.055);
        // Whose men have joined somebody speaks in the colour of his new friends.
        int speaker = SpeakerOf(Match.Setup, deed.Say!);
        for (int n = 0; n < Mission.Events.Length; n++)
            if (Match.Mission!.Happened[n] >= 0 && Mission.Events[n].Do.FirstOrDefault(d => d.Join == $"player:{speaker}") is { } joined) speaker = joined.Player; // no text
        return new Speech(speaker, Nation.Find(deed.Say), Commander.Of(deed.Say!) ?? Machines.Of(deed.Say!), line, _time, _time + Math.Max(voice + 0.8, waiting > 0 ? reading * 0.75 : reading), FaceArt.MoodOf(deed.Mood)) { To = deed.For is { } one && Together != null ? Sides.PersonOf(one == 0 ? 0 : Mission.Friend) ?? "" : "" };
    }

    /// <summary>The file with the voice. What a mission for two has from the one for one is spoken by the same voice.</summary>
    private static string VoiceOf(MissionPlan plan, int word)
    {
        MissionDeed deed = plan.Events[word / 1000].Do[word % 1000];
        string? old = MissionPlan.Find(plan.Of)?.Lines.Where(l => l.Line.Text == deed.Text && l.Line.Who == deed.Say).Select(l => l.Name).FirstOrDefault();
        return old ?? $"m_{plan.Id}_{plan.Events[word / 1000].Id}{word % 1000}";
    }

    /// <summary>How much there is to read. Many languages need more letters than English, and those that need fewer are not read faster.</summary>
    private static int Letters(Line line) => Math.Max(line.Text.Length, CommanderCard.Words(line).Length);

    /// <summary>The player who speaks: a machine is the one without a country.</summary>
    internal static int SpeakerOf(MatchSetup setup, string who) => Machines.IsPerson(who) ? Math.Max(0, Array.FindIndex(setup.Players, p => p.Side == 0 && p.Country == null)) : Math.Max(0, Array.FindIndex(setup.Players, p => p.Country == (Commander.Of(who) == null ? null : who)));

    /// <summary>Development only: plays a mission in the place of the player while <see cref="SkipTo"/> runs.</summary>
    internal Action? Pilot { get; set; }
    private int _saidAt;

    // Of all that was said meanwhile only what is still fresh is shown.
    private void RememberWords()
    {
        if (Mission == null) return;
        if (Match.World.Tick - _saidAt > 6 * Tide.TicksPerSecond) _words.Clear();
        foreach (Event happened in Match.World.Events) if (happened.Kind == EventKind.MissionSaid) (_words, _saidAt, Spoken) = ([happened.Unit * 1000 + happened.Other], Match.World.Tick, null);
    }

    /// <summary>At the end the last line that was said stands on the result.</summary>
    private void EndWords()
    {
        if (_words.Count > 0) LastWord = SpeechOf(_words[^1], 0); else if (Spoken != null) LastWord = Spoken;
        _words.Clear();
        Spoken = null;
    }
}
