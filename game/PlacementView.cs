using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Finding a place for a building: the cells under it in the colour of the ground, how far the base reaches, and what the sea
/// does here at Flood. It also shows where new units of a selected factory go.
/// </summary>
public sealed partial class PlacementView(Hud hud) : HudPart(hud)
{
    private static readonly Color Dry = new("7df08f"), Floods = new("f5b041"), Deep = new("4fb4f0");

    /// <summary>The last lines at the mouse, for the self-test.</summary>
    public string Said { get; private set; } = "";

    internal IReadOnlyList<(Vector2 At, string Text, int Size, Color Colour)> Lines => _lines;
    private List<(Vector2 At, string Text, int Size, Color Colour)> _lines = [];

    protected override void Paint(Snapshot now)
    {
        (Said, _lines) = ("", []);
        if (Battle.Base is not { } own) return;
        PaintRally(now, own);
        Battle.Floats.RemoveAll(f => Battle.MatchClock - f.Born > 2);
        foreach ((Vector3 place, string text, double born) in Battle.Floats)
        {
            float age = (float)(Battle.MatchClock - born);
            if (OnScreen(place.X, place.Z) is { } at) Text(this, at - new Vector2(0, 20 + age * 26), text, Kit.Text, new Color(Gold, 1 - age / 2), HorizontalAlignment.Center, Title);
        }
        if (Battle.Tool != Tool.None && Battle.Tool != Tool.Wall && Battle.HoverWall < 0 && Battle.HoverUnit is >= 0 and var under && now.Kind[under] == Mover.Fixed && now.Player[under] == Battle.Player)
        {
            UnitType foot = Battle.Match.World.Types[now.Type[under]];
            Vector3 at = now.Place[under];
            PaintFoot(at.X - foot.Wide, at.Z - foot.Deep, at.X + foot.Wide, at.Z + foot.Deep, Battle.AsksForLast ? Danger : Battle.Tool == Tool.Sell ? Gold : Good, 0.3f);
        }
        if (Battle.AsksForLast)
        {
            Vector2 mouse = GetViewport().GetMousePosition() + new Vector2(34, 30);
            SayAt(ref mouse, T("If you go on, this match is lost."), Danger, Kit.Text);
        }
        if (Battle.Placing < 0) { PaintWallAdvice(); return; }
        UnitType type = Battle.Match.World.Types[Battle.Placing];
        if (!type.OnVent && Battle.Unfolding < 0) PaintReach(now, type);
        if (Battle.PlaceCell < 0) return;
        PaintCells(now, type);
        PaintAdvice(type);
    }

    /// <param name="calm">For a long line: the height of the ground around it, so that it does not jump at each ledge.</param>
    private Vector2? OnScreen(float x, float z, bool calm = false)
    {
        float high = 0;
        if (calm) for (int n = 0; n < 12; n++) high += Height(x + 9 * Mathf.Sin(n * Mathf.Tau / 12), z + 9 * Mathf.Cos(n * Mathf.Tau / 12)) / 12;
        else high = Height(x, z);
        var place = new Vector3(x, high, z);
        place.Y = Math.Max(place.Y, Battle.WaterLevel) + 0.3f;
        return Battle.Camera.IsPositionBehind(place) ? null : Battle.Camera.UnprojectPosition(place);
    }

    private float Height(float x, float z) => Snapshot.GroundAt(Battle.Match.World.Map, (int)(x * 1000), (int)(z * 1000));

