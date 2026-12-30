using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The page before a match, all of it in one view: the own side at one edge of the screen, the enemies at the other (SidesScreen.Bands.cs), between
/// them the coast with the start places (SidesScreen.Stage.cs), and the foot. Whoever is pressed opens a panel beside himself (SidesScreen.Panel.cs).
/// The set-up and the table of a match together are this page: they only say who plays and what a press does.
/// </summary>
public abstract partial class SidesScreen : ChoiceScreen
{
    private protected bool _short; // only what most matches need: see Newcomer
    private protected SlabFoot _foot = null!;
    private protected Button? _rules;
    private Label? _changed;
    private protected string _note = ""; // what the player should know about his last press

    // ---- What the two pages say ----

    /// <summary>The match as it stands, without its players.</summary>
    private protected abstract MatchSetup Frame { get; }
    private protected virtual string MapNow => Frame.Map;
    private protected virtual SeaSpeed SeaNow => Frame.Sea;
    /// <summary>The bands of both sides, and the fields above the coast.</summary>
    private protected abstract void FillSides();
    private protected abstract void FillFoot();
    private protected abstract void Rebuild();

    // ---- The page ----

    private protected void AddPage()
    {
        _sea = -1;
        (_marks, _panel, _note) = (null, null, "");
        CountryHall.Prepare();
        var page = new Control { Theme = Menu.Theme, MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
        AddChild(page);
        page.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddSides(page);
        AddStage(page);
        _foot = SlabFoot.On(page);
        FillFoot();
    }

    /// <summary>The sides anew, after a press or when somebody else has changed something. An open panel stays, and shows what is so now.</summary>
    private protected void Fill()
    {
        if (_window != null) return; // what is behind a window is filled when it closes
        CloseList(); // its field has the focus again
        string focused = _row != "" ? _row : Focused;
        _row = "";
        ClearSides();
        foreach (Node old in _fields.GetChildren()) { _fields.RemoveChild(old); old.QueueFree(); }
        FillSides();
        ShowPanel();
        Arrange();
        Reach((Control?)_panel ?? this);
        if (focused == "") return;
        // Who sent somebody away, or filled the last place, goes on at the key for one more, or at the last band.
        if (FindChild(focused, true, false) is not Button { Disabled: false }) focused = _about != "" ? _about : $"{(FindChild("AddComputer", true, false) ?? FindChildren("Country*", "Button", true, false).LastOrDefault())?.Name}"; // no text
        FocusOn(focused);
    }

    private protected virtual void Refresh()
    {
        _shores.RemoveAll(k => !IsInstanceValid(k)); // another window can have taken the place of theirs
        _drawing.RemoveAll(d => !IsInstanceValid(d));
        foreach (SetupScreen.ShoreKey key in _shores) key.Mark();
        MarkOwn();
        ShowCoast();
        _marks?.Show();
        ShowChanged();
        Arrange();
        if (_window == null) Reach((Control?)_panel ?? this); // a larger map has new buttons, and a colour can be free again
    }

    private protected override void Close()
    {
        LeaveCoasts();
        _window?.QueueFree();
        (_window, _leave, _list) = (null, null, null);
        Refresh();
        Fill();
        FocusOn(_opener);
    }

    // ---- The foot: the way back and the rules ----

    private protected void ClearFoot()
    {
        foreach (Node old in _foot.Keys.GetChildren()) { _foot.Keys.RemoveChild(old); old.QueueFree(); }
        (_rules, _changed) = (null, null);
        _foot.Forget();
    }

    /// <param name="on">A guest only reads them.</param>
    private protected void AddRules(bool on)
    {
        _rules = _foot.Small(T("Rules"), "gear", OpenRules); // no text
        (_rules.Name, _rules.Disabled) = ("Rules", !on); // no text
    }

    /// <summary>A firm field above the coast. Where its value does not say what it sets, a word stands before it.</summary>
    private protected Button SetField(string id, string sets, string word, Action<Control> open, bool on = true)
    {
        // All of them have one size, on every page.
        float wide = Math.Min(320, (Size.X - 2 * (Room + Slant) - 60) / 2);
        Button key = Field(_fields, id, wide, on, (on, room) => PaintField(on, room, sets, word), open, firm: true);
        key.SetMeta(Stands, word);
        return key;
    }

    /// <summary>The field for the level of all computers.</summary>
    /// <param name="now">Nothing when they play differently.</param>
    /// <param name="about">What a level means, below its name in the list.</param>
    private protected void LevelField(BotLevel? now, Action<BotLevel> take, bool on = true, Func<BotLevel, string>? about = null)
    {
        string[] names = [.. MatchChoice.LevelNames.Select(n => T(n))];
        SetField("LevelOfAll", T("Level"), now is { } same ? T(MatchChoice.NameOf(same)) : T("Mixed", "levels"), under => OpenList(under, T("Level"), 1, // no text
            [.. Enum.GetValues<BotLevel>().Select(l => ($"All{l}", T(MatchChoice.NameOf(l)), about?.Invoke(l) ?? "", true, l == now, (Action<CanvasItem, Rect2>?)null, (Action)(() => { CloseList(); take(l); })))]), on) // no text
            .SetMeta(Lists, names);
    }

    // ---- The rules ----

    internal void OpenRules()
    {
        Shut();
        NoteOpener();
        (_window, VBoxContainer body) = Menu.Window(this, T("Rules of the match"), _tight ? 1380 : 1440, RulesDone);
        _leave = RulesDone;
        _ruled = false;
        FillRules(_rows = body);
        Reach(_window);
    }

    private protected virtual void RulesDone() { Close(); Callable.From(Rebuild).CallDeferred(); }

    private VBoxContainer? _rows;    // those of the open window
    private string _kindsThere = ""; // the kinds that it offers, and which one is chosen
    private protected bool _ruled;   // one of the rules was changed in it

    /// <summary>A kind of match: harbour, survival, a mission.</summary>
    private protected readonly record struct Kind(string Id, string Name, bool Now, Action Take);
    /// <summary>All that can be played here now. The first is the usual one.</summary>
    private protected abstract Kind[] KindsNow { get; }
    /// <summary>A mission and a sharp battle bring their own rules.</summary>
    private protected virtual bool HasRules => true;
    /// <summary>What was changed in the window counts before another kind of match is chosen.</summary>
    private protected virtual void TakeRules() { }

    /// <summary>Another kind of match has other rules. The window stays open and shows them.</summary>
    private protected void RenewRules()
    {
        if (_window == null || _rows == null || !IsInstanceValid(_rows) || _rows.IsQueuedForDeletion() || string.Join(' ', KindsNow) == _kindsThere) return;
        string focused = Focused;
        CloseList();
        FillRules(_rows);
        Reach(_window);
        FocusOn(focused);
    }

    private static string PictureOf(string kind) => kind switch { "KindHarbour" => "tide-flood", "Survival" or "KindSurvival" => "tide-rising", "KindIsle" => "isle", "KindVents" => "ebb", "KindStory" => "campaign-xi", "KindTourney" => "victory", "KindSharp" => "mission-bait", _ => "mission-ten2" }; // no text

    /// <summary>A sea that is not as usual.</summary>
    internal static string WordOf(SeaSpeed sea) => sea switch { SeaSpeed.LowWater => T("Low water, no tide"), SeaSpeed.HighWater => T("High water, no tide"), SeaSpeed.Normal => T("Normal sea"), _ => T("Very slow sea") };

    /// <summary>What is not as usual in the rules of a match.</summary>
    private static List<string> ChangedIn(MatchSetup frame)
    {
        var all = new List<string>();
        if (frame.Sea != MatchChoice.UsualSea && !frame.Isle) all.Add(WordOf(frame.Sea));
        if (frame.Weather != WeatherChoice.Sometimes) all.Add(frame.Weather == WeatherChoice.None ? T("No weather") : T("Weather often"));
        if (frame.Hour != DayChoice.Day) all.Add(DaySign.NameOf(frame.Hour));
        if (frame.MapKnown) all.Add(T("Map open"));
        if (frame.Mode != MatchMode.Bases) return all;
        if (frame.UnlimitedMoney) all.Add(T("Unlimited money"));
        if (frame.Weapons != MassWeapons.All) all.Add(frame.Weapons == MassWeapons.None ? T("No big weapons") : T("No nuclear missiles"));
        if (!frame.Boons) all.Add($"{T("Powers")}: {T("Off", "powers")}"); // no text
        if (!frame.Giants) all.Add($"{T("Giants")}: {T("Off", "powers")}"); // no text
        if (!frame.Landmarks && !frame.Isle && MapFile.PlacesOf(frame.Map) > 2) all.Add($"{T("Places to capture")}: {T("Off", "places")}"); // no text
        if (!frame.Wild && !frame.AgainstOne && WildPlan.IsThere(frame.Map)) all.Add($"{T("Wild land")}: {T("Off", "powers")}"); // no text
        return all;
    }

    /// <summary>Below the name of the key of the rules stands the kind of match, and behind a small dot what is not as usual. What has no room there is counted.</summary>
    private void ShowChanged()
    {
        if (_rules == null) return;
        Kind now = KindsNow.First(k => k.Now);
        List<string> all = HasRules ? ChangedIn(Frame) : [];
        float room = !_tight ? 340 : this is SetupScreen ? 270 : 200; // there also the address stands in the foot
        int said = all.Count;
        while (said > 0 && Look.Wide(Words(), Kit.Small, Look.Strong) > room) said--;
        string words = Words();
        _changed ??= Slab.Under(_rules, "", 16, 8, 6, Kit.Rest, Look.Strong);
        _rules.Alignment = HorizontalAlignment.Left; // both lines begin at the sign
        _rules.SetMeta(Stands, now.Name);
        _changed.Text = words;
        int size = Menu.Letters(words, Kit.Small, room, Look.Strong, true);
        _changed.AddThemeFontSizeOverride("font_size", size); // no text
        // The name stands in the upper part, so that there is room for the words below.
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed", "disabled"]) _rules.GetThemeStylebox(state).ContentMarginBottom = 24; // no text
        _rules.CustomMinimumSize = new Vector2(Look.Wide(words, size, Look.Strong) + 28, _rules.CustomMinimumSize.Y);

        string Words() => now.Name + (all.Count == 0 ? "" : "  • " + Menu.Facts([.. all.Take(said)]) + (said == 0 ? $"+{all.Count}" : said < all.Count ? $"  +{all.Count - said}" : "")); // no text
    }
}
