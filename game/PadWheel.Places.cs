namespace TidebreakWars.Game;

// Where each order stands on the wheel. The player can change it: two of them change their places then, so nothing is ever without one.
public sealed partial class PadWheel
{
    /// <summary>The pages of the orders and how many places each one has.</summary>
    public static readonly (string Name, string Icon, int Size)[] Sheets = [(N("Orders"), "o-attack", 8), (N("Stances"), "s-guard", 12), (N("Select"), "person", 8), (N("Match"), "gear", 12), (N("View"), "eye", 11)];

    /// <summary>Clockwise from the top, page after page. What belongs together lies on opposite sides: attack is up and retreat is down, near and far, left and right.</summary>
    private static readonly Act[] _usual =
    [
        Act.AttackMove, Act.Patrol, Act.Scatter, Act.Escort, Act.Retreat, Act.AwaitTide, Act.Stop, Act.ReverseMove,
        Act.Aggressive, Act.Guard, Act.HoldGround, Act.HoldFire, Act.ForceMove, Act.ForceFire, Act.Planning, Act.LayMines, Act.AskAllies, Act.Ability, Act.OwnAbility, Act.GoHome,
        Act.InView, Act.SameType, Act.NextType, Act.NextHauler, Act.AllUnits, Act.SameTypeAll, Act.PreviousType, Act.Army,
        Act.Faster, Act.QuickSave, Act.QuickLoad, Act.NextWave, Act.Draw, Act.HealthBars, Act.Slower, Act.TidePreview, Act.Photo, Act.Picture, Act.HideScreen, Act.Freeze,
        Act.ZoomIn, Act.View1, Act.View2, Act.TurnRight, Act.Base, Act.ResetView, Act.ZoomOut, Act.LastEvent, Act.View4, Act.TurnLeft, Act.View3,
    ];
    private static readonly Act[] _places = [.. _usual];

    private static readonly Dictionary<Act, (string Short, string Icon)> _looks = new()
    {
        [Act.AttackMove] = (N("Attack"), "o-attack"), [Act.Patrol] = (N("Patrol"), "o-patrol"), [Act.Scatter] = (N("Scatter"), "o-spread"), [Act.Escort] = (N("Escort"), "o-escort"),
        [Act.Retreat] = (N("Retreat"), "o-safe"), [Act.AwaitTide] = (N("Wait"), "o-wait"), [Act.Stop] = (N("Stop"), "o-stop"), [Act.ReverseMove] = (N("Reverse"), "o-back"),
        [Act.Aggressive] = (N("Aggressive"), "s-chase"), [Act.Guard] = (N("Guard"), "s-guard"), [Act.HoldGround] = (N("Hold"), "s-hold"), [Act.HoldFire] = (N("Hold fire"), "s-quiet"),
        [Act.GoHome] = (N("Automatic repairs"), "repair"), [Act.OwnAbility] = (N("Automatic abilities"), "again"), [Act.Ability] = (N("Ability"), "ability"), [Act.ForceMove] = (N("Force move"), "move"), [Act.ForceFire] = ("", "attack"),
        [Act.Planning] = (N("Plan orders"), "flag"), [Act.LayMines] = (N("Mines"), "o-mine"), [Act.AskAllies] = ("", "call"),
        [Act.InView] = (N("All on the screen"), "eye"), [Act.AllUnits] = (N("All on the map"), "globe"), [Act.SameType] = (N("Same type on the screen"), "tank"), [Act.SameTypeAll] = (N("Same type on the map"), "copy"),
        [Act.NextType] = (N("Next type"), "right"), [Act.PreviousType] = (N("Previous type"), "left"), [Act.Army] = (N("The whole army"), "star"), [Act.NextHauler] = ("", "truck"),
        [Act.Faster] = ("", "faster"), [Act.Slower] = ("", "slower"), [Act.Freeze] = (N("Pause"), "pause"), [Act.Draw] = (N("Draw a plan"), "chalk"), [Act.NextWave] = ("", "warning"), [Act.QuickSave] = (N("Quick save"), "disk"),
        [Act.QuickLoad] = (N("Quick load"), "folder"), [Act.HealthBars] = (N("All health bars"), "heart"), [Act.HideScreen] = ("", "menu"), [Act.TidePreview] = (N("What floods next"), "wave"), [Act.Photo] = ("", "camera"), [Act.Picture] = ("", "p-look"),
        [Act.ZoomIn] = ("", "plus"), [Act.ZoomOut] = ("", "minus"), [Act.TurnLeft] = ("", "back"), [Act.TurnRight] = ("", "again"), [Act.ResetView] = ("", "eye"), [Act.Base] = (N("Go to the base"), "base"), [Act.LastEvent] = (N("Last event"), "clock"),
        [Act.View1] = ("", "1"), [Act.View2] = ("", "2"), [Act.View3] = ("", "3"), [Act.View4] = ("", "4"),
    };

