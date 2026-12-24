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
        if (type.IsBuilding && Battle.Base is { } own) { PaintBuilding(now, own, middle, type, same, new Rect2(card.End.X - Pad - AbilityWide, middle.Position.Y, AbilityWide, middle.Size.Y)); return; }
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
        string title = waiting != "" ? waiting : Battle.Selected.Count == 1 || type.IsBuilding && same.Length == Battle.Selected.Count ? type.Name.ToUpper() : $"{Battle.Selected.Count} UNITS SELECTED";
        Plain(this, box.Position + new Vector2(0, 20), title, 25, waiting != "" ? Gold : Ink, font: Title);
        if (waiting != "" || type.IsBuilding) return;
        // What most of them are doing.
        (string text, bool tide) = same.Select(i => (Doing(now, i), now.WaitsForTide[i])).GroupBy(d => d).MaxBy(g => g.Count())!.Key;
        Plain(this, box.Position + new Vector2(box.Size.X, 19), text, 17, tide ? Sea : text.StartsWith("Found") ? Bad : Quiet, HorizontalAlignment.Right);
    }

    private static readonly string[] RankNames = ["New", "Seasoned", "Veteran", "Elite"];

    private string Doing(Snapshot now, int i) => now.Hacks.FirstOrDefault(h => h.Hacker == i, new HackView(-1, -1, false, 0, 0, false)) is { Building: >= 0 } hack ? hack.Done ? "Holds the link: do not move" : "Breaking in" : Battle.Match.World.Types[now.Type[i]].Hacks > 0 && now.Aim[i] >= 0 ? now.Moving[i] ? "Keeps away from the enemy" : "No way in now, waits" : now.Caught[i] ? now.Kind[i] == Mover.Ship ? "Aground" : "Swamped" : now.Swims[i] ? "Swimming, cannot fight" : now.Exposed[i] ? "Found by the enemy" : now.Silent[i] ? "Silent, hides" : now.Landed[i] ? "On the airfield" : now.WaitsForTide[i] ? "Waits for the sea" : now.Locked[i] ? "Holds its ground" : now.Order[i] switch
    {
        OrderKind.Move => "Moving", OrderKind.AttackMove => "Attack-moving", OrderKind.Attack => "Attacking", OrderKind.Retreat => "Going to safe ground", OrderKind.Reverse => "Reversing",
        OrderKind.ForceFire => "Shelling a place", OrderKind.AwaitTide => "Waits for the sea", _ => now.Aim[i] >= 0 ? "Fighting" : now.Depths[i] switch { Depth.Under => "Lies in wait", Depth.Shallow => "Too shallow to hide", _ => "Ready" },
    };

    /// <summary>A tile for each unit in two rows. The more there are, the narrower they get.</summary>
    private void PaintTiles(Snapshot now, Rect2 box)
    {
        int[] units = [.. Battle.Selected.OrderBy(i => now.Type[i]).ThenBy(i => i)];
        int columns = Math.Max(14, (units.Length + 1) / 2);
        float wide = box.Size.X / columns, gap = Math.Min(2.5f, wide * 0.25f);
        const float high = 32, top = 30;
        for (int n = 0; n < units.Length; n++)
        {
            int unit = units[n];
            bool leads = now.Type[unit] == Battle.Subgroup;
            float health = now.Health[unit];
            var tile = new Rect2(box.Position.X + n % columns * wide, box.Position.Y + top + n / columns * (high + 3), wide - gap, high);
            if (wide > 15)
            {
                Part(this, tile, leads ? new Color("24506f") : new Color("142733"), Hovers(tile) ? Ink : leads ? new Color("5aa9d6", 0.8f) : new Color(Line, 0.25f));
                if (wide > 20) Icon(this, Icons.Of(Battle.Match.World.Types[now.Type[unit]]), tile.GetCenter() - new Vector2(0, 4), 22, leads ? Ink : Quiet);
                Bar(this, new Rect2(tile.Position.X + 2, tile.End.Y - 6, tile.Size.X - 4, 4), health, OfHealth(health));
                if (now.Rank[unit] > 0) UnitBars.Chevrons(this, new Vector2(tile.End.X - 7, tile.Position.Y + 7), now.Rank[unit], 0.7f);
            }
            else
            {
                // A crowd: each one is a thin column as high as its health. Round corners would cost more time than the whole rest of the screen.
                DrawRect(tile, leads ? new Color("24506f") : new Color("142733"));
                DrawRect(new Rect2(tile.Position.X, tile.End.Y - high * health, tile.Size.X, high * health), new Color(OfHealth(health), leads ? 0.9f : 0.55f));
            }
            if (now.Caught[unit] && Clock % 0.8 < 0.5) DrawRect(tile, new Color(Danger, 0.4f));
        }
        Button(new Rect2(box.Position.X, box.Position.Y + top, box.Size.X, high * 2 + 3), press =>
        {
            int n = (int)((press.Position.X - box.Position.X) / wide) + (press.Position.Y - box.Position.Y - top > high + 1.5f ? columns : 0);
            if (n < 0 || n >= units.Length) return;
            int unit = units[n];
            if (Battle.HoldsCtrl(press)) Battle.SelectOnly(i => Battle.Now.Type[i] == Battle.Now.Type[unit]); // on a Mac this comes as a right-click
            else if (press.ButtonIndex == MouseButton.Right) Battle.Deselect(unit);
            else Battle.SelectOnly(unit);
        });
    }

    /// <summary>One unit alone shows its numbers.</summary>
    private void PaintNumbers(Snapshot now, Rect2 box, UnitType type, int unit)
    {
        Color text = new("c9dae2");
        Vector2 at = box.Position + new Vector2(0, 45);
        Bar(this, new Rect2(at.X, at.Y - 12, 190, 10), now.Health[unit], OfHealth(now.Health[unit]));
        Plain(this, at + new Vector2(202, -1), $"{Math.Ceiling(now.Health[unit] * type.Health)} of {type.Health}" + (type.Ammo > 0 ? $"      {now.Ammo[unit]} of {type.Ammo} shots" : ""), 17, Ink, font: Strong);
        if (type.Damage > 0)
        {
            int[] against = [.. Enum.GetValues<Armour>().Select(a => type.Prefers[(int)a])];
            string best = ((Armour)Array.IndexOf(against, against.Max())) switch { Armour.Infantry => "infantry", Armour.Light => "light vehicles", Armour.Heavy => "tanks", Armour.Hull => "ships", _ => "aircraft" };
            Plain(this, at + new Vector2(0, 24), $"{type.Damage} damage every {type.Reload / (float)Tide.TicksPerSecond:0.#} s, up to {Battle.Match.World.RangeOf(now.Player[unit], type.Index) / 1000} m. Best against {best}", 16, text);
        }
        if (type.Hacks > 0) Plain(this, at + new Vector2(0, 24), $"Stops enemy buildings up to {type.Hacks / 1000} m away. A hit on it cuts the link", 16, text);
        // What it has learned, and how far it is on the way to the next level.
        if (now.Rank[unit] > 0 || now.Learned[unit] > 0.02f)
        {
            int rank = now.Rank[unit];
            var place = new Rect2(box.Position.X + 318, box.Position.Y + 28, box.Size.X - 318, 24);
            if (rank > 0) UnitBars.Chevrons(this, place.Position + new Vector2(9, 9), rank, 1.35f);
            Plain(this, place.Position + new Vector2(rank > 0 ? 22 : 0, 14), RankNames[rank], 16, rank > 0 ? Gold : Quiet, font: Strong);
            if (rank < World.Ranks) Bar(this, new Rect2(place.Position.X, place.End.Y - 4, place.Size.X, 3), now.Learned[unit], Gold);
            string next = rank == World.Ranks ? "It also repairs itself when it is left in peace." : $"The bar shows how near the next level is: +{World.SkillOf(rank + 1) - 100}% damage and {100 - World.GuileOf(rank + 1)}% less harm. What counts is what it destroys, at 2, 4 and 7 times its own price.";
            Button(place, _ => { }, new Tip(rank == 0 ? "A new crew" : $"{RankNames[rank]}: +{World.SkillOf(rank) - 100}% damage, {100 - World.GuileOf(rank)}% less harm", next));
        }
        string sea = type.Mover switch { Mover.Land => "Drowns on the flats at Flood", Mover.Ship => "Runs aground at Ebb", Mover.Hover => "Goes over land and sea", Mover.Foot => "Swims, but cannot fight then", Mover.Air => "Flies over land and sea", _ => "" };
        if (type.Dives > 0) sea = now.Depths[unit] switch { Depth.Under => now.Exposed[unit] ? "Under water, but the enemy has found it" : $"Under water: found only within {type.Dives / 1000} m", Depth.Up => "Dives again when its gun is silent", _ => $"Needs {World.DiveDepth / 1000f:0.#} m of water to hide" };
        else if (type.Sonar > 0) sea = $"Hears submarines within {type.Sonar / 1000} m";
        Icon(this, type.Mover == Mover.Ship ? "anchor" : "wave", at + new Vector2(8, 41), 17, Sea);
        Plain(this, at + new Vector2(24, 46), $"{sea}.  {Battle.Match.World.SpeedOf(now.Player[unit], type.Index) * Tide.TicksPerSecond / 1000f:0.#} m/s, sees {Battle.Match.World.SightOf(now.Player[unit], type.Index) / 1000} m", 16, text);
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
        (string name, string text) = (type.Ability.Name.ToUpper(), type.Ability.Text);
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
            float share = 1 - Math.Min(1, soonest / (float)Math.Max(1, type.Ability.Rest));
            DrawRect(new Rect2(box.Position.X + 2, box.End.Y - 2 - (box.Size.Y - 4) * share, box.Size.X - 4, (box.Size.Y - 4) * share), new Color(Gold, 0.28f));
        }
        Icon(this, "ability", box.Position + new Vector2(24, 26), 28, ink);
        string key = Keys.Name(Act.Ability);
        float room = Wide(key, 18, Strong) + 16;
        var cap = new Rect2(box.End.X - room - 10, box.Position.Y + 12, room, 26);
        Part(this, cap, new Color(Dark, 0.85f));
        Plain(this, new Vector2(cap.GetCenter().X, cap.Position.Y + 20), key, 18, Gold, HorizontalAlignment.Center, Strong);
        Plain(this, box.Position + new Vector2(12, 72), on ? "LET GO" : name, name.Length > 12 ? 22 : 27, ink, font: Title);
        Plain(this, box.Position + new Vector2(12, 92), on ? $"{type.Ability.Name} is on" : text, Wide(text, 15) > box.Size.X - 20 ? 12 : 15, new Color(ink, 0.85f));
        string state = on ? "" : ready == 0 ? $"In {soonest / Tide.TicksPerSecond + 1} s" : ready < same.Length ? $"{ready} of {same.Length} ready" : "";
        Button(box, press => { if (press.ButtonIndex == MouseButton.Right) Battle.Do(Act.OwnAbility); else Battle.Do(Act.Ability, press.ShiftPressed); }, new Tip(on ? "Let go" : type.Ability.Name, text + ". With Shift it waits its turn.", Act.Ability));
        _shown[Act.Ability] = box;
        // Whether the units decide themselves.
        var self = new Rect2(box.Position.X + 8, box.End.Y - 33, box.Size.X - 16, 26);
        Part(this, self, new Color(Dark, Hovers(self) ? 0.95f : 0.8f), by ? Good : null);
        Plain(this, self.Position + new Vector2(9, 19), by ? "By itself: on" : "By itself: off", 15, by ? Good : Ink, font: Strong);
        if (state != "") Plain(this, self.Position + new Vector2(self.Size.X - 9, 19), state, 15, Ink, HorizontalAlignment.Right, Strong);
        Button(self, _ => Battle.Do(Act.OwnAbility), new Tip("Units decide themselves", "They use the ability when they see fit.", Act.OwnAbility));
        _shown[Act.OwnAbility] = self;
    }

    /// <summary>A building: its health, what stops it, what it is making, and the tools.</summary>
    private void PaintBuilding(Snapshot now, BaseView own, Rect2 box, UnitType type, int[] same, Rect2 side)
    {
        int first = same[0];
        Color text = new("c9dae2");
        Vector2 at = box.Position + new Vector2(0, 45);
        float health = same.Average(i => now.Health[i]);
        Bar(this, new Rect2(at.X, at.Y - 12, 190, 10), health, OfHealth(health));
        Plain(this, at + new Vector2(202, -1), $"{Math.Ceiling(health * type.Health)} of {type.Health}", 17, Ink, font: Strong);
        (string state, Color colour) = own.Hacked[first] > 0 ? ($"Hacked for {own.Hacked[first] / Tide.TicksPerSecond + 1} s more. One hit on the hacker ends it, a jammer keeps him out.", Bad) : own.Offline[first] ? ("Stopped by the sea. It goes on when the water leaves.", Sea) : own.NoPower[first] ? ("No power: it does not fire.", Bad)
            : own.Repairing[first] ? ("Being repaired.", Good) : own.LowPower && type.Makes.Length > 0 ? ("Too little power: half speed.", Bad) : own.Legs[first] ? ("Stands on sea legs: takes a third more damage.", text)
            : (type.Power > 0 ? $"Makes {type.Power} power." : type.Income > 0 ? $"Earns {Battle.Match.IncomeOf(Battle.Player, type.Index)} a minute." : type.Damage > 0 ? $"{type.Damage} damage every {type.Reload / (float)Tide.TicksPerSecond:0.#} s, up to {Battle.Match.World.RangeOf(Battle.Player, type.Index) / 1000} m." : "", text);
        Plain(this, at + new Vector2(0, 21), state, 16, colour);
        // What this building works on, the first job large.
        JobView[] jobs = [.. own.Jobs.Where(j => same.Contains(j.Maker))];
        float x = at.X, y = at.Y + 32;
        foreach ((JobView job, int n) in jobs.Take(9).Select((j, n) => (j, n)))
        {
            UnitType made = Battle.Match.World.Types[job.Type];
            var tile = new Rect2(x, y, 48, 38);
            DrawRect(tile, new Color("0b1b25"));
            if (Portrait(made) is { } photo) DrawTextureRectRegion(photo, tile, new Rect2(0, photo.GetHeight() * 0.04f, photo.GetWidth(), photo.GetWidth() * 38f / 48), n == 0 ? Colors.White : new Color(0.6f, 0.65f, 0.7f));
            else Icon(this, Icons.Of(made), tile.GetCenter(), 26, Quiet);
            if (job.State != JobState.Ready) Bar(this, new Rect2(tile.Position.X, tile.End.Y - 4, tile.Size.X, 4), job.Share, job.State is JobState.NoMoney or JobState.ArmyFull ? Gold : Sea);
            DrawRect(tile, job.State == JobState.Ready ? Good : new Color(Line, 0.6f), false, 1.2f);
            Button(tile, press => { if (press.ButtonIndex == MouseButton.Right) Battle.CancelJob(job.Type); else if (job.State == JobState.Ready) Battle.StartPlacing(job.Type); }, new Tip(made.Name, job.State switch
            {
                JobState.Ready => "Ready. Click to find a place.", JobState.NoMoney => "Waits for money.", JobState.ArmyFull => "The army is full.", JobState.NoPad => "Needs a free place on an airfield.", JobState.WaitsForEbb => "Finished. It drives out when the water is gone.", JobState.NeedsBuilding => $"Needs {Battle.Match.World.Types[own.Missing[job.Type] is >= 0 and var need ? need : job.Type].Name}.", _ => $"Ready in {Minutes(job.TicksLeft)}. A right-click cancels.",
            }));
            x += 51;
        }
        if (jobs.Length > 9) Plain(this, new Vector2(x + 4, y + 25), $"+{jobs.Length - 9}", 17, Quiet, font: Strong);
        if (type.Makes.Any(t => !Battle.Match.World.Types[t].IsBuilding)) Plain(this, box.Position + new Vector2(0, box.Size.Y - 4), own.Rally[first] >= 0 ? "New units go to the flag. Right-click moves it." : "Right-click: where new units go.", 15, Quiet);

        float high = (side.Size.Y - 8) / 2;
        PaintTool(new Rect2(side.Position, side.Size.X, high), Tool.Repair, own.Repairing[first] ? "STOP REPAIR" : "REPAIR", "repair", Act.Repair, health < 1);
        PaintTool(new Rect2(side.Position.X, side.End.Y - high, side.Size.X, high), Tool.Sell, "SELL", "sell", Act.Sell, true);

        void PaintTool(Rect2 key, Tool tool, string name, string icon, Act act, bool works)
        {
            KeyBox(this, key, Hovers(key), false, works);
            Icon(this, icon, key.Position + new Vector2(28, high / 2), 28, new Color(Ink, works ? 1 : 0.3f));
            Plain(this, key.Position + new Vector2(52, high / 2 + 8), name, 22, new Color(Ink, works ? 1 : 0.3f), font: Title);
            Plain(this, new Vector2(key.End.X - 12, key.GetCenter().Y + 6), Keys.Name(act), 16, new Color(Gold, works ? 1 : 0.3f), HorizontalAlignment.Right, Strong);
            Button(key, _ => { if (works) Battle.TakeTool(tool); }, new Tip(Keys.Of(act).Name, tool == Tool.Sell ? $"Pays {same.Average(i => (own.Price[type.Index] + (own.Legs[i] ? Battle.Match.LegsCost(Battle.Player, type.Index) : 0)) * now.Health[i]) / 2:N0} brine-fire{(same.Length > 1 ? " each" : "")}." : "Costs half the price for a repair from nothing to whole.", act));
            _shown[act] = key;
        }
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
