using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the next click on a building does.</summary>
public enum Tool { None, Sell, Repair, Wall }

// The base of the player: what the build menu orders, where buildings go, and what is done with them.
public partial class Battle
{
    /// <summary>Money, power and the queue. Nothing in a match without bases.</summary>
    public BaseView? Base { get; }
    public Tab OpenTab { get; private set; } = Tab.Structures;
    /// <summary>The type of building that the player is finding a place for, or -1.</summary>
    public int Placing { get; private set; } = -1;
    public bool PlaceOnLegs { get; private set; }
    public int PlaceCell { get; private set; } = -1;
    private int _comes = -1; // pressed a moment before it is ready: it is taken up as soon as it is
    private const int AsGoodAsReady = 4 * Tide.TicksPerSecond;
    private int _takesUp = -1; // the building that is ready, while the key of its page is down
    /// <summary>What the rules say about the place under the mouse, and what the ground is there.</summary>
    public Site PlaceState { get; private set; } = Site.Unseen;
    public Footing PlaceGround { get; private set; }
    public Tool Tool { get; private set; }
    private bool _legsChosen; // the player decided about the legs, so they stay as they are
    private int _checkedTick = -1, _checkedCell = -1;
    private bool _checkedLegs;

    /// <summary>Orders that wait for the next tick, or for the match to go on: they count as ordered on the screen.</summary>
    public int Waiting(int type) => Unheard.Count(o => o.Kind == OrderKind.Build && o.Type == type);

    /// <summary>Opens a page of the build menu. The key again takes up a building that is ready.</summary>
    public void OpenPage(Tab tab)
    {
        if (Base == null) { Say(T("There are no bases in this match")); return; }
        bool again = OpenTab == tab;
        OpenTab = tab;
        _sounds.Play("click");
        if (!again || Base.Jobs.FirstOrDefault(j => j.State == JobState.Ready && Match.World.Types[j.Type].Tab == tab) is not { State: JobState.Ready } ready) return;
        // With the key still down a number may follow, so a building is taken up when the key goes up.
        if (BuildMenu.IsHeld(tab)) _takesUp = ready.Type; else StartPlacing(ready.Type);
    }

    /// <summary>Orders something, or takes up a building that is ready.</summary>
    public void Build(int type, int count = 1)
    {
        if (Base == null || _demo) return;
        if (Match.World.Types[type].Upgrade != null && (Base.Has(type) || Waiting(type) > 0 || Base.Jobs.Any(j => j.Type == type))) return; // once is enough
        if (Base.Jobs.Any(j => j.Type == type && j.State == JobState.Ready)) { StartPlacing(type); return; }
        // Whoever presses while the last quarter of it is built, at least four seconds, wants to place it, not one more, also when the money has just run out. Its card
        // is lit from then on, and however often he presses until it is ready, nothing is ordered: he only did not see that he was heard (docs/second-stranger.md).
        if (_comes == type && count == 1) return;
        if (count == 1 && Match.World.Types[type].IsBuilding && Base.Jobs.Any(j => j.Type == type && (j.State is (JobState.Working or JobState.NoMoney) && j.Share >= 0.75f || j.State == JobState.Working && j.TicksLeft is >= 0 and <= AsGoodAsReady)))
        {
            _comes = type;
            _sounds.Play("click");
            return;
        }
        if (Base.Lack[type] != Lack.None || Base.Maker[type] < 0) { _sounds.Play("deny"); Say(Base.Why(type)); return; }
        for (int n = 0; n < count; n++) _orders.Add(new Command(Player, OrderKind.Build, -1, -1, [Base.Maker[type]], Type: type));
        Count();
        _sounds.Play("order");
    }

    /// <summary>The nearest vent of the player without a building on it: only there an extractor can stand.</summary>
    public Vector3? FreeVent()
    {
        Vector3[] free = [.. Enumerable.Range(0, Now.Owner.Length).Where(v => Now.Owner[v] == Player).Select(VentPlace).Where(p => !Enumerable.Range(0, Now.Count).Any(i => Now.Alive[i] && Now.Kind[i] == Mover.Fixed && (Now.Place[i] - p).Length() < 12))];
        return free.Length == 0 ? null : free.MinBy(p => p.DistanceSquaredTo(HomePlace));
    }

