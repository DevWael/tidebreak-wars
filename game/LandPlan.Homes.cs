using Godot;

namespace TidebreakWars.Game;

// Villages, ways, shores, woods, and what an older war has left.
public sealed partial class LandPlan
{
    /// <summary>A house of the map, and the shape it is drawn with here. Its front looks along its turn.</summary>
    public readonly record struct Home(int Thing, Vector2 Place, float Turn, string Name, string Shape, int Village);

    public readonly List<Home> Homes = [];
    /// <summary>For the houses of the map that look different here: their places, and the shape.</summary>
    public readonly Dictionary<(float X, float Z), string> Dressed = [];
    private readonly List<(Vector2 Middle, float Reach, int[] Homes)> _villages = [];

    /// <summary>A thing of the map as it is drawn here.</summary>
    public Landscape.Thing Dress(Landscape.Thing thing) => Dressed.TryGetValue((thing.X, thing.Z), out string? shape) && IsHome(thing.Name) ? thing with { Name = LandShapes.Mark + shape, Turn = thing.Turn, Size = Math.Min(thing.Size, 1.05f), Sink = Math.Min(thing.Sink, 0.3f) } : thing;

    private static bool IsHome(string name) => name is "farmhouse" or "fishing-hut" or "house-a" or "house-b" or "house-c" or "norman-a" or "norman-b" or "delta-house";

