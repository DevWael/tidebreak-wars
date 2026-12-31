using Godot;

namespace TidebreakWars.Game;

// The page for the mouse and the trackpad, and the line above the keys that changes all of them at once.
public partial class SettingsScreen
{
    private Control? _question;

    /// <summary>Opens the page for the mouse.</summary>
    public void OpenMouse()
    {
        _part = MousePart;
        Open(Tab.Controls);
    }

    private void AddMouse(VBoxContainer[] columns)
    {
        Head(T("Mouse"));
        Choice("MouseOrders", T("Orders with the"), "", MouseWays.Orders, () => MouseWays.LeftOrders ? 1 : 0, n => MouseWays.SetOrders(n == 1), 0, "mouseorders"); // no text
        AddSwitch(Row(T("Scroll: hold the right button"), "", "mousescroll", () => !MouseWays.RightScrolls), MouseWays.RightScrolls, MouseWays.SetRightScrolls).Name = "RightScrolls"; // no text
        Choice("WheelUse", T("Hold the wheel"), "", [.. MouseWays.Wheels.Select(w => w.Name)], () => (int)MouseWays.Wheel, n => MouseWays.SetWheel(MouseWays.Wheels[n].Use), 0, "mousewheel"); // no text
        AddSwitch(Row(T("Wheel: reverse direction"), "", "mouseway", () => MouseWays.WheelBack), MouseWays.WheelBack, MouseWays.SetWheelBack).Name = "WheelBack"; // no text
        Choice("TwiceUse", T("Double click on a unit"), "", [.. MouseWays.Twices.Select(t => t.Name)], () => (int)MouseWays.Twice, n => MouseWays.SetTwice(MouseWays.Twices[n].Use), 0, "mousetwice"); // no text
        _rows = columns[1];
        Head(T("Trackpad"));
        Choice("SwipeUse", T("Two fingers"), "", [.. MouseWays.Swipes.Select(s => s.Name)], () => (int)MouseWays.Swipe, n => MouseWays.SetSwipe(MouseWays.Swipes[n].Use), 0, "mouseswipe"); // no text
        AddSwitch(Row(T("Reverse direction"), "", "mouseswipe", () => MouseWays.SwipeBack), MouseWays.SwipeBack, MouseWays.SetSwipeBack).Name = "SwipeBack"; // no text
        Slider(Row(T("Speed", "settings"), "", "mouseswipe", () => MouseWays.SwipePace != 1), 0.5, 2, 0.25, MouseWays.SwipePace, value => { MouseWays.SetSwipePace((float)value); return $"{MouseWays.SwipePace * 100:F0}%"; }, $"{MouseWays.SwipePace * 100:F0}%", 1).Name = "SwipePace"; // no text
        ShowPicture("mouse"); // no text
    }

    /// <summary>The ready-made sets of keys, on every page of keys.</summary>
    private void AddSets(VBoxContainer into)
    {
        HBoxContainer row = Menu.Row(into, 8);
        var group = new ButtonGroup();
        foreach ((string name, KeySet set) in Keys.Sets)
        {
            Button key = Menu.Key(row, name, () => ChooseSet(set), 0, Kit.Low, size: Kit.Text, option: true);
            (key.Name, key.ButtonGroup) = ($"KeySet{set}", group);
            key.SetPressedNoSignal(set == Keys.Chosen);
        }
        _ownKeys = Menu.Words(row, "", Kit.Text, Kit.Changed, Look.Strong);
        ShowOwnKeys();
    }

    private Label? _ownKeys;
    private void ShowOwnKeys() { if (_ownKeys != null && IsInstanceValid(_ownKeys)) _ownKeys.Text = Keys.AllStandard ? "" : T("With own keys"); }

    private void ChooseSet(KeySet set)
    {
        if (Keys.AllStandard) { Keys.Use(set); Again(); return; }
        if (set == Keys.Chosen) { Again(); return; } // the page has "Reset" for that
        (_question, VBoxContainer body) = Menu.Question(this, T("Your own keys will go"), 620, Again);
        HBoxContainer row = Menu.Row(body, 14);
        Menu.Key(row, T("Change all keys"), () => { Keys.Use(set); Again(); }, 300, 58, Menu.Kind.Danger, 24).Name = "Yes"; // no text
        Menu.Gap(row);
        Menu.Key(row, T("Back"), Again, 260, 58, Menu.Kind.Main, 24, "back").Name = "No"; // no text
    }

    /// <summary>The page once more, after the button that was pressed has done its work.</summary>
    private void Again()
    {
        CloseQuestion();
        Callable.From(() => { if (IsInsideTree()) Open(Tab.Controls); }).CallDeferred();
    }

    /// <summary>Tells whether there was one.</summary>
    private bool CloseQuestion()
    {
        PadHand.Ask(null);
        if (_question == null) return false;
        if (IsInstanceValid(_question)) _question.QueueFree();
        _question = null;
        return true;
    }

    /// <summary>Everything of the page that is open as it was at first, and nothing else.</summary>
    private void ResetPart()
    {
        if (_part == 0) Settings.ResetScrolling();
        else if (_part == MousePart) MouseWays.Reset();
        else if (_part < FixedPart)
        {
            int part = _part - FirstKeys;
            Keys.Reset(Keys.Parts[part].First, part + 1 < Keys.Parts.Length ? Keys.Parts[part + 1].First - 1 : Enum.GetValues<Act>()[^1]);
        }
        else if (_part == PadPart) Pad.ResetFeel();
        else if (_part == PadPart + 1) Pad.ResetButtons();
        else if (_part == PadPart + 2) Pad.ResetDeeds();
    }
}