    /// <summary>The building that is taken up as soon as it is ready, or -1.</summary>
    public int Comes => _comes;

    /// <summary>What was pressed a moment too early is taken up now.</summary>
    private void TakeUpWhatComes()
    {
        if (_comes < 0 || Base == null) return;
        if (Base.Jobs.Any(j => j.Type == _comes && j.State == JobState.Ready)) { if (Placing < 0) StartPlacing(_comes); _comes = -1; }
        else if (!Base.Jobs.Any(j => j.Type == _comes)) _comes = -1;
    }

    /// <summary>The cards of a page, each at the place where it came: a card that comes later stands behind the others, and none goes again. A press never meets another one than was meant.</summary>
    public int[] Offered(Tab tab)
    {
        int[] offers = Base!.Offers(tab);
        // In a first match, while the hints lead to the first tank, only what can be built comes: each new building brings the next ones.
        bool few = Settings.Has(Habit.Hints) && Newcomer.IsEased(Match.Setup);
        foreach (int type in offers)
            if (!_came.Contains(type) && (!few || Match.World.Types[type].Upgrade == null && Base.Lack[type] is not (Lack.NeedsBuilding or Lack.NoMaker or Lack.OnlyOne) || Base.Jobs.Any(j => j.Type == type))) _came.Add(type);
        return [.. offers.Where(_came.Contains).OrderBy(t => Match.World.Types[t].Upgrade != null).ThenBy(_came.IndexOf)];
    }
    private readonly List<int> _came = [];

    /// <summary>Orders what has this number on the open page: 1 to 9, 0 for the tenth, and with Shift ten more. See BuildMenu.NumberOf.</summary>
    private void BuildNumber(int number, bool shift)
    {
        _takesUp = -1;
        int place = (number + 9) % 10 + (shift ? 10 : 0);
        if (Offered(OpenTab) is var offers && place < offers.Length) Build(offers[place]);
    }

    /// <summary>Takes the newest job of a type out of the queue. What was paid comes back.</summary>
    /// <param name="count">So many of them, the newest first.</param>
    public void CancelJob(int type, int count = 1)
    {
        if (Base == null) return;
        if (_comes == type) _comes = -1;
        int taken = 0; // orders that have not even left yet
        for (; taken < count && _orders.FindLastIndex(o => o.Kind == OrderKind.Build && o.Type == type) is >= 0 and var waits; taken++) _orders.RemoveAt(waits);
        int[] makers = [.. Base.Jobs.Where(j => j.Type == type && j.Maker >= 0).Reverse().Take(count - taken).Select(j => j.Maker)];
        if (taken + makers.Length == 0) return;
        foreach (int maker in makers) _orders.Add(new Command(Player, OrderKind.Cancel, -1, -1, [maker], Type: type));
        if (makers.Length > 0 && Placing == type) StopPlacing();
        if (makers.Length > 0) Count();
        _sounds.Play("deny");
        _sounds.Voices.Announce("job_cancelled");
    }

    /// <summary>What the narrator says when a building cannot stand somewhere. The reason stands beside the mouse.</summary>
    internal static string RefusalOf(Site site) => site == Site.NoMoney ? "no_money" : "bad_place";

    private void Count() { OrdersGiven++; _lastOrder = Now.Tick * TickLength; }

    // ---- Finding a place ----

    public void StartPlacing(int type)
    {
        StopAiming();
        (Unfolding, Asking) = (-1, Nobody);
        (Placing, PlaceCell, _checkedCell, _legsChosen, PlaceOnLegs, Tool, Pending) = (type, -1, -1, false, false, Tool.None, null);
        _sounds.Play("select");
    }

    private void StopPlacing() => (Placing, Unfolding, Asking) = (-1, -1, Nobody);

    public void ToggleLegs()
    {
        if (Placing < 0) return;
        (_legsChosen, PlaceOnLegs) = (true, !PlaceOnLegs);
        _sounds.Play("click");
    }

    /// <summary>Whether an extractor hangs on the mouse and this vent waits for one: held by the own side, and nothing stands on it.</summary>
    public bool WantsExtractor(int vent)
    {
        if (Placing < 0 || !Match.World.Types[Placing].OnVent || !Now.Found[vent] || Now.Owner[vent] != Side) return false;
        Vector3 place = VentPlace(vent);
        for (int i = 0; i < Now.Count; i++) if (Now.Alive[i] && Now.Kind[i] == Mover.Fixed && new Vector2(Now.Place[i].X - place.X, Now.Place[i].Z - place.Z).LengthSquared() < 9) return false;
        return true;
    }

