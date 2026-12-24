using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The unit card: a picture of the leading type, a tile for each type that is selected, buttons for the orders and stances
/// with their keys, and the ability. Everything on it can be clicked, so a player can start without knowing one key.
/// </summary>
public sealed partial class SelectionPanel(Hud hud) : HudPart(hud)
{
    private const int WideCard = 980, High = 190, Pad = 16, Between = 14, AbilityWide = 220, PictureWide = 168, WorkWide = 400;
    private const int HelpTicks = 150 * Tide.TicksPerSecond;
    private static readonly Color Soft = new("c9dae2");

    /// <summary>In the middle, but never under the build menu, and as wide as what it has to say.</summary>
    public Rect2 Card
    {
        get
        {
            float wide = Battle.Selected.Count > 0 && !Battle.SubgroupType.IsBuilding && Battle.SubgroupType.Ability.Name == "" ? WideCard - AbilityWide - Between : WideCard;
            return new(Mathf.Max(16, Math.Min(Size.X / 2 - wide / 2, Battle.Base != null ? Hud.MapFrame.Position.X - 8 - wide : Size.X)), Size.Y - High - 12, wide, High);
        }
    }

    /// <summary>The buttons as they are drawn now, for the self-test.</summary>
    public IReadOnlyDictionary<Act, Rect2> Buttons => _shown;
    private readonly Dictionary<Act, Rect2> _shown = [];

    protected override void Paint(Snapshot now)
    {
        _shown.Clear();
        PaintHelp(now);
        if (Battle.Selected.Count == 0) return;
        Rect2 card = Card;
        Box(this, card);
        Area(card);
        UnitType type = Battle.SubgroupType;
        int[] same = [.. Battle.Selected.Where(i => now.Type[i] == type.Index).Order()];
        if (same.Length == 0) return;
        bool alone = same.Length == Battle.Selected.Count;
        PaintPicture(card, type, same.Length, alone && (type.IsBuilding || same.Length == 1));
        // What stands at the right leaves its room to the middle when there is nothing to say.
        bool works = type.IsBuilding && Battle.Base != null;
        float side = works ? WorkWide : !type.IsBuilding && type.Ability.Name != "" ? AbilityWide : 0;
        var middle = new Rect2(card.Position.X + Pad + PictureWide + Between, card.Position.Y + Pad, card.Size.X - PictureWide - Pad * 2 - Between - (side > 0 ? side + Between : 0), High - Pad * 2);
        var right = new Rect2(card.End.X - Pad - side, middle.Position.Y, side, middle.Size.Y);
        PaintTitle(now, middle, type, same);
        if (works) { PaintBuilding(now, Battle.Base!, middle, type, same); PaintWork(Battle.Base!, right, type, same); return; }
        if (Battle.Selected.Count == 1) PaintNumbers(now, middle, type, same[0]); else PaintTiles(now, middle);
        PaintOrders(now, middle, same);
        if (side > 0) PaintAbility(now, right, type, same);
    }

    /// <param name="named">The name stands beside the picture already.</param>
    private void PaintPicture(Rect2 card, UnitType type, int count, bool named)
    {
        var frame = new Rect2(card.Position.X + Pad, card.Position.Y + Pad, PictureWide, High - Pad * 2);
        Photo(this, type, frame, Colors.White, 0.5f);
        if (!named)
        {
            var strip = new Rect2(frame.Position.X, frame.End.Y - 30, frame.Size.X, 30);
            DrawRect(strip, new Color(Dark, 0.84f));
            Plain(this, strip.Position + new Vector2(9, 22), type.Name.ToUpper(), 20, Ink, font: Title);
            if (count > 1) Plain(this, strip.Position + new Vector2(strip.Size.X - 8, 22), $"x{count}", 20, Gold, HorizontalAlignment.Right, Title);
        }
        DrawRect(frame, new Color(Line, Hovers(frame) ? 0.9f : 0.5f), false, 1.5f);
        bool more = Battle.Selected.Select(i => Battle.Now.Type[i]).Distinct().Count() > 1;
        Button(frame, _ => Battle.Do(more ? Act.NextType : Act.SameType), more ? new Tip("Next unit type", "The ability button is for this type.", Act.NextType) : new Tip(Keys.Of(Act.SameType).Name, "", Act.SameType));
    }

