using System.Diagnostics;
using System.Reflection;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>A battle between two ticks, ready to be written: the match, what the screen remembers, and the facts for the list of saves.</summary>
public sealed record SavedMoment(SaveHead Head, Packed Match, byte[] Screen);

// Saving and loading. The match is saved by the task that runs the rules, just before a tick, so nobody can step or give an
// order meanwhile. What belongs to the screen is taken at the same moment by the main thread.
public partial class Battle
{
    public MatchState State { get; }
    /// <summary>The number of this match. All its saves have it, so that it counts once in the record.</summary>
    public string Id { get; }
    /// <summary>How often the player went back to an earlier moment of this match.</summary>
    public int WentBack { get; }
    /// <summary>A person plays it, he has not lost everything, and nobody has won yet.</summary>
    public bool CanSave => Race == null && Match.Setup.Players[Player].Computer == null && !_demo && !WhatIf && !Match.Trial && Replay == null && !Now.Open && !_done && !_fell && !_sideFell;
    /// <summary>It has a winner. The task that writes saves asks this too.</summary>
    public bool IsOver => Volatile.Read(ref _done);
    /// <summary>Something would be lost without a save: ten seconds of the match, or an order.</summary>
    public bool WorthSaving => CanSave && (Now.Tick - _firstTick >= 10 * Tide.TicksPerSecond || OrdersGiven != _firstOrders);
    /// <summary>He still plays it, and it cannot be saved: a race at the table, or a turning point tried once more. Who only watches or is out has nothing to lose.</summary>
    public bool IsLostWithoutSave => !CanSave && !Watching && !_demo && Replay == null && !Now.Open && !_done && !_fell && !_sideFell;
    /// <summary>How long the last save held up the main thread, in ms.</summary>
    public (double Work, double Took) SaveCost { get; private set; }

    /// <summary>The hint about the first water was given.</summary>
    public bool TideSaid { get; set; }
    /// <summary>The ids of the units that the player had at the start, for the hints.</summary>
    public HashSet<int>? FirstUnits { get; set; }

    /// <summary>A quick save or a quick load is wanted.</summary>
    public event Action<Act>? SaveWanted;

    private BattleMemory? _memory; // of a loaded match, until it is on the screen
    private int _firstTick, _firstOrders;
    private TaskCompletionSource<SavedMoment?>? _wanted;
    private SavePicture? _picture;

    /// <summary>Takes hold of the next moment between two ticks, also while the match stands still. Two who ask at the same time get the same one.</summary>
    /// <returns>Nothing when the match has ended before that.</returns>
    public Task<SavedMoment?> Capture()
    {
        if (_done || !IsInsideTree()) return Task.FromResult<SavedMoment?>(null);
        if (_step.IsFaulted) return Task.FromException<SavedMoment?>(_step.Exception!);
        return (_wanted ??= new TaskCompletionSource<SavedMoment?>(TaskCreationOptions.RunContinuationsAsynchronously)).Task;
    }

    /// <summary>A small picture of the battlefield as the player sees it, without panels. Empty where nothing can be drawn.</summary>
    public Task<byte[]> TakePicture()
    {
        WorkClock clock = WorkClock.Start();
        if (_picture == null) AddChild(_picture = new SavePicture());
        Task<byte[]> picture = _picture.Take(Camera);
        PictureCost = (clock.Work, clock.Took);
        return picture;
    }
    /// <summary>What a save has cost the thread that draws, in ms: its work, and the time by the clock.</summary>
    public (double Work, double Took) PictureCost { get; private set; }

    /// <summary>One tick, and the picture of it for the drawing. Only the list that nobody looks at now is written. A replay and a match together can go back or change eyes, so there the drawing reads it itself.</summary>
    private Action PlayAhead()
    {
        if (Replay != null || Together != null || _projector != null) return Play;
        (Snapshot next, Snapshot now) = (_spare, Now);
        return () => { Play(); next.ReadAhead(Match, now); };
    }

    // Only when the last tick is over. First comes the save, when somebody wants one, and then the tick.
    private void StartStep(bool tick)
    {
        TaskCompletionSource<SavedMoment?>? wanted = _wanted;
        if (wanted == null) { if (tick) _step = Beside.Run(PlayAhead()); return; }
        _wanted = null;
        Action play = PlayAhead();
        WorkClock clock = WorkClock.Start();
        SaveHead? head = null;
        byte[] screen = [];
        try { (head, screen) = (SaveHead.Of(Match, Player) with { Match = Id, WentBack = WentBack, Code = Together is { HasFar: true, Open: false } far ? far.Code?.Text ?? "" : "", Friends = Together is { Persons.Count: > 1, Open: false } friends ? [.. friends.Persons.Select(p => new SavedFriend(p.Player, p.Name, p.Key))] : null }, Things.Write(Remember())); }
        catch (Exception problem) { wanted.SetException(problem); }
        _step = Beside.Run(() =>
        {
            // Whatever goes wrong with the save, the match goes on.
            if (head != null)
                try
                {
                    long from = Stopwatch.GetTimestamp();
                    MatchState.Held match = State.Hold();
                    Stalls.Saved(Stopwatch.GetTimestamp() - from); // the world stands for as long
                    // The match goes on, and the bytes are put together and packed beside it.
                    Beside.Run(() =>
                    {
                        try { using (match) wanted.SetResult(new SavedMoment(head, match.Pack(), screen)); }
                        catch (Exception problem) { wanted.TrySetException(problem); }
                    });
                }
                catch (Exception problem) { wanted.SetException(problem); }
            if (tick) play();
        });
        SaveCost = (clock.Work, clock.Took);
    }