    /// <summary>Puts the ghost under the mouse and asks the rules about the place.</summary>
    private void FindPlace()
    {
        if (Placing < 0) return;
        if (Base == null || !CanStillPlace()) { StopPlacing(); return; }
        if (PointerOnScreen || Pointer is not { } at) { PlaceCell = -1; return; }
        UnitType type = Match.World.Types[Placing];
        PlaceCell = CellAt(at);
        // An extractor belongs on a vent, so it jumps to the nearest one that the player has found.
        if (type.OnVent)
            for (int v = 0; v < Now.Found.Length; v++)
                if (Now.Found[v] && VentPlace(v) is var vent && new Vector2(vent.X - at.X, vent.Z - at.Z).Length() < 22) PlaceCell = Match.World.Map.Vents[v].Cell;
        int here = PlaceCell;
        if (here == _checkedCell && PlaceOnLegs == _checkedLegs && Now.Tick - _checkedTick < 4 && !_seeks) { PlaceCell = _slipped; return; }
        // The rules may only be asked between two ticks. At the high speeds a tick is always under way, so wait for it.
        if (!_step.IsCompleted) { if (Speed <= 2) { PlaceCell = here == _checkedCell ? _slipped : here; return; } _step.Wait(); }
        if (here != _checkedCell) _sought = 0; // once all around it were asked in vain, the same cell is not asked for again and again
        PlaceState = AskPlace(here);
        _seeks = false;
        // Not here, but beside it: the building slips to the nearest place where it can stand, as an extractor does to its vent.
        if (Unfolding < 0 && !type.OnVent && PlaceState is Site.Uneven or Site.Taken or Site.OnRamp or Site.NearVent or Site.NearPlace or Site.OnGold or Site.NeedsWater or Site.ShutsIn or Site.NeedsLand) Slip(here);
        (_slipped, _checkedCell, _checkedLegs, _checkedTick) = (PlaceCell, here, PlaceOnLegs, Now.Tick);
    }

    private int _slipped = -1, _sought; // where it stands for the cell under the mouse, and how many places around that were asked already
    private bool _seeks; // there are more to ask in the next picture

    /// <summary>For the self-test: how many places around the mouse were asked, and whether there are more to ask.</summary>
    public (int Asked, bool More) PlaceSought => (_sought, _seeks);

    private Site AskPlace(int cell)
    {
        PlaceCell = cell;
        PlaceGround = Match.GroundUnder(Placing, cell);
        bool wants = Match.WantsLegs(Placing, cell);
        if (!_legsChosen || !wants) PlaceOnLegs = wants && Match.CanPayLegs(Player, Placing);
        return Now.Knows(cell) ? Unfolding >= 0 ? Match.CheckUnfold(Player, Unfolding, cell, PlaceOnLegs) : Match.CheckPlace(Player, Placing, cell, PlaceOnLegs) : Site.Unseen;
    }

    // As far as the ground around a vent is closed, and a little more: 26 m. The nearest come first.
    // What floats needs a wide piece of deep water, and nobody sees under the surface how deep it is: that goes up to 60 m.
    private const int SlipNear = 13, SlipCells = 30;
    private static readonly (int X, int Y)[] _around = [.. from y in Enumerable.Range(-SlipCells, SlipCells * 2 + 1) from x in Enumerable.Range(-SlipCells, SlipCells * 2 + 1) where x * x + y * y is > 0 and <= SlipCells * SlipCells orderby x * x + y * y, y, x select (x, y)];
    private static readonly int _near = _around.Count(a => a.X * a.X + a.Y * a.Y <= SlipNear * SlipNear);