    private void PaintTitle(Snapshot now, Rect2 box, UnitType type, int[] same)
    {
        string title = Battle.Selected.Count == 1 || type.IsBuilding && same.Length == Battle.Selected.Count ? type.Name.ToUpper() : $"{Battle.Selected.Count} UNITS";
        if (type.IsBuilding && same.Length > 1) title += $"  x{same.Length}";
        Plain(this, box.Position + new Vector2(0, 21), title, 27, Ink, font: Title);
        if (type.IsBuilding) return;
        // What most of them are doing.
        (string text, bool tide) = same.Select(i => (Doing(now, i), now.WaitsForTide[i])).GroupBy(d => d).MaxBy(g => g.Count())!.Key;
        if (text != "Ready") Plain(this, box.Position + new Vector2(box.Size.X, 20), text, 18, tide ? Sea : Soft, HorizontalAlignment.Right, Strong);
    }

    private static string Doing(Snapshot now, int i) => now.Caught[i] ? now.Kind[i] == Mover.Ship ? "Aground" : "Swamped" : now.Swims[i] ? "Swimming, cannot fight" : now.Landed[i] ? "On the airfield" : now.WaitsForTide[i] ? "Waits for the sea" : now.Locked[i] ? "Holds its ground" : now.Order[i] switch
    {
        OrderKind.Move => "Moving", OrderKind.AttackMove => "Attack-moving", OrderKind.Attack => "Attacking", OrderKind.Retreat => "Going to safe ground", OrderKind.Reverse => "Reversing",
        OrderKind.ForceFire => "Shelling a place", OrderKind.AwaitTide => "Waits for the sea", _ => now.Aim[i] >= 0 ? "Fighting" : "Ready",
    };

    /// <summary>A tile for each type: its picture, how many there are, and under it a small bar for each single unit.</summary>
    private void PaintTiles(Snapshot now, Rect2 box)
    {
        IGrouping<int, int>[] types = [.. Battle.Selected.OrderBy(i => i).GroupBy(i => (int)now.Type[i]).OrderBy(g => g.Key)];
        const float high = 64, gap = 6, foot = 13;
        float wide = Math.Min(types.Length == 1 ? 300 : 168, (box.Size.X - (types.Length - 1) * gap) / types.Length);
        var pips = new List<(Rect2 Box, int Unit)>();
        for (int n = 0; n < types.Length; n++)
        {
            int[] units = [.. types[n]];
            UnitType type = Battle.Match.World.Types[types[n].Key];
            bool leads = type.Index == Battle.Subgroup, broad = wide >= 112;
            var tile = new Rect2(box.Position.X + n * (wide + gap), box.Position.Y + 31, wide, high);
            bool hot = Hovers(tile);
            Part(this, tile, leads ? new Color("1d4a68") : new Color("12252f"), hot ? Ink : leads ? Sea : new Color(Line, 0.35f), leads ? 1.6f : 1);
            var photo = new Rect2(tile.Position + new Vector2(3, 3), broad ? 66 : wide - 6, high - foot - 8);
            Photo(this, type, photo, Colors.White, 0.42f, 1.15f);
            if (broad) Plain(this, new Vector2(photo.End.X + 9, photo.Position.Y + 32), $"x{units.Length}", 27, leads ? Gold : Ink, font: Title);
            else { var badge = new Rect2(photo.End.X - 24, photo.End.Y - 19, 24, 19); DrawRect(badge, new Color(Dark, 0.85f)); Plain(this, new Vector2(badge.GetCenter().X, badge.End.Y - 4), $"{units.Length}", 16, leads ? Gold : Ink, HorizontalAlignment.Center, Strong); }
            float each = (wide - 6) / units.Length;
            for (int u = 0; u < units.Length; u++)
            {
                float health = now.Health[units[u]];
                var pip = new Rect2(tile.Position.X + 3 + u * each, tile.End.Y - foot, Math.Max(1, each - (each > 4 ? 2 : each > 2 ? 0.7f : 0)), 9);
                DrawRect(pip, new Color(1, 1, 1, 0.12f));
                DrawRect(pip with { Size = new Vector2(pip.Size.X * health, pip.Size.Y) }, now.Caught[units[u]] && Clock % 0.8 < 0.5 ? Danger : OfHealth(health));
                pips.Add((pip.GrowIndividual(1, 4, 1, 4), units[u]));
            }
            Button(tile, press =>
            {
                int unit = pips.FirstOrDefault(p => p.Box.HasPoint(press.Position), (default, -1)).Unit;
                bool away = press.ButtonIndex == MouseButton.Right && !Battle.HoldsCtrl(press); // on a Mac Ctrl and a click come as a right-click
                if (unit >= 0 && away) Battle.Deselect(unit);
                else if (unit >= 0 && !Battle.HoldsCtrl(press)) Battle.SelectOnly(unit);
                else Battle.SelectOnly(i => Battle.Now.Type[i] == type.Index != away);
            }, new Tip(type.Name, $"Click: only these {units.Length}. Right-click: all but these. Each small bar is one unit."));
        }
    }