    private void FindHomes()
    {
        var all = new List<(int Thing, Landscape.Thing What)>();
        for (int n = 0; n < _land.Things.Length; n++) if (IsHome(_land.Things[n].Name) && _land.Things[n].Size > 0.45f) all.Add((n, _land.Things[n]));
        // Who lives within 42 m of a neighbour lives in the same village, as in LifePlan.
        int[] of = [.. Enumerable.Range(0, all.Count)];
        int Root(int n) { while (of[n] != n) n = of[n] = of[of[n]]; return n; }
        for (int a = 0; a < all.Count; a++)
            for (int b = 0; b < a; b++) if (new Vector2(all[a].What.X - all[b].What.X, all[a].What.Z - all[b].What.Z).LengthSquared() < 42 * 42) of[Root(a)] = Root(b);
        foreach (var group in Enumerable.Range(0, all.Count).GroupBy(Root))
        {
            int[] mine = [.. group];
            Vector2 middle = Vector2.Zero;
            foreach (int n in mine) middle += new Vector2(all[n].What.X, all[n].What.Z) / mine.Length;
            // The church stands where the village has its middle.
            (int Thing, string Shape) church = (-1, "");
            if (mine.Length >= 6)
                foreach ((string instead, string shape) in _style.Church)
                    if (church.Thing < 0 && mine.Where(n => all[n].What.Name == instead).OrderBy(n => (new Vector2(all[n].What.X, all[n].What.Z) - middle).Length()).Select(n => (int?)n).FirstOrDefault() is { } best) church = (best, shape);
            int first = Homes.Count;
            foreach (int n in mine.OrderBy(n => all[n].What.X))
            {
                Landscape.Thing what = all[n].What;
                var place = new Vector2(what.X, what.Z);
                string shape = n == church.Thing ? church.Shape : "";
                if (shape == "" && _style.Homes.TryGetValue(what.Name, out string[]? choice))
                    // Not the one that a neighbour has, and else the rarest one.
                    shape = choice.OrderBy(s => Homes.Where(h => h.Shape == s).Sum(h => Math.Max(0, 1 - (h.Place - place).Length() / 60) is var near ? near * near * near * 900 : 0) + Homes.Skip(first).Count(h => h.Shape == s) * 4 + Flora.Luck(what.X, what.Z, 31 + s[^1])).First();
                Homes.Add(new Home(all[n].Thing, place, what.Turn, what.Name, shape, _villages.Count));
                if (shape != "") Dressed[(what.X, what.Z)] = shape;
                Take(place, what.Name is "farmhouse" ? 9 : 7);
            }
            // Who came last had no choice: then a neighbour takes another one.
            for (int n = first; n < Homes.Count; n++)
            {
                Home one = Homes[n];
                if (one.Shape == church.Shape || !_style.Homes.TryGetValue(one.Name, out string[]? choice)) continue;
                bool Alike(string shape) => Homes.Any(h => h.Thing != one.Thing && h.Shape == shape && (h.Place - one.Place).Length() < 15);
                if (!Alike(one.Shape) || choice.FirstOrDefault(s => !Alike(s)) is not { } other) continue;
                Homes[n] = one with { Shape = other };
                Dressed[(one.Place.X, one.Place.Y)] = other;
            }
            _villages.Add((middle, Enumerable.Range(first, Homes.Count - first).Max(h => (Homes[h].Place - middle).Length()), [.. Enumerable.Range(first, Homes.Count - first)]));
        }
        // A garden and a yard come before the fields take the ground.
        foreach (Home home in Homes)
        {
            Vector2 front = new(Mathf.Sin(home.Turn), Mathf.Cos(home.Turn)), side = new(front.Y, -front.X);
            float wide = home.Name is "farmhouse" ? 9.5f : home.Name is "norman-b" or "house-b" ? 7.5f : 5.5f;
            if (Chance(0.72f))
                foreach (Vector2 at in (ReadOnlySpan<Vector2>)[home.Place - front * 8.4f, home.Place + side * (wide + 4), home.Place - side * (wide + 4)])
                    if (Garden(at, home.Turn)) break;
            bool paved = Paved(home.Place, 9);
            for (int n = 0, set = 0; n < (paved ? 16 : 9) && set < (paved ? 4 : 3); n++)
            {
                // In a paved town things stand close to the walls, and the streets stay free.
                Vector2 at = home.Place + front * Any(-9, 7) + side * (wide + Any(0, paved ? 1.6f : 4)) * (Chance(0.5f) ? 1 : -1);
                string what = One(_style.Yard);
                if (Set(what, at, home.Turn + (Chance(0.7f) ? 0 : Mathf.Pi / 2) + Any(-0.25f, 0.25f), what is "washing" or "cart" or "logs" ? 2.2f : 1.3f, onRoad: paved)) set++;
            }
        }

        bool Garden(Vector2 at, float turn)
        {
            if (!Set(One(_style.Garden), at, turn + (Chance(0.5f) ? 0 : Mathf.Pi / 2), 3.1f)) return false;
            Vector2 a = new(Mathf.Cos(-turn), Mathf.Sin(-turn)), b = new(-a.Y, a.X);
            if (Chance(0.6f))
                foreach ((Vector2 to, float t) in (ReadOnlySpan<(Vector2, float)>)[(b * 3.6f + a * 2, 0), (b * 3.6f - a * 2, 0), (-b * 3.6f + a * 2, 0), (-b * 3.6f - a * 2, 0), (a * 4 + b * 1.6f, Mathf.Pi / 2), (-a * 4 + b * 1.6f, Mathf.Pi / 2)])
                    if (_road[At(at + to)] > 1 && _ground[At(at + to)] > Dry) Add("fence", at + to, turn + t, 1, along: a);
            return true;
        }
    }

