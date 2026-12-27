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
    private const int WideCard = 1120, Orderly = 684, High = 164, Pad = 16, Between = 14, AbilityWide = 220, PictureWide = 156, WorkWide = 330, BuildingWide = 340;
    private const int HelpTicks = 150 * Tide.TicksPerSecond;
    private static readonly Color Soft = new("c9dae2");

    /// <summary>Its left edge stays where it is, so that every button keeps its place. To the right it is only as wide as what it has to say.</summary>
    public Rect2 Card => new(Mathf.Max(16, Math.Min(Size.X / 2 - 487, (Battle.Base != null ? Hud.MapFrame.Position.X - 8 : Size.X - 16) - WideCard)), Size.Y - High - 12, Breadth(), High);

    private float Breadth()
    {
        const float wide = Pad * 2 + PictureWide + Between;
        if (Battle.Selected.Count == 0) return WideCard;
        UnitType type = Battle.SubgroupType;
        if (type.IsBuilding && Battle.Base != null) return wide + BuildingWide + (type.Makes.Length > 0 ? Between + WorkWide : 0);
        return wide + Orderly + (!type.IsBuilding && (type.Ability.Name != "" || type.Role == Role.BaseVehicle && Battle.Base != null) ? Between + AbilityWide : 0);
    }

    /// <summary>The buttons as they are drawn now, for the self-test.</summary>
    public IReadOnlyDictionary<Act, Rect2> Buttons => _shown;
    private readonly Dictionary<Act, Rect2> _shown = [];
    /// <summary>For the self-test: the room left beside the health of a building and at the end of the line of waiting work. Below 0 something sticks out.</summary>
    public float TitleRoom { get; private set; }
    public float WorkRoom { get; private set; }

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
        bool works = type.IsBuilding && Battle.Base != null;
        float side = works ? type.Makes.Length > 0 ? WorkWide : 0 : type.IsBuilding || type.Ability.Name == "" && (type.Role != Role.BaseVehicle || Battle.Base == null) ? 0 : AbilityWide;
        var middle = new Rect2(card.Position.X + Pad + PictureWide + Between, card.Position.Y + Pad, card.Size.X - PictureWide - Pad * 2 - Between - (side > 0 ? side + Between : 0), High - Pad * 2);
        var right = new Rect2(card.End.X - Pad - side, middle.Position.Y, side, middle.Size.Y);
        PaintTitle(now, middle, type, same);
        if (works) { PaintBuilding(now, Battle.Base!, middle, type, same); if (side > 0) PaintWork(Battle.Base!, right, type, same); return; }
        if (Battle.Selected.Count == 1) PaintNumbers(now, middle, type, same[0]); else PaintTiles(now, middle);
        PaintOrders(now, middle, same);
        if (side > 0 && type.Role == Role.BaseVehicle) PaintUnfold(now, right, type); else if (side > 0) PaintAbility(now, right, type, same);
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
            float left = strip.Size.X - 17 - (count > 1 ? Wide($"x{count}", 20, Title) + 7 : 0), wide = Wide(type.Name.ToUpper(), 20, Title); // a large army has a long number
            Plain(this, strip.Position + new Vector2(9, 22), type.Name.ToUpper(), wide > left ? Math.Max(13, (int)(20 * left / wide)) : 20, Ink, font: Title);
            if (count > 1) Plain(this, strip.Position + new Vector2(strip.Size.X - 8, 22), $"x{count}", 20, Gold, HorizontalAlignment.Right, Title);
        }
        DrawRect(frame, new Color(Line, Hovers(frame) ? 0.9f : 0.5f), false, 1.5f);
        bool more = Battle.Selected.Select(i => Battle.Now.Type[i]).Distinct().Count() > 1;
        Button(frame, _ => Battle.Do(more ? Act.NextType : Act.SameType), more ? new Tip($"{type.Name}", "Click: next type.", Act.NextType, Profile(type)) : new Tip(type.IsBuilding ? Keys.Of(Act.SameType).Name : $"{type.Name}", type.IsBuilding ? "" : "Click: all of this type.", Act.SameType, type.IsBuilding ? null : Profile(type)));
    }

    private void PaintTitle(Snapshot now, Rect2 box, UnitType type, int[] same)
    {
        if (Battle.Selected.Count > 1 && !(type.IsBuilding && same.Length == Battle.Selected.Count)) return; // the tiles say it
        string title = Battle.Selected.Count == 1 || type.IsBuilding && same.Length == Battle.Selected.Count ? type.Name.ToUpper() : $"{Battle.Selected.Count} UNITS";
        if (type.IsBuilding && same.Length > 1) title += $"  x{same.Length}";
        Plain(this, box.Position + new Vector2(0, 21), title, 27, Ink, font: Title);
        if (type.IsBuilding || Battle.Selected.Count > 1) return;
        // What most of them are doing.
        (string text, bool tide) = same.Select(i => (Doing(now, i), now.WaitsForTide[i])).GroupBy(d => d).MaxBy(g => g.Count())!.Key;
        // The number of its health goes up to there. A long name of a friend gets smaller, or is left out.
        float room = box.Size.X - Wide(title, 27, Title) - 200 - Wide($"{type.Health} / {type.Health}", 18, Strong);
        (text, int size) = text.StartsWith("Escorting ") ? Fit(room, 18, text, "Escorting") : (text, 18);
        if (text != "Ready") Plain(this, box.Position + new Vector2(box.Size.X, 20), text, size, tide ? Sea : text.StartsWith("Found") ? Bad : Soft, HorizontalAlignment.Right, Strong);
    }

    /// <summary>An order that goes on. It says more than what the unit does for it at this moment.</summary>
    private string? Standing(Snapshot now, int i)
    {
        if (now.Told[i] == OrderKind.Patrol) return now.Aim[i] >= 0 ? "On patrol, fighting" : "On patrol";
        if (now.Told[i] != OrderKind.Escort || now.Ward[i] is not (>= 0 and var friend) || !now.Alive[friend]) return null;
        // It cannot get to him: the sea is between them, or the land.
        if (!now.Moving[i] && now.Aim[i] < 0 && now.Place[i].DistanceTo(now.Place[friend]) > 60) return "Waits until it can follow";
        return $"Escorting {Battle.Match.World.Types[now.Type[friend]].Name}";
    }

    /// <summary>What a gold truck does by itself.</summary>
    private string? Hauling(Snapshot now, int i) => Battle.Match.World.Types[now.Type[i]].Role == Role.GoldTruck && now.Player[i] == Battle.Player ? now.Hauls[i] switch
    {
        TruckJob.ToGold => "Drives to the gold", TruckJob.Digging => "Loads gold", TruckJob.Home => now.Load[i] > 0 ? "Brings gold home" : "Drives home", TruckJob.Unloading => "Unloads",
        TruckJob.Idle => HasRefinery(now) ? "Looks for safe gold" : "Needs a gold refinery", TruckJob.Rests => "Waits for you", _ => null,
    } : null;

    private bool HasRefinery(Snapshot now) => Enumerable.Range(0, now.Count).Any(i => now.Alive[i] && now.Player[i] == Battle.Player && Battle.Match.World.Types[now.Type[i]].Role == Role.GoldRefinery);

    private static readonly string[] RankNames = ["New", "Seasoned", "Veteran", "Elite"];

    private string Doing(Snapshot now, int i) => DoingOfWarrior(now, i) ?? DoingOfFlyer(now, i) ?? DoingOfAll(now, i);

    private string DoingOfAll(Snapshot now, int i) => now.Hacks.FirstOrDefault(h => h.Hacker == i, new HackView(-1, -1, false, 0, 0, false)) is { Building: >= 0 } hack ? hack.Done ? "Hacking. Do not move" : "Breaking in" : Battle.Match.World.Types[now.Type[i]].Hacks > 0 && now.Aim[i] >= 0 ? now.Moving[i] ? "Keeps away from the enemy" : "Waiting" : now.Caught[i] ? now.Kind[i] == Mover.Ship ? "Aground" : "Swamped" : now.Swims[i] ? "Swimming, cannot fight" : now.Exposed[i] ? "Found by the enemy" : now.Silent[i] ? "Silent, hides" : now.Landed[i] ? "On the airfield" : now.WaitsForTide[i] ? "Waits for the sea" : now.Locked[i] ? "Holds its ground" : Standing(now, i) ?? Hauling(now, i) ?? now.Order[i] switch
    {
        OrderKind.Move => "Moving", OrderKind.AttackMove => "Attack-moving", OrderKind.Attack => "Attacking", OrderKind.Retreat => "Going to safe ground", OrderKind.Reverse => "Reversing",
        OrderKind.ForceFire => "Shelling a place", OrderKind.LayMines => NoMoneyForMines(now, i) ? "No money for mines" : "Laying mines", OrderKind.AwaitTide => "Waits for the sea", _ => now.Aim[i] >= 0 ? "Fighting" : now.Depths[i] switch { Depth.Under => "Lies in wait", Depth.Shallow => "Too shallow to hide", _ => "Ready" },
    };

    /// <summary>A tile for each type: its picture, how many there are, and under it a small bar for each single unit.</summary>
    private void PaintTiles(Snapshot now, Rect2 box)
    {
        IGrouping<int, int>[] types = [.. Battle.Selected.OrderBy(i => i).GroupBy(i => (int)now.Type[i]).OrderBy(g => g.Key)];
        Mover[] caught = [.. Battle.Routes.Pointers.Where(r => r.Leg.Risk is Risk.NoWayBack or Risk.SeaFirst).Select(r => r.Type.Mover)];
        const float high = 66, gap = 6, foot = 13;
        float wide = Math.Min(types.Length == 1 ? 300 : 168, (box.Size.X - (types.Length - 1) * gap) / types.Length);
        var pips = new List<(Rect2 Box, int Unit)>();
        for (int n = 0; n < types.Length; n++)
        {
            int[] units = [.. types[n]];
            UnitType type = Battle.Match.World.Types[types[n].Key];
            bool leads = type.Index == Battle.Subgroup, broad = wide >= 112;
            var tile = new Rect2(box.Position.X + n * (wide + gap), box.Position.Y - 2, wide, high);
            bool hot = Hovers(tile), drowns = !Battle.PointerOnScreen && caught.Contains(type.Mover);
            Part(this, tile, leads ? new Color("1d4a68") : new Color("12252f"), hot ? Ink : leads ? Sea : new Color(Line, 0.35f), leads ? 1.6f : 1);
            var photo = new Rect2(tile.Position + new Vector2(3, 3), broad ? 66 : wide - 6, high - foot - 8);
            Photo(this, type, photo, Colors.White, 0.42f, 1.15f);
            if (broad) Plain(this, new Vector2(photo.End.X + 9, photo.Position.Y + 32), $"x{units.Length}", 27, leads ? Gold : Ink, font: Title);
            else { var badge = new Rect2(photo.End.X - 24, photo.End.Y - 19, 24, 19); DrawRect(badge, new Color(Dark, 0.85f)); Plain(this, new Vector2(badge.GetCenter().X, badge.End.Y - 4), $"{units.Length}", 16, leads ? Gold : Ink, HorizontalAlignment.Center, Strong); }
            // The ones that the place under the mouse would cost.
            if (drowns) { DrawRect(tile.Grow(-1), Bad, false, 2.5f); if (wide >= 150) { Vector2 sign = new(tile.End.X - 20, photo.Position.Y + 20); DrawCircle(sign, 14, Bad, true, -1, true); Icon(this, type.Mover == Mover.Ship ? "anchor" : "drowns", sign, 20, Dark); } }
            float each = (wide - 6) / units.Length;
            for (int u = 0; u < units.Length; u++)
            {
                float health = now.Health[units[u]];
                var pip = new Rect2(tile.Position.X + 3 + u * each, tile.End.Y - foot, Math.Max(1, each - (each > 4 ? 2 : each > 2 ? 0.7f : 0)), 9);
                DrawRect(pip, new Color(1, 1, 1, 0.12f));
                DrawRect(pip with { Size = new Vector2(pip.Size.X * health, pip.Size.Y) }, now.Caught[units[u]] && Clock % 0.8 < 0.5 ? Danger : OfHealth(health));
                if (now.Rank[units[u]] > 0) DrawRect(new Rect2(pip.Position.X, pip.Position.Y - 3, pip.Size.X, 2), Gold); // an experienced crew
                pips.Add((pip.GrowIndividual(1, 4, 1, 4), units[u]));
            }
            Button(tile, press =>
            {
                int unit = pips.FirstOrDefault(p => p.Box.HasPoint(press.Position), (default, -1)).Unit;
                bool away = press.ButtonIndex == MouseButton.Right && !Battle.HoldsCtrl(press); // on a Mac Ctrl and a click come as a right-click
                if (unit >= 0 && away) Battle.Deselect(unit);
                else if (unit >= 0 && !Battle.HoldsCtrl(press)) Battle.SelectOnly(unit);
                else Battle.SelectOnly(i => Battle.Now.Type[i] == type.Index != away);
            }, new Tip(type.Name, "Click: only these. Right-click: remove these."));
        }
    }

    private bool NoMoneyForMines(Snapshot now, int i) => !now.Moving[i] && Battle.Base is { } own && own.Money < MineField.PriceOf(World.LaysAtSea(Battle.Match.World.Types[now.Type[i]]));

    /// <summary>How many mines the field at the mouse has, and what they cost.</summary>
    private IReadOnlyList<(string Text, Color Colour)> MineBill(Snapshot now)
    {
        if (Battle.Pending != OrderKind.LayMines || Battle.MineBill is not { Mines: > 0 } bill) return [];
        return [($"{bill.Mines} mines", Ink), ($"{bill.Price} money", Battle.Base is { } own && own.Money < bill.Price ? Bad : Gold)];
    }

    /// <summary>One unit alone shows its numbers.</summary>
    private void PaintNumbers(Snapshot now, Rect2 box, UnitType type, int unit)
    {
        float x = box.Position.X, y = box.Position.Y + 2, health = now.Health[unit], after = x + Wide(type.Name.ToUpper(), 27, Title) + 16;
        Bar(this, new Rect2(after, y + 6, 150, 11), health, OfHealth(health));
        Plain(this, new Vector2(after + 160, y + 18), $"{Math.Ceiling(health * type.Health)} / {type.Health}", 18, Ink, font: Strong);
        var facts = new List<(string Name, string Value)>();
        if (type.Damage > 0)
        {
            facts.Add(("Damage", $"{type.Damage * Tide.TicksPerSecond / Math.Max(1, type.Reload)} a second"));
            facts.Add(("Range", $"{Battle.Match.World.RangeOf(now.Player[unit], type.Index) / 1000} m"));
            facts.Add(("Strong against", Best(type)));
        }
        if (type.Hacks > 0) { facts.Add(("Hacks up to", $"{type.Hacks / 1000} m")); facts.Add(("One hit", "Cuts the link")); }
        facts.Add(("Speed", $"{Battle.Match.World.SpeedOf(now.Player[unit], type.Index) * Tide.TicksPerSecond / 1000f:0.#} m/s"));
        facts.AddRange(FactsOfWarrior(now, type, unit));
        if (type.Damage == 0 && type.Hacks == 0 && !type.Helps) facts.Add(("Sight", $"{Battle.Match.World.SightOf(now.Player[unit], type.Index) / 1000} m"));
        if (type.Holds > 0) facts.Add(("Gold on board", $"{Mathf.RoundToInt(now.Load[unit] * type.Holds)} of {type.Holds}"));
        if (type.Ammo > 0) facts.Add(("Shots", $"{now.Ammo[unit]} of {type.Ammo}"));
        if (type.Dives > 0) facts.Add(now.Depths[unit] switch { Depth.Under => ("Under water", now.Exposed[unit] ? "The enemy has found it" : $"Found within {type.Dives / 1000} m"), Depth.Up => ("On the surface", "Dives when it stops firing"), _ => ("Too shallow", $"Hides in {World.DiveDepth / 1000f:0.#} m of water") });
        else if (type.Sonar > 0) facts.Add(("Hears submarines", $"Within {type.Sonar / 1000} m"));
        else if (!Battle.Tides.Still && AtSea(type) is { Length: > 0 } sea) facts.Add(("Sea", sea));
        float room = facts.Sum(f => Room(f)), gap = Math.Min(34, (box.Size.X - room) / Math.Max(1, facts.Count - 1));
        foreach ((string Name, string Value) fact in facts)
        {
            Plain(this, new Vector2(x, y + 41), fact.Name.ToUpper(), 16, Quiet, font: Title);
            Plain(this, new Vector2(x, y + 61), fact.Value, 19, Ink, font: Strong);
            x += Room(fact) + gap;
        }
        PaintCrew(new Rect2(box.Position.X - Between - PictureWide, box.End.Y - 32, PictureWide, 32), now.Rank[unit], now.Learned[unit]);

        static float Room((string Name, string Value) f) => Math.Max(Wide(f.Name.ToUpper(), 16, Title), Wide(f.Value, 19, Strong));
    }

    /// <summary>On the picture of a single unit: what its crew has learned, and how far it is on the way to the next level.</summary>
    private void PaintCrew(Rect2 strip, int rank, float learned)
    {
        if (rank == 0 && learned <= 0.02f) return;
        DrawRect(strip, new Color(Dark, 0.84f));
        if (rank > 0) UnitBars.Chevrons(this, strip.Position + new Vector2(15, 14), rank, 1.35f);
        Plain(this, strip.Position + new Vector2(rank > 0 ? 31 : 9, 21), (rank == 0 ? "New crew" : RankNames[rank]).ToUpper(), 18, rank > 0 ? Gold : Soft, font: Title);
        if (rank < World.Ranks) Bar(this, new Rect2(strip.Position.X + 6, strip.End.Y - 6, strip.Size.X - 12, 4), learned, Gold);
        string next = rank == World.Ranks ? "Repairs itself." : $"Next level: +{World.SkillOf(rank + 1) - 100}% damage.";
        Button(strip, _ => { }, new Tip(rank == 0 ? "A new crew" : $"{RankNames[rank]}: +{World.SkillOf(rank) - 100}% damage, {100 - World.GuileOf(rank)}% less harm", next));
    }

    private static string AtSea(UnitType type) => type.Mover switch { Mover.Land => "Drowns on low ground", Mover.Ship => "Runs aground", Mover.Hover => "Swims on", Mover.Foot when type.Skates => "Walks over the water", Mover.Foot => "Swims, cannot fight", _ => "" };

    private static string Best(UnitType type)
    {
        int[] against = [.. Enum.GetValues<Armour>().Select(a => type.Prefers[(int)a])];
        return ((Armour)Array.IndexOf(against, against.Max())) switch { Armour.Infantry => "Soldiers", Armour.Light => "Vehicles", Armour.Heavy => "Tanks", Armour.Hull => "Ships", _ => "Aircraft" };
    }

    /// <summary>What a type is good for, for the tooltip of its picture.</summary>
    private TipCard Profile(UnitType type)
    {
        var lines = new List<(string, string, Color)>();
        if (type.Strong != "") lines.Add(("Strong against", type.Strong, Good));
        if (type.Weak != "") lines.Add(("Weak against", type.Weak, Bad));
        if (type.CannotAttack is { Length: > 0 } never) lines.Add(("Cannot attack", char.ToUpper(never[0]) + never[1..], Quiet));
        lines.Add(type.Damage > 0 ? ("Range", $"{Battle.Match.World.RangeOf(Battle.Player, type.Index) / 1000} m", Quiet) : ("Sight", $"{Battle.Match.World.SightOf(Battle.Player, type.Index) / 1000} m", Quiet));
        lines.AddRange(TalentsOf(type).Concat(TalentsOfFlyer(type)).Select(t => (t.Name, t.Value, Good)));
        if (!Battle.Tides.Still && AtSea(type) is { Length: > 0 } sea) lines.Add(("Sea", sea, Sea));
        if (type.Dives > 0) lines.Add(("Under water", $"found within {type.Dives / 1000} m", Good));
        if (type.Loud < 100) lines.Add(("Quiet", $"sonar hears it from {100 - type.Loud}% less far", Good));
        if (type.Sonar > 0) lines.Add(("Hears submarines", $"within {type.Sonar / 1000} m", Quiet));
        return new TipCard([], [.. lines], "", Quiet, "");
    }

    private static readonly (Act Act, string Name, string Icon, OrderKind Waits)[] Orders =
        [(Act.AttackMove, "Attack", "o-attack", OrderKind.AttackMove), (Act.Patrol, "Patrol", "o-patrol", OrderKind.Patrol), (Act.Escort, "Escort", "o-escort", OrderKind.Escort), (Act.ReverseMove, "Reverse", "o-back", OrderKind.Reverse), (Act.Stop, "Stop", "o-stop", OrderKind.None), (Act.Scatter, "Scatter", "o-spread", OrderKind.None), (Act.Retreat, "Retreat", "o-safe", OrderKind.None), (Act.AwaitTide, "Wait", "o-wait", OrderKind.None)];
    private static readonly (Act Act, string Name, string Icon, Stance Stance)[] Stances =
        [(Act.Aggressive, "Chase", "s-chase", Stance.Aggressive), (Act.Guard, "Guard", "s-guard", Stance.Guard), (Act.HoldGround, "Hold", "s-hold", Stance.HoldGround), (Act.HoldFire, "Hold fire", "s-quiet", Stance.HoldFire)];

    private void PaintOrders(Snapshot now, Rect2 box, int[] same)
    {
        const float high = 62;
        bool mines = Battle.CanLayMines;
        int count = mines ? 14 : 13;
        float side = Math.Min(62, (box.Size.X - 24 - (count - 1) * 4) / count), x = box.Position.X, y = box.End.Y - high + 3;
        Stance stance = Battle.StanceOf(same[0]);
        int letters = 17;
        while (letters > Least && Orders.Select(o => o.Name).Concat(Stances.Select(s => s.Name)).Max(n => Wide(n, letters, Title)) > side - 5) letters--;
        foreach ((Act act, string name, string icon, OrderKind waits) in Orders) Key(act, name, icon, waits != OrderKind.None && Battle.Pending == waits);
        if (mines) Key(Act.LayMines, "Mines", "o-mine", Battle.Pending == OrderKind.LayMines);
        x += 12;
        // The four stances are one switch: exactly one of them is on.
        Part(this, new Rect2(x - 5, y - 5, side * 4 + 22, high + 9), new Color(0, 0, 0, 0.35f), new Color(Brass, 0.45f));
        foreach ((Act act, string name, string icon, Stance which) in Stances) Key(act, name, icon, which == stance);
        // A switch of its own: any stance goes with it.
        x += 12;
        Key(Act.GoHome, "Repair", "repair", same.All(Battle.CaresOf));

        // The sign, what it does in a word, and the key for it.
        void Key(Act act, string name, string icon, bool lit)
        {
            var key = new Rect2(x, y, side, high);
            KeyBox(this, key, Hovers(key), lit);
            Relief(this, icon, new Vector2(key.GetCenter().X, y + 16), 24, lit ? new Color("241400") : Brass.Lightened(0.25f));
            Plain(this, new Vector2(key.GetCenter().X, y + 42), name, letters, lit ? Dark : Ink, HorizontalAlignment.Center, Title);
            KeyName(this, act, key, new Vector2(key.GetCenter().X, y + 57), side - 6, lit ? Dark : Gold, HorizontalAlignment.Center);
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
        Part(this, box, new Color("0c1c26"), on ? Sea : by && can ? new Color(Brass, hot ? 1 : 0.7f) : can ? hot ? new Color("ffe0a0") : Gold : new Color(Line, 0.6f), can ? 2 : 1);
        var head = new Rect2(box.Position + new Vector2(2, 2), box.Size.X - 4, 32);
        DrawRect(head, on ? new Color("1f6f9e") : can ? hot ? new Color("ffc457") : Gold : new Color("1a2f3b"));
        // While it rests the head fills up again.
        if (!can && soonest > 0) DrawRect(head with { Size = new Vector2(head.Size.X * (1 - Math.Min(1, soonest / (float)Math.Max(1, type.Ability.Rest))), head.Size.Y) }, new Color(Gold, 0.35f));
        // One that works by itself needs no loud call for a click.
        bool calm = by && can && !on;
        if (calm) DrawRect(head, hot ? new Color("3a5666") : new Color("24404f"));
        Color ink = on || !can || calm ? Ink : new Color("1a1200");
        string end = type.Ability.Effect == Effect.SetDown ? "Take off" : "Let go", name = on ? end.ToUpper() : type.Ability.Name.ToUpper(), key = Keys.Short(Act.Ability);
        Icon(this, "ability", head.Position + new Vector2(19, 16), 21, ink);
        // The name of the ability goes first, and the key takes what is left.
        float cap = CapWide(key, most: Math.Max(46, head.Size.X - 52 - Wide(name, 18, Title)));
        int size = 24;
        while (size > 14 && Wide(name, size, Title) > head.Size.X - 56 - cap) size--;
        Plain(this, head.Position + new Vector2(36, 25), name, size, ink, font: Title);
        var keyAt = new Rect2(head.End.X - cap - 7, head.Position.Y + 4, cap, 25);
        Look.Cap(this, keyAt.Position, key, most: Math.Max(26, cap + 0.1f));
        KeyNames["SelectionPanel Ability"] = (head, keyAt, key);
        string about = on ? $"{type.Ability.Name} is on." : type.Ability.Text + ".";
        size = 16;
        while (size > 13 && Letters.GetMultilineStringSize(about, HorizontalAlignment.Left, box.Size.X - 22, size).Y > Letters.GetHeight(size) * 2.5f) size--;
        DrawMultilineString(Letters, box.Position + new Vector2(12, 51), about, HorizontalAlignment.Left, box.Size.X - 22, size, 2, Ink);
        string state = on ? $"Press {key} to end it" : ready == 0 ? $"Again in {soonest / Tide.TicksPerSecond + 1} s" : ready < same.Length ? $"{ready} of {same.Length} ready" : "Ready";
        (state, size) = Fit(box.Size.X - 22, 16, state, state.Replace($"Press {key}", "Click").Replace($"{key} again", "A click"));
        Plain(this, box.Position + new Vector2(12, 93), state, size, ready == 0 ? Soft : Good, font: Strong);
        Button(box, press => { if (press.ButtonIndex == MouseButton.Right) Battle.Do(Act.OwnAbility); else Battle.Do(Act.Ability, press.ShiftPressed); }, new Tip(on ? end : type.Ability.Name, type.Ability.Text + ".", Act.Ability));
        _shown[Act.Ability] = box;
        // Whether the units decide themselves.
        var self = new Rect2(box.Position.X + 6, box.End.Y - 32, box.Size.X - 12, 28);
        Part(this, self, new Color(1, 1, 1, Hovers(self) ? 0.14f : 0.06f));
        Plain(this, self.Position + new Vector2(8, 20), "Automatic", 16, by ? Ink : Quiet, font: Strong);
        // A signal lamp, as on the bridge of a ship.
        var lamp = new Vector2(self.End.X - 15, self.GetCenter().Y);
        DrawCircle(lamp, 9.5f, Brass.Darkened(0.35f), true, -1, true);
        DrawCircle(lamp, 7, by ? new Color("3fdc68") : new Color("14221a"), true, -1, true);
        DrawCircle(lamp - new Vector2(2, 2), 2, new Color(1, 1, 1, by ? 0.8f : 0.25f), true, -1, true);
        Plain(this, new Vector2(self.End.X - 31, self.Position.Y + 20), by ? "ON" : "OFF", 16, by ? Good : Quiet, HorizontalAlignment.Right, Title);
        Button(self, _ => Battle.Do(Act.OwnAbility), new Tip("Automatic ability", "Units use it by themselves.", Act.OwnAbility));
        _shown[Act.OwnAbility] = self;
    }

    /// <summary>A building: its health, what it is good for, and what stops it. Repair and sell are in the build menu.</summary>
    /// <summary>What a defence with something of its own does now, or nothing when the usual line says enough.</summary>
    private (string, Color)? Special(Snapshot now, UnitType type, int i)
    {
        World world = Battle.Match.World;
        if (type.Dome > 0)
            return now.Dome[i] ? ($"Shield: {now.Store[i] * type.Store:0} left.", now.Store[i] < 0.3f ? Gold : Soft)
                : ($"Shield down. Charging: {now.Store[i] * 100:0}%", Gold);
        if (now.Heat[i] > 0) return ($"+{now.Heat[i]}% damage on this target.", Gold);
        if (type.Tunnel)
        {
            bool open = Enumerable.Range(0, now.Count).Any(n => n != i && now.Alive[n] && now.Player[n] == now.Player[i] && world.Types[now.Type[n]].Tunnel);
            return open ? ("Soldiers can walk to the other Tunnel Gun.", Good) : ("Build a second one to make a tunnel.", Soft);
        }
        if (now.Down[i]) return ("Under the ground: takes less damage.", Soft);
        if (world.Types.Bonds.FirstOrDefault(b => b.Taker == type.Index) is not { } bond) return null;
        string helper = world.Types[bond.Giver].Name, gives = bond.Damage > 0 ? $"{bond.Damage}% more damage" : $"{bond.Range}% more range";
        return now.Gain[i] > 0 ? ($"+{now.Gain[i]}% {(bond.Damage > 0 ? "damage" : "range")} from neighbours.", Good) : ($"{helper} nearby: {gives}.", Soft);
    }

    private void PaintBuilding(Snapshot now, BaseView own, Rect2 box, UnitType type, int[] same)
    {
        int first = same[0];
        float health = same.Average(i => now.Health[i]), y = box.Position.Y + 2, after = box.Position.X + Wide(type.Name.ToUpper() + (same.Length > 1 ? $"  x{same.Length}" : ""), 27, Title) + 16;
        // A long name leaves less room: then the bar is shorter, and at last only the number stands there.
        string points = $"{Math.Ceiling(health * type.Health)} / {type.Health}";
        float bar = Math.Min(90, box.End.X - after - 10 - Wide(points, 18, Strong));
        if (bar < 24) (points, bar) = ($"{Math.Ceiling(health * type.Health)}", Math.Clamp(box.End.X - after - 10 - Wide($"{type.Health}", 18, Strong), 0, 90));
        if (bar >= 12) Bar(this, new Rect2(after, y + 6, bar, 11), health, OfHealth(health));
        float number = bar >= 12 ? after + bar + 10 : after;
        Plain(this, new Vector2(number, y + 18), points, 18, Ink, font: Strong);
        TitleRoom = box.End.X - number - Wide(points, 18, Strong);
        (string state, Color colour) = now.Unfolded[first] < 1 ? (now.FoldsUp[first] ? "Folds up into a vehicle." : "Unfolds. Then it works.", Sea) : own.Hacked[first] > 0 ? ($"Hacked: {own.Hacked[first] / Tide.TicksPerSecond + 1} s. Shoot the hacker.", Bad) : own.Offline[first] ? ("Stopped by the sea.", Sea) : now.Suffers(first, ConditionLook.Sparks) ? ("Switched off for a moment.", Bad) : own.NoPower[first] ? (type.Dome > 0 ? "No power: the dome is off." : "No power: it does not fire.", Bad)
            : own.Repairing[first] ? ("Being repaired.", Good) : own.LowPower && type.Makes.Length > 0 ? ("Too little power: half speed.", Bad) : own.Legs[first] ? ("On sea legs: weaker.", Soft)
            : Special(now, type, first) ?? (type.Power > 0 ? $"Makes {type.Power} power." : type.Role == Role.OilRefinery ? OilText(now, type, first) : type.Income > 0 ? $"Earns {Battle.Match.IncomeOf(Battle.Player, type.Index)} a minute." : type.Damage > 0 ? $"{type.Damage} damage every {type.Reload / (float)Tide.TicksPerSecond:0.#} s, up to {Battle.Match.World.RangeOf(Battle.Player, type.Index) / 1000} m.{(type.IsOfPlace ? " Comes back when destroyed." : "")}" : type.Job, Soft);
        DrawMultilineString(Letters, new Vector2(box.Position.X, y + 42), state, HorizontalAlignment.Left, box.Size.X, 17, 2, colour);
        if (type.Role == Role.Command && now.Player[first] == Battle.Player) PaintFoldUp(now, box, first);
        if (!type.Makes.Any(t => !Battle.Match.World.Types[t].IsBuilding)) return;
        Icon(this, "flag", new Vector2(box.Position.X + 10, box.End.Y - 12), 20, own.Rally[first] >= 0 ? Good : Quiet);
        Plain(this, new Vector2(box.Position.X + 28, box.End.Y - 6), own.Rally[first] >= 0 ? "Right-click moves the flag" : "Right-click: set the flag", 16, Soft);
    }

    private string OilText(Snapshot now, UnitType type, int unit)
    {
        int share = now.OilShare[unit];
        return $"Earns {Battle.Match.IncomeOf(Battle.Player, type.Index) * share / 100} a minute{(share < 100 ? $" ({share}%)" : "")}.";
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
            Plain(this, box.GetCenter() + new Vector2(0, 24), makes ? "Nothing in production" : "Works by itself", 17, Quiet, HorizontalAlignment.Center);
            return;
        }
        JobView job = jobs[0];
        UnitType made = Battle.Match.World.Types[job.Type];
        bool ready = job.State == JobState.Ready, stuck = job.State is JobState.NoMoney or JobState.MapFull or JobState.NoPad or JobState.NeedsBuilding;
        var large = new Rect2(box.Position + new Vector2(8, 8), 104, 72);
        Photo(this, made, large, Colors.White);
        DrawRect(large, ready ? Good : new Color(Line, 0.7f), false, 1.5f);
        float x = large.End.X + 14, room = box.End.X - 12 - x;
        Plain(this, new Vector2(x, box.Position.Y + 22), stuck ? "WAITING" : ready ? "READY" : "NOW", 16, stuck ? Gold : ready ? Good : Sea, font: Title);
        if (!ready) Plain(this, new Vector2(box.End.X - 12, box.Position.Y + 23), BuildMenu.StateOf(job), stuck ? 18 : 22, stuck ? Gold : Ink, HorizontalAlignment.Right, Title);
        float name = Math.Min(24, 24 * room / Wide(made.Name.ToUpper(), 24, Title));
        Plain(this, new Vector2(x, box.Position.Y + 46), made.Name.ToUpper(), (int)name, Ink, font: Title);
        Bar(this, new Rect2(x, box.Position.Y + 55, room, 9), job.Share, stuck ? Gold : Sea);
        Plain(this, new Vector2(x, box.Position.Y + 80), ready ? "Click it to find a place" : "Right-click cancels", 15, Quiet);
        Button(large, press => Click(press, job), new Tip(made.Name, About(own, job)));
        const float wide = 56;
        float left = box.Position.X + 8, low = box.End.Y - 45;
        // As many as fit beside each other. When more wait, the last place says how many.
        int places = (int)((box.Size.X - 16 + 5) / (wide + 5)), waiting = jobs.Length - 1, shown = waiting > places ? places - 1 : waiting;
        for (int n = 1; n <= shown; n++)
        {
            JobView next = jobs[n];
            UnitType waits = Battle.Match.World.Types[next.Type];
            var tile = new Rect2(left, low, wide, 38);
            Photo(this, waits, tile, new Color(0.80f, 0.84f, 0.88f), 0.42f, 1.25f);
            if (next.Share > 0) Bar(this, new Rect2(tile.Position.X, tile.End.Y - 5, wide, 5), next.Share, Sea);
            DrawRect(tile, Hovers(tile) ? Ink : new Color(Line, 0.6f), false, 1.2f);
            Button(tile, press => Click(press, next), new Tip(waits.Name, About(own, next)));
            left += wide + 5;
        }
        // Empty places show how the line goes on.
        if (waiting < places) { var free = new Rect2(left, low, wide, 38); DrawRect(free, new Color(1, 1, 1, 0.03f)); DrawRect(free, new Color(Line, 0.35f), false, 1); Icon(this, "plus", free.GetCenter(), 15, new Color(Quiet, 0.6f)); left += wide + 5; }
        if (jobs.Length == 1) Plain(this, new Vector2(left + 5, low + 25), "Next in line", 16, new Color(Quiet, 0.8f));
        if (waiting > shown) { Plain(this, new Vector2(left + 6, low + 25), $"+{waiting - shown}", 18, Quiet, font: Strong); left += 6 + Wide($"+{waiting - shown}", 18, Strong) + 5; }
        WorkRoom = box.End.X - 8 - (left - 5);

        void Click(InputEventMouseButton press, JobView job) { if (press.ButtonIndex == MouseButton.Right) Battle.CancelJob(job.Type); else if (job.State == JobState.Ready) Battle.StartPlacing(job.Type); }
    }

    private string About(BaseView own, JobView job) => job.State switch
    {
        JobState.Ready => "Ready. Click to find a place.", JobState.NoMoney => "Waits for money.", JobState.MapFull => "Unit limit reached.", JobState.NoPad => "No room for more aircraft.", JobState.WaitsForEbb => "Waits for low water.", JobState.NeedsBuilding => $"Needs {Battle.Match.World.Types[own.Missing[job.Type] is >= 0 and var need ? need : job.Type].Name}.", _ => $"Ready in {Minutes(job.TicksLeft)}. A right-click cancels.",
    };

    /// <summary>
    /// A strip with keys at the bottom. While an order waits for a place it says what the mouse does then; otherwise it shows
    /// the first keys to know, until the player has found the way around.
    /// </summary>
    private void PaintHelp(Snapshot now)
    {
        string esc = "Right-click", title = "";
        IReadOnlyList<(string Text, Color Colour)> about = Battle.Aiming >= 0 ? Hud.Part<PowerPanel>().About : MineBill(now);
        (string Key, string Text)[] keys;
        if (Battle.Aiming >= 0) (title, keys) = ("Choose a target", [("Left-click", "launch"), (esc, "cancel")]);
        else if (Battle.Unfolding >= 0) (title, keys) = ("Unfold the base", [("Left-click", "place"), (esc, "cancel")]);
        else if (Battle.Placing >= 0) (title, keys) = ($"Place the {Battle.Match.World.Types[Battle.Placing].Name}", [("Left-click", "build here"), (esc, "cancel")]);
        else if (Battle.Tool != Tool.None) (title, keys) = (Battle.Tool == Tool.Sell ? "Sell" : "Repair", [("Left-click", "a building"), (esc, "cancel")]);
        else if (Battle.Pending is OrderKind.AttackMove or OrderKind.Reverse or OrderKind.Move) (title, keys) = (Battle.Pending switch { OrderKind.AttackMove => "Attack-move", OrderKind.Reverse => "Reverse", _ => "Force move" }, [("Left-click", "a place"), ("Shift", "more places"), ("Esc", "cancel")]);
        else if (Battle.Pending == OrderKind.Patrol) (title, keys) = ("Patrol", [("Left-click", "a point"), ("Shift", "more points"), ("Click the start", "a circle"), ("Esc", "cancel")]);
        else if (Battle.Pending == OrderKind.LayMines) (title, keys) = ("Lay mines", [("Drag", "a line"), ("Ctrl + drag", "an area"), ("Click", "a few"), (esc, "cancel")]);
        else if (Battle.Pending == OrderKind.Escort) (title, keys) = ("Escort", [("Left-click", "a friendly unit"), ("Esc", "cancel")]);
        else if (Battle.Selected.Count > 0 || now.Tick > HelpTicks || Battle.OrdersGiven > 8) return;
        else keys = [("Drag", "select"), (Keys.Short(Act.Army), "whole army"), ("Right-click", "move, attack"), (Keys.Short(Act.AttackMove), "attack-move"), (Keys.Short(Act.Retreat), "retreat"), ("Esc", "menu")];

        if (Battle.Placing >= 0 && Battle.PlaceGround is Footing.Floods or Footing.Deep && !Battle.Match.World.Types[Battle.Placing].OnWater && !Battle.Match.World.Types[Battle.Placing].OnVent)
            keys = [keys[0], (Keys.Short(Act.Ability), Battle.PlaceOnLegs ? "without legs" : "sea legs"), keys[1]];
        float right = Battle.Base != null ? Hud.MapFrame.Position.X - 8 : Size.X - 16, most = 200;
        float head = title == "" ? 0 : Wide(title.ToUpper(), 20, Title) + 22, wide;
        // Long names of keys get smaller before the strip reaches the small map.
        while ((wide = head + keys.Sum(k => Room(k)) + 16) > right - 16 && most > 50) most -= 10;
        // What a strike would do here stands below the keys, not over the target.
        float more = about.Count == 0 ? 0 : 30, told = about.Sum(a => Wide(a.Text, 18, Strong) + 34);
        wide = Math.Max(wide, told + 16);
        float y = Battle.Selected.Count > 0 ? Card.Position.Y - GroupBar.High - 64 : Size.Y - 58;
        y -= more;
        var box = new Rect2(Mathf.Clamp(Size.X / 2 - wide / 2, 16, Math.Max(16, right - wide)), y, wide, 46 + more);
        Box(this, box);
        Area(box);
        float x = box.GetCenter().X - told / 2 + 17;
        foreach ((string text, Color colour) in about)
        {
            Plain(this, new Vector2(x, y + more + 26), text, 18, colour, font: Strong);
            x += Wide(text, 18, Strong) + 34;
            if (text != about[^1].Text) DrawRect(new Rect2(x - 18, y + more + 12, 1.5f, 16), new Color(Line, 0.9f));
        }
        x = about.Count > 0 ? box.GetCenter().X - (head + keys.Sum(k => Room(k)) - 25) / 2 : box.Position.X + 18;
        if (title != "") Plain(this, new Vector2(x, y + 30), title.ToUpper(), 20, Gold, font: Title);
        x += head;
        foreach ((string key, string text) in keys)
        {
            float cap = Look.Cap(this, new Vector2(x, y + 11), key, most: most);
            Plain(this, new Vector2(x + cap + 7, y + 29), text, 17, Ink);
            x += Room((key, text));
        }

        float Room((string Key, string Text) f) => CapWide(f.Key, most: most) + Wide(f.Text, 17) + 25;
    }
}