    /// <summary>One unit alone shows its numbers.</summary>
    private void PaintNumbers(Snapshot now, Rect2 box, UnitType type, int unit)
    {
        float x = box.Position.X, y = box.Position.Y + 32, health = now.Health[unit];
        Bar(this, new Rect2(x, y, 210, 12), health, OfHealth(health));
        Plain(this, new Vector2(x + 222, y + 12), $"{Math.Ceiling(health * type.Health)} / {type.Health}", 18, Ink, font: Strong);
        string sea = type.Mover switch { Mover.Land => "Drowns on the flats at Flood", Mover.Ship => "Runs aground at Ebb", Mover.Hover => "Goes over land and sea", Mover.Foot => "Swims, cannot fight then", Mover.Air => "Flies over land and sea", _ => "" };
        Plain(this, new Vector2(box.End.X, y + 12), sea, 16, Sea, HorizontalAlignment.Right);
        var facts = new List<(string Name, string Value)>();
        if (type.Damage > 0)
        {
            int[] against = [.. Enum.GetValues<Armour>().Select(a => type.Prefers[(int)a])];
            facts.Add(("Damage", $"{type.Damage} / {type.Reload / (float)Tide.TicksPerSecond:0.#} s"));
            facts.Add(("Range", $"{Battle.Match.World.RangeOf(now.Player[unit], type.Index) / 1000} m"));
            facts.Add(("Best against", ((Armour)Array.IndexOf(against, against.Max())) switch { Armour.Infantry => "Infantry", Armour.Light => "Light vehicles", Armour.Heavy => "Tanks", Armour.Hull => "Ships", _ => "Aircraft" }));
        }
        facts.Add(("Speed", $"{Battle.Match.World.SpeedOf(now.Player[unit], type.Index) * Tide.TicksPerSecond / 1000f:0.#} m/s"));
        facts.Add(("Sight", $"{Battle.Match.World.SightOf(now.Player[unit], type.Index) / 1000} m"));
        if (type.Ammo > 0) facts.Add(("Shots", $"{now.Ammo[unit]} of {type.Ammo}"));
        float room = facts.Sum(f => Room(f)), gap = Math.Min(34, (box.Size.X - room) / Math.Max(1, facts.Count - 1));
        foreach ((string Name, string Value) fact in facts)
        {
            Plain(this, new Vector2(x, y + 32), fact.Name.ToUpper(), 15, Quiet, font: Title);
            Plain(this, new Vector2(x, y + 52), fact.Value, 19, Ink, font: Strong);
            x += Room(fact) + gap;
        }

        static float Room((string Name, string Value) f) => Math.Max(Wide(f.Name.ToUpper(), 15, Title), Wide(f.Value, 19, Strong));
    }

