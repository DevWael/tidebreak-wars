using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The unit card: a picture of the leading type, a tile for each selected unit, buttons for the orders and stances, and the
/// ability. Everything on it can be clicked, so a player can start without knowing one key.
/// </summary>
public sealed partial class SelectionPanel(Hud hud) : HudPart(hud)
{
    private const int WideCard = 884, High = 172, Pad = 16, AbilityWide = 206, PictureWide = 168;
    private const int HelpTicks = 150 * Tide.TicksPerSecond;

    public Rect2 Card => new(Mathf.Max(16, Size.X / 2 - WideCard / 2), Size.Y - High - 12, WideCard, High);

    /// <summary>The buttons as they are drawn now, for the self-test.</summary>
    public IReadOnlyDictionary<Act, Rect2> Buttons => _shown;
    private readonly Dictionary<Act, Rect2> _shown = [];

    protected override void Paint(Snapshot now)
    {
        _shown.Clear();
        if (Battle.Selected.Count == 0) { PaintHelp(now); return; }
        Rect2 card = Card;
        Box(this, card);
        Area(card);
        UnitType type = Battle.SubgroupType;
        int[] same = [.. Battle.Selected.Where(i => now.Type[i] == type.Index).Order()];
        if (same.Length == 0) return;
        PaintPicture(card, type, same.Length);
        var middle = new Rect2(card.Position.X + Pad + PictureWide + 14, card.Position.Y + Pad, WideCard - PictureWide - AbilityWide - Pad * 2 - 28, High - Pad * 2);
        PaintTitle(now, middle, type, same);
        if (Battle.Selected.Count == 1) PaintNumbers(now, middle, type, same[0]); else PaintTiles(now, middle);
        PaintOrders(now, middle, same);
        PaintAbility(now, new Rect2(card.End.X - Pad - AbilityWide, middle.Position.Y, AbilityWide, middle.Size.Y), type, same);
    }

    private void PaintPicture(Rect2 card, UnitType type, int count)
    {
        var frame = new Rect2(card.Position.X + Pad, card.Position.Y + Pad, PictureWide, High - Pad * 2);
        if (Portrait(type) is { } picture) DrawTextureRect(picture, frame, false);
        else { DrawRect(frame, new Color("143040")); Icon(this, Icons.Of(type), frame.GetCenter() - new Vector2(0, 10), 76, Quiet); }
        var strip = new Rect2(frame.Position.X, frame.End.Y - 28, frame.Size.X, 28);
        DrawRect(strip, new Color(Dark, 0.80f));
        Plain(this, strip.Position + new Vector2(9, 21), type.Name.ToUpper(), 19, Ink, font: Title);
        if (count > 1) Plain(this, strip.Position + new Vector2(strip.Size.X - 8, 20), $"x{count}", 17, Gold, HorizontalAlignment.Right, Strong);
        DrawRect(frame, new Color(Line, Hovers(frame) ? 0.9f : 0.5f), false, 1.5f);
        bool more = Battle.Selected.Select(i => Battle.Now.Type[i]).Distinct().Count() > 1;
        Button(frame, _ => Battle.Do(more ? Act.NextType : Act.SameType), more ? new Tip("Next unit type", "The ability button is for this type.", Act.NextType) : new Tip(Keys.Of(Act.SameType).Name, "", Act.SameType));
    }

    private void PaintTitle(Snapshot now, Rect2 box, UnitType type, int[] same)
    {
        string waiting = Battle.Pending switch { OrderKind.AttackMove => "ATTACK-MOVE: CLICK A PLACE", OrderKind.Reverse => "REVERSE: CLICK A PLACE", OrderKind.Move => "FORCE MOVE: CLICK A PLACE", _ => "" };
        string title = waiting != "" ? waiting : Battle.Selected.Count == 1 ? type.Name.ToUpper() : $"{Battle.Selected.Count} UNITS SELECTED";
        Plain(this, box.Position + new Vector2(0, 20), title, 25, waiting != "" ? Gold : Ink, font: Title);
        if (waiting != "") return;
        // What most of them are doing.
        (string text, bool tide) = same.Select(i => (Doing(now, i), now.WaitsForTide[i])).GroupBy(d => d).MaxBy(g => g.Count())!.Key;
        Plain(this, box.Position + new Vector2(box.Size.X, 19), text, 17, tide ? Sea : Quiet, HorizontalAlignment.Right);
    }