    /// <summary>A save while no tick comes: in a menu, or while the match stands still.</summary>
    private void SaveStandingStill()
    {
        if (_wanted == null || !_step.IsCompleted) return;
        CheckStep();
        // One tick more is ready than the screen shows. Its events have to be seen before the save, or they would be lost. When
        // it was the last one the result is told in the loaded match.
        if (Match.World.Tick != Now.Tick && Match.Winner < 0) { ShowTick(); _sinceTick = Math.Max(0, _sinceTick); }
        StartStep(false);
    }

    // A fault in the rules stops the match. Whoever waits for a save hears of it, or he would wait for ever.
    private void CheckStep()
    {
        if (!_step.IsFaulted) return;
        _wanted?.TrySetException(_step.Exception!);
        _wanted = null;
        throw _step.Exception!;
    }

    private void DropCapture()
    {
        _wanted?.TrySetResult(null);
        _wanted = null;
    }

    /// <summary>The first look at the match. A loaded one can have events that nobody has seen yet, and they stay for the first tick.</summary>
    private void ReadFirst()
    {
        Event[] unseen = _memory == null ? [] : [.. Match.World.Events];
        Now.Read(Match);
        _before.Read(Match);
        Match.World.Events.AddRange(unseen);
    }

    /// <summary>Only for the self-test: a loaded match stands still at first, so that it can be compared with the one that was saved.</summary>
    internal static bool StillForTests { get; set; }

    /// <summary>What the screen has to remember. It holds the living things themselves, so write it before anything goes on.</summary>
    internal BattleMemory Remember()
    {
        return new BattleMemory
        {
            Focus = _focus, ZoomTo = _zoomTo, Zoom = _zoom, WantedZoom = _wantedZoom, Yaw = _yaw, Bookmarks = _bookmarks,
            Selected = Selected, Groups = _groups, Subgroup = Subgroup, OpenTab = OpenTab, Came = _came,
            Book = Book.Kept, Orders = Waits(_orders), Planned = Waits(_planned), Planning = Planning, LetGo = _letGo, Steered = _steered,
            OrdersGiven = OrdersGiven, LastOrder = _lastOrder, LongestWait = LongestWait,
            SpeedStep = SpeedStep, AtOnce = _atOnce, Follows = _follows, Greeted = _greeted, Clock = _clock, Time = _time,
            Course = Course, Witness = Witness, Chronicle = Chronicle, Held = _held, Talk = _talk, Heard = _heard, Narrated = _narrated, Narrator = _narrator.Memory, Alerts = Alerts.Kept, Words = _words, FieldSeen = _fieldSeen,
            Sunken = _sunken, Strikes = Strikes.Marks.Kept, Warned = _warned, TideSaid = TideSaid, FirstUnits = FirstUnits,
        };

        WaitingOrder[] Waits(List<Command> orders) => [.. orders.Select(o => new WaitingOrder(o, _notes.GetValueOrDefault(o)))];
    }

    /// <summary>
    /// Puts back what the screen remembered. The match goes on at once, also when it was saved in a pause: who drove drives on.
    /// It used to stand still until a key was pressed, and then units that answered and did not move looked like a fault.
    /// </summary>
    private void Recall(BattleMemory memory)
    {
        (_focus, _zoomTo, _zoom, _wantedZoom, _yaw) = (memory.Focus, memory.ZoomTo, memory.Zoom, memory.WantedZoom, memory.Yaw);
        memory.Bookmarks.CopyTo(_bookmarks, 0);
        Selected.UnionWith(memory.Selected);
        memory.Groups.CopyTo(_groups, 0);
        (Subgroup, OpenTab) = (memory.Subgroup, memory.OpenTab);
        _came.AddRange(memory.Came);
        Wait(_orders, memory.Orders);
        Wait(_planned, memory.Planned);
        (Planning, _letGo, _steered) = (memory.Planning && memory.Planned.Length > 0, memory.LetGo, memory.Steered); // an empty plan would only swallow the first orders
        (OrdersGiven, _lastOrder, LongestWait) = (memory.OrdersGiven, memory.LastOrder, memory.LongestWait);
        (SpeedStep, _atOnce, _follows, _greeted, _clock, _time) = (memory.SpeedStep, memory.AtOnce, memory.Follows, memory.Greeted, memory.Clock, memory.Time);
        memory.FieldSeen.CopyTo(_fieldSeen, 0);
        _sunken.AddRange(memory.Sunken);
        Strikes.Marks.Know(memory.Strikes);
        memory.Held.CopyTo(_held, 0);
        (_heard, _narrated) = (memory.Heard, memory.Narrated);
        (_warned, TideSaid, FirstUnits) = (memory.Warned, memory.TideSaid, memory.FirstUnits);
        // The view stays as it was, also when the settings have changed since.
        (_chosenZoom, _chosenTurn) = (ChosenZoom, ChosenTurn);
        (_firstTick, _firstOrders) = (Now.Tick, OrdersGiven);
        _started = true; // no welcome a second time
        Frozen = StillForTests && Match.Winner < 0;
        if (Now.Tick < 12 && OrdersGiven == 0) AwaitFirstOrder(true);
        _sinceTick = TickLength; // the first tick comes at once when it goes on
        Fog?.ShowNow(Now);
        _memory = null;

        void Wait(List<Command> orders, WaitingOrder[] waiting)
        {
            foreach (WaitingOrder one in waiting)
            {
                orders.Add(one.Order);
                if (one.Step is not { } step) continue;
                _notes[one.Order] = step;
                Step.GoOnAfter(step.Id);
            }
        }
    }