    /// <summary>Along the Nile: doves above the villages, donkeys on their way to the field, water lifted from the canals, and sails at the bank.</summary>
    private void Bank()
    {
        if (!_style.Nile) return;
        foreach ((Vector2 middle, float reach, int[] homes) in _villages)
        {
            for (int n = 0, set = 0; n < 60 && set < 1 + homes.Length / 5; n++) if (Set("dove", middle + Vector2.FromAngle(Any(0, Mathf.Tau)) * Any(8, reach + 9), Any(0, 6), 3.2f)) set++;
            for (int n = 0, set = 0; n < 60 && set < 1 + homes.Length / 9; n++) if (Set("donkey", middle + Vector2.FromAngle(Any(0, Mathf.Tau)) * Any(6, reach + 14), Any(0, 6), 2.2f, onRoad: Paved(middle, 9))) set++;
        }
        int wheels = 0, beams = 0, sails = 0;
        List<Vector2> lifts = [], boats = [];
        for (int n = 0; n < 60000 && (wheels < 9 || beams < 14 || sails < 12); n++)
        {
            Vector2 at = new(Any(-60, _land.MapWide + 60), Any(-60, _land.MapHigh + 60));
            int c = At(at);
            if (_kept[c]) continue;
            Vector2 down = Low(at);
            if (sails < 12 && _ground[c] is > -1.6f and < -0.9f && _sea[c] == 0 && _ground[At(at + down * -7)] > 0.4f && boats.TrueForAll(b => (b - at).Length() > 45))
            {
                Add("felucca", at, Mathf.Atan2(-down.Y, down.X), 1, true); // along the bank
                boats.Add(at);
                sails++;
            }
            // Where a field ends at a ditch.
            else if ((wheels < 9 || beams < 14) && _plot[c] > 0 && Math.Abs(_edge[c]) < 1.2f && _ground[c] > 0.6f && _ground[At(at + down * 6)] < _ground[c] - 0.35f && _road[c] > 3)
            {
                bool wheel = wheels < 9 && Chance(0.4f);
                if (!lifts.TrueForAll(b => (b - at).Length() > 34)) continue;
                lifts.Add(at);
                // The wheel, on the left of the sakia, and the bucket, before the shaduf, hang over the water.
                Add(wheel ? "sakia" : "shaduf", at, wheel ? Mathf.Atan2(down.Y, -down.X) : Mathf.Atan2(down.X, down.Y));
                if (wheel) wheels++; else beams++;
            }
        }

        Vector2 Low(Vector2 at) => new Vector2(_ground[At(at.X - 5, at.Y)] - _ground[At(at.X + 5, at.Y)], _ground[At(at.X, at.Y - 5)] - _ground[At(at.X, at.Y + 5)]) is var way && way.Length() > 0.01f ? way.Normalized() : Vector2.Right;
    }

    private bool Sandy(int c) => _kind[c] is "sand" or "dune" or "gravel" or "mud" or "plain";