    private void Slip(int here)
    {
        (Site why, Footing ground, bool legs) = (PlaceState, PlaceGround, PlaceOnLegs);
        long until = System.Diagnostics.Stopwatch.GetTimestamp() + System.Diagnostics.Stopwatch.Frequency * 3 / 1000; // no picture may wait for it
        bool floats = Match.World.Types[Placing].OnWater;
        int far = floats ? _around.Length : _near;
        for (; _sought < far; _sought++)
        {
            if (System.Diagnostics.Stopwatch.GetTimestamp() > until) { _seeks = true; break; }
            (int x, int y) = (here % Map.Width + _around[_sought].X, here / Map.Width + _around[_sought].Y);
            if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height || floats && !Match.World.Map.NeverCloses(Mover.Ship, y * Map.Width + x) || AskPlace(y * Map.Width + x) != Site.Fine) continue;
            PlaceState = Site.Fine;
            return;
        }
        // Half over the edge of the deep water: that is no matter of flat ground.
        (PlaceCell, PlaceState, PlaceGround, PlaceOnLegs) = (here, floats && why == Site.Uneven ? Site.NeedsWater : why, ground, legs);
    }

    /// <summary>The building as it would stand there, in the colour of the answer.</summary>
    private void DrawGhost()
    {
        if (Placing >= 0 && PlaceCell >= 0) DrawGhost(Placing, PlaceCell, PlaceGround, PlaceOnLegs, PlaceState == Site.Fine);
        else if (LaidInPause is { } laid) DrawGhost(laid.Type, laid.Cell, Match.GroundUnder(laid.Type, laid.Cell), laid.Legs, true);
        else Buildings.HideGhost();
    }

    /// <summary>What the player has put down since the match stands still. The rules hear of it when it goes on, and until then its ghost shows where it will be.</summary>
    public Command? LaidInPause => Frozen && _orders.FindLastIndex(o => o.Kind == OrderKind.Place) is >= 0 and var n ? _orders[n] : null;

    /// <summary>For the self-test: orders of a kind that the rules have not heard of yet.</summary>
    public int OrdersWaiting(OrderKind kind) => _orders.Count(o => o.Kind == kind);

    private void DrawGhost(int building, int cell, Footing footing, bool legs, bool fine)
    {
        UnitType type = Match.World.Types[building];
        bool floats = footing == Footing.Deep;
        // The middle of an even number of cells lies between two of them.
        float x = Map.CentreX(cell) / 1000f - (type.Wide % 2 == 0 ? 1 : 0), z = Map.CentreY(cell) / 1000f - (type.Deep % 2 == 0 ? 1 : 0);
        float ground = floats || legs ? Snapshot.GroundAt(Match.World.Map, (int)(x * 1000), (int)(z * 1000)) : Snapshot.BedOf(Match.World.Map, type, (int)(x * 1000), (int)(z * 1000)).Floor;
        Color colour = !fine ? BuildingModels.Refused : footing switch { Footing.Dry => BuildingModels.Dry, Footing.Deep => BuildingModels.Deep, _ => legs ? BuildingModels.Deep : BuildingModels.Floods };
        Buildings.Ghost(type, new Vector3(x, BuildingModels.HeightOf(ground, WaterLevel, legs, floats), z), Map.IsTurned(Match.World.StartOf(Player)), legs, colour);
    }

    private void PutDown()
    {
        if (PlaceCell < 0) return;
        if (PlaceState != Site.Fine) { _sounds.Play("deny"); _sounds.Voices.Announce(RefusalOf(PlaceState)); return; }
        if (Unfolding >= 0) { UnfoldThere(); return; }
        // Put down once more while the match stands still: it moves, for there is only one of it.
        if (Frozen && _orders.Count(o => o.Kind == OrderKind.Place && o.Type == Placing) >= Base!.Jobs.Count(j => j.Type == Placing && j.State == JobState.Ready)) _orders.RemoveAt(_orders.FindLastIndex(o => o.Kind == OrderKind.Place && o.Type == Placing));
        _orders.Add(new Command(Player, OrderKind.Place, PlaceCell, -1, [], Type: Placing, Legs: PlaceOnLegs));
        Alerts.Settle(Placing);
        Count();
        _sounds.Play("order");
        // With more of the same ready and Shift held, the next one follows.
        if (!Input.IsKeyPressed(Key.Shift) || Base!.Jobs.Count(j => j.Type == Placing && j.State == JobState.Ready) < 2) StopPlacing();
    }

    // ---- Selling and repairing ----

    public void TakeTool(Tool tool)
    {
        if (Base == null) { Say(T("There are no bases in this match")); return; }
        int[] chosen = [.. Selected.Where(i => Now.Kind[i] == Mover.Fixed)];
        if (chosen.Length > 0) chosen = [.. chosen.Where(i => tool == Tool.Repair || !CannotBeSold(i))];
        StopPlacing();
        DropLine();
        // With buildings selected it happens to them at once. The main building chooses itself when it is new: it is only sold by a click on it, or somebody who means another one loses it.
        bool main = tool == Tool.Sell && chosen.Any(i => Match.World.Types[Now.Type[i]].Role == Role.Command) && !IsLastSale(chosen);
        if (tool != Tool.Wall && chosen.Length > 0 && Tool == Tool.None && !main) { Use(tool, chosen); return; }
        Tool = Tool == tool ? Tool.None : tool;
        Pending = null;
    }

    private bool CannotBeSold(int i) => Match.World.Types[Now.Type[i]] is { IsOfPlace: true } or { IsForNow: true };

    private void Use(Tool tool, int[] buildings)
    {
        if (tool == Tool.Repair)
        {
            int[] hurt = [.. buildings.Where(i => Now.Health[i] < 1)];
            if (hurt.Length == 0) { Say(T("Nothing to repair here")); return; }
            _orders.Add(new Command(Player, OrderKind.Repair, Base!.Repairing[hurt[0]] ? 0 : 1, -1, hurt));
            if (!Base.Repairing[hurt[0]]) _sounds.Voices.Announce("repair_start");
        }
        else
        {
            if (buildings.All(i => Match.World.Types[Now.Type[i]].IsForNow)) { Say(T("This cannot be sold")); _sounds.Play("deny"); return; }
            if (buildings.All(CannotBeSold)) { Say(T("Fort guns cannot be sold")); _sounds.Play("deny"); return; }
            if (Together is { } open && buildings.Count(i => !CannotBeSold(i)) > open.MaySell) { Say(T($"Sell {TidebreakWars.Together.Session.SellsAtMost} at most in two minutes")); _sounds.Play("deny"); return; } // no text
            if (!SellAsks(buildings)) return;
            _orders.Add(new Command(Player, OrderKind.Sell, -1, -1, buildings));
            _sounds.Voices.Announce("sold");
        }
        Count();
        _sounds.Play("order");
    }

    // ---- The last building ----

    private int[] _lastSale = [];
    private double _askedAt = -100;
    /// <summary>How long the question stands, and how soon the second press counts: a double-click is no answer.</summary>
    private const double SaleAsksFor = 5, NoAnswer = 0.4;
    /// <summary>One more press on SELL would lose the match.</summary>
    public bool AsksForLast => _lastSale.Length > 0 && _time - _askedAt < SaleAsksFor;

    /// <summary>Selling is one press, but for the one that would end the match: that one is asked for twice. Tells whether to sell now.</summary>
    private bool SellAsks(int[] buildings)
    {
        if (!IsLastSale(buildings)) { _lastSale = []; return true; }
        bool answers = AsksForLast && _lastSale.SequenceEqual(buildings);
        if (answers && _time - _askedAt < NoAnswer) return false;
        if (answers) { _lastSale = []; return true; }
        (_lastSale, _askedAt) = (buildings, _time);
        _sounds.Play("deny");
        return false;
    }

    /// <summary>Whether nothing would be left with which he, or with whom he stands or falls, can go on. As the rules say it: Match.FindWinner, HandOver, EndOfSurvival, EndOfShared, EndOfIsle and EndOfMission.</summary>
    internal bool IsLastSale(int[] buildings)
    {
        if (Now.Winner >= 0 || Now.PlayerOut || Mission is { IsSharp: true } || Match.Mission is { Peace: true } || Mission is { } plan && !plan.Players[Player].Base) return false;
        HashSet<int> sold = [.. buildings, .. Unheard.Where(o => o.Kind == OrderKind.Sell).SelectMany(o => o.Units)];
        bool Keeps(int i) => Now.Alive[i] && Match.World.Types[Now.Type[i]].KeepsAlive;
        if (!buildings.Any(Keeps)) return false;
        // There a friend who still stands keeps the match going, and can help him up again.
        bool together = Match.IsShared || Match.HasFriends || Now.Isle != null || Mission is { IsTwo: true };
        for (int i = 0; i < Now.Count; i++)
            if (Keeps(i) && !sold.Contains(i) && (Now.Player[i] == Player || together && Now.Team[i] == Side && (Mission == null || Now.Player[i] == Mission.Friend || Now.Player[i] == 0))) return false;
        return true;
    }

    /// <summary>The match ended because he, or a friend of his, sold what was left of the base, and nobody took it from him.</summary>
    internal bool SoldTheLast => !Won && Base != null && Match.Log.LastOrDefault(l => l.Command.Kind == OrderKind.Sell && Match.Setup.Players[l.Command.Player].Side == Side) is { Command: not null } last && Now.Tick - last.Tick <= 2;

    /// <summary>Whether a click belongs to the base: a building is put down, sold or repaired. A right-click ends it.</summary>
    private bool ClickBase(InputEventMouseButton button)
    {
        if (Placing < 0 && Tool == Tool.None && Aiming < 0)
        {
            // Who ends the tool by a right-click, as in other games, although it ended by itself, does not send his army away.
            if (button.ButtonIndex == MouseButton.Right && (button.Pressed ? _time - _toolEnded < 1 : _toLate)) { _toLate = button.Pressed; return true; }
            // While the mouse leads a beam, clicks do nothing else. The right one lets it go.
            if (!Steering) return false;
            if (button.Pressed && button.ButtonIndex == MouseButton.Right) _letGo = true;
            return true;
        }
        if (Aiming >= 0)
        {
            if (button.ButtonIndex == MouseButton.Right) { if (button.Pressed) AimBack(); }
            else if (GroundUnder(button.Position) is { } target) { if (button.Pressed) AimAt(target); else AimDrawn(target); }
            return true;
        }
        if (Tool == Tool.Wall) { ClickLine(button); return true; }
        if (!button.Pressed) return true;
        if (button.ButtonIndex == MouseButton.Right) { StopPlacing(); (Tool, _lastSale) = (Tool.None, []); return true; }
        if (Placing >= 0)
        {
            // Where the click was, not where the mouse was at the last picture.
            (Pointer, PointerOnScreen) = (GroundUnder(button.Position), false); // no panel has taken it
            FindPlace();
            PutDown();
            return true;
        }
        int at = UnitAt(button.Position, team => team == Side), piece = WallUnder(button.Position);
        if (piece >= 0 && Now.WallAt(piece) is { } wall && wall.Player == Player) UseOnWall(Tool, piece); else if (at >= 0 && Now.Kind[at] == Mover.Fixed && Now.Player[at] == Player) Use(Tool, [at]); else _sounds.Play("deny");
        if (!button.ShiftPressed && !AsksForLast) (Tool, _toolEnded) = (Tool.None, _time); // while it asks the next click is the answer
        return true;
    }

    private double _toolEnded = -10;    // when a sale or a repair put its tool away
    private bool _toLate;               // the right button that is down now was meant for it

    /// <summary>Esc first ends what the mouse is doing. Only then it opens the menu.</summary>
    private bool EndMode()
    {
        if (Asking != Nobody) { Asking = Nobody; return true; }
        if (AsksForLast) { (_lastSale, Tool) = ([], Tool.None); return true; }
        if (_byButton) { _byButton = false; DropHand(); return true; }
        if (BoonAim != null) { DropBoon(); return true; }
        if (Placing < 0 && Tool == Tool.None && Pending == null && Aiming < 0)
        {
            if (!Steering) return false;
            return _letGo = true;
        }
        if (DropLine()) return true; // first the line that is being drawn, then the tool
        StopPlacing();
        StopAiming();
        (Tool, Pending) = (Tool.None, null);
        return true;
    }

    /// <summary>New units of the selected buildings will go here.</summary>
    private bool SetRally(int cell)
    {
        int[] makers = [.. Selected.Where(i => Now.Kind[i] == Mover.Fixed)];
        if (makers.Length == 0 || makers.Length < Selected.Count) return false;
        makers = [.. makers.Where(i => Match.World.Types[Now.Type[i]].Makes.Any(t => !Match.World.Types[t].IsBuilding))];
        if (makers.Length == 0) return true;
        _orders.Add(new Command(Player, OrderKind.SetRally, cell, -1, makers));
        Count();
        _sounds.Play("order");
        Mark(GroundOf(cell), new Color("7df08f"));
        return true;
    }
}