    private static readonly (Act Act, string Name, string Icon, OrderKind Waits)[] Orders =
        [(Act.AttackMove, "Attack", "o-attack", OrderKind.AttackMove), (Act.ReverseMove, "Reverse", "o-back", OrderKind.Reverse), (Act.Stop, "Stop", "o-stop", OrderKind.None), (Act.Scatter, "Scatter", "o-spread", OrderKind.None), (Act.Retreat, "To safety", "o-safe", OrderKind.None), (Act.AwaitTide, "Wait tide", "o-wait", OrderKind.None)];
    private static readonly (Act Act, string Name, string Icon, Stance Stance)[] Stances =
        [(Act.Aggressive, "Chase", "s-chase", Stance.Aggressive), (Act.Guard, "Guard", "s-guard", Stance.Guard), (Act.HoldGround, "Hold", "s-hold", Stance.HoldGround), (Act.HoldFire, "No fire", "s-quiet", Stance.HoldFire)];

    private void PaintOrders(Snapshot now, Rect2 box, int[] same)
    {
        const float high = 60;
        float side = Math.Min(62, (box.Size.X - 12 - 8 * 4) / 10), x = box.Position.X, y = box.End.Y - high + 3;
        Stance stance = Battle.StanceOf(same[0]);
        foreach ((Act act, string name, string icon, OrderKind waits) in Orders) Key(act, name, icon, waits != OrderKind.None && Battle.Pending == waits);
        DrawRect(new Rect2(x + 3, y + 6, 1, high - 12), new Color(Line, 0.8f));
        x += 12;
        foreach ((Act act, string name, string icon, Stance which) in Stances) Key(act, name, icon, which == stance);

        // The sign, what it does in a word, and the key for it.
        void Key(Act act, string name, string icon, bool lit)
        {
            var key = new Rect2(x, y, side, high);
            KeyBox(this, key, Hovers(key), lit);
            Relief(this, icon, new Vector2(key.GetCenter().X, y + 15), 22, lit ? new Color("241400") : Brass.Lightened(0.25f));
            Plain(this, new Vector2(key.GetCenter().X, y + 40), name, 15, lit ? Dark : Ink, HorizontalAlignment.Center, Title);
            Plain(this, new Vector2(key.GetCenter().X, y + 55), Keys.Name(act).Replace("Shift + ", "Sh+").Replace("Ctrl + ", "Ct+").Replace(" + ", "+"), 14, lit ? Dark : Gold, HorizontalAlignment.Center, Strong);
            Button(key, press => Battle.Do(act, press.ShiftPressed), new Tip(Keys.Of(act).Name, Keys.Of(act).Note, act));
            _shown[act] = key;
            x += side + 4;
        }
    }

