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
    private const int WideCard = 750, Orderly = 500, KeyWide = 98, High = 140, Pad = 10, Between = 12, PictureWide = 168, WorkWide = 330, BuildingWide = 300, AboutWide = 198;
    /// <summary>Whether what an ability does fits into its two lines, in the smallest letters that they may have.</summary>
    public static bool FitsAbility(string about) => Tall(about, AboutWide, Least) <= Letters.GetHeight(Least) * 2.5f;
    private const int HelpTicks = 150 * Tide.TicksPerSecond;
    private static readonly Color Soft = Kit.Quiet;

    /// <summary>In the lower left corner. To the right it is only as wide as what it has to say, and the ground is free there.</summary>
    public Rect2 Card => new(0, Size.Y - High, Breadth(), High);

    private float Breadth()
    {
        const float wide = Pad * 2 + PictureWide + Between;
        if (Battle.Selected.Count == 0) return WideCard;
        UnitType type = Battle.SubgroupType;
        if (type.IsBuilding && Battle.Base != null) return wide + BuildingWide + (HasWork(type) ? Between + WorkWide : 0);
        // The orders all have the width of the longest of their words. The ability gets more when its own name is longer.
        bool mines = Battle.CanLayMines;
        return wide + Math.Max(Orderly, (First.Length + 1 + (mines ? 1 : 0)) * (OrderWide(mines) + 4) + (HasAbility(type) ? AbilityWide(type) + 4 : 0) + 40);
    }

    private static float OrderWide(bool mines)
    {
        float most = mines ? WideOf(Act.LayMines) : 0;
        foreach (Act act in First) most = Math.Max(most, WideOf(act));
        foreach (var stance in Stances) most = Math.Max(most, WideOf(stance.Act));
        return Math.Clamp(most + 6, KeyWide, 140);
        static float WideOf(Act act) => Wide(Keys.Of(act).Name, Kit.Small, Strong);
    }

    private bool HasAbility(UnitType type) => !type.IsBuilding && (type.Ability.Name != "" || type.Role == Role.BaseVehicle && Battle.Base != null);
    private static string EndOf(UnitType type) => type.Ability.Effect == Effect.SetDown ? T("Take off") : T("Let go");
    private static float AbilityWide(UnitType type) => Math.Clamp((type.Role == Role.BaseVehicle ? Wide(T("Unfold"), Kit.Small, Strong) : Math.Max(Wide(T(type.Ability.Name), Kit.Small, Strong), Wide(EndOf(type), Kit.Small, Strong))) + 12, KeyWide, 170);

    /// <summary>Whether one of the selected buildings of this type works on something. Without that the card is short.</summary>
    private bool HasWork(UnitType type)
    {
        if (type.Makes.Length == 0 || Battle.Base is not { } own) return false;
        foreach (JobView job in own.Jobs) foreach (int i in Battle.Selected) if (job.Maker == i && Battle.Now.Type[i] == type.Index) return true;
        return false;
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
        Straight(this);
        Slab.Paint(this, [new(-8, card.Position.Y), new(card.End.X - Slab.Cut, card.Position.Y), new(card.End.X, card.Position.Y + Slab.Cut), new(card.End.X, card.End.Y + 8), new(-8, card.End.Y + 8)]);
        Area(card);
        Turn(this, card);
        UnitType type = Battle.SubgroupType;
        int[] same = [.. Battle.Selected.Where(i => now.Type[i] == type.Index).Order()];
        if (same.Length == 0) return;
        bool alone = same.Length == Battle.Selected.Count;
        bool works = HasTitle(type);
        PaintPicture(card, type, alone && works, same);
        float side = works && HasWork(type) ? WorkWide : 0;
        var middle = new Rect2(card.Position.X + Pad + PictureWide + Between, card.Position.Y + Pad, card.Size.X - PictureWide - Pad * 2 - Between - (side > 0 ? side + Between : 0), High - Pad * 2);
        var right = new Rect2(card.End.X - Pad - side, middle.Position.Y, side, middle.Size.Y);
        PaintTitle(middle, type, same);
        if (works) { PaintBuilding(now, Battle.Base!, middle, type, same); if (side > 0) PaintWork(Battle.Base!, right, type, same); return; }
        if (Battle.Selected.Count == 1) PaintNumbers(now, middle, type, same[0]); else PaintTiles(now, middle);
        PaintOrders(now, middle, type, same);
    }

    /// <param name="named">The name stands beside the picture already.</param>
    /// <param name="same">Those of this type: a mission can call them something else.</param>
    private void PaintPicture(Rect2 card, UnitType type, bool named, int[] same)
    {
        var frame = new Rect2(card.Position.X + Pad, card.Position.Y + Pad, PictureWide, High - Pad * 2);
        Photo(this, type, frame, Colors.White);
        if (!named)
        {
            var strip = new Rect2(frame.Position.X, frame.End.Y - 30, frame.Size.X, 30);
            DrawRect(strip, new Color(Dark, 0.84f));
            string name = Big(type, same);
            float left = strip.Size.X - 17, wide = Wide(name, Kit.Text, Title);
            Plain(this, strip.Position + new Vector2(9, 22), name, wide > left ? Math.Max(Language.IsEnglish ? Kit.Small : 10, (int)(Kit.Text * left / wide)) : Kit.Text, Ink, font: Title);
        }
        if (Hovers(frame)) DrawRect(frame, Pointed);
        DrawRect(frame, Kit.Corner, false, 1.5f);
        bool more = Battle.Selected.Select(i => Battle.Now.Type[i]).Distinct().Count() > 1;
        // The way back to them. The other button does what the key does: the next type leads, or all of this one are chosen.
        Button(frame, press =>
        {
            if (press.ButtonIndex == MouseButton.Right) Battle.Do(more ? Act.NextType : Act.SameType); else Battle.LookAtSelected();
        }, new Tip(NameOf(type, same), "", more ? Act.NextType : Act.SameType, type.IsBuilding ? null : Profile(type)));
        PictureBox = Seen(frame);
    }

    /// <summary>The name of a building beside its picture. It gets smaller before it is cut. At its end stands the flag, so it keeps free of that.</summary>
    private void PaintTitle(Rect2 box, UnitType type, int[] same)
    {
        if (!HasTitle(type) || same.Length != Battle.Selected.Count) return; // the tiles say it
        string title = Big(type, same) + (same.Length > 1 ? $"  ×{same.Length}" : "");
        float room = box.Size.X - (HasFlag(type) ? 46 : 12);
        Plain(this, box.Position + new Vector2(0, 21), title, Menu.Letters(title, Kit.Title, room, Title, true), Ink, font: Title);
    }

    /// <summary>What leads on every card: how much it still stands. The bar takes all the room that the number leaves.</summary>
    private void PaintHealth(Rect2 line, float health, int most)
    {
        string points = $"{Math.Ceiling(health * most)}";
        float number = Wide($"{most}", Kit.Text, Title);
        Bar(this, line with { Size = new Vector2(line.Size.X - number - 12, line.Size.Y) }, health, OfHealth(health));
        Plain(this, new Vector2(line.End.X - number, line.GetCenter().Y + 8), points, Kit.Text, Ink, font: Title);
    }

    /// <summary>A building of a base has its name beside the picture. A gun that somebody holds in a battle without bases has the card of a unit: its name is on the picture, and its health stands where the title would be.</summary>
    private bool HasTitle(UnitType type) => type.IsBuilding && Battle.Base != null;

    /// <summary>An order that goes on. It says more than what the unit does for it at this moment.</summary>
    private string? Standing(Snapshot now, int i)
    {
        if (now.Told[i] == OrderKind.Patrol) return now.Aim[i] >= 0 ? T("On patrol, fighting") : T("On patrol");
        if (!IsEscorting(now, i, out int friend)) return null;
        if (WaitsForFriend(now, i)) return T("Waits until it can follow");
        return T($"Escorting {Battle.Match.World.Types[now.Type[friend]].Name}");
    }

    /// <summary>What a gold truck does by itself. Grandma's cart is no gold truck, nor is the tea cart: who has a name in a mission looks for no gold.</summary>
    private string? Hauling(Snapshot now, int i) => !Battle.Baseless && Battle.Match.World.Types[now.Type[i]].Role == Role.GoldTruck && now.Player[i] == Battle.Player && !now.Called.ContainsKey(i) ? now.Hauls[i] switch
    {
        TruckJob.ToGold => T("Drives to the gold"), TruckJob.Digging => T("Loads gold"), TruckJob.Home => now.Load[i] > 0 ? T("Brings gold home") : T("Drives home"), TruckJob.Unloading => T("Unloads"),
        TruckJob.Idle => HasRefinery(now) ? T("Looks for safe gold") : T("Needs a gold refinery"), TruckJob.Rests => T("Waits for you"), _ => null,
    } : null;

    private bool HasRefinery(Snapshot now) => Enumerable.Range(0, now.Count).Any(i => now.Alive[i] && now.Player[i] == Battle.Player && Battle.Match.World.Types[now.Type[i]].Role == Role.GoldRefinery);

    private static readonly string[] RankNames = [N("New"), N("Seasoned"), N("Veteran"), N("Elite")];

    private string Doing(Snapshot now, int i) => DoingOfWarrior(now, i) ?? DoingOfFlyer(now, i) ?? DoingOfAll(now, i);

    /// <summary>Of what a unit does only that which the card shows in its own way.</summary>
    private enum Does { Something, Nothing, Found, Escorts }

    /// <summary>It asks in the same order as <see cref="DoingOfAll"/>.</summary>
    private Does DoesNow(Snapshot now, int i)
    {
        if (DoingOfWarrior(now, i) != null || now.Hacks.Any(h => h.Hacker == i && h.Building >= 0) || Battle.Match.World.Types[now.Type[i]].Hacks > 0 && now.Aim[i] >= 0 || now.Settled[i] || now.Loads[i] || now.Plugged[i] || now.Caught[i] || now.Swims[i]) return Does.Something;
        if (now.Exposed[i]) return Does.Found;
        if (now.Silent[i] || now.Landed[i] || now.WaitsForTide[i] || now.Locked[i]) return Does.Something;
        if (Standing(now, i) != null) return IsEscorting(now, i, out _) && !WaitsForFriend(now, i) ? Does.Escorts : Does.Something;
        if (Hauling(now, i) != null || now.Order[i] is OrderKind.Move or OrderKind.AttackMove or OrderKind.Attack or OrderKind.Retreat or OrderKind.Reverse or OrderKind.ForceFire or OrderKind.LayMines or OrderKind.AwaitTide) return Does.Something;
        return now.Aim[i] >= 0 || now.Depths[i] is Depth.Under or Depth.Shallow ? Does.Something : Does.Nothing;
    }

    private static bool IsEscorting(Snapshot now, int i, out int friend) => (friend = now.Ward[i]) >= 0 && now.Told[i] == OrderKind.Escort && now.Alive[friend];
    /// <summary>It cannot get to him: the sea is between them, or the land.</summary>
    private static bool WaitsForFriend(Snapshot now, int i) => !now.Moving[i] && now.Aim[i] < 0 && now.Place[i].DistanceTo(now.Place[now.Ward[i]]) > 60;

    private string DoingOfAll(Snapshot now, int i) => now.Hacks.FirstOrDefault(h => h.Hacker == i, new HackView(-1, -1, false, 0, 0, false)) is { Building: >= 0 } hack ? hack.Done ? T("Hacking. Do not move") : T("Breaking in") : Battle.Match.World.Types[now.Type[i]].Hacks > 0 && now.Aim[i] >= 0 ? now.Moving[i] ? T("Keeps away from the enemy") : T("Waiting") : now.LetsOut[i] ? T("Lets them out") : now.Loads[i] ? T("Takes them in") : now.Settled[i] ? Battle.Match.World.Types[now.Type[i]].Seats > 0 ? T("On the ground") : T("On the ground: a fort") : now.Plugged[i] ? T("Gives power to the base") : now.Caught[i] ? now.Kind[i] == Mover.Ship ? T("Aground") : T("Swamped") : now.Swims[i] ? T("Swimming, cannot fight") : now.Exposed[i] ? T("Found by the enemy") : now.Silent[i] ? T("Silent, hides") : now.Landed[i] ? T("On the airfield") : now.FliesTo[i] >= 0 ? T("Flies home to load") : now.WaitsForTide[i] ? T("Waits for the sea") : now.Locked[i] ? T("Holds its ground") : Standing(now, i) ?? Hauling(now, i) ?? now.Order[i] switch
    {
        OrderKind.Move => T("Moving"), OrderKind.AttackMove => T("Attack-moving"), OrderKind.Attack when Battle.Match.World.Types[now.Type[i]].Robs => T("Goes to rob"), OrderKind.Attack => T("Attacking"), OrderKind.Retreat => T("Going to safe ground"), OrderKind.Reverse => T("Reversing"),
        OrderKind.ForceFire => T("Shelling a place"), OrderKind.LayMines => NoMoneyForMines(now, i) ? T("No money for mines") : T("Laying mines"), OrderKind.AwaitTide => T("Waits for the sea"), _ => now.Aim[i] >= 0 ? T("Fighting") : now.Depths[i] switch { Depth.Under => T("Lies in wait"), Depth.Shallow => T("Too shallow to hide"), _ => T("Ready", "unit") },
    };

    /// <summary>Where the picture of each type stands, for the self-test.</summary>
    internal readonly Dictionary<int, Rect2> Tiles = [];
    private int _ledBy = -1, _tiles; // which types are shown when there are too many

    /// <summary>A tile for each type: its picture, how many there are, and once somebody is hurt a small bar for each single unit.</summary>
    private void PaintTiles(Snapshot now, Rect2 box)
    {
        IGrouping<int, int>[] all = [.. Battle.Selected.OrderBy(i => i).GroupBy(i => (int)now.Type[i]).OrderBy(g => g.Key)], types = all;
        Mover[] caught = [.. Battle.Routes.Pointers.Where(r => r.Leg.Risk is Risk.NoWayBack or Risk.SeaFirst).Select(r => r.Type.Mover)];
        const float high = 58, gap = 6, foot = 14;
        float wide = Math.Min(types.Length == 1 ? 300 : 168, (box.Size.X - (types.Length - 1) * gap) / types.Length);
        // More types than have room for their pictures: some of them, the leading one among these, and a key for the next ones.
        const int most = 8;
        const float turn = 46;
        if (all.Length > most + 1) // for a single one more there is still room
        {
            if (_ledBy != Battle.Subgroup) (_ledBy, _tiles) = (Battle.Subgroup, Math.Max(0, Array.FindIndex(all, g => g.Key == Battle.Subgroup)) / most);
            int pages = (all.Length + most - 1) / most;
            _tiles %= pages;
            types = [.. all.Skip(_tiles * most).Take(most)];
            wide = (box.Size.X - turn - most * gap) / most;
            var more = new Rect2(box.End.X - turn, box.Position.Y - 2, turn, high);
            Part(this, more, Hovers(more) ? Kit.Steel.Lerp(Ink, 0.16f) : Kit.Steel, new Color(Line, 0.6f));
            Plain(this, new Vector2(more.GetCenter().X, more.Position.Y + 28), $"+{all.Length - types.Length}", Kit.Text, Ink, HorizontalAlignment.Center, Title);
            Icon(this, "right", new Vector2(more.GetCenter().X, more.Position.Y + 43), 16, Ink);
            Button(more, _ => _tiles++, new Tip(T("More"), ""));
        }
        Tiles.Clear();
        var pips = new List<(Rect2 Box, int Unit)>();
        for (int n = 0; n < types.Length; n++)
        {
            int[] units = [.. types[n]];
            UnitType type = Battle.Match.World.Types[types[n].Key];
            bool leads = type.Index == Battle.Subgroup, broad = wide >= 112;
            var tile = new Rect2(box.Position.X + n * (wide + gap), box.Position.Y - 2, wide, high);
            bool hot = Hovers(tile), drowns = !Battle.PointerOnScreen && caught.Contains(type.Mover) && !all.All(g => caught.Contains(Battle.Match.World.Types[g.Key].Mover)); // when it is so for all, the line at the mouse says it once
            bool hurt = units.Any(u => now.Health[u] < 0.995f || now.Caught[u]);
            if (leads || hot) Part(this, tile, leads ? Kit.Lit : Kit.Steel.Lerp(Ink, 0.16f), leads ? Sea : null, 1.6f);
            var photo = new Rect2(tile.Position + new Vector2(3, 3), broad ? 66 : wide - 6, high - 6 - (hurt || broad ? foot - 3 : 0));
            Photo(this, type, photo, Colors.White);
            if (broad) Plain(this, new Vector2(photo.End.X + 9, photo.Position.Y + 30), $"×{units.Length}", Kit.Title, Ink, font: Title);
            else if (units.Length > 1) Count(this, photo.Position, units.Length);
            // The ones that the place under the mouse would cost.
            if (drowns)
            {
                Vector2 sign = photo.End - new Vector2(12, 12);
                DrawCircle(sign, 11, Bad, true, -1, true);
                Icon(this, type.Mover == Mover.Ship ? "anchor" : "drowns", sign, 16, Dark);
            }
            float each = (wide - 6) / units.Length;
            // One bar for all of them. Under the mouse a part for each unit, to click on, as long as they can be told apart.
            if (each < 22 || !hot)
            {
                float mean = units.Average(u => now.Health[u]);
                var whole = new Rect2(tile.Position.X + 3, tile.End.Y - foot + 1, wide - 6, 10);
                if (hurt) DrawRect(whole, new Color(1, 1, 1, 0.12f));
                if (hurt) DrawRect(whole with { Size = new Vector2(Math.Max(5, whole.Size.X * mean), 10) }, units.Any(u => now.Caught[u]) && Hud.Alarms.Lights(AlarmKind.Sea) ? Hud.Alarms.Red : OfHealth(mean));
            }
            else for (int u = 0; u < units.Length; u++)
            {
                float health = now.Health[units[u]];
                var pip = new Rect2(tile.Position.X + 3 + u * each, tile.End.Y - foot, Math.Max(1, each - 2), 10);
                if (hurt) DrawRect(pip, new Color(1, 1, 1, 0.12f));
                if (hurt) DrawRect(pip with { Size = new Vector2(Math.Max(4, pip.Size.X * health), pip.Size.Y) }, now.Caught[units[u]] && Hud.Alarms.Lights(AlarmKind.Sea) ? Hud.Alarms.Red : OfHealth(health));
                pips.Add((pip.GrowIndividual(1, 4, 1, 4), units[u]));
            }
            Tiles[type.Index] = tile;
            Button(tile, press =>
            {
                int unit = pips.FirstOrDefault(p => p.Box.HasPoint(press.Position), (default, -1)).Unit;
                bool away = press.ButtonIndex == MouseButton.Right && !Battle.HoldsCtrl(press); // on a Mac Ctrl and a click come as a right-click
                // One less, as in Red Alert 3: the one under the mouse, otherwise the one that is hurt most. With Shift all of the type.
                if (away && !press.ShiftPressed) Battle.Deselect(unit >= 0 ? unit : units.Where(Battle.Selected.Contains).DefaultIfEmpty(units[0]).MinBy(u => Battle.Now.Health[u]));
                else if (unit >= 0 && !Battle.HoldsCtrl(press)) Battle.SelectOnly(unit);
                else Battle.SelectOnly(i => Battle.Now.Type[i] == type.Index != away);
            }, new Tip(NameOf(type, units), Game.Pad.InUse ? "" : T("Click: only these. Right-click: one less.")));
        }
    }

    private bool NoMoneyForMines(Snapshot now, int i) => !now.Moving[i] && Battle.Base is { } own && own.Money < MineField.PriceOf(World.LaysAtSea(Battle.Match.World.Types[now.Type[i]]));

    /// <summary>How many mines the field at the mouse has, and what they cost.</summary>
    private IReadOnlyList<(string Text, Color Colour)> MineBill(Snapshot now)
    {
        if (Battle.Pending != OrderKind.LayMines || Battle.MineBill is not { Mines: > 0 } bill) return [];
        return [(P(bill.Mines, $"{bill.Mines} mines", $"{bill.Mines} mines"), Ink), (T($"{bill.Price} money"), Battle.Base is { } own && own.Money < bill.Price ? Bad : Gold)];
    }

    /// <summary>One unit alone: its health, and below it what it does and what changes while it fights. All that never changes is in the card of its picture.</summary>
    private void PaintNumbers(Snapshot now, Rect2 box, UnitType type, int unit)
    {
        const float gap = 22, between = 7;
        PaintHealth(new Rect2(box.Position + new Vector2(0, 1), box.Size.X * 0.52f, 20), now.Health[unit], type.Health);
        List<(string Name, string Value)> facts = [.. Moments(now, type, unit)];
        Does does = DoesNow(now, unit);
        string text = does == Does.Nothing ? "" : Doing(now, unit);
        float x = box.Position.X, y = box.Position.Y + 47;
        while (facts.Count > 1 && facts.Sum(Room) - gap > box.Size.X) facts.RemoveAt(facts.Count - 1);
        if (text != "")
        {
            float room = box.Size.X * 0.48f - 34; // the corner of the steel is cut
            // A long name of a friend gets smaller, or is left out.
            (text, int size) = does == Does.Escorts ? Fit(room, Kit.Small, text, T("Escorting")) : (text, Shrunk(text, Kit.Small, room, Strong));
            Plain(this, new Vector2(box.End.X - 14, box.Position.Y + 18), text, size, now.WaitsForTide[unit] ? Sea : does == Does.Found ? Bad : Quiet, HorizontalAlignment.Right, Strong);
        }
        foreach ((string Name, string Value) fact in facts)
        {
            Plain(this, new Vector2(x, y), fact.Name, Kit.Small, Quiet);
            Plain(this, new Vector2(x + Wide(fact.Name, Kit.Small) + between, y), fact.Value, Kit.Small, Ink, font: Strong);
            x += Room(fact);
        }
        PaintCrew(new Rect2(box.Position.X - Between - PictureWide, box.Position.Y, PictureWide, 30), now.Rank[unit], now.Learned[unit]);

        static float Room((string Name, string Value) f) => gap + Wide(f.Name, Kit.Small) + between + Wide(f.Value, Kit.Small, Strong);
    }

    /// <summary>Whether this type has a line of its own for that. Without it the orders are larger. It goes by the type, so that no key moves in a fight.</summary>
    private bool HasMoments(UnitType type) => type.Seats > 0 || type.Holds > 0 && !Battle.Baseless || type.Ammo > 0 || type.Dives > 0 || type.Crosses is Crossing.Leap or Crossing.Dig || type.Mover == Mover.Ship && (type.Dome > 0 || type.Plugs > 0);

    /// <summary>What one looks at again and again while it fights.</summary>
    private IEnumerable<(string Name, string Value)> Moments(Snapshot now, UnitType type, int unit)
    {
        if (type.Seats > 0) yield return (T("Inside"), T($"{now.Cargo[unit]} of {type.Seats}"));
        if (type.Holds > 0 && !Battle.Baseless && !now.Called.ContainsKey(unit)) yield return (T("Gold on board"), T($"{Mathf.RoundToInt(now.Load[unit] * type.Holds)} of {type.Holds}"));
        if (type.Ammo > 0) yield return (T("Shots"), T($"{now.Ammo[unit]} of {type.Ammo}"));
        if (type.Dives > 0) yield return now.Depths[unit] switch { Depth.Under => (T("Under water"), now.Exposed[unit] ? T("The enemy has found it") : T($"Found within {Battle.Match.World.FoundNow(type.Dives) / 1000} m")), Depth.Up => (T("On the surface"), T("Dives when it stops firing")), _ => (T("Too shallow"), T($"Hides in {World.DiveDepth / 1000f:0.#} m of water")) };
        // A leap or a tunnel that rests, a dome, a plug: only these talents have another word from one moment to the next.
        if (now.CrossRest[unit] <= 0 && (type.Mover != Mover.Ship || type.Dome <= 0 && type.Plugs <= 0)) yield break;
        (string Name, string Value)[] always = [.. TalentsOf(type)];
        foreach ((string Name, string Value) talent in TalentsOf(type, now.CrossRest[unit], now, unit)) if (!always.Contains(talent)) yield return talent;
    }

    /// <summary>On the picture of a single unit: what its crew has learned, and how far it is on the way to the next level.</summary>
    private void PaintCrew(Rect2 strip, int rank, float learned)
    {
        if (rank == 0 && learned <= 0.02f) return;
        // A new crew has no name yet: the first sign that it can earn, still dark, and how far it is on its way.
        if (rank == 0) strip = strip with { Size = new Vector2(strip.Size.X, 24) };
        DrawRect(strip, new Color(Dark, 0.84f));
        if (rank == 0)
        {
            UnitBars.Chevrons(this, strip.Position + new Vector2(15, 12), 1, 1.35f);
            DrawRect(new Rect2(strip.Position.X, strip.Position.Y, 28, strip.Size.Y), new Color(Dark, 0.5f));
            Bar(this, new Rect2(strip.Position.X + 30, strip.GetCenter().Y - 3, strip.Size.X - 38, 6), learned, Gold);
        }
        else
        {
            UnitBars.Chevrons(this, strip.Position + new Vector2(15, 14), rank, 1.35f);
            string crew = T(RankNames[rank]).Caps();
            Plain(this, strip.Position + new Vector2(31, 21), crew, Shrunk(crew, Kit.Small, strip.Size.X - 37, Title), Gold, font: Title);
        }
        if (rank > 0 && rank < World.Ranks) Bar(this, new Rect2(strip.Position.X + 4, strip.End.Y - 8, strip.Size.X - 8, 5), learned, Gold);
        string next = rank == World.Ranks ? T("Repairs itself.") : T($"Next level: +{World.SkillOf(rank + 1) - 100}% damage.");
        Button(strip, _ => { }, new Tip(rank == 0 ? T("A new crew") : T($"{RankNames[rank]}: +{World.SkillOf(rank) - 100}% damage, {100 - World.GuileOf(rank)}% less harm"), next));
    }

    private string AtSea(UnitType type, int upgrades = 0) => type.Mover == Mover.Foot && Battle.Match.World.Types.Upgrades.Any(u => u.Gift == Gift.Vests && (upgrades >> u.Number & 1) != 0) ? T("Swims and shoots") : type.Mover switch { Mover.Land => T("Drowns on low ground"), Mover.Ship when type.Seats > 0 => T("Sits down"), Mover.Ship when type.Settles > 0 => T("Sits down, a fort"), Mover.Ship => T("Runs aground"), Mover.Hover => T("Swims on"), Mover.Foot when type.Skates => T("Walks over the water"), Mover.Foot => T("Swims, cannot fight"), _ => "" };

    private static string Best(UnitType type)
    {
        int[] against = [.. Enum.GetValues<Armour>().Select(a => type.Prefers[(int)a])];
        return ((Armour)Array.IndexOf(against, against.Max())) switch { Armour.Infantry => T("Soldiers"), Armour.Light => T("Vehicles"), Armour.Heavy => T("Tanks"), Armour.Hull => T("Ships"), _ => T("Aircraft") };
    }

    /// <summary>The words of <see cref="UnitType.CannotAttack"/>, so that the tables have them.</summary>
    private static readonly string[] _never = [N("soldiers"), N("vehicles"), N("tanks"), N("ships"), N("aircraft"), N("anything that is not a ship"), N("anything on the ground")];

    /// <summary>What none of its weapons can aim at, beginning with a capital, or nothing.</summary>
    public static string CannotAttack(UnitType type) =>
        type.CannotAttack is { Length: > 0 } never && string.Join(T(", ", "list"), never.Split(", ").Select(n => T(n))) is var all ? all[..1].Caps() + all[1..] : "";

    /// <summary>The name of a type in capitals.</summary>
    private static string Big(UnitType type) => T(type.Name).Caps();
    /// <summary>The same for some of them: a mission can call them something else.</summary>
    private string Big(UnitType type, int[] units) => T(NameOf(type, units)).Caps();
    /// <summary>What a mission calls all of them, or the name of their type.</summary>
    private string NameOf(UnitType type, int[] units) => Battle.Now.Called.GetValueOrDefault(units[0]) is { } name && units.All(i => Battle.Now.Called.GetValueOrDefault(i) == name) ? name : type.Name;

    /// <summary>What a type is good for, for the tooltip of its picture.</summary>
    /// <summary>The picture of what is selected, for the self-test.</summary>
    public Rect2 PictureBox { get; private set; }

    private TipCard Profile(UnitType type)
    {
        var lines = new List<(string, string, Color)>();
        if (type.Strong != "") lines.Add((T("Strong against"), type.Strong, Good));
        if (type.Weak != "") lines.Add((T("Weak against"), type.Weak, Bad));
        if (CannotAttack(type) is { Length: > 0 } never) lines.Add((T("Cannot attack"), never, Quiet));
        if (type.Damage > 0) lines.Add((T("Damage"), T($"{type.Damage * Tide.TicksPerSecond / Math.Max(1, type.Reload)} a second"), Quiet));
        if (type.Hacks > 0) { lines.Add((T("Hacks up to"), T($"{type.Hacks / 1000} m"), Quiet)); lines.Add((T("One hit"), T("Cuts the link"), Bad)); }
        lines.Add(type.Damage > 0 ? (T("Range"), World.IsAfloat(type) && Battle.Tides.Speed != SeaSpeed.LowWater ? T($"{Battle.Match.World.RangeOf(Battle.Player, type.Index) / 1000} m, {Battle.Match.World.RangeAtHighWater(Battle.Player, type.Index) / 1000} m at high water") : T($"{Battle.Match.World.RangeOf(Battle.Player, type.Index) / 1000} m"), Quiet) : (T("Sight"), T($"{Battle.Match.World.SightNow(Battle.Player, type.Index) / 1000} m"), Quiet));
        lines.Add((T("Speed"), T($"{Battle.Match.World.SpeedOf(Battle.Player, type.Index) * Tide.TicksPerSecond / 1000f:0.#} m/s"), Quiet));
        lines.AddRange(TalentsOf(type).Concat(TalentsOfFlyer(type)).Select(t => (t.Name, t.Value, Good)));
        if (!Battle.Tides.Still && AtSea(type) is { Length: > 0 } sea) lines.Add((T("Sea"), sea, Sea));
        if (type.Dives > 0) lines.Add((T("Under water"), T($"found within {Battle.Match.World.FoundNow(type.Dives) / 1000} m"), Good));
        if (type.Loud < 100) lines.Add((T("Quiet"), T($"sonar hears it from {100 - type.Loud}% less far"), Good));
        if (type.Sonar > 0) lines.Add((T("Hears submarines"), T($"within {type.Sonar / 1000} m"), Quiet));
        // What it has been given. On the picture itself these would be crumbs.
        int unit = Battle.Selected.FirstOrDefault(i => Battle.Now.Type[i] == type.Index && Battle.Now.Upgrades[i] != 0, -1);
        if (unit >= 0) lines.AddRange(Battle.Match.World.Types.Upgrades.Where(u => (Battle.Now.Upgrades[unit] >> u.Number & 1) != 0).Select(u => (T(u.Name), T(u.Text), Gold)));
        return new TipCard([], [.. lines], "", Quiet, "");
    }

    private static readonly (Act Act, string Icon, OrderKind Waits)[] Orders =
        [(Act.AttackMove, "o-attack", OrderKind.AttackMove), (Act.Patrol, "o-patrol", OrderKind.Patrol), (Act.Escort, "o-escort", OrderKind.Escort), (Act.ReverseMove, "o-back", OrderKind.Reverse), (Act.Stop, "o-stop", OrderKind.None), (Act.Scatter, "o-spread", OrderKind.None), (Act.Retreat, "o-safe", OrderKind.None), (Act.AwaitTide, "o-wait", OrderKind.None)];
    private static readonly (Act Act, string Icon, Stance Stance)[] Stances =
        [(Act.Aggressive, "s-chase", Stance.Aggressive), (Act.Guard, "s-guard", Stance.Guard), (Act.HoldGround, "s-hold", Stance.HoldGround), (Act.HoldFire, "s-quiet", Stance.HoldFire)];

    /// <summary>What everybody needs, with its name. The rest opens above the last key, and stays until that is pressed again.</summary>
    private static readonly Act[] First = [Act.AttackMove, Act.Stop, Act.Retreat];
    /// <summary>The key for all orders or the few, for the self-test.</summary>
    public Rect2 MoreOrders { get; private set; }

    private const float RestHigh = 136, SwitchHigh = 38;
    /// <summary>How far the opened orders reach above the card.</summary>
    private float Above => Settings.AllOrders && Battle.Selected.Count > 0 && !Battle.SubgroupType.IsBuilding ? RestHigh + SwitchHigh : 0;

    private void PaintOrders(Snapshot now, Rect2 box, UnitType type, int[] same)
    {
        const float last = 40;
        // Of a single unit without numbers the orders are the largest thing after its health.
        float high = Battle.Selected.Count == 1 && !HasMoments(type) ? 88 : 60, grow = high > 60 ? 1.3f : 1, lower = high > 60 ? 13 : 0;
        bool all = Settings.AllOrders, mines = Battle.CanLayMines, able = HasAbility(type);
        float ability = able ? AbilityWide(type) + 4 : 0;
        Stance stance = Battle.StanceOf(same[0]);
        Act[] first = Battle.Selected.All(i => Battle.Match.World.Types[now.Type[i]].Robs) ? [Act.Stop, Act.Retreat] : First; // who cannot fight is not offered it
        bool outs = same.Any(i => now.Cargo[i] > 0);
        int count = first.Length + (first == First || outs ? 1 : 0) + (mines ? 1 : 0);
        float side = (box.Size.X - last - ability - count * 4) / count, x = box.Position.X, y = box.End.Y - high;
        foreach ((Act act, string icon, OrderKind waits) in Orders) if (first.Contains(act)) Key(act, icon, waits != OrderKind.None && Battle.Pending == waits);
        if (mines) Key(Act.LayMines, "o-mine", Battle.Pending == OrderKind.LayMines);
        // One key for the stance: it says which one it is, and a press takes the next.
        int at = Array.FindIndex(Stances, s => s.Stance == stance);
        // While somebody is inside, to let him out stands in its place. The stances are above the last key too.
        if (outs) Key(Act.Scatter, "door", false, called: T("Everybody out")); else if (first == First) Key(Stances[at].Act, Stances[at].Icon, false, Stances[(at + 1) % Stances.Length].Act);
        if (able) PaintAbility(now, new Rect2(x, y, ability - 4, high), type, same);
        var more = MoreOrders = new Rect2(box.End.X - last, y, last, high);
        if (all || Hovers(more)) KeyBox(this, more, Hovers(more), all);
        Icon(this, all ? "minus" : "plus", more.GetCenter(), 22, Ink); // no text
        Button(more, _ => Settings.SetAllOrders(!all), new Tip(all ? T("Fewer orders") : T("All orders"), ""));
        if (!all) return;

        (high, grow, lower) = (60, 1, 0);
        // All others open right above that key, where the mouse is: the orders, and below them the stances, of which one is on, and the repairs.
        side = 62;
        bool selves = type.Ability.Name != "" && !type.IsBuilding;
        float tall = selves ? RestHigh + SwitchHigh : RestHigh;
        var rest = new Rect2(more.End.X - 5 * (side + 4) - 16, box.Position.Y - Pad - tall, 5 * (side + 4) + 12, tall);
        Box(this, rest);
        Area(rest);
        (x, y) = (rest.Position.X + 8, rest.Position.Y + 6);
        foreach ((Act act, string icon, OrderKind waits) in Orders) if (!First.Contains(act) && !(outs && act == Act.Scatter)) Key(act, icon, waits != OrderKind.None && Battle.Pending == waits);
        (x, y) = (rest.Position.X + 8, y + high + 4);
        if (first == First) foreach ((Act act, string icon, Stance which) in Stances) Key(act, icon, which == stance);
        Key(Act.GoHome, "repair", same.All(Battle.CaresOf));
        if (selves) PaintSelf(new Rect2(rest.Position.X + 8, y + high + 4, rest.Size.X - 16, SwitchHigh - 4), same.All(Battle.AutoOf));

        // The sign, and the key for it. With room for it the name stands there too, else in the card under the mouse.
        void Key(Act act, string icon, bool lit, Act? does = null, string? called = null)
        {
            var key = new Rect2(x, y, side, high);
            if (lit || side < 80 || Hovers(key)) KeyBox(this, key, Hovers(key), lit); // on the steel only sign and word
            Color ink = Ink;
            if (side < 80)
            {
                Relief(this, icon, new Vector2(key.GetCenter().X, y + 24), 32, ink);
                if (ShowsKeys) KeyName(this, act, key, new Vector2(key.GetCenter().X, y + 55), side - 6, KeyInk(key), HorizontalAlignment.Center, Kit.Small);
            }
            else
            {
                Relief(this, icon, new Vector2(key.GetCenter().X, y + 20 + lower), 34 * grow, ink);
                string name = called ?? Keys.Of(act).Name;
                Plain(this, new Vector2(key.GetCenter().X, key.End.Y - 6 - lower / 2), name, Menu.Letters(name, Kit.Small, side - 4, Strong, true), Ink, HorizontalAlignment.Center, Strong);
                if (does == null && ShowsKeys) KeyName(this, act, key, new Vector2(key.End.X - 4, y + 14), side / 2 - 18, KeyInk(key), HorizontalAlignment.Right, Kit.Small);
            }
            Button(key, press => Battle.Do(does ?? act, press.ShiftPressed), act == Act.Scatter && Battle.AnyoneInside ? new Tip(T("Everybody out"), "", act) : new Tip(Keys.Of(act).Name, Keys.Of(act).Note, act));
            _shown[act] = Seen(key);
            x += side + 4;
        }
    }

    /// <summary>One more key beside the orders. While it rests its time runs over it, blue while it is at work. A right-click switches whether the units use it by themselves.</summary>
    private void PaintAbility(Snapshot now, Rect2 key, UnitType type, int[] same)
    {
        bool folds = type.Role == Role.BaseVehicle, hot = Hovers(key);
        int ready = folds ? same.Length : same.Count(i => now.AbilityReady[i] <= now.Tick), soonest = folds ? 0 : same.Min(i => now.AbilityReady[i]) - now.Tick;
        bool on = folds ? Battle.Unfolding >= 0 : same.All(i => now.Locked[i]), can = on || ready > 0;
        if (on || hot) KeyBox(this, key, hot, on, can);
        string name = folds ? T("Unfold") : on ? EndOf(type) : T(type.Ability.Name);
        bool large = key.Size.Y > 60;
        var sign = new Vector2(key.GetCenter().X, key.Position.Y + (large ? 33 : 20));
        if (can) Relief(this, folds ? "base" : "ability", sign, large ? 44 : 34, Ink);
        Plain(this, new Vector2(key.GetCenter().X, key.End.Y - (large ? 12.5f : 6)), name, Menu.Letters(name, Kit.Small, key.Size.X - 4, Strong, true), can ? Ink : Quiet, HorizontalAlignment.Center, Strong);
        if (!can)
        {
            Plain(this, sign + new Vector2(0, 10), Minutes(soonest + Tide.TicksPerSecond - 1), Kit.Title, Ink, HorizontalAlignment.Center, Title);
            Bar(this, new Rect2(key.Position.X + 6, key.End.Y - 3, key.Size.X - 12, 3), 1 - soonest / (float)Math.Max(1, type.Ability.Rest), Quiet);
        }
        else if (!on && ready < same.Length)
        {
            string few = $"{ready}/{same.Length}"; // no text
            if (Wide(few, Kit.Small, Title) > key.Size.X / 2 - 22) few = $"{ready}"; // with two large numbers it would lie over the sign, and how many there are stands above
            Plain(this, key.Position + new Vector2(6, 17), few, Kit.Small, Quiet, font: Title);
        }
        if (ShowsKeys) KeyName(this, Act.Ability, key, new Vector2(key.End.X - 4, key.Position.Y + 14), key.Size.X / 2 - 18, KeyInk(key), HorizontalAlignment.Right, Kit.Small);
        Tip tip = folds ? new Tip(T("Unfold"), T("Click a place. It drives there and becomes a base."), Act.Ability)
            : new Tip(on ? EndOf(type) : type.Ability.Name, $"{T(type.Ability.Text)}.\n{T("Right-click")}: {T("Automatic")} ({(same.All(Battle.AutoOf) ? T("On") : T("Off"))})", Act.Ability); // no text
        Button(key, click => { if (click.ButtonIndex == MouseButton.Right && !folds) Battle.Do(Act.OwnAbility); else Battle.Do(Act.Ability, click.ShiftPressed); }, tip);
        _shown[Act.Ability] = Seen(key);
    }

    /// <summary>Whether the units decide themselves, with the switch of the menus.</summary>
    private void PaintSelf(Rect2 self, bool by)
    {
        if (Hovers(self)) Part(this, self, new Color(1, 1, 1, 0.12f));
        var knob = new Rect2(self.End.X - 63, self.Position.Y + 5, 59, 24);
        Plain(this, self.Position + new Vector2(8, 24), T("Automatic"), Menu.Letters(T("Automatic"), Kit.Small, self.Size.X - 78, Strong, true), by ? Ink : Quiet, font: Strong);
        Unmirrored(this, Menu.Theme.GetIcon(by ? "checked" : "unchecked", "CheckButton"), knob, Colors.White); // no text
        Button(self, _ => Battle.Do(Act.OwnAbility), new Tip(T("Automatic ability"), T("Units use it by themselves."), Act.OwnAbility));
        _shown[Act.OwnAbility] = Seen(self);
    }

    /// <summary>What a defence with something of its own does now, or nothing when the usual line says enough.</summary>
    private (string, Color)? Special(Snapshot now, UnitType type, int i)
    {
        World world = Battle.Match.World;
        if (type.Dome > 0)
            return now.Dome[i] ? (T($"Shield: {now.Store[i] * type.Store:0} left."), now.Store[i] < 0.3f ? Gold : Soft)
                : (T($"Shield down. Charging: {now.Store[i] * 100:0}%"), Gold);
        if (now.Heat[i] > 0) return (T($"+{now.Heat[i]}% damage on this target."), Gold);
        if (type.Tunnel && Enumerable.Range(0, now.Count).Any(n => n != i && now.Alive[n] && now.Player[n] == now.Player[i] && world.Types[now.Type[n]].Tunnel))
            return (T("Soldiers can walk to the other Tunnel Gun."), Good);
        if (now.Down[i]) return (T("Under the ground: takes less damage."), Soft);
        if (now.Gain[i] <= 0 || world.Types.Bonds.FirstOrDefault(b => b.Taker == type.Index) is not { } bond) return null;
        return (bond.Damage > 0 ? T($"+{now.Gain[i]}% damage from neighbours.") : T($"+{now.Gain[i]}% range from neighbours."), Good);
    }

    private void PaintBuilding(Snapshot now, BaseView own, Rect2 box, UnitType type, int[] same)
    {
        int first = same[0];
        PaintHealth(new Rect2(box.Position + new Vector2(0, 30), box.Size.X, 18), same.Average(i => now.Health[i]), type.Health);
        TitleRoom = box.Size.X - (HasFlag(type) ? 46 : 12) - Wide(Big(type, same) + (same.Length > 1 ? $"  ×{same.Length}" : ""), Kit.Small, Title);
        (string state, Color colour) = now.Unfolded[first] < 1 ? (now.FoldsUp[first] ? T("Folds up.") : T("Unfolds."), Sea) : own.Hacked[first] > 0 ? (T($"Hacked: {own.Hacked[first] / Tide.TicksPerSecond + 1} s. Shoot the hacker."), Bad) : own.Offline[first] ? (T("Stopped by the sea."), Sea) : now.Suffers(first, ConditionLook.Sparks) ? (T("Switched off for a moment."), Bad) : own.NoPower[first] ? (type.Dome > 0 ? T("No power: the dome is off.") : T("No power: it does not fire."), Bad)
            : own.Repairing[first] ? (T("Being repaired."), Good) : own.LowPower && type.Makes.Length > 0 ? (T("Too little power: half speed."), Bad) : own.Legs[first] ? (T("On sea legs: weaker."), Soft)
            : Special(now, type, first) ?? (type.Power > 0 ? T($"Makes {type.Power} power.") : type.Role == Role.OilRefinery ? OilText(now, type, first) : type.Income > 0 ? T($"Earns {Battle.Match.IncomeOf(Battle.Player, type.Index)} a minute.") : type.Damage > 0 ? T($"{type.Damage} damage every {type.Reload / (float)Tide.TicksPerSecond:0.#} s, up to {Battle.Match.World.RangeOf(Battle.Player, type.Index) / 1000} m.") + (type.IsOfPlace ? " " + T("Comes back when destroyed.") : "") : "", Soft);
        if (state != "") Lines(this, new Vector2(box.Position.X, box.Position.Y + 66), state, box.Size.X, Kit.Small, colour, 2);
        if (type.Role == Role.Command && now.Player[first] == Battle.Player) PaintFoldUp(now, box, first);
        if (!HasFlag(type)) return;
        Icon(this, "flag", new Vector2(box.End.X - 24, box.Position.Y + 12), 24, own.Rally[first] >= 0 ? Good : Quiet);
        Button(new Rect2(box.End.X - 40, box.Position.Y - 4, 32, 32), _ => { }, new Tip(Game.Pad.InUse ? $"{Game.Pad.Sign(PadKey.Order)} {T("Set the flag")}" : MouseWays.LeftGives ? T("Click: set the flag") : own.Rally[first] >= 0 ? T("Right-click moves the flag") : T("Right-click: set the flag"), ""));
    }

    /// <summary>Where the units go that it makes.</summary>
    private bool HasFlag(UnitType type) => type.Makes.Any(t => !Battle.Match.World.Types[t].IsBuilding);

    private string OilText(Snapshot now, UnitType type, int unit)
    {
        int share = now.OilShare[unit];
        return share < 100 ? T($"Earns {Battle.Match.IncomeOf(Battle.Player, type.Index) * share / 100} a minute ({share}%).") : T($"Earns {Battle.Match.IncomeOf(Battle.Player, type.Index) * share / 100} a minute.");
    }

    /// <summary>What this building works on: the first job large, with how far it is, and the ones behind it.</summary>
    private void PaintWork(BaseView own, Rect2 box, UnitType type, int[] same)
    {
        JobView[] jobs = [.. own.Jobs.Where(j => same.Contains(j.Maker))];
        if (jobs.Length == 0) return;
        Part(this, box, new Color(0, 0, 0, 0.32f), new Color(Line, 0.35f));
        JobView job = jobs[0];
        UnitType made = Battle.Match.World.Types[job.Type];
        bool ready = job.State == JobState.Ready, stuck = job.State is JobState.NoMoney or JobState.MapFull or JobState.NoPad or JobState.NeedsBuilding;
        var large = new Rect2(box.Position + new Vector2(8, 6), 96, 64);
        Photo(this, made, large, Colors.White);
        DrawRect(large, ready ? Good : new Color(Line, 0.7f), false, 1.5f);
        float x = large.End.X + 14, room = box.End.X - 12 - x;
        string head = stuck ? T("WAITING") : ready ? T("READY") : T("NOW"), state = BuildMenu.StateOf(job);
        Plain(this, new Vector2(x, box.Position.Y + 22), head, Kit.Small, stuck ? Quiet : ready ? Good : Sea, font: Title);
        if (!ready) Plain(this, new Vector2(box.End.X - 12, box.Position.Y + 23), state, Shrunk(state, stuck ? 18 : 22, room - Wide(head, Kit.Small, Title) - 8, Title), Ink, HorizontalAlignment.Right, Title);
        float name = Math.Min(24, 24 * room / Wide(Big(made), Kit.Text, Title));
        Plain(this, new Vector2(x, box.Position.Y + 46), Big(made), (int)name, Ink, font: Title);
        Bar(this, new Rect2(x, box.Position.Y + 55, room, 9), job.Share, stuck ? Quiet : Sea);
        Button(large, press => Click(press, job), new Tip(made.Name, About(own, job)));
        const float wide = 56;
        float left = box.Position.X + 8, low = box.End.Y - 43;
        // As many as fit beside each other. When more wait, the last place says how many.
        int places = (int)((box.Size.X - 16 + 5) / (wide + 5)), waiting = jobs.Length - 1, shown = waiting > places ? places - 1 : waiting;
        for (int n = 1; n <= shown; n++)
        {
            JobView next = jobs[n];
            UnitType waits = Battle.Match.World.Types[next.Type];
            var tile = new Rect2(left, low, wide, 38);
            Photo(this, waits, tile, new Color(0.80f, 0.84f, 0.88f));
            if (next.Share > 0) Bar(this, new Rect2(tile.Position.X, tile.End.Y - 5, wide, 5), next.Share, Sea);
            if (Hovers(tile)) DrawRect(tile, Pointed);
            DrawRect(tile, new Color(Line, 0.6f), false, 1.2f);
            Button(tile, press => Click(press, next), new Tip(waits.Name, About(own, next)));
            left += wide + 5;
        }
        // Empty places show how the line goes on.
        if (waiting < places) { var free = new Rect2(left, low, wide, 38); DrawRect(free, new Color(1, 1, 1, 0.03f)); DrawRect(free, new Color(Line, 0.35f), false, 1); Icon(this, "plus", free.GetCenter(), 15, new Color(Quiet, 0.6f)); left += wide + 5; }
        if (waiting > shown) { Plain(this, new Vector2(left + 6, low + 25), $"+{waiting - shown}", Kit.Small, Quiet, font: Strong); left += 6 + Wide($"+{waiting - shown}", Kit.Small, Strong) + 5; }
        WorkRoom = box.End.X - 8 - (left - 5);

        void Click(InputEventMouseButton press, JobView job) { if (press.ButtonIndex == MouseButton.Right) Battle.CancelJob(job.Type); else if (job.State == JobState.Ready) Battle.StartPlacing(job.Type); }
    }

    private string About(BaseView own, JobView job) => job.State switch
    {
        JobState.Ready => T("Ready. Click to find a place."), JobState.NoMoney => T("Waits for money."), JobState.MapFull => T("Unit limit reached."), JobState.NoPad => T("No room for more aircraft."), JobState.WaitsForEbb => T("Waits for low water."), JobState.NeedsBuilding => T($"Needs {Battle.Match.World.Types[own.Missing[job.Type] is >= 0 and var need ? need : job.Type].Name}."), _ => T($"Ready in {Minutes(job.TicksLeft)}. A right-click cancels."),
    };

    /// <summary>The strip with keys at the bottom, while it is there.</summary>
    public Rect2? Strip { get; private set; }

    /// <summary>
    /// A strip with keys at the bottom. While an order waits for a place it says what the mouse does then. Together with the
    /// hints for the first match it shows the first keys to know, and it goes with them.
    /// </summary>
    private void PaintHelp(Snapshot now)
    {
        Strip = null;
        string esc = Game.Pad.Or(PadKey.Order, T("Right-click")), click = Game.Pad.Or(PadKey.Choose, T("Left-click")), drag = Game.Pad.Or(PadKey.Choose, T("Drag")), behind = Game.Pad.InUse ? Game.Pad.Sign(PadKey.Orders) + Game.Pad.Sign(PadKey.Order) : T("Shift"), leave = Game.Pad.Or(PadKey.Back, T("Esc")), cancel = T("cancel"), title = "";
        IReadOnlyList<(string Text, Color Colour)> about = Battle.Aiming >= 0 ? Hud.Part<PowerPanel>().About : [];
        (string Key, string Text)[] keys;
        if (Battle.Aiming >= 0) (title, keys) = (T("Choose a target"), [(click, T("launch")), (esc, cancel)]);
        else if (Battle.Unfolding >= 0) (title, keys) = (T("Unfold the base"), [(click, T("place", "to put down")), (esc, cancel)]);
        else if (Battle.Placing >= 0) (title, keys) = (T($"Place the {Battle.Match.World.Types[Battle.Placing].Name}"), [(click, T("build here")), (esc, cancel)]);
        else if (Battle.Tool == Tool.Wall) (title, keys) = (T("Wall"), [(drag, T("a line")), (T("Click a wall"), T("a gate")), (esc, T("end"))]);
        else if (Battle.Tool != Tool.None) (title, keys) = (Battle.Tool == Tool.Sell ? T("Sell") : T("Repair"), [(click, T("a building or wall")), (esc, cancel)]);
        else if (Battle.Pending is OrderKind.AttackMove or OrderKind.Reverse or OrderKind.Move) (title, keys) = (Battle.Pending switch { OrderKind.AttackMove => T("Attack-move"), OrderKind.Reverse => T("Reverse"), _ => T("Force move") }, [(click, T("a place")), (behind, T("more places")), (leave, cancel)]);
        else if (Battle.Pending == OrderKind.Patrol) (title, keys) = (T("Patrol"), [(click, T("a point")), (behind, T("more points")), (T("Click the start"), T("a circle")), (leave, cancel)]);
        else if (Battle.Pending == OrderKind.Escort) (title, keys) = (T("Escort"), [(click, T("a friendly unit")), (leave, cancel)]);
        else if (Battle.Pending == OrderKind.LayMines) (title, keys) = (T("Lay mines"), [(drag, T("a line")), .. Game.Pad.InUse ? (ReadOnlySpan<(string, string)>)[] : [(T("Ctrl + drag"), T("an area")), (T("Click"), T("a few"))], (esc, cancel)]);
        else if (!Settings.Has(Habit.Hints) || Battle.Mission?.IsSharp == true || Battle.LooksOn || Battle.Selected.Count > 0 || now.Tick > HelpTicks || Battle.OrdersGiven > 8 || Hud.Part<Guide>() is { Rebuild: not null }) return; // whoever lost his main building has one thing to do
        else keys = [(drag, T("select")), (Keys.Short(Act.Army), T("whole army")), (MouseWays.LeftGives ? click : esc, T("move, attack")), (Keys.Short(Act.AttackMove), T("attack-move")), (Keys.Short(Act.Retreat), T("retreat")), (Game.Pad.Or(PadKey.Menu, T("Esc")), T("menu"))];

        // Whoever has switched off the hints knows the mouse. What a strike would do, and sea legs, he sees all the same.
        bool legs = Battle.Placing >= 0 && Battle.PlaceGround is Footing.Floods or Footing.Deep;
        if (!Settings.Has(Habit.Hints) && about.Count == 0 && !legs) return;
        if (Battle.Placing >= 0 && Battle.PlaceGround is Footing.Floods or Footing.Deep && !Battle.Match.World.Types[Battle.Placing].OnWater && !Battle.Match.World.Types[Battle.Placing].OnVent)
            keys = [keys[0], (Keys.Short(Act.Ability), Battle.PlaceOnLegs ? T("without sea legs") : T("sea legs")), keys[1]];
        float right = Battle.Base != null ? Hud.MapFrame.Position.X - 8 : Size.X - 16, most = 200;
        float head = title == "" ? 0 : Wide(title.Caps(), Kit.Text, Title) + 22, wide;
        // Long names of keys get smaller before the strip reaches the small map.
        while ((wide = head + keys.Sum(k => Room(k)) + 16) > right - 16 && most > 50) most -= 10;
        // What a strike would do here stands below the keys, not over the target.
        float more = about.Count == 0 ? 0 : 30, told = about.Sum(a => Wide(a.Text, Kit.Small, Strong) + 34);
        wide = Math.Max(wide, told + 16);
        float y = Battle.Selected.Count > 0 ? Card.Position.Y - Math.Max(GroupBar.High, Above) - 64 : Size.Y - 58;
        y -= more;
        var box = new Rect2(Mathf.Clamp(Size.X / 2 - wide / 2, 16, Math.Max(16, right - wide)), y, wide, 46 + more);
        // While the mouse has to find a place, the strip is in nobody's way: it goes when the pointer comes, and the click counts for the ground.
        bool seeks = Battle.Aiming >= 0 || Battle.Unfolding >= 0 || Battle.Placing >= 0 || Battle.Tool != Tool.None || Battle.Pending is not null;
        if (seeks && !Game.Pad.InUse && Look.Seen(box).Grow(12).HasPoint(GetLocalMousePosition())) return;
        Strip = box;
        Box(this, box);
        if (!seeks) Area(box);
        Turn(this, box);
        float x = box.GetCenter().X - told / 2 + 17;
        foreach ((string text, Color colour) in about)
        {
            Plain(this, new Vector2(x, y + more + 26), text, Kit.Small, colour, font: Strong);
            x += Wide(text, Kit.Small, Strong) + 34;
            if (text != about[^1].Text) DrawRect(new Rect2(x - 18, y + more + 12, 1.5f, 16), new Color(Line, 0.9f));
        }
        x = about.Count > 0 ? box.GetCenter().X - (head + keys.Sum(k => Room(k)) - 25) / 2 : box.Position.X + 18;
        if (title != "") Plain(this, new Vector2(x, y + 30), title.Caps(), Kit.Text, Ink, font: Title);
        x += head;
        foreach ((string key, string text) in keys)
        {
            float cap = Look.Cap(this, new Vector2(x, y + 11), key, most: most);
            Plain(this, new Vector2(x + cap + 7, y + 29), text, Kit.Small, Ink);
            x += Room((key, text));
        }
        Straight(this);

        float Room((string Key, string Text) f) => CapWide(f.Key, most: most) + Wide(f.Text, Kit.Small) + 25;
    }
}
