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

    // ---- The foot: the way back, the rules, and the kind of match ----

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

    private protected readonly record struct Kind(string Id, string Name, bool Now, Action Take);
    private protected const string Kinds = "Kinds"; // no text

    private protected void AddKind(Kind[] all, bool on = true)
    {
        float wide = Math.Min(_tight ? 280 : 360, all.Max(k => Look.Wide(k.Name, Kit.Text, Look.Strong)) + 56);
        Button field = WordField(_foot.Keys, Kinds, wide, on, all.First(k => k.Now).Name, under => OpenList(under, T("Match"), 1, // no text
            [.. all.Select(k => (k.Id, k.Name, "", true, k.Now, (Action<CanvasItem, Rect2>?)null, (Action)(() => { CloseList(); if (!k.Now) k.Take(); })))]), firm: true);
        field.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        field.SetMeta(Lists, all.Select(k => k.Name).ToArray());
        field.SetMeta(Stands, all.First(k => k.Now).Name);
    }

    /// <summary>A firm field above the coast. Where its value does not say what it sets, a word stands before it.</summary>
    /// <param name="all">What can stand in it: it is as wide as the longest of them.</param>
    private protected Button SetField(string id, string sets, string word, string[] all, Action<Control> open, bool on = true)
    {
        float most = (Size.X - 2 * (Room + Slant) - 60) / 2, before = sets == "" ? 0 : Look.Wide(Shown(sets), Kit.Text, Look.Letters) + 12;
        float wide = Math.Clamp(all.Max(w => Look.Wide(Shown(w), Kit.Title, Look.Strong)) + before + 56, 180, most);
        return Field(_fields, id, wide, on, (on, room) =>
        {
            if (sets != "") Look.Plain(on, new Vector2(room.Position.X + 12, room.GetCenter().Y + Kit.Text * 0.36f), sets, Kit.Text, Kit.Quiet);
            float left = room.Position.X + 12 + before;
            int size = Menu.Letters(word, Kit.Title, room.End.X - left - 4, Look.Strong, true);
            Look.Plain(on, new Vector2(left, room.GetCenter().Y + size * 0.36f), word, size, Kit.Rest, font: Look.Strong);
        }, open, firm: true);
    }

    /// <summary>The field for the level of all computers.</summary>
    /// <param name="now">Nothing when they play differently.</param>
    private protected void LevelField(BotLevel? now, Action<BotLevel> take, bool on = true)
    {
        string[] names = [.. MatchChoice.LevelNames.Select(n => T(n))];
        SetField("LevelOfAll", T("Level"), now is { } same ? T(MatchChoice.NameOf(same)) : T("Mixed", "levels"), [.. names, T("Mixed", "levels")], under => OpenList(under, T("Level"), 1, // no text
            [.. Enum.GetValues<BotLevel>().Select(l => ($"All{l}", T(MatchChoice.NameOf(l)), "", true, l == now, (Action<CanvasItem, Rect2>?)null, (Action)(() => { CloseList(); take(l); })))]), on) // no text
            .SetMeta(Lists, names);
    }

    // ---- The rules ----

    internal void OpenRules()
    {
        Shut();
        NoteOpener();
        (_window, VBoxContainer body) = Menu.Window(this, T("Rules of the match"), _tight ? 1380 : 1440, RulesDone);
        _leave = RulesDone;
        SetupScreen.FillRules(body);
        Reach(_window);
    }

    private protected virtual void RulesDone() { Close(); Callable.From(Rebuild).CallDeferred(); }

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

    /// <summary>Below the name of the key of the rules stands what is not as usual, behind a small dot. What has no room there is counted.</summary>
    private void ShowChanged()
    {
        if (_rules == null) return;
        List<string> all = ChangedIn(Frame);
        float room = !_tight ? 340 : this is SetupScreen ? 270 : 200; // there also the address stands in the foot
        int said = all.Count;
        while (said > 1 && Look.Wide(Words(), Kit.Small, Look.Strong) > room) said--;
        string words = all.Count == 0 ? "" : Words();
        _changed ??= Slab.Under(_rules, "", 12, 12, 0, Kit.Rest, Look.Strong);
        _changed.HorizontalAlignment = HorizontalAlignment.Center;
        (_changed.Text, _changed.Visible) = (words, words != "");
        int size = Menu.Letters(words, Kit.Small, room, Look.Strong, true);
        _changed.AddThemeFontSizeOverride("font_size", size); // no text
        // The name stands in the upper part, so that there is room for the words below.
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed", "disabled"]) _rules.GetThemeStylebox(state).ContentMarginBottom = words == "" ? 0 : 26; // no text
        _rules.CustomMinimumSize = new Vector2(words == "" ? 0 : Look.Wide(words, size, Look.Strong) + 28, _rules.CustomMinimumSize.Y);

        string Words() => "• " + Menu.Facts([.. all.Take(said)]) + (said < all.Count ? $"  +{all.Count - said}" : ""); // no text
    }
}