    /// <summary>A dark card with a golden head that is lit when the ability can be used.</summary>
    private void PaintAbility(Snapshot now, Rect2 box, UnitType type, int[] same)
    {
        int ready = same.Count(i => now.AbilityReady[i] <= now.Tick), soonest = same.Min(i => now.AbilityReady[i]) - now.Tick;
        bool on = same.All(i => now.Locked[i]), hot = Hovers(box), by = same.All(Battle.AutoOf), can = on || ready > 0;
        Part(this, box, new Color("0c1c26"), on ? Sea : can ? hot ? new Color("ffe0a0") : Gold : new Color(Line, 0.6f), can ? 2 : 1);
        var head = new Rect2(box.Position + new Vector2(2, 2), box.Size.X - 4, 36);
        DrawRect(head, on ? new Color("1f6f9e") : can ? hot ? new Color("ffc457") : Gold : new Color("1a2f3b"));
        // While it rests the head fills up again.
        if (!can && soonest > 0) DrawRect(head with { Size = new Vector2(head.Size.X * (1 - Math.Min(1, soonest / (float)Math.Max(1, type.Ability.Rest))), head.Size.Y) }, new Color(Gold, 0.35f));
        Color ink = on || !can ? Ink : new Color("1a1200");
        string name = on ? "LET GO" : type.Ability.Name.ToUpper(), key = Keys.Name(Act.Ability);
        Icon(this, "ability", head.Position + new Vector2(19, 18), 22, ink);
        int size = 24;
        while (size > 18 && Wide(name, size, Title) > head.Size.X - 82) size--;
        Plain(this, head.Position + new Vector2(36, 27), name, size, ink, font: Title);
        float cap = Math.Max(26, Wide(key, 16, Strong) + 14);
        Look.Cap(this, new Vector2(head.End.X - cap - 7, head.Position.Y + 6), key);
        DrawMultilineString(Letters, box.Position + new Vector2(12, 58), on ? $"{type.Ability.Name} is on." : type.Ability.Text + ".", HorizontalAlignment.Left, box.Size.X - 22, 16, 2, Ink);
        string state = on ? "" : ready == 0 ? $"Again in {soonest / Tide.TicksPerSecond + 1} s" : ready < same.Length ? $"{ready} of {same.Length} ready" : "Ready";
        Plain(this, box.Position + new Vector2(12, 112), state, 16, ready == 0 ? Soft : Good, font: Strong);
        Button(box, press => { if (press.ButtonIndex == MouseButton.Right) Battle.Do(Act.OwnAbility); else Battle.Do(Act.Ability, press.ShiftPressed); }, new Tip(on ? "Let go" : type.Ability.Name, type.Ability.Text + ". With Shift it waits its turn.", Act.Ability));
        _shown[Act.Ability] = box;
        // Whether the units decide themselves.
        var self = new Rect2(box.Position.X + 6, box.End.Y - 35, box.Size.X - 12, 29);
        Part(this, self, new Color(1, 1, 1, Hovers(self) ? 0.14f : 0.06f));
        Plain(this, self.Position + new Vector2(8, 20), "Automatic", 16, by ? Ink : Quiet, font: Strong);
        // A signal lamp, as on the bridge of a ship.
        var lamp = new Vector2(self.End.X - 15, self.GetCenter().Y);
        DrawCircle(lamp, 9.5f, Brass.Darkened(0.35f), true, -1, true);
        DrawCircle(lamp, 7, by ? new Color("3fdc68") : new Color("14221a"), true, -1, true);
        DrawCircle(lamp - new Vector2(2, 2), 2, new Color(1, 1, 1, by ? 0.8f : 0.25f), true, -1, true);
        Plain(this, new Vector2(self.End.X - 31, self.Position.Y + 20), by ? "ON" : "OFF", 16, by ? Good : Quiet, HorizontalAlignment.Right, Title);
        Button(self, _ => Battle.Do(Act.OwnAbility), new Tip("Units decide themselves", "They use the ability when they see fit.", Act.OwnAbility));
        _shown[Act.OwnAbility] = self;
    }

    /// <summary>A building: its health, what it is good for, and what stops it. Repair and sell are in the build menu.</summary>
    private void PaintBuilding(Snapshot now, BaseView own, Rect2 box, UnitType type, int[] same)
    {
        int first = same[0];
        float health = same.Average(i => now.Health[i]), y = box.Position.Y + 32;
        Bar(this, new Rect2(box.Position.X, y, 210, 12), health, OfHealth(health));
        Plain(this, new Vector2(box.Position.X + 222, y + 12), $"{Math.Ceiling(health * type.Health)} / {type.Health}", 18, Ink, font: Strong);
        (string state, Color colour) = own.Offline[first] ? ("Stopped by the sea. It goes on when the water leaves.", Sea) : own.NoPower[first] ? ("No power: it does not fire.", Bad)
            : own.Repairing[first] ? ("Being repaired.", Good) : own.LowPower && type.Makes.Length > 0 ? ("Too little power: half speed.", Bad) : own.Legs[first] ? ("Stands on sea legs: takes a third more damage.", Soft)
            : (type.Power > 0 ? $"Makes {type.Power} power." : type.Income > 0 ? $"Earns {Battle.Match.IncomeOf(Battle.Player, type.Index)} a minute." : type.Damage > 0 ? $"{type.Damage} damage every {type.Reload / (float)Tide.TicksPerSecond:0.#} s, up to {Battle.Match.World.RangeOf(Battle.Player, type.Index) / 1000} m." : type.Job, Soft);
        DrawMultilineString(Letters, new Vector2(box.Position.X, y + 38), state, HorizontalAlignment.Left, box.Size.X, 17, 2, colour);
        if (!type.Makes.Any(t => !Battle.Match.World.Types[t].IsBuilding)) return;
        Icon(this, "flag", new Vector2(box.Position.X + 10, box.End.Y - 12), 20, own.Rally[first] >= 0 ? Good : Quiet);
        Plain(this, new Vector2(box.Position.X + 28, box.End.Y - 6), own.Rally[first] >= 0 ? "Right-click moves the flag" : "Right-click: where new units go", 16, Soft);
    }

