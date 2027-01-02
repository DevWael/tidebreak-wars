using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Health bars, ranks and warnings above the units.</summary>
public sealed partial class UnitBars(Hud hud) : HudPart(hud)
{
    /// <summary>Over the building: what is happening to it, whose work it is, and for how long. It can be read from the normal height.</summary>
    private void PaintHack(Snapshot now, HackView hack)
    {
        UnitType type = Battle.Match.World.Types[now.Type[hack.Building]];
        Color colour = hack.Ours ? Good : Danger;
        string text = hack.Done ? hack.Ours ? T($"Hacked by you  {Mathf.CeilToInt(hack.Ticks / (float)Tide.TicksPerSecond)} s") : T($"Hacked  {Mathf.CeilToInt(hack.Ticks / (float)Tide.TicksPerSecond)} s") : hack.Ours ? T("Breaking in") : T("Somebody breaks in");
        Banner(now.Place[hack.Building] + Vector3.Up * (5 + type.Wide * 0.5f), "link", text, colour, hack.Done, hack.Part);
    }

    private readonly List<Vector2> _off = [];

    /// <summary>The sign of power over every defence that has none, equally large from every height. Where they stand close together one is enough.</summary>
    private void PaintUnpowered(Snapshot now)
    {
        _off.Clear();
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] || !now.Unpowered[i] || !Hud.Sight.See(now.Place[i] + Vector3.Up * 11.2f, out Vector2 at)) continue;
            at.Y -= 20; // above the bar of its health
            if (now.Exposed[i]) at.X += 29; // beside the eye
            if (at.X < -20 || at.Y < -20 || at.X > Size.X + 20 || at.Y > Size.Y + 20 || Near(at) || Hud.IsUnderPanel(new Rect2(at - Vector2.One * 15, Vector2.One * 30))) continue;
            _off.Add(at);
            PowerBar.Starved(this, at, 15);
        }

        bool Near(Vector2 at) { foreach (Vector2 other in _off) if (other.DistanceSquaredTo(at) < 26 * 26) return true; return false; }
    }

    /// <summary>The signs of missing power as they stand now, for the self-test.</summary>
    public IReadOnlyList<Vector2> Off => _off;

    /// <summary>A plate over a place: a sign, a few words, and a bar that says how far something has come.</summary>
    private void Banner(Vector3 place, string icon, string text, Color colour, bool steady, float part)
    {
        if (!Hud.Sight.See(place, out Vector2 at)) return;
        if (at.X < -80 || at.Y < -30 || at.X > Size.X + 80 || at.Y > Size.Y + 30) return;
        float wide = text == "" ? 28 : Wide(text, Kit.Mark, Strong) + 34;
        var box = new Rect2(at.X - wide / 2, at.Y - 30, wide, 27);
        Part(this, box, new Color(Dark, 0.88f), steady || Clock % 0.6 < 0.35 ? colour : null);
        Icon(this, icon, box.Position + new Vector2(14, 12), 17, colour);
        Plain(this, box.Position + new Vector2(27, 18), text, Kit.Mark, Ink, font: Strong);
        DrawRect(new Rect2(box.Position.X + 3, box.End.Y - 5, (wide - 6) * Mathf.Clamp(part, 0, 1), 3), colour);
    }

    /// <summary>The level of a crew: one, two or three golden chevrons, one above the other, with a dark edge so that they stand out from everything.</summary>
    public static void Chevrons(CanvasItem on, Vector2 middle, int rank, float scale)
    {
        float half = 5.5f * scale, step = 4.4f * scale;
        for (int pass = 0; pass < 2; pass++)
            for (int n = 0; n < rank; n++)
            {
                float y = middle.Y + step * ((rank - 1) / 2f - n) + 2 * scale;
                on.DrawPolyline([new(middle.X - half, y), new(middle.X, y - 3.4f * scale), new(middle.X + half, y)], pass == 0 ? new Color(0, 0.02f, 0.03f, 0.9f) : Kit.Changed, (pass == 0 ? 4.6f : 2.1f) * scale, true);
            }
    }

    /// <summary>The name of a unit. When it is not the player's, it says whose it is: "France: Halberd".</summary>
    private string NameOf(Snapshot now, int i, string name)
    {
        if (now.Player[i] == Battle.Player) return T(name);
        string? owner = (Flags.FliesOn(Battle.Match.World.Types[now.Type[i]]) ? Persons.Of(now.Player[i]) : null) ?? Sides.NationOf(now.Player[i])?.Name ?? (now.Team[i] == Sides.Own ? T("Ally") : Sides.Many ? Sides.FullName(now.Team[i]) : null);
        return owner == null ? T($"Enemy {name}") : $"{T(owner)}: {T(name)}";
    }

    /// <summary>For so many seconds after a hit the bar stays, and then it fades.</summary>
    private const double HitStays = 4;

    /// <summary>The bars of the selected units as they stand now. The lines at the mouse keep clear of them.</summary>
    public IReadOnlyList<Rect2> Boxes => _boxes;
    /// <summary>The signs over the squads as they stand now, for the same reason.</summary>
    public IEnumerable<Rect2> Signs => _squads.Select(s => new Rect2(s.At - new Vector2(18, 18), new Vector2(s.Count > 1 ? 62 : 36, 36)));
    private readonly List<Rect2> _boxes = [], _taken = [], _giants = [];
    private readonly List<int> _walking = []; // all giants, so that nobody looks through the whole army for them

    private readonly List<(Vector2 At, int Player, string Sign, float Health, int Count)> _squads = [];

    /// <summary>What a squad is for: to repair, to fight tanks, or to fight soldiers.</summary>
    private static string SignOf(UnitType type) => type.Repairs ? "repair" : type.Prefers[(int)Armour.Heavy] > type.Prefers[(int)Armour.Infantry] ? "rocket" : "person";

    /// <summary>For the self-test: how many signs stand at the edge of the panel for the units behind it.</summary>
    public int SignsAtPanel { get; private set; }

    /// <summary>
    /// Selected units behind the panel at the right are shown at its edge, so that none is forgotten: up to eight chosen ones by type and height,
    /// of an army all together in one sign. With a sign for each a hundred units filled the whole edge.
    /// </summary>
    private void PointUnder(Snapshot now)
    {
        if (Battle.Base == null) return;
        float edge = Hud.MapFrame.Position.X;
        Vector2 all = Size;
        bool army = Battle.Selected.Count > 8;
        var rows = new List<(float Y, int Type, float Health, int Count)>();
        foreach (int i in Battle.Selected)
        {
            if (!now.Alive[i] || now.Kind[i] == Mover.Fixed || !Hud.Sight.See(Battle.PlaceOf(i), out Vector2 at)) continue;
            if (at.X < edge - 16 || at.X > all.X || at.Y < 0 || at.Y > all.Y || !Hud.IsUnderPanel(new Rect2(at - Vector2.One * 6, Vector2.One * 12))) continue;
            int near = army ? rows.Count - 1 : rows.FindIndex(r => r.Type == now.Type[i] && Math.Abs(r.Y - at.Y) < 80);
            if (near < 0) { rows.Add((at.Y, now.Type[i], now.Health[i], 1)); continue; }
            rows[near] = ((rows[near].Y * rows[near].Count + at.Y) / (rows[near].Count + 1), rows[near].Type, rows[near].Health + now.Health[i], rows[near].Count + 1);
        }
        SignsAtPanel = rows.Count;
        float low = 0;
        foreach ((float y, int type, float health, int count) in rows.OrderBy(r => r.Y))
        {
            low = Math.Max(low + 38, y);
            var box = new Rect2(edge - 70, low - 16, 60, 32);
            Part(this, box, new Color(Dark, 0.90f), Good, 1.5f);
            DrawColoredPolygon([new(box.End.X, low - 8), new(box.End.X + 9, low), new(box.End.X, low + 8)], Good);
            Icon(this, army ? "tank" : Icons.Of(Battle.Match.World.Types[type]), box.Position + new Vector2(19, 13), 21, Ink);
            Plain(this, box.Position + new Vector2(35, 20), $"×{count}", Kit.Mark, Ink, font: Title);
            Bar(this, new Rect2(box.Position.X + 5, box.End.Y - 8, box.Size.X - 10, 4), health / count, OfHealth(health / count));
        }
    }

    /// <summary>For the self-test: how many bombs the bars of the last picture showed as still there.</summary>
    public int ShotsShown { get; private set; }

    /// <summary>What a jet still carries, a part for each shot. On its pad they fill up again.</summary>
    private void PaintShots(Rect2 row, int all, int left, float loaded)
    {
        ShotsShown += left;
        DrawRect(row.Grow(1), new Color(0, 0.02f, 0.03f, 0.85f));
        float part = row.Size.X / all;
        if (left == 0 && loaded > 0) DrawRect(row with { Size = new Vector2(row.Size.X * loaded, row.Size.Y) }, new Color(Quiet, 0.8f));
        for (int n = 0; n < left; n++) DrawRect(new Rect2(row.Position.X + part * n, row.Position.Y, part - 1, row.Size.Y), Kit.Changed);
        for (int n = 1; n < all; n++) DrawRect(new Rect2(row.Position.X + part * n - 1, row.Position.Y, 1, row.Size.Y), new Color(0, 0.02f, 0.03f));
    }

    /// <summary>From so many bars on the picture is a great fight.</summary>
    private const int Crowd = 20;
    /// <summary>In a great fight only who is hurt this badly keeps the bar that tells of a hit: seventy red bars were louder than the front, and the units are seen without them.</summary>
    private const float Badly = 0.4f;
    private float _great; // how much of a great fight it is, 0 to 1. It changes slowly, so that no bar blinks
    private int _hit;     // so many in view have a bar only because they were hit
    private double _painted;
    private int _tick = -999, _jumped;

    /// <summary>Whether a sign stands close to this place already. If not, it is noted: the next one there is not drawn.</summary>
    private bool HasSign(Vector2 at)
    {
        foreach (Vector2 other in _signs) if (other.DistanceSquaredTo(at) < 46 * 46) return true;
        _signs.Add(at);
        return false;
    }
    private readonly List<Vector2> _signs = [];
    private readonly Vector2[] _diamond = new Vector2[4];

    private bool IsTaken(Rect2 bar) { foreach (Rect2 other in _taken) if (other.Intersects(bar)) return true; return false; }

    private int SquadNear(int player, string sign, Vector2 at)
    {
        for (int n = 0; n < _squads.Count; n++) if (_squads[n].Player == player && _squads[n].Sign == sign && _squads[n].At.DistanceTo(at) < 52) return n;
        return -1;
    }

    protected override void Paint(Snapshot now)
    {
        Vector2 all = Size;
        _boxes.Clear();
        _taken.Clear();
        _signs.Clear();
        ShotsShown = 0;
        _squads.Clear();
        // After a jump in a replay, and in the first pictures, it is at once as it will be.
        if (Math.Abs(now.Tick - _tick) > Tide.TicksPerSecond) _jumped = 3;
        float fights = _hit > Crowd ? 1 : _hit < Crowd * 3 / 4 ? 0 : _great;
        _great = _jumped-- > 0 ? fights : Mathf.MoveToward(_great, fights, (float)Math.Clamp(Clock - _painted, 0, 1));
        (_hit, _painted, _tick, _jumped) = (0, Clock, now.Tick, Math.Max(_jumped, 0));
        foreach (HackView hack in now.Hacks) PaintHack(now, hack);
        PaintUnpowered(now);
        PaintIdleGold(now);
        foreach (CharmView charm in now.Charms) PaintCharm(now, charm);
        foreach (StormView storm in now.Storms) PaintStorm(storm);
        foreach (ChargeView charge in now.Charges) PaintCharge(now, charge);
        foreach (HoldView hold in now.Holds) PaintHold(now, hold);
        foreach (FieldView field in now.Grounds) PaintField(field);
        for (int i = 0; i < now.Count; i++) if (now.Alive[i] && now.Slung[i] >= 0) PaintLift(now, i);
        PaintMines();
        PaintSpies(now);
        NoteGiants();
        Battle.SpySigns.Clear();
        TideClock? rises = Hud.Alarms.Calls.Count > 0 && Hud.Alarms.Calls[0].Kind == AlarmKind.Sea && Hud.Part<TideClock>() is var clock && clock.Threatens(now) != 0 ? clock : null;
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] || now.Within[i] >= 0 || now.IsInside(i) || now.Young[i] && now.CarriedBy[i] >= 0 || now.Spies[i] == SpyLook.Guise) continue;
            bool spy = now.Spies[i] != SpyLook.None, chosen = Battle.Selected.Contains(i), pointed = i == Battle.HoverUnit && Battle.Aiming < 0;
            if (now.Kind[i] == Mover.Foot && !spy && !chosen && i != Battle.HoverUnit && NoteSquad(i, now.Player[i]) && !now.Caught[i] && !now.Exposed[i]) continue; // the ring of the badge is its health, and a bar would lie below it
            // A bar is there for who is chosen, under the mouse or was just hit, and for all when the setting says so. Of a large army that is chosen only the hurt ones have one: the ring says the rest.
            bool risks = rises != null && now.Kind[i] is Mover.Land or Mover.Ship && rises.Warns(now, i);
            float shown = spy || Settings.Has(Habit.HealthBars) || pointed || chosen && (Battle.Selected.Count <= 8 || now.Health[i] < 0.995f) || now.Caught[i] || now.Exposed[i] || now.Melts[i] is > 0 and < MeltsSoon ? 1 : Mathf.Clamp((float)(HitStays + 1 - Battle.SinceHit(i)), 0, 1);
            if (shown <= 0 && !risks) continue;
            Vector3 place = Battle.PlaceOf(i) + Vector3.Up * (UnitModels.HeightOf(Battle.Match.World.Types[now.Type[i]]) + 2.2f);
            if (!Hud.Sight.See(place, out Vector2 at)) continue;
            UnitType type = Battle.Match.World.Types[now.Type[i]];
            if (at.X < -60 || at.Y < (type.IsGiant ? -200 : -20) || at.X > all.X + 60 || at.Y > all.Y + 20) continue;
            bool giant = type.IsGiant, ranked = pointed || Battle.Selected.Count <= 8 && chosen;
            // Who stands under a giant has no bar over its body, or nobody would know whose it is.
            if (!giant && !pointed && !(chosen && (Battle.Selected.Count <= 8 || type.Health >= 3000)) && (Under(i) || Covered(at))) continue; // but the player must see what he has selected, above all what is dear
            float health = Mathf.Clamp(now.Health[i], 0, 1);
            int parts = type.Figures > 1 ? type.Figures : 1; // of a squad one part for each man
            float wide = Math.Clamp(32 + type.Health / 60f, 40, 90) * (giant ? 1.35f : 1), high = giant || now.Team[i] != Sides.Own ? 8 : 6;
            Color colour = now.Team[i] != Sides.Own ? Danger : OfHealth(health); // red is the enemy alone
            var bar = new Rect2(at.X - wide / 2, at.Y, wide, high);
            // Where units stand close together their bars go up like the steps of a stair, so that each can be read. In a huge
            // army nobody could read them anyway, and comparing each with all others would hold up the picture.
            // And in a great fight the stairs became a wall that hid the units: there a bar that only tells of a hit goes up one step, or is not there.
            bool must = giant || chosen || pointed || risks || spy || Settings.Has(Habit.HealthBars) || now.Caught[i] && now.Team[i] == Sides.Own || now.Exposed[i] || now.Melts[i] is > 0 and < MeltsSoon;
            if (!must)
            {
                _hit++;
                if (health > Badly) shown *= 1 - _great;
                if (shown <= 0.01f) continue;
            }
            int steps = must ? 6 : _taken.Count < Crowd ? 3 : 1;
            for (int step = 0; step < steps && _taken.Count < 250 && IsTaken(bar.Grow(3)); step++) bar.Position -= new Vector2(0, high + 9);
            if (!must && IsTaken(bar.Grow(1))) continue;
            // The bar of a giant stays in sight below the panels at the top. Of the others none looks out from behind a panel.
            if (giant) bar.Position = new Vector2(bar.Position.X, Math.Max(12, bar.Position.Y));
            if (giant) for (int step = 0; step < 20 && bar.Position.Y < Size.Y / 3 && Hud.IsUnderPanel(bar.Grow(16)); step++) bar.Position += new Vector2(0, 10);
            else if (!pointed && Hud.IsUnderPanel(bar.Grow(3))) continue;
            at.Y = bar.Position.Y;
            _taken.Add(bar);
            if (risks)
            {
                // The sea will take this one: the sign of the alarm stands over it.
                var sign = new Vector2(at.X, at.Y - 20);
                // In gold and at rest: red is the enemy alone, and a column with a red sign on each looked like his. Close together one sign is enough.
                if (!HasSign(sign))
                {
                    bool lit = Hud.Alarms.Lights(AlarmKind.Sea);
                    DrawCircle(sign, 13, Kit.Steel, true, -1, true);
                    DrawArc(sign, 13, 0, Mathf.Tau, 28, lit ? Gold : Quiet, 2, true);
                    Icon(this, now.Kind[i] == Mover.Ship ? "anchor" : "drowns", sign, 18, lit ? Gold : Colors.White);
                }
            }
            if (shown <= 0) continue;
            if (chosen) _boxes.Add(bar.GrowIndividual(24, 8, 4, 4));
            // One dark ground for all, friend and enemy: only what is left has a colour.
            DrawRect(bar.Grow(1.5f), new Color(0, 0.02f, 0.03f, 0.72f * shown));
            float full = Math.Max(wide * health, 5);
            DrawRect(bar with { Size = new Vector2(full, high) }, new Color(colour, shown));
            for (int n = 1; n < parts; n++) DrawRect(new Rect2(bar.Position.X + wide * n / parts - 0.5f, bar.Position.Y, 1, high), new Color(0, 0.02f, 0.03f, 0.75f * shown));
            // With more than one enemy the sign says which, and with allies a dot says whose it is.
            if (now.Team[i] == Sides.Own ? now.Player[i] != Battle.Player : Sides.Many) Sides.Draw(this, new Vector2(bar.Position.X - 10, bar.GetCenter().Y), 6.5f, Sides.SignOf(now.Team[i]), Sides.ColourOf(now.Player[i]), new Color(0, 0.02f, 0.03f, 0.9f));
            if (type.Role == Role.GoldTruck && now.Team[i] == Sides.Own)
            {
                var gold = new Rect2(bar.Position.X, bar.End.Y + 3, wide, 4);
                DrawRect(gold.Grow(1), new Color(0, 0.02f, 0.03f, 0.85f));
                DrawRect(gold with { Size = new Vector2(wide * now.Load[i], 4) }, Kit.Changed);
            }
            if (type is { Jet: true, Ammo: > 0 } && now.Player[i] == Battle.Player) PaintShots(new Rect2(bar.Position.X, bar.End.Y + 3, wide, 4), type.Ammo, now.Ammo[i], now.Loaded[i]);
            if (now.Rank[i] > 0 && ranked) Chevrons(this, giant ? new Vector2(bar.Position.X - 17, at.Y + 7) : new Vector2(bar.End.X + 11, at.Y + 4), now.Rank[i], giant ? 1.9f : 1.35f);
            // Where a click would make them stay with it, the line at the mouse has its name.
            if (pointed && Hud.Points && !(chosen && Battle.Selected.Count == 1) && Battle.Intent().Kind != OrderKind.Escort) Name(at + new Vector2(0, -9), NameOf(now, i, now.Called.GetValueOrDefault(i, type.Name)), now.Team[i] == Sides.Own ? Ink : Sides.ColourOf(now.Player[i]).Lightened(0.35f));
            if (spy && now.Player[i] == Battle.Player) Battle.SpySigns[i] = at - new Vector2(0, 17);
            if (now.Exposed[i] && !now.Caught[i]) State("eye", T("Found"), Bad);
            else if (spy && now.LookedAt[i] > 0) State("eye", T("Watched! Go away"), Clock % 0.4 < 0.25 ? Bad : Ink);
            else if (spy && now.Spies[i] != SpyLook.Bare && now.Robbery[i] <= 0) State(now.Spies[i] == SpyLook.Under ? "dive" : "mask", now.Spies[i] == SpyLook.Under ? T("Under water") : T("Masked"), Good);
            else if (spy && now.Team[i] != Sides.Own) State("mask", T("Spy"), Bad);
            if (now.Melts[i] is > 0 and < MeltsSoon && Clock % 0.8 < 0.55) Name(at + new Vector2(0, pointed ? -34 : -9), T($"Ice melts in {Mathf.CeilToInt(now.Melts[i] / (float)Tide.TicksPerSecond)} s"), Bad);
            if (now.Caught[i] && now.Team[i] == Sides.Own)
                State(now.Kind[i] == Mover.Ship ? "anchor" : "drowns", now.Kind[i] == Mover.Ship ? T("Aground") : T("Drowning"), Hud.Alarms.Lights(AlarmKind.Sea) ? Bad : Ink);

            // A sign at rest, the word for it under the mouse.
            void State(string icon, string word, Color colour)
            {
                if (pointed) { Name(at + new Vector2(0, -34), word, colour); return; }
                if (risks) return; // it has the sign of the alarm already
                if (!spy && HasSign(at - new Vector2(0, 17))) return;
                Disc(this, at - new Vector2(0, 17), 12, new Color(Dark, 0.85f));
                Icon(this, icon, at - new Vector2(0, 17), 18, colour);
            }
        }

        foreach ((Vector2 at, int player, string sign, float health, int count) in _squads)
            if (!Hud.IsUnderPanel(new Rect2(at - new Vector2(18, 18), new Vector2(62, 36)))) MarkSquad(at, player, sign, health / count, count);
        PointUnder(now);

        bool Under(int i)
        {
            foreach (int g in _walking)
                if (g != i && now.Kind[i] is not (Mover.Air or Mover.Fixed) && new Vector2(now.Place[g].X - now.Place[i].X, now.Place[g].Z - now.Place[i].Z).Length() < 20) return true;
            return false;
        }

        // The body of each giant on the screen. What lies behind it has no bar on its body: it would look like a part of the giant.
        void NoteGiants()
        {
            _giants.Clear();
            _walking.Clear();
            for (int g = 0; g < now.Count; g++)
            {
                UnitType type = Battle.Match.World.Types[now.Type[g]];
                if (!now.Alive[g] || !type.IsGiant) continue;
                _walking.Add(g);
                if (Battle.Camera.IsPositionBehind(Battle.PlaceOf(g))) continue;
                Vector2 foot = Battle.Camera.UnprojectPosition(Battle.PlaceOf(g)), head = Battle.Camera.UnprojectPosition(Battle.PlaceOf(g) + Vector3.Up * UnitModels.HeightOf(type));
                float tall = foot.Y - head.Y;
                _giants.Add(new Rect2(head.X - tall * 0.45f, head.Y, tall * 0.9f, tall));
            }
        }

        bool Covered(Vector2 at) { foreach (Rect2 giant in _giants) if (giant.HasPoint(at)) return true; return false; }

        // Squads of one kind that stand close together share a badge. An enemy always has one, or nobody would see him. The own ones only near the mouse: else they have a bar when they are hurt, as all others.
        bool NoteSquad(int i, int player)
        {
            Vector3 over = Battle.PlaceOf(i) + Vector3.Up * 5.5f;
            if (!Hud.Sight.See(over, out Vector2 at) || !new Rect2(Vector2.Zero, all).HasPoint(at)) return true;
            if (now.Team[i] == Sides.Own && !Look.AllKeys && (Battle.PointerOnScreen || at.DistanceTo(Hud.Mouse) > 70)) return false;
            string sign = SignOf(Battle.Match.World.Types[now.Type[i]]);
            int near = SquadNear(player, sign, at);
            if (near < 0) { _squads.Add((at, player, sign, now.Health[i], 1)); return true; }
            var squad = _squads[near];
            _squads[near] = ((squad.At * squad.Count + at) / (squad.Count + 1), player, sign, squad.Health + now.Health[i], squad.Count + 1);
            return true;
        }

        // Soldiers are small: a disc in the colour of their side stands over each squad, and an enemy's is a diamond. The arc is their health.
        void MarkSquad(Vector2 at, int player, string sign, float health, int count)
        {
            int team = Sides.SideOf(player);
            Color side = Sides.ColourOf(player);
            if (team == Sides.Own)
            {
                Disc(this, at, 11.5f, new Color(Dark, 0.88f));
                // A whole ring is a disc under another one. Only one with a gap has to be drawn as a line.
                if (health > 0.995f) { Disc(this, at, 11, OfHealth(1)); Disc(this, at, 9.2f, new Color(Dark, 1)); }
                Disc(this, at, 8.6f, side.Darkened(0.15f));
                if (health <= 0.995f) DrawArc(at, 10.1f, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * health, 28, OfHealth(health), 2.2f, true);
            }
            else foreach ((float r, Color colour) in (ReadOnlySpan<(float, Color)>)[(11.2f, new Color(Dark, 0.80f)), (9.4f, side.Darkened(0.30f))])
            {
                (_diamond[0], _diamond[1], _diamond[2], _diamond[3]) = (at + new Vector2(0, -r), at + new Vector2(r, 0), at + new Vector2(0, r), at + new Vector2(-r, 0));
                DrawColoredPolygon(_diamond, colour); // the engine takes a copy
            }
            Icon(this, sign, at, team == Sides.Own ? 12.5f : 11, Colors.White);
            if (team == Sides.Own ? player != Battle.Player : Sides.Many) Sides.Draw(this, at - new Vector2(12.5f, 11), 5.5f, Sides.SignOf(team), side, new Color(0, 0.02f, 0.03f, 0.9f));
            if (count > 1) Plate(this, at + new Vector2(17, 5), $"×{count}", Kit.Mark, Ink);
        }

        void Name(Vector2 at, string text, Color colour) => Plate(this, at - new Vector2(Wide(text, Kit.Mark, Strong) / 2, 0), text, Kit.Mark, colour);
    }
}
