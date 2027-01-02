using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The page of the field orders, beside the campaigns: three orders lie on a table, each with its coast, what is wanted, how long, how hard and what is
// different in it. Below them those that were kept, or that a friend has given as a number. docs/field-orders.md
public sealed partial class MissionScreen
{
    /// <summary>The name of this page for <see cref="Main.ShowMissions"/>.</summary>
    public const string Orders = "orders"; // no text
    private const float Wide = 196; // six keys stand in the head

    private HBoxContainer _both = null!;
    private HBoxContainer? _table;
    private HBoxContainer? _orderFoot, _shelf;
    private LineEdit _number = null!;
    private Label _answer = null!;
    private Button _start = null!;
    private readonly OrderCard?[] _cards = new OrderCard?[OrderDesk.Slots];
    private readonly ButtonGroup _orders = new();
    private string _shelved = "-"; // what the shelf shows, to see when it changes

    /// <summary>The order that is chosen, or null while none is ready.</summary>
    public MissionPlan? Order { get; private set; }

    private void OrderKey(HBoxContainer head, ButtonGroup group)
    {
        Button key = Menu.Key(head, Campaign.NameOf("orders"), ShowOrders, Wide, Kit.Low, size: Kit.Text, icon: "book", option: true); // no text
        (key.Name, key.ButtonGroup) = ("Campaign orders", group); // no text
        key.SetPressedNoSignal(wanted == Orders);
    }

    private void LayTable(VBoxContainer body)
    {
        _table = Menu.Row(body, 16);
        (_table.Name, _table.SizeFlagsVertical, _table.Visible) = ("Table", SizeFlags.ExpandFill, false); // no text
        body.MoveChild(_table, _both.GetIndex());
    }

    // Number and shelf stand in the foot, so the three have the whole page.
    private void OrderFoot(HBoxContainer foot)
    {
        _orderFoot = Menu.Row(foot, 12);
        _orderFoot.Visible = false;
        Menu.Tag(_orderFoot, T("Number", "order")).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _number = new LineEdit { Name = "OrderNumber", MaxLength = 9, CustomMinimumSize = new Vector2(136, Kit.Low), CaretBlink = true, SelectAllOnFocus = true, ContextMenuEnabled = false, TextDirection = TextDirection.Ltr, SizeFlagsVertical = SizeFlags.ShrinkCenter }; // no text
        SavesScreen.Dress(_number, Kit.Text);
        _number.TextChanged += Typed;
        _orderFoot.AddChild(_number);
        _answer = Menu.Words(_orderFoot, "", Kit.Small, Kit.Quiet);
        _shelf = Menu.Row(_orderFoot, 8);
    }

    // Eight digits are an order, with or without the gap in the middle.
    private void Typed(string text)
    {
        string digits = string.Concat(text.Where(char.IsAsciiDigit));
        if (digits.Length > 8) digits = digits[..8];
        string shown = digits.Length > 4 ? $"{digits[..4]} {digits[4..]}" : digits; // no text
        if (shown != text) (_number.Text, _number.CaretColumn) = (shown, shown.Length);
        if (digits.Length == 8) FieldBook.Ask(int.Parse(digits));
        _typed = digits.Length == 8 ? int.Parse(digits) : -1;
    }

    private int _typed = -1;

    public static string NumberOf(MissionPlan plan) => AsIs($"{plan.Order!.Number / 10000:0000} {plan.Order.Number % 10000:0000}");

    private void ShowOrders()
    {
        _voice.Stop();
        (_line, _rest) = (_lines.Count, 0);
        (_both.Visible, _table!.Visible, _orderFoot!.Visible) = (false, true, true);
        if (_total != null) _total.Visible = false;
        for (int n = 0; n < _cards.Length; n++)
        {
            if (_cards[n] != null) continue;
            var card = new OrderCard(Take) { Name = $"Order{n}", ButtonGroup = _orders, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill }; // no text
            _cards[n] = card;
            _table!.AddChild(card);
        }
        FieldBook.Work();
        FollowOrders(0);
    }

