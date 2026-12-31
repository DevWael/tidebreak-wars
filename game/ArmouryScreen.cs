using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The hands of the armoury: mouse, wheel, keys and controller, and the few keys on the screen. In the hall one goes to a country or a kind, before a
/// piece it moves and shoots, and on the range one leads it. Everything can be had at once. docs/armoury.md
/// </summary>
public sealed partial class ArmouryScreen(ArmouryView view) : Control
{
    public event Action? Closed;
    private static readonly (ArmouryKind Kind, string Name, string Icon)[] Kinds =
    [
        (ArmouryKind.Soldiers, N("Soldiers"), "person"), (ArmouryKind.Vehicles, N("Vehicles"), "tank"), (ArmouryKind.Aircraft, N("Aircraft"), "plane"), (ArmouryKind.Ships, N("Ships"), "ship"),
        (ArmouryKind.Defences, N("Defences"), "shield"), (ArmouryKind.Buildings, N("Buildings"), "base"), (ArmouryKind.Giants, N("Giants"), "fortress"),
    ];
    private static readonly Color Good = new("62d98b"), Bad = new("ff6b57");

    private Control _panels = null!;
    private readonly ColorRect _dark = new() { Color = Colors.Black, MouseFilter = MouseFilterEnum.Ignore };
    private bool _numbers;                                  // somebody has asked for them
    private Vector2? _down;                                 // where the mouse went down
    private bool _pulls;
    private MouseButton _with;
    private string _bay = "";
    private ArmouryPiece? _over;