    private static string Doing(Snapshot now, int i) => now.Caught[i] ? now.Kind[i] == Mover.Ship ? "Aground" : "Swamped" : now.WaitsForTide[i] ? "Waits for the sea" : now.Locked[i] ? "Locked down" : now.Order[i] switch
    {
        OrderKind.Move => "Moving", OrderKind.AttackMove => "Attack-moving", OrderKind.Attack => "Attacking", OrderKind.Retreat => "Going to safe ground", OrderKind.Reverse => "Reversing",
        OrderKind.ForceFire => "Shelling a place", OrderKind.AwaitTide => "Waits for the sea", _ => now.Aim[i] >= 0 ? "Fighting" : "Ready",
    };

    /// <summary>A tile for each unit in two rows. The more there are, the narrower they get.</summary>
    private void PaintTiles(Snapshot now, Rect2 box)
    {
        int[] units = [.. Battle.Selected.OrderBy(i => now.Type[i]).ThenBy(i => i)];
        int columns = Math.Max(14, (units.Length + 1) / 2);
        float wide = box.Size.X / columns, high = 32;
        for (int n = 0; n < units.Length; n++)
        {
            int unit = units[n];
            bool leads = now.Type[unit] == Battle.Subgroup;
            var tile = new Rect2(box.Position.X + n % columns * wide, box.Position.Y + 30 + n / columns * (high + 3), wide - 2.5f, high);
            bool hot = Hovers(tile);
            Part(this, tile, leads ? new Color("24506f") : new Color("142733"), hot ? Ink : leads ? new Color("5aa9d6", 0.8f) : new Color(Line, 0.25f));
            if (wide > 20) Icon(this, Icons.Of(Battle.Match.World.Types[now.Type[unit]]), tile.GetCenter() - new Vector2(0, 4), 22, leads ? Ink : Quiet);
            Bar(this, new Rect2(tile.Position.X + 2, tile.End.Y - 6, tile.Size.X - 4, 4), now.Health[unit], OfHealth(now.Health[unit]));
            if (now.Caught[unit] && Clock % 0.8 < 0.5) DrawRect(tile, new Color(Danger, 0.4f));
            Button(tile, press =>
            {
                if (Battle.HoldsCtrl(press)) Battle.SelectOnly(i => Battle.Now.Type[i] == now.Type[unit]); // on a Mac this comes as a right-click
                else if (press.ButtonIndex == MouseButton.Right) Battle.Deselect(unit);
                else Battle.SelectOnly(unit);
            });
        }
    }

    /// <summary>One unit alone shows its numbers.</summary>
    private void PaintNumbers(Snapshot now, Rect2 box, UnitType type, int unit)
    {
        Color text = new("c9dae2");
        Vector2 at = box.Position + new Vector2(0, 45);
        Bar(this, new Rect2(at.X, at.Y - 12, 190, 10), now.Health[unit], OfHealth(now.Health[unit]));
        Plain(this, at + new Vector2(202, -1), $"{Math.Ceiling(now.Health[unit] * type.Health)} of {type.Health}", 17, Ink, font: Strong);
        if (type.Damage > 0)
        {
            int[] against = [.. Enum.GetValues<Armour>().Select(a => type.Prefers[(int)a])];
            string best = ((Armour)Array.IndexOf(against, against.Max())) switch { Armour.Infantry => "infantry", Armour.Light => "light vehicles", Armour.Heavy => "tanks", Armour.Hull => "ships", _ => "aircraft" };
            Plain(this, at + new Vector2(0, 24), $"{type.Damage} damage every {type.Reload / (float)Tide.TicksPerSecond:0.#} s, up to {type.Range / 1000} m. Best against {best}", 16, text);
        }
        string sea = type.Mover switch { Mover.Land => "Drowns on the flats at Flood", Mover.Ship => "Runs aground at Ebb", Mover.Hover => "Goes over land and sea", _ => "" };
        Icon(this, type.Mover == Mover.Ship ? "anchor" : "wave", at + new Vector2(8, 41), 17, Sea);
        Plain(this, at + new Vector2(24, 46), $"{sea}.  {type.Speed * Tide.TicksPerSecond / 1000f:0.#} m a second, sees {type.Sight / 1000} m", 16, text);
    }