    /// <summary>What a coast is known for: LandStyle.Known.</summary>
    private void Known()
    {
        foreach ((string shape, int many, LandSpot where, float room) in _style.Known)
        {
            // A small map has less of it.
            var mine = new List<Vector2>(); // not all things of the land: there are thousands of them
            float apart = where == LandSpot.Village ? 25 : where == LandSpot.Meadow ? 48 : 30;
            int set = 0, wanted = Math.Max((many + 1) / 2, (int)(many * Math.Min(1, _land.MapWide * _land.MapHigh / 2.2e6f)));
            for (int n = 0; n < 20000 && set < wanted; n++)
            {
                Vector2 at = where == LandSpot.Village && _villages.Count > 0 ? _villages[_dice.Next(_villages.Count)] is var v ? v.Middle + Vector2.FromAngle(Any(0, Mathf.Tau)) * Any(6, v.Reach + 12) : default : new(Any(-90, _land.MapWide + 90), Any(-90, _land.MapHigh + 90));
                int c = At(at);
                float high = _ground[c];
                if (_kept[c] || mine.Exists(t => (t - at).LengthSquared() < apart * apart)) continue;
                int before = set;
                switch (where)
                {
                    case LandSpot.Village: if (Set(shape, at, Any(0, 6), room)) set++; break;
                    case LandSpot.Meadow: // on grass, or in a pasture
                        if (!IsGreen(_kind[c]) || _road[c] < 4 || ToBase(at) < 20 || _plot[c] > 0 && Fields[_plot[c] - 1].Crop != Crop.Pasture) break;
                        if (_plot[c] == 0 ? Set(shape, at, Any(0, 6), room) : _edge[c] > room) { if (_plot[c] > 0) Add(shape, at, Any(0, 6)); set++; }
                        break;
                    case LandSpot.Outside or LandSpot.Landing: // beyond the edge of the map one sees it, and nobody drives there
                        float away = Math.Max(Math.Max(-at.X, at.X - _land.MapWide), Math.Max(-at.Y, at.Y - _land.MapHigh));
                        if (away is < 9 or > 62 || _taken[c]) break;
                        if (where == LandSpot.Outside)
                        {
                            if (IsGreen(_kind[c]) && high > Dry + 0.3f && Set(shape, at, Any(-0.7f, 0.7f), room, 1.15f)) set++;
                            break;
                        }
                        Vector2 deep = new(_ground[At(at.X - 6, at.Y)] - _ground[At(at.X + 6, at.Y)], _ground[At(at.X, at.Y - 6)] - _ground[At(at.X, at.Y + 6)]);
                        if (high is < -0.4f or > 0.6f || deep.Length() < 0.5f) break;
                        deep = deep.Normalized();
                        Things.Add(new Put(shape, at.X, 1.7f, at.Y, Mathf.Atan2(deep.X, deep.Y), 1.1f, 1, 0, false)); // over the highest water
                        for (int k = 0; k < 4; k++) Add(k % 2 == 0 ? "boat" : "boat-blue", at + deep * (k * 3.2f - 2) + new Vector2(deep.Y, -deep.X) * (k % 2 == 0 ? 4.2f : -4.0f), Mathf.Atan2(deep.X, deep.Y) + Any(-0.2f, 0.2f), 1.12f, true);
                        for (int k = 0; k < 3; k++) Set(k == 0 ? "netrack" : k == 1 ? "crates" : "nets", at - deep * (11 + k * 2.4f) + new Vector2(deep.Y, -deep.X) * Any(-5, 5), Any(0, 6), 1.4f);
                        Take(at, room);
                        set++;
                        break;
                    case LandSpot.Shore: // people work beside the sea and not in it, before a village where one is near
                        if (n % 2 == 0 && _villages.Count > 0) { var near = _villages[_dice.Next(_villages.Count)]; at = near.Middle + Vector2.FromAngle(Any(0, Mathf.Tau)) * Any(near.Reach, near.Reach + 75); c = At(at); high = _ground[c]; if (_kept[c] || mine.Exists(t => (t - at).LengthSquared() < apart * apart)) break; }
                        Vector2 sea = new(_ground[At(at.X - 7, at.Y)] - _ground[At(at.X + 7, at.Y)], _ground[At(at.X, at.Y - 7)] - _ground[At(at.X, at.Y + 7)]);
                        if (!Inside(at) || high < Dry + 0.1f || high > Dry + 1.1f || sea.Length() is < 0.35f or > 3.5f || _ground[At(at + sea.Normalized() * 14)] > Dry - 0.2f || _kind[c] is "house" or "wall" or "block" or "ruin" or "forest" or "rock") break;
                        if (Set(shape, at, Mathf.Atan2(sea.X, sea.Y) + Any(-0.3f, 0.3f), room)) set++;
                        break;
                    case LandSpot.Ditch: // boards from one field to the other, where it is narrow
                        for (int k = 0; k < 4; k++)
                        {
                            Vector2 way = Vector2.FromAngle(k * Mathf.Pi / 4);
                            float a = _ground[At(at + way * 4)], b = _ground[At(at - way * 4)];
                            if (_plot[At(at + way * 6)] == 0 || _plot[At(at - way * 6)] == 0 || _road[c] < 4 || a < 0.7f || b < 0.7f || Math.Abs(a - b) > 0.4f || high > Math.Min(a, b) - 0.45f || a > 4.5f) continue;
                            Things.Add(new Put(shape, at.X, Math.Min(a, b) - 0.30f, at.Y, -Mathf.Atan2(way.Y, way.X), 1.45f, Any(0.9f, 1.1f), 0, false));
                            Take(at, room);
                            set++;
                            break;
                        }
                        break;
                    default:
                        (float low, float top) = where == LandSpot.Water ? (-1.25f, -0.4f) : where == LandSpot.Flat ? (0.25f, 1.1f) : (0.7f, 2.2f);
                        if (high < low || high > top || where == LandSpot.Water && _ground[At(at.X + 26, at.Y)] < 0.4f && _ground[At(at.X - 26, at.Y)] < 0.4f && _ground[At(at.X, at.Y + 26)] < 0.4f && _ground[At(at.X, at.Y - 26)] < 0.4f) break;
                        if (where != LandSpot.Water && (_taken[c] || !Sandy(c))) break;
                        if (where == LandSpot.Water) Things.Add(new Put(shape, at.X, 2.1f, at.Y, Any(0, 6), 1, Any(0.9f, 1.1f), 0, false)); else Add(shape, at, Any(0, 6), 1, where == LandSpot.Beach);
                        Take(at, room);
                        set++;
                        break;
                }
                if (set > before) mine.Add(at);
            }
        }
    }