    /// <summary>The name of an order without what belongs to its key: on the wheel nobody presses it twice or holds it.</summary>
    private static string NameFor(Act act) => act is Act.InView or Act.AllUnits or Act.SameType or Act.SameTypeAll or Act.LastEvent or Act.TidePreview ? _looks[act].Short : Keys.Of(act).Name;
    /// <summary>The name of an action in the settings of the controller.</summary>
    public static string LongName(Act act) => T(act is Act.InView or Act.SameType ? _looks[act].Short : Keys.Of(act).Name);
    /// <summary>A short name of an action, for a line about a button.</summary>
    public static string NameOf(Act act) => T(_looks.TryGetValue(act, out var look) && look.Short != "" ? look.Short : Keys.Of(act).Name);
    /// <summary>Its sign.</summary>
    public static string IconOf(Act act) => _looks.TryGetValue(act, out var look) ? look.Icon : "";

    /// <summary>Paints the sign of an order: a picture, or a number.</summary>
    public static void PaintSign(Godot.CanvasItem on, string icon, Godot.Vector2 at, float size, Godot.Color colour)
    {
        if (icon is [>= '0' and <= '9']) Look.Plain(on, at + new Godot.Vector2(0, size * 0.36f), icon, (int)size, colour, Godot.HorizontalAlignment.Center, Look.Title);
        else Look.Relief(on, icon, at, size, colour);
    }

    // ---- Which place ----

    /// <summary>Its place, counted over all pages, or -1.</summary>
    public static int IndexOf(Act act) => Array.IndexOf(_places, act);
    public static Act At_(int place) => _places[place];
    /// <summary>The page of a place and which one it is there.</summary>
    public static (int Page, int Slot) Find(int place)
    {
        int page = 0;
        while (place >= Sheets[page].Size) place -= Sheets[page++].Size;
        return (page, place);
    }
    /// <summary>Where the places of a page begin.</summary>
    public static int Start(int page) => Sheets.Take(page).Sum(s => s.Size);

    /// <summary>Where an order stands on the first page, clockwise from the top, or -1.</summary>
    public static int WayOf(Act act) => IndexOf(act) is >= 0 and var at && at < Sheets[0].Size ? at : -1;
    /// <summary>The button of the wheel for what texts tell the player to press.</summary>
    public static string WheelSign(Act act) => WayOf(act) is >= 0 and var way ? Pad.Sign(PadKey.Orders) + Pad.Arrow(way) : IsBuild(act) ? Pad.Sign(PadKey.Build) : act is Act.Army or Act.Ability ? Pad.Sign(PadKey.Orders) : "";
    public static bool IsOrder(Act act) => IndexOf(act) >= 0;
    public static bool IsStance(Act act) => IndexOf(act) >= Sheets[0].Size && NeedsUnits(act);
    private static bool NeedsUnits(Act act) => act is >= Act.AttackMove and <= Act.LayMines and not Act.Planning or >= Act.Aggressive and <= Act.GoHome or Act.NextType or Act.PreviousType or Act.SameType or Act.SameTypeAll;

    /// <summary>Puts an order on this place. The one that stood there takes the old place.</summary>
    public static void Put(Act act, int place) => Swap(act, place, true);

    private static void Swap(Act act, int place, bool save)
    {
        if (IndexOf(act) is not (>= 0 and var old) || place < 0 || place >= _places.Length) return;
        (_places[old], _places[place]) = (_places[place], _places[old]);
        if (save) Settings.Save();
    }

    public static bool AllStandard => _places.AsSpan().SequenceEqual(_usual);
    public static bool IsStandard(Act act) => IndexOf(act) == Array.IndexOf(_usual, act);
    public static void Reset() => _usual.CopyTo(_places, 0);
    /// <summary>For the file: what stands on a place where something else stood at first.</summary>
    public static string Saved => string.Join(' ', Enumerable.Range(0, _places.Length).Where(n => _places[n] != _usual[n]).Select(n => $"{n}:{_places[n]}"));
    public static void Read(string saved)
    {
        // One change after the other, and each one is a swap: so whatever stands in the file, nothing is lost.
        foreach (string line in saved.Split(' '))
            if (line.Split(':') is [var where, var name] && int.TryParse(where, out int place) && Enum.TryParse(name, out Act act) && Enum.IsDefined(act)) Swap(act, place, false);
    }
}