    private static readonly (Act Act, string Icon, OrderKind Waits)[] Orders =
        [(Act.AttackMove, "fight", OrderKind.AttackMove), (Act.ReverseMove, "reverse", OrderKind.Reverse), (Act.Stop, "stop", OrderKind.None), (Act.Scatter, "scatter", OrderKind.None), (Act.Retreat, "home", OrderKind.None), (Act.AwaitTide, "wave", OrderKind.None)];
    private static readonly (Act Act, string Icon, Stance Stance)[] Stances =
        [(Act.Aggressive, "chase", Stance.Aggressive), (Act.Guard, "shield", Stance.Guard), (Act.HoldGround, "hold", Stance.HoldGround), (Act.HoldFire, "silent", Stance.HoldFire)];

    private void PaintOrders(Snapshot now, Rect2 box, int[] same)
    {
        const int side = 36;
        float x = box.Position.X, y = box.End.Y - side + 2;
        foreach ((Act act, string icon, OrderKind waits) in Orders) Key(act, icon, waits != OrderKind.None && Battle.Pending == waits);
        x += 16;
        Stance stance = Battle.StanceOf(same[0]);
        foreach ((Act act, string icon, Stance which) in Stances) Key(act, icon, which == stance);

        void Key(Act act, string icon, bool lit)
        {
            var key = new Rect2(x, y, side, side);
            KeyBox(this, key, Hovers(key), lit);
            Icon(this, icon, key.GetCenter(), 21, lit ? Dark : Ink);
            Button(key, press => Battle.Do(act, press.ShiftPressed), new Tip(Keys.Of(act).Name, Keys.Of(act).Note, act));
            _shown[act] = key;
            x += side + 5;
        }
    }