    /// <summary>All around it is street: a town, and no village beside a road.</summary>
    private bool Paved(Vector2 at, float far)
    {
        int street = 0;
        for (int n = 0; n < 12; n++) if (_road[At(at + Vector2.FromAngle(n * Mathf.Tau / 12) * far)] < 2) street++;
        return street >= 8 || InTown(at);
    }

    /// <summary>The market and what stands in the middle of a village.</summary>
    private void Settle()
    {
        foreach ((Vector2 middle, float reach, int[] homes) in _villages)
        {
            if (homes.Length < 4) continue;
            // The well as near to the middle as there is room.
            bool paved = homes.Count(h => Paved(Homes[h].Place, 9)) * 2 > homes.Length;
            for (int n = 0; n < 40; n++) if (Set("well", middle + Vector2.FromAngle(Any(0, Mathf.Tau)) * (2 + n * 0.45f), Any(0, 6), 1.8f, 1.15f, onRoad: paved)) { _wells[homes[0]] = new Vector2(Things[^1].X, Things[^1].Z); break; }
            if (_wells.TryGetValue(homes[0], out Vector2 well)) Sell(well, homes.Length, paved); // LandPlan.Street.cs
            for (int n = 0, set = 0; n < 60 && set < Math.Min(paved ? 14 : 8, 2 + homes.Length / 3); n++)
            {
                Vector2 at = middle + new Vector2(Any(-1, 1), Any(-1, 1)) * Math.Min(24, reach);
                string what = set < (paved ? 8 : 3) ? (set % 2 == 0 ? "stall" : "stall-blue") : One((string[])["crates", "bench", "cart", "crates", "trough", "bench"]);
                Vector2 to = middle - at;
                if (Set(what, at, Mathf.Atan2(to.X, to.Y), what == "bench" ? 1 : 2.0f, onRoad: paved)) set++;
            }
            // A town has more than one market: stalls in a row before some of its houses, with what is carried there.
            for (int n = 0, rows = 0; paved && n < homes.Length * 3 && rows < homes.Length / 5; n++)
            {
                Home by = Homes[homes[_dice.Next(homes.Length)]];
                Vector2 front = Vector2.FromAngle(-by.Turn + Mathf.Pi / 2 * _dice.Next(4)), side = new(-front.Y, front.X), from = by.Place + front * Any(10.5f, 12.5f);
                int set = 0;
                for (int k = -2; k <= 2; k++) if (Set(k % 2 == 0 ? "stall" : "stall-blue", from + side * k * 3.7f + front * Any(-0.3f, 0.3f), Mathf.Atan2(front.X, front.Y) + Any(-0.08f, 0.08f), 1.7f, 1.1f, onRoad: true)) set++;
                if (set == 0) continue;
                rows++;
                for (int k = 0; k < 5; k++) Set(One((string[])["crates", "jars", "cart", "crates", "bench"]), from + side * Any(-9, 9) + front * (Chance(0.5f) ? 3.4f : -3.2f), Any(0, 6), 1.3f, onRoad: true);
            }
            // Loose fences and trees' stumps at its edge.
            for (int n = 0, set = 0; n < 30 && set < 3; n++)
                if (Set(One((string[])["logs", "stump", "hives", "haystack", "stones"]), middle + Vector2.FromAngle(Any(0, Mathf.Tau)) * (reach + Any(6, 18)), Any(0, 6), 2.4f)) set++;
        }
    }

    // ---- Ways ----

    private readonly List<(Vector3 From, Vector3 To)> _wires = [];
    /// <summary>From pole to pole.</summary>
    public IReadOnlyList<(Vector3 From, Vector3 To)> Wires => _wires;