    /// <summary>Every cell under the building: green stays dry, amber floods, blue is always deep. Red says no.</summary>
    private void PaintCells(Snapshot now, UnitType type)
    {
        Map map = Battle.Match.World.Map;
        bool fine = Battle.PlaceState == Site.Fine;
        foreach (int cell in Map.Under(type, Battle.PlaceCell))
        {
            float x = Map.CentreX(cell) / 1000f, z = Map.CentreY(cell) / 1000f;
            if (OnScreen(x - 0.92f, z - 0.92f) is not { } a || OnScreen(x + 0.92f, z - 0.92f) is not { } b || OnScreen(x + 0.92f, z + 0.92f) is not { } c || OnScreen(x - 0.92f, z + 0.92f) is not { } d) continue;
            Color ground = !now.Knows(cell) ? Quiet : map.NeverCloses(Mover.Land, cell) ? Dry : map.NeverCloses(Mover.Ship, cell) ? Deep : Floods;
            DrawColoredPolygon([a, b, c, d], fine ? new Color(ground, 0.42f) : new Color(Danger.Lerp(ground, 0.25f), 0.42f));
        }
        int[] cells = [.. Map.Under(type, Battle.PlaceCell)];
        if (cells.Length > 0) PaintFoot(cells.Min(c => c % Map.Width) * 2, cells.Min(c => c / Map.Width) * 2, cells.Max(c => c % Map.Width) * 2 + 2, cells.Max(c => c / Map.Width) * 2 + 2, fine ? Good : Danger, 0);
        foreach (float reach in Battle.ReachesOf(type)) PaintCircle(Map.CentreX(Battle.PlaceCell) / 1000f, Map.CentreY(Battle.PlaceCell) / 1000f, reach, new Color(Sea, 0.8f));
        // Where one can build once the base stands there.
        if (Battle.Unfolding >= 0) PaintCircle(Map.CentreX(Battle.PlaceCell) / 1000f, Map.CentreY(Battle.PlaceCell) / 1000f, type.BuildRange / 1000f, new Color(fine ? Sea : Danger, 0.8f));
        if (type.Damage > 0) PaintCircle(Map.CentreX(Battle.PlaceCell) / 1000f, Map.CentreY(Battle.PlaceCell) / 1000f, (Battle.Match.World.IsHighWater ? Battle.Match.World.RangeAtHighWater(Battle.Player, type.Index) : Battle.Match.World.RangeOf(Battle.Player, type.Index)) / 1000f, new Color(Bad, 0.7f));
    }

    private void PaintFoot(float left, float top, float right, float bottom, Color colour, float fill)
    {
        if (OnScreen(left, top) is not { } a || OnScreen(right, top) is not { } b || OnScreen(right, bottom) is not { } c || OnScreen(left, bottom) is not { } d) return;
        if (fill > 0) DrawColoredPolygon([a, b, c, d], new Color(colour, fill));
        DrawPolyline([a, b, c, d, a], new Color(0, 0.03f, 0.05f, 0.6f), 6, true);
        DrawPolyline([a, b, c, d, a], colour, 2.5f, true);
    }

    private void PaintCircle(float x, float z, float radius, Color colour)
    {
        var line = new List<Vector2>();
        for (int n = 0; n <= 72; n++)
        {
            float turn = n * Mathf.Tau / 72;
            if (OnScreen(x + radius * Mathf.Sin(turn), z + radius * Mathf.Cos(turn)) is { } at) line.Add(at);
        }
        if (line.Count > 2) DrawPolyline([.. line], colour, 2, true);
    }