    private void HideOrders()
    {
        if (_table is not { Visible: true }) return;
        (_both.Visible, _table.Visible, _orderFoot!.Visible, _start.Disabled) = (true, false, false, false);
        (_line, _rest) = (-1, 0.6);
    }

    private void Take(MissionPlan plan)
    {
        Order = plan;
        Ahead.Want(plan.Map, plan.Sea);
    }

    private void FollowOrders(double delta)
    {
        FieldBook.Follow();
        if (_table is not { Visible: true }) return;
        for (int n = 0; n < _cards.Length; n++) _cards[n]!.Show(FieldBook.Offer(n));
        MissionPlan[] keeps = FieldBook.Keeps;
        string now = string.Join(" ", keeps.Select(k => k.Id)); // no text
        if (now != _shelved)
        {
            _shelved = now;
            foreach (Node old in _shelf!.GetChildren()) { _shelf.RemoveChild(old); old.QueueFree(); }
            foreach (MissionPlan keep in keeps)
            {
                Button key = Menu.Key(_shelf, T(keep.Title), () => Take(keep), 232, Kit.Low, size: Kit.Text, icon: "pin", option: true);
                (key.Name, key.ButtonGroup) = (keep.Id, _orders);
                key.SetPressedNoSignal(Order == keep);
            }
        }
        // What a friend has sent is chosen as soon as it is there.
        if (_typed >= 0 && FieldBook.Asked == FieldBook.Answer.Good && Array.Find(keeps, k => k.Order!.Number == _typed) is { } came)
        {
            _typed = -1;
            Take(came);
            foreach (Button key in _shelf!.GetChildren().OfType<Button>()) if (key.Name == came.Id) key.ButtonPressed = true;
        }
        _answer.Text = _typed < 0 ? "" : FieldBook.Asked == FieldBook.Answer.Bad ? T("Nobody can win this one") : FieldBook.Asked == FieldBook.Answer.Plays ? T("One moment...") : "";
        if (Order == null && _cards.FirstOrDefault(c => c!.Plan != null) is { } first) { first.ButtonPressed = true; Take(first.Plan!); }
        // New ones came, and what was chosen is not there any more.
        else if (Order != null && _cards.All(c => c!.Plan != Order) && !keeps.Contains(Order)) Order = null;
        _start.Disabled = Order == null;
    }
}

/// <summary>One order on the table. While it is being made there is only an empty sheet.</summary>
public sealed partial class OrderCard(Action<MissionPlan> take) : Button
{
    public MissionPlan? Plan { get; private set; }
    private Control? _inside;
    private double _clock;

    public override void _Ready()
    {
        (ToggleMode, Disabled) = (true, true);
        Menu.Dress(this, Menu.Kind.Plain, Kit.Text, 16, true);
        MouseEntered += () => { if (!Disabled) Main.Point(); };
        Pressed += Main.Click;
        Pressed += () => take(Plan!);
    }

    public override void _Process(double delta)
    {
        if (Plan != null) return;
        _clock += delta;
        QueueRedraw();
    }

    // Three dots walk while the pilot plays it.
    public override void _Draw()
    {
        if (Plan != null) return;
        for (int n = 0; n < 3; n++) DrawCircle(Size / 2 + new Vector2((n - 1) * 30, 0), 7, new Color(Kit.Quiet, 0.25f + 0.55f * Math.Max(0, Mathf.Sin((float)_clock * 4 - n * 0.9f))), true, -1, true);
    }

    public void Show(MissionPlan? plan)
    {
        if (plan == Plan) { Mark(); return; }
        Plan = plan;
        Disabled = plan == null;
        if (plan == null) ButtonPressed = false;
        if (_inside != null) { RemoveChild(_inside); _inside.QueueFree(); _inside = null; }
        QueueRedraw();
        if (plan != null) Fill(plan);
    }