    /// <summary>Poles with wires along the ways, from village to village.</summary>
    private void Line()
    {
        if (!_style.Poles) return;
        var linked = new HashSet<(int, int)>();
        var stands = new List<Vector2>();
        int[] from = _line!;
        var price = new int[_wide * _high];
        for (int v = 0; v < _villages.Count; v++)
        {
            if (_villages[v].Homes.Length < 2) continue;
            // The nearest others by road.
            Array.Fill(from, -1);
            int start = Nearest(_villages[v].Middle);
            if (start < 0) continue;
            var line = new List<int> { start };
            from[start] = start;
            for (int n = 0; n < line.Count; n++)
            {
                int c = line[n];
                foreach (int to in (ReadOnlySpan<int>)[c - 1, c + 1, c - _wide, c + _wide, c - _wide - 1, c - _wide + 1, c + _wide - 1, c + _wide + 1])
                    if (to > 0 && to < from.Length && from[to] < 0 && _kind[to] == "road") { from[to] = c; line.Add(to); }
            }
            foreach (int other in Enumerable.Range(0, _villages.Count).Where(o => o != v && _villages[o].Homes.Length > 1).OrderBy(o => (_villages[o].Middle - _villages[v].Middle).Length()).Take(2))
            {
                if (!linked.Add((Math.Min(v, other), Math.Max(v, other)))) continue;
                int end = Nearest(_villages[other].Middle);
                if (end < 0 || from[end] < 0) continue;
                var way = new List<Vector2>();
                for (int c = end; c != start; c = from[c]) way.Add(Middle(c));
                Set(way);
            }
        }

        int Nearest(Vector2 at) => _road[At(at)] < 30 && _kind[_way[At(at)]] == "road" ? _way[At(at)] : -1;

        void Set(List<Vector2> way)
        {
            Vector3? last = null;
            for (int n = 8; n < way.Count - 8; n++)
            {
                Vector2 to = way[n + 8] - way[n - 8];
                Vector2 side = new Vector2(-to.Y, to.X).Normalized();
                // Beside the way, not on it.
                Vector2? stand = null;
                for (float off = 3; off < 13 && stand == null; off += 1) if (_road[At(way[n] + side * off)] >= 2) stand = way[n] + side * (off + 0.6f);
                if (last is { } one && stand is { } here && (here - new Vector2(one.X, one.Z)).Length() is var far && far < 29) { if (far < 29) continue; }
                if (stand is not { } at) continue;
                int cell = At(at);
                bool bad = _ground[cell] < Dry + 0.1f || _kind[cell] is "house" or "wall" or "block" or "ruin" || stands.Any(s => (s - at).Length() < 14) || Homes.Any(h => (h.Place - at).Length() < 7);
                if (bad) { if (last is { } gone && (at - new Vector2(gone.X, gone.Z)).Length() > 60) last = null; continue; }
                if (_kept[cell]) { last = null; continue; } // no wires over a base
                Add("pole", at, -Mathf.Atan2(to.Y, to.X) + Mathf.Pi / 2, 1.05f);
                stands.Add(at);
                var top = new Vector3(at.X, Things[^1].Y + 7.4f, at.Y);
                if (last is { } before && (top - before).Length() < 62) _wires.Add((before, top));
                last = top;
            }
        }
    }

    /// <summary>Signposts and a chapel where ways meet, milestones and benches between.</summary>
    private void Cross()
    {
        var posts = new List<Vector2>();
        int chapels = 0;
        for (int z = 8; z < _high - 8; z += 2)
            for (int x = 8; x < _wide - 8; x += 2)
            {
                int c = z * _wide + x;
                if (_kind[c] != "road") continue;
                Vector2 at = Middle(c);
                if (posts.Any(p => (p - at).Length() < 90)) continue;
                // How often the ring around it changes from way to no way.
                int turns = 0;
                bool was = _kind[At(at + Vector2.FromAngle(-Mathf.Tau / 40) * 17)] == "road";
                for (int n = 0; n < 40; n++) { bool now = _kind[At(at + Vector2.FromAngle(n * Mathf.Tau / 40) * 17)] == "road"; if (now != was) turns++; was = now; }
                if (turns < 6) continue;
                posts.Add(at);
                for (int n = 0; n < 40; n++) if (Set("signpost", at + Vector2.FromAngle(Any(0, Mathf.Tau)) * Any(6, 12), Any(0, 6), 0.8f, 1.35f)) break;
                if (chapels < 5 && Homes.All(h => (h.Place - at).Length() > 45))
                    for (int n = 0; n < 40; n++)
                    {
                        Vector2 there = at + Vector2.FromAngle(Any(0, Mathf.Tau)) * Any(11, 18), to = at - there;
                        if (!Set("chapel", there, Mathf.Atan2(to.X, to.Y), 2.6f, 1.15f)) continue;
                        chapels++;
                        Set("bench", there + new Vector2(to.Y, -to.X).Normalized() * 4, Mathf.Atan2(to.X, to.Y), 1);
                        break;
                    }
            }
        // Here and there along the ways.
        for (int n = 0; n < _land.MapWide * _land.MapHigh / 900; n++)
        {
            Vector2 at = new(Any(-120, _land.MapWide + 120), Any(-120, _land.MapHigh + 120));
            int c = At(at);
            if (_road[c] is < 2 or > 4) continue;
            Vector2 to = Middle(_way[c]) - at;
            Set(One((string[])["milestone", "milestone", "stones", "bench", "logs", "cart", "stump"]), at, Mathf.Atan2(to.X, to.Y), 1.2f);
        }
    }