    public ArmouryView View => view;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Theme, TextureFilter, MouseFilter) = (Menu.Theme, TextureFilterEnum.LinearWithMipmaps, MouseFilterEnum.Pass);
        AddChild(_panels = new Control { MouseFilter = MouseFilterEnum.Ignore });
        _panels.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_dark);
        _dark.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        view.LookAtHall();
        view.Jump();
        Build();
        CreateTween().TweenProperty(_dark, "modulate:a", 0f, 0.7f).SetDelay(0.15f); // no text
    }

    // ---- What Esc does ----

    public void Back()
    {
        if (view.OnRange) { view.LeaveRange(); view.LookAtPiece(); Build(); }
        else if (view.Chosen != null) { view.LookAtHall(); view.Choose(null); Build(); }
        else Closed?.Invoke();
    }

    public void Choose(ArmouryPiece? piece) { Main.Click(); view.Choose(piece); Build(); }

    public void Try(ArmouryFoe? foe = null)
    {
        if (view.Chosen is not { } piece) return;
        view.Try(piece.Type, piece.Coat, foe, foe == null ? 1 : view.OnRange ? view.Count : 1);
        Build();
    }

    // ---- The keys on the screen ----

    internal void Build()
    {
        foreach (Node old in _panels.GetChildren()) { _panels.RemoveChild(old); old.QueueFree(); }
        bool hall = view.Chosen == null;
        if (hall)
        {
            var band = new CoastHead { MouseFilter = MouseFilterEnum.Ignore };
            band.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
            band.OffsetBottom = Menu.HeadHigh;
            _panels.AddChild(band);
        }
        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        foreach ((string side, int wide) in (ReadOnlySpan<(string, int)>)[("left", hall ? 60 : 32), ("right", hall ? 60 : 32), ("top", hall ? 6 : 24)]) edges.AddThemeConstantOverride("margin_" + side, wide);
        _panels.AddChild(edges);
        HBoxContainer top = Menu.Row(edges, 8);
        if (view.Chosen is { } piece) Tell(top, piece);
        else
        {
            top.CustomMinimumSize = new Vector2(0, Menu.HeadHigh - 12);
            top.AddChild(new Emblem { CustomMinimumSize = new Vector2(58, 58) });
            Menu.Heading(top, T("Armoury"), Menu.Tight ? 38 : 44);
        }
        Menu.Gap(top);
        if (hall) AddBays(top); else if (!view.OnRange) AddCoats(top, view.Chosen!);
        var steel = SlabFoot.On(_panels, Back);
        Menu.Gap(steel.Keys);
        if (view.OnRange) AddRange(steel); else if (view.Chosen is { } one) AddShow(steel, one); else foreach ((ArmouryKind kind, string name, string icon) in Kinds) Foot(steel, icon, T(name), () => view.GoTo(kind));
        Menu.Gap(steel.Keys);
        if (!view.OnRange)
            foreach ((float hour, string icon, string name) in new[] { (ArmouryView.Day, "sun", T("Day", "time of day")), (ArmouryView.Dusk, "dusk", T("Dusk")), (ArmouryView.Night, "moon", T("Night")) })
                Foot(steel, icon, name, () => { view.SetHour(hour); Build(); }, view.Hour == hour);
        if (view.Chosen != null && !view.OnRange) steel.Begin(T("TRY IT"), () => Try());
    }

    /// <summary>A key of the foot. Where the words have no room its sign stands alone, and the word comes under the mouse.</summary>
    private static void Foot(SlabFoot steel, string icon, string name, Action press, bool on = false, bool alone = false) => Says(SlabFoot.ShrinksToSign(steel.Small(alone ? "" : name, icon, press, on)), name);

    private static Button Sign(Container into, string icon, string name, Action press, bool on = false)
    {
        Button key = Menu.Key(into, "", press, 60, 56, icon: icon, option: true);
        (key.ToggleMode, key.ButtonPressed) = (on, on);
        Says(key, name);
        return key;
    }

    /// <summary>The name of a key with a sign, at once when somebody is on it.</summary>
    public const string Said = "says"; // no text
    private static void Says(Button key, string name)
    {
        key.SetMeta(Said, name);
        key.Draw += () =>
        {
            if (!key.IsHovered() || key.Text != "") return;
            float wide = Look.Wide(name, 20, Look.Strong) + 22, x = (key.Size.X - wide) / 2, left = key.GlobalPosition.X + x, right = left + wide - key.GetViewportRect().Size.X;
            x += Math.Max(0, 8 - left) - Math.Max(0, right + 8);
            var box = new Rect2(x, key.GlobalPosition.Y > 300 ? -38 : key.Size.Y + 6, wide, 31);
            Look.Part(key, box, new Color(Look.Dark, 0.94f), new Color(Menu.Sea, 0.8f));
            Look.Plain(key, new Vector2(box.GetCenter().X, box.Position.Y + 22), name, 20, Look.Ink, HorizontalAlignment.Center, Look.Strong);
        };
    }

    private void AddBays(Container top)
    {
        foreach (string bay in ArmouryPlan.Bays)
        {
            if (Nation.Find(bay) is not { } nation) { Menu.Key(top, bay == "nato" ? T("NATO") : T("Soviet Union"), () => Go(bay), 0, 44, size: 18, option: true).SizeFlagsVertical = SizeFlags.ShrinkCenter; continue; }
            Flag(top, nation, () => Go(bay), 66).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        }
        void Go(string bay) { view.GoTo(bay); _bay = bay; }
    }

    private static Button Flag(Container into, Nation nation, Action press, float wide, bool on = false)
    {
        Button key = Menu.Key(into, "", press, wide, 44, option: true);
        (key.SizeFlagsVertical, key.ToggleMode, key.ButtonPressed) = (SizeFlags.ShrinkBegin, on, on);
        var flag = new TextureRect { Texture = nation.Flag, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore };
        Says(key, T(nation.Name));
        key.AddChild(flag);
        flag.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 7);
        return key;
    }

    /// <summary>What one learns about a piece: its name, and whom it beats and whom it fears, as pictures that one can call to the range.</summary>
    private void Tell(Container top, ArmouryPiece piece)
    {
        VBoxContainer words = Menu.Panel(top, 6, sides: 18, above: 12);
        words.GetParent<Control>().SizeFlagsVertical = SizeFlags.ShrinkBegin;
        HBoxContainer name = Menu.Row(words, 12);
        Menu.Heading(name, T(piece.Type.Name), 44);
        if (piece.Rank > 0) name.AddChild(new Stripes(piece.Rank));
        Sign(name, "book", T("Numbers"), () => { _numbers = !_numbers; Build(); }, _numbers);
        foreach ((bool strong, string title, Color colour) in new[] { (true, T("Strong against"), Good), (false, T("Weak against"), Bad) })
        {
            List<ArmouryFoe> foes = view.FoesOf(piece.Type, strong);
            if (foes.Count == 0) continue;
            Menu.Tag(words, title, colour, 17);
            HBoxContainer row = Menu.Row(words, 8);
            foreach (ArmouryFoe foe in foes) row.AddChild(new FoeKey(foe, colour, view.OnRange && view.Foe is { } now && now.Type == foe.Type && now.Word == foe.Word, () => Try(foe)));
        }
        if (_numbers) AddNumbers(words, piece.Type);
    }

    private static void AddNumbers(Container into, UnitType type)
    {
        PanelContainer field = Menu.Field(into, 14, 8);
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 22);
        field.AddChild(grid);
        void Fact(string name, string value) { Menu.Tag(grid, name, size: 16); Menu.Words(grid, value, 19, font: Look.Strong); }
        if (type.Cost > 1) Fact(T("Money"), $"{type.Cost:N0}");
        Fact(T("Health"), $"{type.Health:N0}");
        if (type.Damage > 0) { Fact(T("Damage"), T($"{type.Damage * Tide.TicksPerSecond / Math.Max(1, type.Reload)} a second")); Fact(T("Range"), T($"{type.Guns.Max(g => g.Range) / 1000} m")); }
        if (!type.IsBuilding) Fact(T("Speed"), T($"{type.Speed * Tide.TicksPerSecond / 1000f:0.#} m/s"));
        Fact(T("Sight"), T($"{type.Sight / 1000} m"));
    }

    private void AddCoats(Container top, ArmouryPiece piece)
    {
        foreach (Nation nation in Nation.All.Where(n => piece.Bay is "nato" or "soviet" ? n.Union == (piece.IsNato ? Union.Nato : Union.Soviet) : n.Id == piece.Bay))
            Flag(top, nation, () => { piece.Coat = nation.Id; Build(); }, 66, piece.Coat == nation.Id);
    }

    private void AddShow(SlabFoot steel, ArmouryPiece piece)
    {
        int way = IsLayoutRtl() ? -1 : 1; // the hall is not mirrored: a key that points right goes right
        Foot(steel, "left", way > 0 ? T("Back") : T("Next"), () => Choose(view.Next(-way)), alone: true);
        if (view.CanMove) Foot(steel, piece.Kind switch { ArmouryKind.Aircraft => "plane", ArmouryKind.Ships => "ship", ArmouryKind.Soldiers => "person", _ => "tank" }, piece.Kind == ArmouryKind.Aircraft ? T("Fly") : T("Drive"), view.Move);
        if (view.CanOpen) Foot(steel, "door", T("Open"), view.Open);
        if (view.CanShoot) Foot(steel, "attack", T("Shoot"), view.Shoot);
        if (!piece.Type.IsBuilding && !piece.Type.IsGiant) Foot(steel, "star", T("Stars"), () => { piece.Rank = (piece.Rank + 1) % (World.Ranks + 1); Build(); }, piece.Rank > 0);
        Foot(steel, "repair", T("Damage"), () => { view.Hurt(); Build(); }, piece.Hurt > 0);
        Foot(steel, "right", way > 0 ? T("Next") : T("Back"), () => Choose(view.Next(way)), alone: true);
    }

    private void AddRange(SlabFoot steel)
    {
        for (int n = 1; n <= 3; n++) { int count = n; steel.Small($"{n}", "", () => { view.SetCount(count); Build(); }, view.Count == n); }
        steel.Keys.AddChild(new Control { CustomMinimumSize = new Vector2(16, 0), MouseFilter = MouseFilterEnum.Ignore });
        Foot(steel, "fall", T("Low water"), () => { view.SetBelow(false); view.ChooseSea(false); Build(); }, !view.High);
        if (view.CanGoBelow) Foot(steel, "dive", T("Under water"), () => { view.SetBelow(!view.Below); Build(); }, view.Below);
        Foot(steel, "rise", T("High water"), () => { view.ChooseSea(true); Build(); }, view.High);
        steel.Keys.AddChild(new Control { CustomMinimumSize = new Vector2(16, 0), MouseFilter = MouseFilterEnum.Ignore });
        if (view.HasAbility) Foot(steel, "ability", T(view.TriedType!.Ability.Name), view.UseAbility);
        Foot(steel, "again", T("Try again"), () => { view.SetCount(view.Count); Build(); });
        if (view.Foe != null) Foot(steel, "attack", T("Targets"), () => Try());
    }

    // ---- Mouse, wheel and keys ----

    public override void _UnhandledInput(InputEvent input)
    {
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true }: Zoom(MouseWays.WheelWay > 0 ? 0.88f : 1.136f); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true }: Zoom(MouseWays.WheelWay > 0 ? 1.136f : 0.88f); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle } button:
                if (button.Pressed) (_down, _pulls, _with) = (button.Position, false, button.ButtonIndex);
                else if (_down != null) { if (!_pulls) Press(button.Position); _down = null; }
                break;
            case InputEventMouseMotion motion when _down is { } from:
                if (!_pulls && motion.Position.DistanceTo(from) < 6) break;
                _pulls = true;
                if (_with == MouseButton.Right && view.Chosen == null) { Walk(new Vector2(-motion.Relative.X, -motion.Relative.Y) * view.Far * 0.0013f); break; }
                view.TakeOver();
                view.WantedYaw -= motion.Relative.X * 0.0052f;
                view.WantedPitch = Mathf.Clamp(view.WantedPitch - motion.Relative.Y * 0.0042f, -1.35f, 0.42f);
                break;
            case InputEventKey { Pressed: true, Echo: false } key when Tapped(key.PhysicalKeycode): break;
            default: return;
        }
        GetViewport().SetInputAsHandled();
    }

    // ---- Controller: one stick walks, the other turns, the triggers go near and far. What is in the middle of the screen is meant. ----

    private bool _aims;                                     // the controller goes around, and is not on the keys

    public void Stick(Vector2 walk, Vector2 turn, float nearer, bool aims, float delta)
    {
        _aims = aims;
        bool near = view.Chosen != null && !view.OnRange;
        if (near) turn += walk; else if (walk != Vector2.Zero) Walk(walk * (12 + view.Far * 0.6f) * delta);
        if (turn != Vector2.Zero) view.TakeOver();
        view.WantedYaw -= turn.X * 1.9f * delta;
        view.WantedPitch = Mathf.Clamp(view.WantedPitch - turn.Y * 1.1f * delta, -1.35f, 0.42f);
        if (nearer != 0) Zoom(Mathf.Exp(-nearer * 1.3f * delta));
    }

    public bool Push(JoyButton button)
    {
        if (view.Directed) { view.TakeOver(); return true; }
        switch (button)
        {
            case JoyButton.A or JoyButton.X when view.OnRange: view.Order(Middle); return true;
            case JoyButton.A when view.Chosen == null: if (_over != null) Choose(_over); return true;
            case JoyButton.A or JoyButton.X when view.Chosen != null: if (view.CanShoot) view.Shoot(); else view.Open(); return true;
            case JoyButton.Y when view.OnRange: if (view.HasAbility) view.UseAbility(); return true;
            case JoyButton.Y when view.Chosen != null: Try(); return true;
            default: return false;
        }
    }

    /// <summary>The next piece, or in the hall the next country.</summary>
    public void Turn(int step)
    {
        if (view.OnRange) return;
        if (view.Chosen != null) { Choose(view.Next(step)); return; }
        string[] bays = [.. view.Plan.Reach.OrderBy(r => r.Value.From).Select(r => r.Key)];
        view.GoTo(bays[Math.Clamp(Array.IndexOf(bays, view.BayNow) + step, 0, bays.Length - 1)]);
    }

    private Vector2 Middle => Size * new Vector2(0.5f, 0.54f);

    /// <summary>Who stands closest to the middle of the screen.</summary>
    private ArmouryPiece? InTheMiddle()
    {
        Camera3D camera = view.Battle.Camera;
        return view.PieceAt(Middle) ?? view.Plan.Pieces.Where(p => !camera.IsPositionBehind(p.Middle)).Select(p => (Piece: p, Off: camera.UnprojectPosition(p.Middle).DistanceTo(Middle))).Where(p => p.Off < 260).OrderBy(p => p.Off).FirstOrDefault().Piece;
    }

    private bool Tapped(Key key)
    {
        switch (key)
        {
            case Key.Left when view.Chosen != null && !view.OnRange: Choose(view.Next(-1)); return true;
            case Key.Right when view.Chosen != null && !view.OnRange: Choose(view.Next(1)); return true;
            case Key.Enter or Key.KpEnter when view.OnRange: view.SetCount(view.Count); Build(); return true;
            case Key.Enter or Key.KpEnter when view.Chosen != null: Try(); return true;
            case Key.F when view.OnRange && view.HasAbility: view.UseAbility(); return true;
            case Key.Space when view.Chosen != null && !view.OnRange: view.Shoot(); return true;
            case Key.Key1 or Key.Key2 or Key.Key3 when view.OnRange: view.SetCount((int)(key - Key.Key0)); Build(); return true;
            default: return false;
        }
    }

    private void Press(Vector2 at)
    {
        if (view.Directed) { view.TakeOver(); return; }
        if (view.OnRange) { view.Order(at); return; }
        if (view.PieceAt(at) is { } piece && piece != view.Chosen) Choose(piece);
    }

    private void Zoom(float by) => view.WantedFar = Mathf.Clamp(view.WantedFar * by, view.Chosen is { } one && !view.OnRange ? Math.Max(3.2f, one.Size * 0.42f) : 8, 230);

    /// <param name="way">In m: to the side, and ahead.</param>
    private void Walk(Vector2 way)
    {
        if (view.Chosen != null && !view.OnRange) return;
        Vector3 step = new Vector3(way.X, 0, way.Y).Rotated(Vector3.Up, view.Yaw);
        Vector3 at = view.WantedAt + step;
        view.WantedAt = view.OnRange ? new Vector3(Mathf.Clamp(at.X, 790, 1172), at.Y, Mathf.Clamp(at.Z, 60, 392)) : new Vector3(Mathf.Clamp(at.X, -20, 776), at.Y, Mathf.Clamp(at.Z, 60, 300));
    }

    public override void _Process(double delta)
    {
        float step = (float)Math.Min(delta, 0.1);
        if (_panels.Visible == view.Directed) { _panels.Visible = !view.Directed; if (_panels.Visible) Build(); } // nothing is written over the scene
        Vector2 way = Vector2.Zero;
        bool near = view.Chosen != null && !view.OnRange; // there the arrows go to the next one
        bool Down(Key key, Act act) => Input.IsPhysicalKeyPressed(key) || !near && Keys.Holds(act);
        if (Down(Key.A, Act.ScrollLeft)) way.X--;
        if (Down(Key.D, Act.ScrollRight)) way.X++;
        if (Down(Key.W, Act.ScrollUp)) way.Y--;
        if (Down(Key.S, Act.ScrollDown)) way.Y++;
        if (way != Vector2.Zero) { if (view.Chosen != null && !view.OnRange) { view.WantedYaw -= way.X * 1.6f * step; view.WantedPitch = Mathf.Clamp(view.WantedPitch - way.Y * step, -1.35f, 0.42f); } else Walk(way * (10 + view.Far * 0.55f) * step); }
        if (Input.IsPhysicalKeyPressed(Key.Q)) view.WantedYaw += 1.4f * step;
        if (Input.IsPhysicalKeyPressed(Key.E)) view.WantedYaw -= 1.4f * step;
        ArmouryPiece? over = Pad.InUse ? _aims && view.Chosen == null ? InTheMiddle() : null : view.OnRange || _pulls || GetViewport().GuiGetHoveredControl() is { } on && on != this ? null : view.PieceAt(GetViewport().GetMousePosition());
        if (over != _over) { _over = over; MouseDefaultCursorShape = over != null ? CursorShape.PointingHand : CursorShape.Arrow; }
        QueueRedraw();
    }

    // ---- Names and bars in the picture ----

    public override void _Draw()
    {
        if (view.OnRange) { foreach (int unit in view.Everybody) Bar(unit); if (Pad.InUse && _aims) Aim(); return; }
        if (_over is { } piece && piece != view.Chosen) Name(piece);
    }

    private void Name(ArmouryPiece piece)
    {
        Vector3 head = piece.Place + Vector3.Up * (piece.High + 1.2f);
        Camera3D camera = view.Battle.Camera;
        if (camera.IsPositionBehind(head)) return;
        Vector2 at = camera.UnprojectPosition(head);
        string name = T(piece.Type.Name);
        float wide = Look.Wide(name, 24, Look.Title) + 28;
        // Who is higher than the screen has his name at his side, and not on the keys above.
        if (at.Y < 128) at = camera.UnprojectPosition(piece.Middle) is var middle ? new Vector2(middle.X + wide * 0.5f + 40, Mathf.Clamp(middle.Y, 150, Size.Y - 130)) : at;
        at.X = Mathf.Clamp(at.X, wide / 2 + 8, Size.X - wide / 2 - 8);
        var box = new Rect2(at.X - wide / 2, at.Y - 36, wide, 34);
        Look.Part(this, box, new Color(Look.Dark, 0.82f), new Color(piece.IsNato ? new Color("4fb4ff") : new Color("ff6a2c"), 0.9f));
        Look.Plain(this, new Vector2(at.X, at.Y - 11), name, 24, Look.Ink, HorizontalAlignment.Center, Look.Title);
    }

    /// <summary>Where the controller sends somebody.</summary>
    private void Aim()
    {
        Color colour = view.Battle.FoeAt(Middle) >= 0 || view.Battle.WallUnder(Middle) >= 0 ? Bad : Look.Ink;
        for (int n = 0; n < 4; n++) { Vector2 way = Vector2.Up.Rotated(n * Mathf.Pi / 2); DrawLine(Middle + way * 9, Middle + way * 21, Colors.Black with { A = 0.6f }, 5); DrawLine(Middle + way * 9, Middle + way * 21, colour, 2.5f, true); }
    }

    private void Bar(int unit)
    {
        Snapshot now = view.Battle.Now;
        if (unit >= now.Count || !now.Alive[unit]) return;
        UnitType type = view.Battle.Match.World.Types[now.Type[unit]];
        Vector3 head = view.Battle.PlaceOf(unit) + Vector3.Up * (type.IsBuilding ? 5 + type.Wide * 0.9f : UnitModels.HeightOf(type) + 1.5f);
        Camera3D camera = view.Battle.Camera;
        if (camera.IsPositionBehind(head)) return;
        Vector2 at = camera.UnprojectPosition(head);
        float wide = Mathf.Clamp(type.Health / 24f, 46, 130);
        Look.Bar(this, new Rect2(at.X - wide / 2, at.Y - 9, wide, 8), now.Health[unit], now.Team[unit] == Sides.Own ? Good : Bad);
        // What a spy has stolen here, or how far he is at the door.
        foreach (TheftView theft in now.Thefts) if (theft.Building == unit) Sign(Battle.SignOf(theft.What), theft.Part);
        if (now.Robbery[unit] > 0) Sign("mask", now.Robbery[unit]);

        void Sign(string icon, float part)
        {
            var box = new Rect2(at.X - 21, at.Y - 52, 42, 40);
            Look.Part(this, box, new Color(Look.Dark, 0.88f), Good);
            Look.Icon(this, icon, box.Position + new Vector2(21, 17), 25, Good);
            DrawRect(new Rect2(box.Position.X + 4, box.End.Y - 7, 34 * Mathf.Clamp(part, 0, 1), 4), Good);
        }
    }

    /// <summary>The picture of an opponent. A click calls it to the range.</summary>
    private sealed partial class FoeKey : Button
    {
        private readonly ArmouryFoe _foe;
        private readonly Color _colour;
        private readonly bool _on;

        public FoeKey(ArmouryFoe foe, Color colour, bool on, Action press)
        {
            (_foe, _colour, _on, CustomMinimumSize) = (foe, colour, on, new Vector2(112, 74));
            Says(this, T(foe.Type.Name));
            foreach (string state in (string[])["normal", "hover", "pressed", "focus", "disabled"]) AddThemeStyleboxOverride(state, new StyleBoxEmpty()); // no text
            Pressed += () => { Main.Click(); press(); };
        }

        public override void _Draw()
        {
            var box = new Rect2(Vector2.Zero, Size);
            Look.Photo(this, _foe.Type, box, Colors.White, closer: IsHovered() || HasFocus() ? 1.12f : 1);
            if (IsHovered()) DrawRect(box, Look.Pointed);
            DrawRect(box.Grow(-1), new Color(_on ? Menu.Gold : _colour, _on || HasFocus() ? 1 : 0.75f), false, _on || HasFocus() ? 3 : 2);
            if (_foe.Count > 1) DrawRect(new Rect2(Size.X - 40, Size.Y - 29, 37, 26), new Color(Look.Dark, 0.8f));
            if (_foe.Count > 1) Look.Plain(this, new Vector2(Size.X - 8, Size.Y - 8), $"×{_foe.Count}", 22, Look.Ink, HorizontalAlignment.Right, Look.Strong); // no text
        }
    }

    /// <summary>The stars of a crew.</summary>
    private sealed partial class Stripes(int rank) : Control
    {
        public override void _Ready() => (CustomMinimumSize, MouseFilter) = (new Vector2(44, 44), MouseFilterEnum.Ignore);
        public override void _Draw() => UnitBars.Chevrons(this, Size / 2, rank, 2.6f);
    }
}