    /// <summary>A message about saving, in the middle of the screen.</summary>
    public void Tell(string text, bool trouble = false) => Announce(text, trouble ? Look.Danger : new Color("dce7ec"));

    // ---- What is not kept ----

    private const string Made = "made again with the match", Again = "worked out again in the next picture", Hand = "what the mouse and the keys were just doing: a loaded match begins with a free hand",
        Short = "seen for some seconds only", Told = "somebody listens or not, whoever that is", Saving = "belongs to saving itself", View = "the photo mode ends before anything is saved", Net = "a saved match together is played on alone", Lost = "whoever has lost everything cannot save that match any more", Opens = "a loaded match has no start";

    /// <summary>The fields of Battle, OrderBook and Alerts that are in no save, and why a loaded match does without them. Everything else has to be in the memory.</summary>
    internal static readonly Dictionary<(Type Owner, string Field), string> NotKept = new()
    {
        [(typeof(Battle), "_followed")] = "a gun looks around again in the next half second", [(typeof(Battle), "WorksForShow")] = "for pictures only", [(typeof(Battle), "_breathed")] = "whose turn it is to breathe", [(typeof(Battle), "_breathTurn")] = "whose turn it is to breathe", [(typeof(Battle), "_breathing")] = "read from a table", [(typeof(Battle), "Breaths")] = "for tests only", [(typeof(Battle), "_out")] = "warm air from a gate for three seconds, for the eye only",
        [(typeof(Battle), "_prints")] = "steps in snow and sand, for the eye only", [(typeof(Battle), "_noticing")] = "whose turn it is to look around", [(typeof(Battle), "_fieldFire")] = "a burning field, for the eye only", [(typeof(Battle), "_leaving")] = "a sold building goes in two seconds, for the eye only", [(typeof(Battle), "_proud")] = "a second after a building is finished", [(typeof(Battle), "_sites")] = Again, [(typeof(Battle), "_sitesNow")] = Again, [(typeof(Battle), "_rose")] = "how far a new building is follows from the tick in which it was placed", [(typeof(Battle), "_work")] = Made, [(typeof(Battle), "_lamps")] = Made,
        [(typeof(Battle), "_blows")] = "the front of a blast runs for some seconds, for the eye only", [(typeof(Battle), "_blackouts")] = "the windows of a village are dark for less than a minute, for the eye only", [(typeof(Battle), "_outHomes")] = "belongs to it", [(typeof(Battle), "_ashfalls")] = "ash falls for a minute, for the eye only", [(typeof(Battle), "_flakes")] = "belongs to it", [(typeof(Battle), "_gusts")] = "parts of a puff of wind", [(typeof(Battle), "_fled")] = "birds that have flown up", [(typeof(Battle), "_torn")] = "a hole in the shadow of the clouds for a minute, for the eye only", [(typeof(Battle), "_tornAt")] = "belongs to it", [(typeof(Battle), "_tears")] = "belongs to it", [(typeof(Battle), "_beats")] = "the next beat comes in some seconds, for the eye only", [(typeof(Battle), "_soaked")] = "water runs off a giant for some seconds, for the eye only", [(typeof(Battle), "_runs")] = "belongs to it", [(typeof(Battle), "_molten")] = "what the Domna has thrown flies for two seconds, for the eye only", [(typeof(Battle), "_shining")] = "belongs to it", [(typeof(Battle), "_thrown")] = "belongs to it", [(typeof(Battle), "_drips")] = "belongs to it", [(typeof(Battle), "_slag")] = "thrown slag flies for two seconds, for the eye only", [(typeof(Battle), "_sweep")] = "the light of a giant that wakes turns once, for the eye only", [(typeof(Battle), "_rays")] = "belongs to it", [(typeof(Battle), "_bleeds")] = "sparks of a giant that is hurt, for the eye only", [(typeof(Battle), "_embers")] = "the glow of cracks at night, for the eye only",
        [(typeof(Battle), "Joy")] = "a word that stands there for some seconds",
        [(typeof(Battle), "_closed")] = Again, [(typeof(Battle), "_nextClosed")] = Again, // the cracks of Ember Island under buildings: looked up every second
        [(typeof(Battle), "_horns")] = "belongs to it", [(typeof(Battle), "Fell")] = Short,
        [(typeof(Battle), "_toolEnded")] = "one second after a sale", [(typeof(Battle), "_toLate")] = "a mouse button that is down", [(typeof(Battle), "_toldStopped")] = "a missile that was shot down is told once more after loading, for less than a minute",
        [(typeof(Battle), "_lies")] = Again, [(typeof(Battle), "_landAt")] = Again, [(typeof(Battle), "_nearWalls")] = Again, [(typeof(Battle), "_next")] = "which of the last ones is looked at next",
        [(typeof(Battle), "_seaOf")] = Again, [(typeof(Battle), "_seaNow")] = Again, [(typeof(Battle), "_beds")] = Made, [(typeof(Battle), "_asks")] = "whose turn it is to push the grass aside",
        [(typeof(Battle), "SpySigns")] = Again, [(typeof(Battle), "WhatIf")] = "such a match is not saved", [(typeof(Battle), "State")] = "it is the match, which is saved beside this", [(typeof(Battle), "Match")] = "saved beside this", [(typeof(Battle), "Id")] = "in the head of the save", [(typeof(Battle), "WentBack")] = "in the head of the save",
        [(typeof(Battle), "Replay")] = "a replay is never saved", [(typeof(Battle), "_projector")] = "a replay is never saved", [(typeof(Battle), "_broken")] = "a replay is never saved", [(typeof(Battle), "_replayTaken")] = "whoever goes on with the match has a longer replay",
        [(typeof(Battle), "Level")] = Made, [(typeof(Battle), "Levels")] = Made, [(typeof(Battle), "CanBeHarder")] = Made, [(typeof(Battle), "Seed")] = Made,
        [(typeof(Battle), "Spoken")] = Short, [(typeof(Battle), "Pilot")] = "for pictures only", [(typeof(Battle), "_saidAt")] = "for pictures only", [(typeof(Battle), "Commanders")] = Again, [(typeof(Battle), "LastWord")] = "said when all is over", [(typeof(Battle), "_lastWordWaits")] = "said when all is over",
        [(typeof(Battle), "_seaFloor")] = Made, [(typeof(Battle), "_dive")] = View, [(typeof(Battle), "_shoals")] = Made, [(typeof(Battle), "_shipsNow")] = Again, [(typeof(Battle), "_foaming")] = Again, [(typeof(Battle), "_wet")] = Again, [(typeof(Battle), "_flock")] = Again, [(typeof(Battle), "_sunRays")] = Again, [(typeof(Battle), "_blast")] = Again, [(typeof(Battle), "_sterns")] = Made, [(typeof(Battle), "_torpedo")] = Again, [(typeof(Battle), "_standing")] = Again, [(typeof(Battle), "_toLay")] = "worked out from the ships that sank",
        [(typeof(Battle), "_sketches")] = "read from the match: every plan is in it", [(typeof(Battle), "_strokes")] = Hand, [(typeof(Battle), "_underHand")] = Hand, [(typeof(Battle), "_pen")] = Hand, [(typeof(Battle), "_byButton")] = Hand, [(typeof(Battle), "_lifted")] = Hand, [(typeof(Battle), "_scratched")] = Hand, [(typeof(Battle), "_sketched")] = Again, [(typeof(Battle), "_chalk")] = Made, [(typeof(Battle), "_handTold")] = Hand, [(typeof(Battle), "_handPoints")] = Hand, [(typeof(Battle), "_handStrokes")] = Hand, [(typeof(Battle), "_threats")] = Again, [(typeof(Battle), "_threatWork")] = Again, [(typeof(Battle), "_threatAsked")] = Again, [(typeof(Battle), "_threatSince")] = Again, [(typeof(Battle), "_threatFill")] = Again,
        [(typeof(Battle), "_firstCamp")] = "a loaded match looks where the camera was, and the units stand elsewhere by then",
        [(typeof(Battle), "_toCut")] = Again, [(typeof(Battle), "_footAt")] = Made, [(typeof(Battle), "_footBeside")] = Made,
        [(typeof(Battle), "_guns")] = Again, [(typeof(Battle), "_naval")] = Made, [(typeof(Battle), "_hits")] = Again, [(typeof(Battle), "_wasHigh")] = "follows from the tick", [(typeof(Battle), "_swell")] = Short, [(typeof(Battle), "_moment")] = Short,
        [(typeof(Battle), "_wild")] = Again, [(typeof(Battle), "_stirred")] = Short, [(typeof(Battle), "_blown")] = Short,
        [(typeof(Battle), "_goalTold")] = "follows from the waves", [(typeof(Battle), "_harbours")] = Made, [(typeof(Battle), "GoalReached")] = Told,
        [(typeof(Battle), "Watching")] = Lost, [(typeof(Battle), "_fell")] = Lost, [(typeof(Battle), "_sideFell")] = Lost, [(typeof(Battle), "Saved")] = Lost, [(typeof(Battle), "FellOut")] = Told, [(typeof(Battle), "SideFell")] = Told, [(typeof(Battle), "_demo")] = Made, [(typeof(Battle), "Now")] = "read from the match", [(typeof(Battle), "_before")] = "read from the match", [(typeof(Battle), "_spare")] = "read from the match",
        [(typeof(Battle), "_sense")] = "the music listens to the match anew", [(typeof(Battle), "_senses")] = "the music listens to the match anew", [(typeof(Battle), "Heard")] = "the music listens to the match anew",
        [(typeof(Battle), "Base")] = "read from the match", [(typeof(Battle), "Fog")] = "read from the match", [(typeof(Battle), "Routes")] = "asked again by itself", [(typeof(Battle), "_phase")] = "follows from the tick",
        [(typeof(Battle), "_paused")] = "only a menu over the battle", [(typeof(Battle), "_waits")] = "a match with an order has begun", [(typeof(Battle), "RetryWanted")] = Told, [(typeof(Battle), "BackWanted")] = Told, [(typeof(Battle), "Frozen")] = "a loaded match goes on at once", [(typeof(Battle), "_started")] = "a loaded match has started", [(typeof(Battle), "_done")] = "a match with a winner is not saved",
        [(typeof(Battle), "_step")] = "a save is made between two ticks", [(typeof(Battle), "_sinceTick")] = "a save is made between two ticks",
        [(typeof(Battle), "_overture")] = Opens, [(typeof(Battle), "_startDoor")] = Opens, [(typeof(Battle), "_tooLate")] = Opens, [(typeof(Battle), "_opened")] = Opens, [(typeof(Battle), "_tracked")] = Opens, [(typeof(Battle), "_hurries")] = Opens, [(typeof(Battle), "_arrivals")] = Opens, [(typeof(Battle), "_carrier")] = Opens, [(typeof(Battle), "_mainAt")] = Opens, [(typeof(Battle), "_towerAt")] = Opens, [(typeof(Battle), "_crewLeaves")] = Opens, [(typeof(Battle), "_honour")] = Opens, [(typeof(Battle), "Landed")] = Told,
        [(typeof(Battle), "_began")] = "life in the world goes on from the tick", [(typeof(Battle), "_finale")] = "a match with a winner is not saved", [(typeof(Battle), "_lift")] = "a match with a winner is not saved", [(typeof(Battle), "_after")] = "a match with a winner is not saved", [(typeof(Battle), "FieldSeen")] = Told, [(typeof(Battle), "_lowered")] = Short, [(typeof(Battle), "_flagged")] = Again, [(typeof(Battle), "Lent")] = "for pictures only",
        [(typeof(Battle), "HudHidden")] = "a loaded match shows its panels, or nobody would read that it stands still", [(typeof(Battle), "ShowTide")] = Hand,
        [(typeof(Battle), "_chosenZoom")] = "taken from the settings of now", [(typeof(Battle), "_chosenTurn")] = "taken from the settings of now",
        [(typeof(Battle), "Finished")] = Told, [(typeof(Battle), "Defeated")] = Told, [(typeof(Battle), "Received")] = Told, [(typeof(Battle), "Announced")] = Told, [(typeof(Battle), "SaveWanted")] = Told,
        [(typeof(Battle), "Placing")] = Hand, [(typeof(Battle), "Unfolding")] = Hand, [(typeof(Battle), "_takesUp")] = Hand, [(typeof(Battle), "_lastSale")] = Hand, [(typeof(Battle), "_askedAt")] = Hand, [(typeof(Battle), "_comes")] = Hand, [(typeof(Battle), "PlaceOnLegs")] = Hand, [(typeof(Battle), "PlaceCell")] = Hand, [(typeof(Battle), "PlaceState")] = Hand, [(typeof(Battle), "PlaceGround")] = Hand, [(typeof(Battle), "Tool")] = Hand,
        [(typeof(Battle), "WallLine")] = Hand, [(typeof(Battle), "GateHere")] = Hand, [(typeof(Battle), "WallWorth")] = Hand, [(typeof(Battle), "HoverWall")] = Hand, [(typeof(Battle), "_lineFrom")] = Hand, [(typeof(Battle), "_lineTo")] = Hand, [(typeof(Battle), "_lineAsked")] = Hand, [(typeof(Battle), "_lineTick")] = Hand, [(typeof(Battle), "_ghosts")] = Again, [(typeof(Battle), "_laid")] = Short, [(typeof(Battle), "_gateAsked")] = Short, [(typeof(Battle), "_walls")] = Again,
        [(typeof(Battle), "_legsChosen")] = Hand, [(typeof(Battle), "_slipped")] = Hand, [(typeof(Battle), "_sought")] = Hand, [(typeof(Battle), "_seeks")] = Hand, [(typeof(Battle), "_asked")] = Hand, [(typeof(Battle), "_checkedTick")] = Hand, [(typeof(Battle), "_checkedCell")] = Hand, [(typeof(Battle), "_checkedLegs")] = Hand,
        [(typeof(Battle), "BoonAim")] = Hand, [(typeof(Battle), "PowersOpen")] = Hand, [(typeof(Battle), "BoonProblem")] = Hand, [(typeof(Battle), "_boonLack")] = Hand, [(typeof(Battle), "_boonView")] = Again, [(typeof(Battle), "_boonSpot")] = Again, [(typeof(Battle), "_boonBad")] = Again,
        [(typeof(Battle), "_heldFrom")] = "only where a light begins", [(typeof(Battle), "_seaHeld")] = "follows from the clock of the sea",
        [(typeof(Battle), "Aiming")] = Hand, [(typeof(Battle), "AimPlace")] = Hand, [(typeof(Battle), "AimPlaces")] = Hand, [(typeof(Battle), "AimClicks")] = Hand, [(typeof(Battle), "Pending")] = Hand, [(typeof(Battle), "Asking")] = Hand, [(typeof(Battle), "_pendingStays")] = Hand,
        [(typeof(Battle), "DragBox")] = Hand, [(typeof(Battle), "Pointer")] = Hand, [(typeof(Battle), "HoverUnit")] = Hand, [(typeof(Battle), "PointerOnScreen")] = Hand, [(typeof(Battle), "_leftDown")] = Hand, [(typeof(Battle), "_rightDown")] = Hand,
        [(typeof(Battle), "_formation")] = Hand, [(typeof(Battle), "_formationEnd")] = Hand, [(typeof(Battle), "_dragging")] = Hand, [(typeof(Battle), "_turning")] = Hand, [(typeof(Battle), "_grabs")] = Hand, [(typeof(Battle), "_heldFor")] = Hand, [(typeof(Battle), "_bothDown")] = Hand, [(typeof(Battle), "_swallow")] = Hand,
        [(typeof(Battle), "_lastKey")] = Hand, [(typeof(Battle), "_lastKeyTime")] = Hand, [(typeof(Battle), "LastOrder")] = "only the self-test asks for it",
        [(typeof(Battle), "_notes")] = "each waiting order is saved together with its step",
        [(typeof(Battle), "GroupMade")] = Short, [(typeof(Battle), "_markTime")] = Short, [(typeof(Battle), "_mark")] = Short, [(typeof(Battle), "_markColour")] = Short, [(typeof(Battle), "_orderTime")] = Short, [(typeof(Battle), "Floats")] = Short,
        [(typeof(Battle), "_tricks")] = Made, [(typeof(Battle), "_working")] = Again, [(typeof(Battle), "_whereAt")] = Hand, // Battle.Abilities.cs
        [(typeof(Battle), "_steps")] = Short, [(typeof(Battle), "_notices")] = Short, [(typeof(Battle), "_stolen")] = Short, [(typeof(Battle), "_bows")] = Short, [(typeof(Battle), "_loot")] = Short, [(typeof(Battle), "_finders")] = Short, [(typeof(Battle), "_lastStep")] = Short, [(typeof(Battle), "_hitAt")] = Short, [(typeof(Battle), "_volleys")] = Short, [(typeof(Battle), "_nextPass")] = Short, [(typeof(Battle), "_commandHit")] = "set and used within one tick", [(typeof(Battle), "_flares")] = Short, [(typeof(Battle), "_wings")] = Short, [(typeof(Battle), "_wasSettled")] = Short, [(typeof(Battle), "_wrecks")] = Short, [(typeof(Battle), "_ruins")] = Short, [(typeof(Battle), "_oilFires")] = Short, [(typeof(Battle), "_crashed")] = Short, [(typeof(Battle), "_swept")] = Short,
        [(typeof(Battle), "_flashAt")] = Short, [(typeof(Battle), "_links")] = Again,
        [(typeof(Battle), "Camera")] = Again, [(typeof(Battle), "_up")] = Again, [(typeof(Battle), "_soaring")] = Again, [(typeof(Battle), "_wakes")] = Again, [(typeof(Battle), "_wheels")] = Again, [(typeof(Battle), "_damp")] = Again, [(typeof(Battle), "_sunk")] = Again, [(typeof(Battle), "_sunkId")] = Again, [(typeof(Battle), "_rings")] = Again, [(typeof(Battle), "_ringDraw")] = Again,
        [(typeof(Battle), "_vehicles")] = Again, [(typeof(Battle), "_under")] = Again, [(typeof(Battle), "_alive")] = Again, [(typeof(Battle), "_upgrades")] = Again, [(typeof(Battle), "_companions")] = Again, [(typeof(Battle), "_fellows")] = Again, [(typeof(Battle), "_carriers")] = Again, [(typeof(Battle), "_carriersNow")] = Again, [(typeof(Battle), "_could")] = Again, [(typeof(Battle), "_couldNow")] = Again, [(typeof(Battle), "_fighters")] = Again, [(typeof(Battle), "_loudUntil")] = Short, [(typeof(Battle), "_mirrorSaid")] = Short, [(typeof(Battle), "_mended")] = Short, [(typeof(Battle), "_ambushes")] = Short, [(typeof(Battle), "_domes")] = Again, [(typeof(Battle), "_sailing")] = Again, [(typeof(Battle), "_seaLife")] = Again, [(typeof(Battle), "_homing")] = Short, [(typeof(Battle), "_iced")] = Again, [(typeof(Battle), "_plates")] = Short, [(typeof(Battle), "_lastPlate")] = Short, [(typeof(Battle), "_beatAt")] = Again, [(typeof(Battle), "_vents")] = Again, [(typeof(Battle), "_places")] = Again, [(typeof(Battle), "_parcels")] = Again, [(typeof(Battle), "_levers")] = Again, [(typeof(Battle), "_lampPosts")] = Again, [(typeof(Battle), "Glimpses")] = Short, [(typeof(Battle), "_units")] = Again, [(typeof(Battle), "_buildings")] = Again, [(typeof(Battle), "_effects")] = Again, [(typeof(Battle), "_missiles")] = Again, [(typeof(Battle), "_pontoons")] = Again, [(typeof(Battle), "_flags")] = Again, [(typeof(Battle), "_poles")] = Again, [(typeof(Battle), "_caught")] = Short, [(typeof(Battle), "_ensigns")] = Again,
        [(typeof(Battle), "_breakage")] = "ruins are seen for a minute", [(typeof(Battle), "_partsOf")] = Again, [(typeof(Battle), "_plumes")] = Short, [(typeof(Battle), "_known")] = Again, [(typeof(Battle), "_wounds")] = Again, [(typeof(Battle), "Cameraman")] = "only for pictures of the inspection", [(typeof(Battle), "_hitFrom")] = Short, [(typeof(Battle), "_onSkin")] = Short, [(typeof(Battle), "_shieldWas")] = Again, [(typeof(Battle), "_singed")] = Again, [(typeof(Battle), "_lingers")] = Short, [(typeof(Battle), "_houseHoles")] = Again, [(typeof(Battle), "_ofHouses")] = Again, [(typeof(Battle), "_costs")] = Again, [(typeof(Battle), "BreakingCost")] = Again, [(typeof(Battle), "_cleared")] = Again, [(typeof(Battle), "_threatened")] = Again,
        [(typeof(Battle), "_mines")] = Again, [(typeof(Battle), "_mineFrom")] = Hand, [(typeof(Battle), "_minePlan")] = Hand, [(typeof(Battle), "MineBlasts")] = Short,
        [(typeof(Battle), "_salvage")] = Again, [(typeof(Battle), "_gold")] = Again, [(typeof(Battle), "_bridges")] = Again, [(typeof(Battle), "_life")] = "everybody is where he would be at this time", [(typeof(Battle), "_aim")] = Again, [(typeof(Battle), "_flash")] = Again,
        [(typeof(Battle), "_terrain")] = "the ground is made again. The tracks in the sand are gone, and soon there are new ones", [(typeof(Battle), "_sounds")] = "what sounds just now is over soon",
        [(typeof(Battle), "_weather")] = "the weather follows from the match and its tick", [(typeof(Battle), "_night")] = "the hour follows from the tick", [(typeof(Battle), "_homes")] = Again, [(typeof(Battle), "_torches")] = Again, [(typeof(Battle), "_blinked")] = Short,
        [(typeof(Battle), "SaveCost")] = Saving, [(typeof(Battle), "PictureCost")] = Saving, [(typeof(Battle), "_memory")] = Saving, [(typeof(Battle), "_wanted")] = Saving, [(typeof(Battle), "_picture")] = Saving, [(typeof(Battle), "_firstTick")] = Saving, [(typeof(Battle), "_firstOrders")] = Saving,
        [(typeof(Battle), "Scars")] = "the ground is made again without its craters, and soon there are new ones", [(typeof(Battle), "WaterMarks")] = Short, [(typeof(Battle), "_jolt")] = Short,
        [(typeof(Battle), "_houseFell")] = "a loaded match shows its ruins from the match", [(typeof(Battle), "_houseShakes")] = Short, [(typeof(Battle), "_boarded")] = Short, [(typeof(Battle), "LastShown")] = Short, [(typeof(Battle), "_cameFrom")] = Short,
        [(typeof(Battle), "_giants")] = "how a giant stands follows from the match", [(typeof(Battle), "_asksForGiants")] = Again, [(typeof(Battle), "_sight")] = Again, [(typeof(Battle), "_shock")] = Short, [(typeof(Battle), "_great")] = Short, [(typeof(Battle), "_treads")] = Short, [(typeof(Battle), "_tread")] = Short, [(typeof(Battle), "_stilled")] = Short, [(typeof(Battle), "_rotors")] = Short, [(typeof(Battle), "_washed")] = Short, [(typeof(Battle), "_settles")] = "only at the end of a replay", [(typeof(Battle), "_foamed")] = Short, [(typeof(Battle), "_boomed")] = Short, [(typeof(Battle), "_strikes")] = Short,
        [(typeof(Battle), "_flying")] = Short, [(typeof(Battle), "_landed")] = Short, [(typeof(Battle), "_dresses")] = Again, [(typeof(Battle), "_armies")] = Again,
        [(typeof(Battle), "_dressed")] = Again, [(typeof(Battle), "_dressedNow")] = Again, [(typeof(Battle), "_chairs")] = Again, [(typeof(Battle), "_doors")] = Again, [(typeof(Battle), "_sleepers")] = Again, [(typeof(Battle), "_awake")] = Again,
        [(typeof(Battle), "_diveWatch")] = "only in the last seconds of a mission, and then the view goes down anew", [(typeof(Battle), "_diveEye")] = "only in the last seconds of a mission, and then the view goes down anew",
        [(typeof(Battle), "_isle")] = Again, [(typeof(Battle), "_isleMarks")] = Again, [(typeof(Battle), "_isleFalls")] = Again, [(typeof(Battle), "_isleGlow")] = Again, [(typeof(Battle), "_legWater")] = Again, [(typeof(Battle), "_isleGulls")] = Again, [(typeof(Battle), "_isleRound")] = Again, [(typeof(Battle), "_isleRaise")] = Again, [(typeof(Battle), "_isleAims")] = Short, [(typeof(Battle), "_rockFell")] = Short, [(typeof(Battle), "_isleBurst")] = Short, [(typeof(Battle), "_isleTick")] = Short, [(typeof(Battle), "_isleStirred")] = Short, [(typeof(Battle), "_isleSalvos")] = Short,
        [(typeof(Battle), "_isleWatch")] = "only while the island falls, and then the view goes there anew", [(typeof(Battle), "_isleLeft")] = "only while the island falls, and then the view goes there anew", [(typeof(Battle), "_isleEye")] = "only while the island falls, and then the view goes there anew",
        [(typeof(Battle), "DrawsMore")] = Made, [(typeof(Battle), "_shownGiants")] = Again,
        [(typeof(Battle), "Photo")] = View, [(typeof(Battle), "PhotoWanted")] = Told, [(typeof(Battle), "EyesWanted")] = Told, [(typeof(Battle), "_beforePhoto")] = View, [(typeof(Battle), "_cameraBefore")] = View, [(typeof(Battle), "_stands")] = Again, [(typeof(Battle), "_tall")] = Again, [(typeof(Battle), "_photoNight")] = View,
        [(typeof(Battle), "Together")] = Net, [(typeof(Battle), "_turn")] = Net, [(typeof(Battle), "_sent")] = Net, [(typeof(Battle), "_print")] = Net, [(typeof(Battle), "_keptNow")] = Net, [(typeof(Battle), "_wentDown")] = Net, [(typeof(Battle), "Kept")] = Net, [(typeof(Battle), "_led")] = Net, [(typeof(Battle), "_forgot")] = Net, [(typeof(Battle), "_signs")] = Net, [(typeof(Battle), "_answers")] = Net, [(typeof(Battle), "SignsWanted")] = Told, [(typeof(Battle), "Race")] = "a battle of a race is not saved",
        [(typeof(OrderBook), "map")] = Made, [(typeof(OrderBook), "_steps")] = "Kept has those of all units that have something to do",
        [(typeof(Alerts), "battle")] = Made, [(typeof(Alerts), "_mainHit")] = "it counts for 5 seconds, and the next shot at the main building sets it again",
    };