    private Button? _pin;
    private void Mark() { if (_pin != null && Plan != null) _pin.SetPressedNoSignal(FieldBook.IsKept(Plan)); }

    private void Fill(MissionPlan plan)
    {
        bool tight = Menu.Tight;
        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (string side in (ReadOnlySpan<string>)["margin_left", "margin_right", "margin_top", "margin_bottom"]) edges.AddThemeConstantOverride(side, tight ? 12 : 16); // no text
        AddChild(edges);
        _inside = edges;
        VBoxContainer all = Menu.Column(edges, tight ? 8 : 12, true);
        MissionOrder order = plan.Order!;

        // The piece of the coast where it happens, with its sea.
        var pictures = new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(0, 150), ClipContents = true };
        all.AddChild(pictures);
        var map = new MissionMap(plan, 1.9f);
        map.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        pictures.AddChild(map);

        Label title = Menu.Heading(all, T(plan.Title), Kit.Title);
        Menu.Fitted(title, Kit.Title, Look.Title);
        float room = Size.X > 100 ? Size.X - 40 : 440;
        Label said = Menu.Words(all, T(plan.Briefing[0].Text), Kit.Text, Kit.Rest, Look.Strong, room);
        said.CustomMinimumSize = new Vector2(room, tight ? 58 : 64);

        HBoxContainer facts = Menu.Row(all, 8);
        Menu.Sign(facts, "clock", 22, Kit.Quiet); // no text
        int minutes = FieldBook.MinutesOf(plan);
        Menu.Words(facts, About(minutes > 0 ? minutes : plan.Minutes), Kit.Text, Kit.Rest, Look.Strong);
        Menu.Gap(facts);
        Menu.Words(facts, Menu.Facts(MatchChoice.NameOf(new OrderCode(0, order.Hard).Level), Shown(plan.Map)), Kit.Small, Kit.Quiet, Look.Strong);
        if (order.Special != "")
        {
            HBoxContainer special = Menu.Row(all, 8);
            Menu.Sign(special, order.Sign, 24, Kit.Changed);
            Menu.Fitted(Menu.Words(special, T(order.Special), Kit.Text, Kit.Changed, Look.Strong), Kit.Text, Look.Strong);
        }
        else all.AddChild(new Control { CustomMinimumSize = new Vector2(0, 30), MouseFilter = MouseFilterEnum.Ignore });

        Menu.Line(all);
        HBoxContainer foe = Menu.Row(all, 12);
        foe.AddChild(new OrderFace(plan.Briefing[1]) { CustomMinimumSize = new Vector2(tight ? 58 : 66, tight ? 66 : 76), MouseFilter = MouseFilterEnum.Ignore });
        float words = room - (tight ? 72 : 80);
        Label line = Menu.Words(foe, T(plan.Briefing[1].Text), Kit.Small, Kit.Quiet, Look.Strong, words);
        line.CustomMinimumSize = new Vector2(words, 0);
        line.SizeFlagsVertical = SizeFlags.ShrinkCenter;

        HBoxContainer foot = Menu.Row(all, 8);
        Menu.Words(foot, MissionScreen.NumberOf(plan), Kit.Text, Kit.Quiet, Look.Strong).Name = "Number"; // no text
        Menu.Gap(foot);
        _pin = Menu.Key(foot, T("Keep"), () => FieldBook.Turn(plan), 0, Kit.Low, size: Kit.Text, icon: "pin", option: true);
        _pin.Name = "Keep"; // no text
        Mark();
    }
}

/// <summary>The face of who speaks on a sheet.</summary>
internal sealed partial class OrderFace(MissionLine line) : Control
{
    public override void _Ready() => TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    public override void _Draw()
    {
        Look.Turn(this);
        CommanderFace.Draw(this, Nation.Find(line.Who), new Rect2(Vector2.Zero, Size), look: new(FaceArt.MoodOf(line.Mood), 1, false), who: line.Who);
    }
}
