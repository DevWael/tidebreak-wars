using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The page before a match, all of it in one view: a panel with everybody who plays (SidesScreen.Bands.cs) and the rules (SidesScreen.Rules.cs), beside it the coast as land in relief on which
/// they stand (SidesScreen.Stage.cs, SidesScreen.Marks.cs), and the foot. Whoever is pressed, in the panel or on the coast, opens what can be chosen for him (SidesScreen.Panel.cs).
/// The set-up and the table of a match together are this page: they only say who plays and what a press does. docs/skirmish.md
/// </summary>
public abstract partial class SidesScreen : ChoiceScreen
{
    private protected bool _short; // only what most matches need: see Newcomer
    private protected SlabFoot _foot = null!;
    private protected string _note = ""; // what the player should know about his last press

    // ---- What the two pages say ----

    /// <summary>The match as it stands, without its players.</summary>
    private protected abstract MatchSetup Frame { get; }
    private protected virtual string MapNow => Frame.Map;
    private protected virtual SeaSpeed SeaNow => Frame.Sea;
    private protected virtual DayChoice DayNow => Frame.Hour;
    /// <summary>The rows of both sides, and the fields above them.</summary>
    private protected abstract void FillSides();
    private protected abstract void FillFoot();
    private protected abstract void Rebuild();

    // ---- The page ----

    private protected void AddPage()
    {
        (_marks, _panel, _note) = (null, null, "");
        CountryHall.Prepare();
        var page = new Control { Theme = Menu.Theme, MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
        AddChild(page);
        page.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddStage(page);
        AddSides(page);
        _foot = SlabFoot.On(page, flat: true);
        FillFoot();
    }

    /// <summary>The sides anew, after a press or when somebody else has changed something. An open panel stays, and shows what is so now.</summary>
    private protected void Fill()
    {
        if (_window != null && _strip == null) return; // what is behind a window is filled when it closes
        CloseList(); // its field has the focus again
        string focused = _row != "" ? _row : Focused;
        _row = "";
        ClearSides();
        foreach (Node old in _fields.GetChildren()) { _fields.RemoveChild(old); old.QueueFree(); }
        bool usual = !Unusual;
        FillSides();
        FillRules();
        if (usual == Unusual) FillFoot();
        ShowPanel();
        Arrange();
        Reach(_window ?? _panel ?? this);
        if (focused == "") return;
        // Who sent somebody away, or filled the last place, goes on at the key for one more, or at the last row.
        if (FindChild(focused, true, false) is not Button { Disabled: false }) focused = _about != "" ? _about : $"{(FindChild("AddComputer", true, false) ?? FindChildren("Country*", "Button", true, false).LastOrDefault())?.Name}"; // no text
        FocusOn(focused);
    }

    private protected virtual void Refresh()
    {
        _shores.RemoveAll(k => !IsInstanceValid(k)); // another window can have taken the place of theirs
        foreach (SetupScreen.ShoreKey key in _shores) key.Mark();
        MarkOwn();
        ShowCoast();
        _marks?.Show();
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

    // ---- The foot ----

    private protected void ClearFoot()
    {
        foreach (Node old in _foot.Keys.GetChildren()) { _foot.Keys.RemoveChild(old); old.QueueFree(); }
        _foot.Forget();
    }

    /// <summary>All rules as they are for a new player: the key is there only when one of them is not.</summary>
    private protected void AddUsual()
    {
        if (!Unusual || !CanRule || !HasRules) return;
        _foot.Small(T("Usual rules"), "again", () => { MatchChoice.SetUsualRules(); Callable.From(TakeRules).CallDeferred(); }).Name = "Normal"; // no text
    }

    // ---- The fields at the head of the panel ----

    private protected GridContainer _fields = null!;
    private Action<HBoxContainer>? _levels; // the field for the level of all, until the heading of the enemies takes it

    /// <summary>A firm field. Where its value does not say what it sets, a word stands before it.</summary>
    private protected Button SetField(string id, string sets, string word, Action<Control> open, bool on = true)
    {
        Button key = Field(_fields, id, (Room - 2 * Edge - 8) / 2, on, (on, room) => PaintField(on, room, sets, word), open, firm: true, high: _tight ? Kit.Low : 50);
        key.SetMeta(Stands, word);
        return key;
    }

    /// <summary>A kind of match: harbour, survival, a mission.</summary>
    private protected readonly record struct Kind(string Id, string Name, bool Now, Action Take);
    /// <summary>All that can be played here now. The first is the usual one.</summary>
    private protected abstract Kind[] KindsNow { get; }

    /// <summary>What kind of match it is stands first, because it says which of the other choices count.</summary>
    private protected void KindField(bool on = true)
    {
        Kind[] kinds = KindsNow;
        SetField("RuleKindField", "", kinds.First(k => k.Now).Name, under => OpenList(under, T("Match"), 1, // no text
            [.. kinds.Select(k => (k.Id, k.Name, "", true, k.Now, (Action<CanvasItem, Rect2>?)((on, room) => SetupScreen.Cover(on, Handed.Picture(PictureOf(k.Id)), new Rect2(room.GetCenter() - new Vector2(17, 13), new Vector2(34, 26)), Colors.White)), (Action)(() => { CloseList(); if (!k.Now) k.Take(); })))]), on && kinds.Length > 1)
            .SetMeta(Lists, kinds.Select(k => k.Name).ToArray());
    }

    private static string PictureOf(string kind) => kind switch { "KindHarbour" => "tide-flood", "Survival" or "KindSurvival" => "tide-rising", "KindIsle" => "isle", "KindVents" => "ebb", "KindStory" => "campaign-xi", "KindTourney" => "victory", "KindSharp" => "mission-bait", _ => "mission-ten2" }; // no text

    /// <summary>The field for the level of all computers.</summary>
    /// <param name="now">Nothing when they play differently.</param>
    /// <param name="about">What a level means, below its name in the list.</param>
    /// <param name="below">It stands beside the name of the enemies, not at the head of the page.</param>
    private protected void LevelField(BotLevel? now, Action<BotLevel> take, bool on = true, Func<BotLevel, string>? about = null, bool below = false)
    {
        string[] names = [.. MatchChoice.LevelNames.Select(n => T(n))];
        string word = now is { } same ? T(MatchChoice.NameOf(same)) : T("Mixed", "levels");
        if (!below) { Dress(SetField("LevelOfAll", T("Level"), word, Open, on)); return; } // no text
        _levels = head => Dress(Field(head, "LevelOfAll", Math.Clamp(Look.Wide(word, Kit.Text, Look.Strong) + 64, 130, 200), on, (on, room) => PaintField(on, room, "", word), Open)); // no text

        void Dress(Button key) { key.SetMeta(Stands, word); key.SetMeta(Lists, names); }
        void Open(Control under) => OpenList(under, T("Level"), 1,
            [.. Enum.GetValues<BotLevel>().Select(l => ($"All{l}", T(MatchChoice.NameOf(l)), about?.Invoke(l) ?? "", true, l == now, (Action<CanvasItem, Rect2>?)null, (Action)(() => { CloseList(); take(l); })))]); // no text
    }
}