    /// <summary>The circle around each base building in which this building may have its middle, drawn as one line around all of them. That of an ally has his colour and his name.</summary>
    private void PaintReach(Snapshot now, UnitType type)
    {
        bool anew = Battle.Base is { LacksCommand: true } own && own.Command == type.Index; // then every building will do
        var homes = new List<(Vector2 At, float Round, int Player)>();
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] || now.Team[i] != Sides.Own || now.Kind[i] != Mover.Fixed || now.Unfolded[i] < 1) continue;
            UnitType from = Battle.Match.World.Types[now.Type[i]];
            float range = anew && !from.IsOfPlace && now.Player[i] == Battle.Player ? Match.RebuildReach : from.BuildRange;
            if (range > 0) homes.Add((new Vector2(now.Place[i].X, now.Place[i].Z), range / 1000f, now.Player[i]));
        }
        var tops = new Dictionary<int, Vector2>(); // where the name of each player goes
        foreach ((Vector2 middle, float round, int player) in homes)
        {
            var line = new List<Vector2>();
            const int parts = 160;
            for (int n = 0; n <= parts; n++)
            {
                float turn = n % parts * Mathf.Tau / parts;
                Vector2 place = middle + round * new Vector2(Mathf.Sin(turn), Mathf.Cos(turn));
                // What lies within the reach of another building is no edge.
                bool inside = homes.Any(h => h.At != middle && place.DistanceTo(h.At) < h.Round - 0.2f);
                if (!inside && OnScreen(place.X, place.Y, calm: true) is { } at) { line.Add(at); if (new Rect2(500, 150, Size.X - 1000, Size.Y - 300).HasPoint(at) && (!tops.TryGetValue(player, out Vector2 top) || at.Y < top.Y)) tops[player] = at; }
                else Finish(line, player);
            }
            Finish(line, player);
        }
        foreach ((int player, Vector2 at) in tops.OrderBy(t => t.Key))
        {
            if (player == Battle.Player) continue; // the line says it
            string text = Sides.NationOf(player) is { } nation ? T($"WITH {T(nation.Name).Caps()}") : T("WITH YOUR ALLY");
            Plate(this, at - new Vector2(Wide(text, Kit.Mark, Strong) / 2, -5), text, Kit.Mark, Light(player));
        }

        static Color Light(int player) => player == Battle.Player ? Sea : Sides.ColourOf(player).Lightened(0.25f);

        void Finish(List<Vector2> line, int player)
        {
            if (line.Count > 1) { DrawPolyline([.. line], new Color(0, 0.05f, 0.08f, 0.45f), 6, true); DrawPolyline([.. line], new Color(Light(player), player == Battle.Player ? 0.95f : 0.7f), 2.5f, true); }
            line.Clear();
        }
    }

    /// <summary>Whether an ally is still in the match: one may build around his bases too.</summary>
    private static bool HasAlly(Battle battle) => Enumerable.Range(0, battle.Match.Players.Length).Any(p => p != Battle.Player && battle.Match.World.SideOf(p) == Sides.Own && !battle.Match.Players[p].Out);

    /// <summary>Whether the mouse is at a vent that nobody holds. A new player clicks it again and again: he has to hear how it becomes his.</summary>
    private static bool IsFreeVent(Battle battle)
    {
        Vent[] vents = battle.Map.Vents;
        for (int v = 0; v < vents.Length; v++) if (battle.PlaceCell >= 0 && battle.Now.Found[v] && battle.Now.Owner[v] < 0 && battle.Map.Between(vents[v].Cell, battle.PlaceCell) < (long)Match.VentRadius * Match.VentRadius) return true;
        return false;
    }

    /// <summary>Why something cannot stand there, in a few words.</summary>
    private static string Reason(Site site, UnitType type, Battle battle) => site switch
    {
        Site.Fine => "", Site.Unseen => battle.Now.Knows(battle.PlaceCell) ? T("Out of sight") : T("Not explored"), Site.TooFar => HasAlly(battle) ? T("Too far from your base and allies") : T("Too far from your base"), Site.Uneven => T("Ground is not flat"), Site.Taken => T("Something is in the way"),
        Site.OnRamp => T("Blocks the road"), Site.NearVent => T("Too near to the vent"), Site.OnGold => T("Gold lies here"), Site.NearPlace => T("Too near to a place to capture"), Site.NeedsVent => IsFreeVent(battle) ? T("Send a unit here first") : T("Needs a vent that you hold"), Site.NeedsWater => T("Needs deep water"),
        Site.NeedsLegs => T("Needs sea legs here"), Site.OnIce => T("Not on ice"), Site.UnderWater => type.Role == Role.GoldRefinery ? T("Under water. Wait for low water") : T("Under water. Use sea legs, or wait"), Site.NoWay => T("The vehicle cannot get there"), Site.NeedsLand => T("No way out for tanks"), Site.ShutsIn => T("Blocks a unit"), Site.NoMoney => T("Not enough money for sea legs"), _ => T("Not here"),
    };

    private void PaintAdvice(UnitType type)
    {
        Vector2 at = GetViewport().GetMousePosition() + new Vector2(34, 30);
        string no = Reason(Battle.PlaceState, type, Battle);
        if (no != "") Say(no, Bad);
        else if (type.Role == Role.OilRefinery && Battle.Match.NextOilShare(Battle.Player, Battle.PlaceCell) is < 100 and var share) Say(T($"Earns only {share}% here"), Gold);
        // What the ground is only matters when legs or the tide could still make it a good place.
        if (Battle.PlaceState is not (Site.Fine or Site.NeedsLegs or Site.UnderWater or Site.NoMoney)) return;
        int cost = Battle.Match.LegsCost(Battle.Player, type.Index);
        string key = Keys.Name(Act.Ability);
        switch (Battle.PlaceGround)
        {
            case Footing.Floods when Battle.PlaceOnLegs: Say(T($"Sea legs: works in high water, +{cost:N0}"), Sea); Say(T($"{key}: without sea legs"), Ink); break;
            case Footing.Floods: Say(T("Floods: stops in high water"), Floods); Say(T($"{key}: sea legs, {cost:N0} more"), Ink); break;
            case Footing.Deep when !type.OnWater: Say(T($"Sea legs: +{cost:N0}"), Sea); break;
        }

        void Say(string text, Color colour) => SayAt(ref at, text, colour);
    }

    /// <summary>A line of text beside the mouse. The next one goes below it.</summary>
    private void SayAt(ref Vector2 at, string text, Color colour, int size = Kit.Small)
    {
        // Left of the mouse when the build menu would cover it.
        float left = Math.Min(at.X, Hud.MapFrame.Position.X - 16 - Wide(text, size, Strong));
        if (left < at.X) left = Math.Min(left, GetViewport().GetMousePosition().X - 24 - Wide(text, size, Strong));
        _lines.Add((at with { X = left }, text, size, colour));
        Said += text + "\n";
        at.Y += size + 9;
    }

    /// <summary>What the line of wall under the mouse costs and how long it is, or what an old one brings or needs.</summary>
    private void PaintWallAdvice()
    {
        if (Battle.PointerOnScreen || Battle.Tool == Tool.None) return;
        Vector2 at = GetViewport().GetMousePosition() + new Vector2(34, 30);
        if (Battle.Tool != Tool.Wall)
        {
            if (Battle.WallWorth is not { } worth) return;
            if (Battle.Tool == Tool.Sell) SayAt(ref at, $"+{worth.Sells:N0}", Gold, Kit.Text);
            else if (worth.Mends < 0) SayAt(ref at, T("Wait until nobody shoots at it"), Ink);
            else if (worth.Mends == 0) SayAt(ref at, T("Nothing to repair here"), Ink);
            else SayAt(ref at, T($"Repair: {worth.Mends:N0}"), Battle.Base!.Money < worth.Mends ? Bad : Good, 20);
            return;
        }
        if (Battle.GateHere is { } gate) SayAt(ref at, gate.Length == 0 ? T("No gate at a corner") : Battle.HoverWall >= 0 && Battle.Now.WallAt(Battle.HoverWall) is { Gate: true } ? T("Make it a wall") : T($"Gate: {Wall.GatePrice}"), gate.Length == 0 ? Bad : Gold, 20);
        else if (Battle.WallLine is not { } line) return;
        else if (line.Problem != Site.Fine) SayAt(ref at, WhyNoWall(line.Problem, Battle), Bad);
        else SayAt(ref at, T($"{line.Price:N0} · {line.Metres} m"), Gold, Kit.Text);
    }

    /// <summary>The reasons are those of buildings. Only two mean something else for a wall.</summary>
    public static string WhyNoWall(Site site, Battle battle) => site switch { Site.NoMoney => T("Not enough money"), Site.ShutsIn => T("No room for a gate"), _ => Reason(site, battle.Match.World.Types[0], battle) };

    /// <summary>How long the water keeps a building here from working in each cycle: until the last of its cells is free again.</summary>
    private string Stopped()
    {
        Map map = Battle.Match.World.Map;
        int most = 0;
        foreach (int cell in Map.Under(Battle.Match.World.Types[Battle.Placing], Battle.PlaceCell))
        {
            if (map.NeverCloses(Mover.Land, cell) || !map.EverOpen(Mover.Land, cell)) continue;
            int closes = map.UntilClosed(Mover.Land, cell, 0);
            most = Math.Max(most, map.UntilOpen(Mover.Land, cell, closes));
        }
        return Minutes(most);
    }

    private void PaintRally(Snapshot now, BaseView own)
    {
        foreach (int i in Battle.Selected)
        {
            if (now.Kind[i] != Mover.Fixed || own.Rally[i] < 0) continue;
            Vector3 flag = Battle.GroundOf(own.Rally[i]);
            if (OnScreen(now.Place[i].X, now.Place[i].Z) is not { } from || OnScreen(flag.X, flag.Z) is not { } to) continue;
            DrawLine(from, to, new Color(0, 0.03f, 0.05f, 0.5f), 6, true);
            // Dash by dash only on the picture: a flag just before the eye lies millions of points away. See OrderLines.OnPicture.
            float length = from.DistanceTo(to), next = 0;
            Vector2 way = (to - from) / Math.Max(0.01f, length);
            foreach (float at in OrderLines.OnPicture(GetViewportRect().Grow(40), from, way, length, 20, ref next)) DrawLine(from + way * at, from + way * Math.Min(at + 10, length), new Color(Good, 0.9f), 2.5f, true);
            DrawCircle(to, 15, new Color(Dark, 0.85f), true, -1, true);
            Icon(this, "flag", to, 19, Good);
        }
    }
}

/// <summary>The words at the mouse while a place is looked for. They lie above the names and signs of the units there, which would cover them.</summary>
public sealed partial class PlacementWords(Hud hud) : HudPart(hud)
{
    protected override void Paint(Snapshot now) { foreach (var line in Hud.Part<PlacementView>().Lines) Plate(this, line.At, line.Text, line.Size, line.Colour); }
}