    // ---- The shore ----

    private void Shore()
    {
        // Before a village: boats, nets, pots.
        foreach ((Vector2 middle, float reach, int[] homes) in _villages)
        {
            int want = Math.Min(14, 3 + homes.Length), set = 0;
            for (int n = 0; n < 900 && set < want; n++)
            {
                Vector2 at = middle + Vector2.FromAngle(Any(0, Mathf.Tau)) * Any(4, reach + 46);
                int c = At(at);
                string what = One(_style.Coast);
                bool boat = what.StartsWith("boat") && what != "boat-over";
                float high = _ground[c];
                if (boat ? high is < 0.7f or > 2.5f || !Sandy(c) : high < Dry - 0.05f || _sea[c] > 12) continue;
                Vector2 down = Down(at);
                if (Set(what, at, Mathf.Atan2(down.X, down.Y) + Any(-0.5f, 0.5f) + (boat ? Mathf.Pi : 0), boat ? 2.4f : 2, 1.12f, boat)) set++;
            }
        }
        // Everywhere: what the sea brings and what it has taken.
        int hulls = 0;
        for (int n = 0; n < _land.Wide * _land.High / 260; n++)
        {
            Vector2 at = new(Any(-200, _land.MapWide + 200), Any(-200, _land.MapHigh + 200));
            int c = At(at);
            float high = _ground[c];
            if (!Sandy(c) || high is < 0.5f or > 3.3f || _taken[c]) continue;
            Vector2 down = Down(at);
            float turn = Mathf.Atan2(down.X, down.Y);
            if (high is > 2.0f and < 2.9f && Chance(0.5f)) Low("drift", turn + Any(-0.4f, 0.4f), Any(0.7f, 1.2f), 1.6f);
            else if (high < 1.5f && Chance(0.03f)) for (int k = 0; k < 4; k++) { Add("stakes", at + down * (k * 6.2f), turn + Mathf.Pi / 2, 1.05f); Take(at + down * (k * 6.2f), 3); }
            else if (hulls < 5 && high is > 0.7f and < 1.7f && Chance(0.10f) && Homes.All(h => (h.Place - at).Length() > 60)) { Low("ribs", Any(0, 6), 1.2f, 4); hulls++; }
            else if (Chance(0.13f)) Low("stones", Any(0, 6), Any(0.6f, 1.2f), 1.4f);

            void Low(string what, float t, float size, float room) { Add(what, at, t, size); Take(at, room); }
        }

        Vector2 Down(Vector2 at) => new Vector2(_ground[At(at.X - 5, at.Y)] - _ground[At(at.X + 5, at.Y)], _ground[At(at.X, at.Y - 5)] - _ground[At(at.X, at.Y + 5)]) is var way && way.Length() > 0.01f ? way.Normalized() : Vector2.Right;
    }

    // ---- Woods, and the older war ----