    /// <summary>What this building works on: the first job large, with how far it is, and the ones behind it.</summary>
    private void PaintWork(BaseView own, Rect2 box, UnitType type, int[] same)
    {
        Part(this, box, new Color(0, 0, 0, 0.32f), new Color(Line, 0.35f));
        JobView[] jobs = [.. own.Jobs.Where(j => same.Contains(j.Maker))];
        if (jobs.Length == 0)
        {
            bool makes = type.Makes.Length > 0;
            Icon(this, makes ? "clock" : "check", box.GetCenter() - new Vector2(0, 16), 34, new Color(Quiet, 0.7f));
            Plain(this, box.GetCenter() + new Vector2(0, 24), makes ? "Nothing to do. Order something in the build menu" : "Works by itself", 17, Quiet, HorizontalAlignment.Center);
            return;
        }
        JobView job = jobs[0];
        UnitType made = Battle.Match.World.Types[job.Type];
        bool ready = job.State == JobState.Ready, stuck = job.State is JobState.NoMoney or JobState.ArmyFull or JobState.NoPad or JobState.NeedsBuilding;
        var large = new Rect2(box.Position + new Vector2(8, 8), 124, 86);
        Photo(this, made, large, Colors.White);
        DrawRect(large, ready ? Good : new Color(Line, 0.7f), false, 1.5f);
        float x = large.End.X + 14, room = box.End.X - 12 - x;
        Plain(this, new Vector2(x, box.Position.Y + 26), stuck ? "WAITING" : ready ? "READY" : "NOW", 16, stuck ? Gold : ready ? Good : Sea, font: Title);
        Plain(this, new Vector2(x, box.Position.Y + 51), made.Name.ToUpper(), 24, Ink, font: Title);
        Plain(this, new Vector2(box.End.X - 12, box.Position.Y + 51), BuildMenu.StateOf(job), stuck ? 18 : 25, stuck ? Gold : ready ? Good : Ink, HorizontalAlignment.Right, Title);
        Bar(this, new Rect2(x, box.Position.Y + 64, room, 12), job.Share, stuck ? Gold : Sea);
        Plain(this, new Vector2(x, box.Position.Y + 94), ready ? "Click it to find a place" : "Right-click cancels", 15, Quiet);
        Button(large, press => Click(press, job), new Tip(made.Name, About(own, job)));
        const float wide = 56;
        float left = box.Position.X + 8, low = box.End.Y - 52;
        for (int n = 1; n < Math.Min(jobs.Length, 7); n++)
        {
            JobView next = jobs[n];
            UnitType waits = Battle.Match.World.Types[next.Type];
            var tile = new Rect2(left, low, wide, 44);
            Photo(this, waits, tile, new Color(0.80f, 0.84f, 0.88f), 0.42f, 1.25f);
            if (next.Share > 0) Bar(this, new Rect2(tile.Position.X, tile.End.Y - 5, wide, 5), next.Share, Sea);
            DrawRect(tile, Hovers(tile) ? Ink : new Color(Line, 0.6f), false, 1.2f);
            Button(tile, press => Click(press, next), new Tip(waits.Name, About(own, next)));
            left += wide + 5;
        }
        if (jobs.Length == 1) Plain(this, new Vector2(box.Position.X + 10, low + 28), "Nothing waits behind it", 16, new Color(Quiet, 0.8f));
        else if (jobs.Length > 7) Plain(this, new Vector2(left + 2, low + 28), $"+{jobs.Length - 7}", 18, Quiet, font: Strong);

        void Click(InputEventMouseButton press, JobView job) { if (press.ButtonIndex == MouseButton.Right) Battle.CancelJob(job.Type); else if (job.State == JobState.Ready) Battle.StartPlacing(job.Type); }
    }