    /// <summary>For the self-test: what somebody has added to the screen without thinking of the saves, and what is wrong with the list above.</summary>
    internal static string[] Forgotten()
    {
        var wrong = new List<string>();
        foreach ((Type owner, Type memory) in (ReadOnlySpan<(Type, Type)>)[(typeof(Battle), typeof(BattleMemory)), (typeof(Alerts), typeof(AlertsMemory)), (typeof(OrderBook), typeof(BattleMemory))])
        {
            string[] kept = [.. memory.GetFields().Select(f => f.Name)], fields = [.. FieldsOf(owner).Select(NameOf)];
            foreach (string field in fields)
                if (!NotKept.ContainsKey((owner, field)) && !kept.Contains(Plain(field))) wrong.Add($"{owner.Name}.{field} is not in {memory.Name}, and Battle.NotKept does not say why");
            foreach ((Type of, string field) in NotKept.Keys) if (of == owner && !fields.Contains(field)) wrong.Add($"{owner.Name}.{field} in Battle.NotKept does not exist");
            if (owner != typeof(OrderBook)) foreach (string field in kept) if (!fields.Any(f => Plain(f) == field)) wrong.Add($"{memory.Name}.{field} belongs to no field of {owner.Name}");
        }
        return [.. wrong];
    }

    /// <summary>For the self-test: fields that the memory has but does not fill with what the battle holds.</summary>
    internal string[] Unfilled()
    {
        BattleMemory memory = Remember();
        return [.. from field in FieldsOf(typeof(Battle))
                   where !NotKept.ContainsKey((typeof(Battle), NameOf(field)))
                   let kept = typeof(BattleMemory).GetField(Plain(NameOf(field)))
                   where kept?.FieldType == field.FieldType && !Equals(kept.GetValue(memory), field.GetValue(this))
                   select NameOf(field)];
    }

    private static FieldInfo[] FieldsOf(Type type) => type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
    // "Winner" for the field behind a property or a parameter of the class, and otherwise the name as it stands in the code.
    private static string NameOf(FieldInfo field) => field.Name.StartsWith('<') ? field.Name[1..field.Name.IndexOf('>')] : field.Name;
    private static string Plain(string name) => name.StartsWith('_') ? char.ToUpper(name[1]) + name[2..] : name;
}