    private void PaintAbility(Snapshot now, Rect2 box, UnitType type, int[] same)
    {
        (string name, string text) = type.Ability switch
        {
            Ability.LockDown => ("LOCK DOWN", "+40% range, no movement"), Ability.SurgeBoost => ("SURGE BOOST", "60% faster for 4 seconds"), _ => ("", ""),
        };
        if (name == "")
        {
            Part(this, box, new Color(1, 1, 1, 0.03f), new Color(Line, 0.25f));
            Plain(this, box.GetCenter() + new Vector2(0, 5), "No ability", 17, new Color(Quiet, 0.7f), HorizontalAlignment.Center);
            return;
        }
        int ready = same.Count(i => now.AbilityReady[i] <= now.Tick), soonest = same.Min(i => now.AbilityReady[i]) - now.Tick;
        bool on = same.All(i => now.Locked[i]), hot = Hovers(box), by = same.All(Battle.AutoOf);
        Color ink = on || ready == 0 ? Ink : new Color("1a1200");
        Part(this, box, on ? new Color("1f5f8a") : ready == 0 ? new Color("1a2c37") : hot ? new Color("ffc457") : Gold, on ? Sea : ready == 0 ? new Color(Line, 0.5f) : new Color("ffe0a0"), 1.5f);
        if (ready == 0 && soonest > 0)
        {
            // It fills up again from the bottom.
            float share = 1 - Math.Min(1, soonest / (float)((type.Ability == Ability.SurgeBoost ? 20 : 2) * Tide.TicksPerSecond));
            DrawRect(new Rect2(box.Position.X + 2, box.End.Y - 2 - (box.Size.Y - 4) * share, box.Size.X - 4, (box.Size.Y - 4) * share), new Color(Gold, 0.28f));
        }
        Icon(this, "ability", box.Position + new Vector2(24, 26), 28, ink);
        string key = Keys.Name(Act.Ability);
        float room = Wide(key, 18, Strong) + 16;
        var cap = new Rect2(box.End.X - room - 10, box.Position.Y + 12, room, 26);
        Part(this, cap, new Color(Dark, 0.85f));
        Plain(this, new Vector2(cap.GetCenter().X, cap.Position.Y + 20), key, 18, Gold, HorizontalAlignment.Center, Strong);
        Plain(this, box.Position + new Vector2(12, 72), on ? "LET GO" : name, 27, ink, font: Title);
        Plain(this, box.Position + new Vector2(12, 92), on ? "Tanks are locked down" : text, 15, new Color(ink, 0.85f));
        string state = on ? "" : ready == 0 ? $"In {soonest / Tide.TicksPerSecond + 1} s" : ready < same.Length ? $"{ready} of {same.Length} ready" : "";
        Button(box, press => { if (press.ButtonIndex == MouseButton.Right) Battle.Do(Act.OwnAbility); else Battle.Do(Act.Ability, press.ShiftPressed); }, new Tip(on ? "Let go of the ground" : name[..1] + name[1..].ToLower(), text + ". With Shift it waits its turn.", Act.Ability));
        _shown[Act.Ability] = box;
        // Whether the units decide themselves.
        var self = new Rect2(box.Position.X + 8, box.End.Y - 33, box.Size.X - 16, 26);
        Part(this, self, new Color(Dark, Hovers(self) ? 0.95f : 0.8f), by ? Good : null);
        Plain(this, self.Position + new Vector2(9, 19), by ? "By itself: on" : "By itself: off", 15, by ? Good : Ink, font: Strong);
        if (state != "") Plain(this, self.Position + new Vector2(self.Size.X - 9, 19), state, 15, Ink, HorizontalAlignment.Right, Strong);
        Button(self, _ => Battle.Do(Act.OwnAbility), new Tip("Units decide themselves", "They use the ability when they see fit.", Act.OwnAbility));
        _shown[Act.OwnAbility] = self;
    }

    /// <summary>With nothing selected: the first keys to know, until the player has found the way around.</summary>
    private void PaintHelp(Snapshot now)
    {
        if (now.Tick > HelpTicks && Battle.OrdersGiven > 8) return;
        (string Key, string Text)[] first = [("Drag", "select units"), (Keys.Name(Act.Army), "the whole army"), ("Right-click", "move, attack"), (Keys.Name(Act.AttackMove), "attack-move"), ("Shift", "queue orders"), (Keys.Name(Act.Retreat), "to safe ground"), ("Esc", "all keys")];
        float wide = first.Sum(f => Room(f)) + 24;
        var box = new Rect2(Size.X / 2 - wide / 2, Size.Y - 58, wide, 46);
        Box(this, box);
        Area(box);
        float x = box.Position.X + 18;
        foreach ((string key, string text) in first)
        {
            var cap = new Rect2(x, box.Position.Y + 11, Wide(key, 16, Strong) + 14, 24);
            Part(this, cap, new Color(1, 1, 1, 0.10f), new Color(Gold, 0.7f));
            Plain(this, cap.Position + new Vector2(7, 18), key, 16, Gold, font: Strong);
            Plain(this, new Vector2(cap.End.X + 7, box.Position.Y + 29), text, 16, Ink);
            x += Room((key, text));
        }

        static float Room((string Key, string Text) f) => Wide(f.Key, 16, Strong) + Wide(f.Text, 16) + 40;
    }
}