    private string About(BaseView own, JobView job) => job.State switch
    {
        JobState.Ready => "Ready. Click to find a place.", JobState.NoMoney => "Waits for money.", JobState.ArmyFull => "The army is full.", JobState.NoPad => "Needs a free place on an airfield.", JobState.WaitsForEbb => "Finished. It drives out when the water is gone.", JobState.NeedsBuilding => $"Needs {Battle.Match.World.Types[own.Missing[job.Type] is >= 0 and var need ? need : job.Type].Name}.", _ => $"Ready in {Minutes(job.TicksLeft)}. A right-click cancels.",
    };

    /// <summary>
    /// A strip with keys at the bottom. While an order waits for a place it says what the mouse does then; otherwise it shows
    /// the first keys to know, until the player has found the way around.
    /// </summary>
    private void PaintHelp(Snapshot now)
    {
        string esc = "Right-click", title = "";
        (string Key, string Text)[] keys;
        if (Battle.Aiming >= 0) (title, keys) = ("Choose a target", [("Left-click", "launch"), (esc, "cancel")]);
        else if (Battle.Placing >= 0) (title, keys) = ($"Place the {Battle.Match.World.Types[Battle.Placing].Name}", [("Left-click", "build here"), (esc, "cancel")]);
        else if (Battle.Tool != Tool.None) (title, keys) = (Battle.Tool == Tool.Sell ? "Sell" : "Repair", [("Left-click", "a building"), (esc, "cancel")]);
        else if (Battle.Pending is OrderKind.AttackMove or OrderKind.Reverse or OrderKind.Move) (title, keys) = (Battle.Pending switch { OrderKind.AttackMove => "Attack-move", OrderKind.Reverse => "Reverse", _ => "Force move" }, [("Left-click", "a place"), ("Shift", "more places"), (esc, "cancel")]);
        else if (Battle.Selected.Count > 0 || now.Tick > HelpTicks || Battle.OrdersGiven > 8) return;
        else keys = [("Drag", "select"), (Keys.Name(Act.Army), "whole army"), ("Right-click", "move, attack"), (Keys.Name(Act.AttackMove), "attack-move"), (Keys.Name(Act.Retreat), "to safe ground"), ("Esc", "menu")];

        if (Battle.Placing >= 0 && Battle.PlaceGround is Footing.Floods or Footing.Deep && !Battle.Match.World.Types[Battle.Placing].OnWater && !Battle.Match.World.Types[Battle.Placing].OnVent)
            keys = [keys[0], (Keys.Name(Act.Ability), Battle.PlaceOnLegs ? "without legs" : "on legs above the sea"), keys[1]];
        float head = title == "" ? 0 : Wide(title.ToUpper(), 20, Title) + 22, wide = head + keys.Sum(k => Room(k)) + 16;
        float right = Battle.Base != null ? Hud.MapFrame.Position.X - 8 : Size.X - 16, y = Battle.Selected.Count > 0 ? Card.Position.Y - GroupBar.High - 64 : Size.Y - 58;
        var box = new Rect2(Mathf.Clamp(Size.X / 2 - wide / 2, 16, Math.Max(16, right - wide)), y, wide, 46);
        Box(this, box);
        Area(box);
        float x = box.Position.X + 18;
        if (title != "") Plain(this, new Vector2(x, y + 30), title.ToUpper(), 20, Gold, font: Title);
        x += head;
        foreach ((string key, string text) in keys)
        {
            float cap = Look.Cap(this, new Vector2(x, y + 11), key);
            Plain(this, new Vector2(x + cap + 7, y + 29), text, 17, Ink);
            x += Room((key, text));
        }

        static float Room((string Key, string Text) f) => Math.Max(26, Wide(f.Key, 16, Strong) + 14) + Wide(f.Text, 17) + 25;
    }
}