    /// <summary>Under the trees and at the edge of the woods.</summary>
    private void Woods()
    {
        for (int z = 2; z < _high - 2; z++)
            for (int x = 2; x < _wide - 2; x++)
            {
                int c = z * _wide + x;
                bool wood = IsWood(_kind[c]), edge = !wood && (IsWood(_kind[c - 2]) || IsWood(_kind[c + 2]) || IsWood(_kind[c - 2 * _wide]) || IsWood(_kind[c + 2 * _wide]));
                if (!wood && !edge || _taken[c] || _ground[c] < Dry + 0.1f || _road[c] < 2) continue;
                float luck = _dice.NextSingle();
                Vector2 at = Middle(c) + new Vector2(Any(-0.8f, 0.8f), Any(-0.8f, 0.8f));
                string? what = edge ? luck < 0.10f ? "ferns" : luck < 0.125f ? "stones" : luck < 0.135f ? "stump" : luck < 0.141f ? "logs" : luck < 0.150f ? "trunk" : null
                    : luck < 0.030f ? "ferns" : luck < 0.036f ? "caps" : luck < 0.041f ? "trunk" : luck < 0.049f ? "stump" : null;
                if (what == null) continue;
                Add(what, at, Any(0, 6), Any(0.8f, 1.2f));
                Take(at, what is "trunk" or "logs" ? 2.4f : 1);
            }
    }

    private void OldWar()
    {
        int pillboxes = 0, guns = 0, rows = 0;
        for (int n = 0; n < 6000 && (pillboxes < 4 || guns < 4 || rows < 3); n++)
        {
            Vector2 at = new(Any(10, _land.MapWide - 10), Any(10, _land.MapHigh - 10));
            int c = At(at);
            if (_taken[c] || Homes.Any(h => (h.Place - at).Length() < 30)) continue;
            if (pillboxes < 4 && _ground[c] > Dry + 0.5f && _sea[c] is > 2 and < 9 && Set("pillbox", at, Any(0, 6), 3.4f)) pillboxes++;
            else if (guns < 4 && _ground[c] > Dry + 0.5f && _free[c] && _road[c] > 5 && Set("oldgun", at, Any(0, 6), 2.4f, 1.15f)) guns++;
            else if (rows < 3 && _ground[c] is > 0.9f and < 2.2f && _kind[c] == "sand")
            {
                rows++;
                Vector2 way = Vector2.FromAngle(Any(0, Mathf.Tau));
                for (int k = 0; k < 8; k++)
                {
                    Vector2 one = at + way * k * 5.4f + new Vector2(way.Y, -way.X) * (k % 2 * 3.5f);
                    if (_ground[At(one)] is > 0.7f and < 2.6f && !_taken[At(one)]) Add("hedgehog", one, Any(0, 6), 1.1f);
                }
            }
        }
    }

    /// <summary>Where people walk every day: around the houses, and from each to its neighbours.</summary>
    private void Tread()
    {
        void Mark(Vector2 at, float reach, float strong)
        {
            for (float z = -reach; z <= reach; z += Cell)
                for (float x = -reach; x <= reach; x += Cell)
                {
                    int c = At(at.X + x, at.Y + z);
                    float much = strong * Mathf.SmoothStep(reach, reach * 0.35f, (Middle(c) - at).Length());
                    if (_ground[c] > Dry - 0.4f) Paint[c * 4 + 3] = (byte)Math.Max(Paint[c * 4 + 3], much * 255);
                }
        }
        foreach (Home home in Homes)
        {
            Vector2 door = home.Place + new Vector2(Mathf.Sin(home.Turn), Mathf.Cos(home.Turn)) * 5;
            Mark(home.Place, home.Name == "farmhouse" ? 13 : 9, 0.34f); // the paths are bare, and between them a little grows
            Mark(door, 4.5f, 1);
            TreadLane(home, Mark);
            if (_road[At(door)] < 14) Way(door, Middle(_way[At(door)]));
            foreach (Home other in Homes) if (other.Thing > home.Thing && (other.Place - home.Place).Length() is < 15) Way(door, other.Place + new Vector2(Mathf.Sin(other.Turn), Mathf.Cos(other.Turn)) * 5);
        }

        void Way(Vector2 from, Vector2 to) { for (float s = 0; s <= 1; s += 1.5f / Math.Max(3, (to - from).Length())) Mark(from.Lerp(to, s), 3.4f, 0.85f); }
    }
}
