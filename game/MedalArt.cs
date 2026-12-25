using System.Globalization;
using Godot;
using TidebreakWars.Record;

namespace TidebreakWars.Game;

/// <summary>
/// The pictures of the medals, drawn as shapes so that they stay sharp at every size. Each rank has a body of its own shape: a
/// coin with a rope of bronze, a silver plate with eight sides, a golden sun, and mother of pearl in dark steel. What is on it
/// tells the condition. A medal that is not won yet is an empty form of dark steel.
/// </summary>
public static class MedalArt
{
    // Everything stands in a square of 96 x 96. The field for the motif is a circle around the middle.
    private const float Side = 96, Middle = 48, Field = 29;

    /// <summary>The colours of a motif: the light metal, the darker one, the ground, the light of the sea, and the sea.</summary>
    private readonly record struct Paint(string A, string B, string D, string W, string S);

    private static readonly Paint[] Metals =
    [
        new("#ffd2a6", "#c67c44", "#2c1408", "#8fd6e6", "#2f7d92"),
        new("#f4f9fc", "#94a9b8", "#10273a", "#86d3f2", "#2a78a6"),
        new("#ffe596", "#d29a2b", "#06262e", "#8be0ee", "#1f8196"),
        new("#16303f", "#4f7487", "#f0ebf0", "#1f7f9c", "#5fb3c8"),
    ];
    private static readonly Paint Empty = new("#7b92a0", "#4c606d", "#111b22", "#5d7c8d", "#2a3d49");

    // ---- What is on them ----

    private static readonly Dictionary<string, string> Motifs = new()
    {
        // A flag on a dune in front of the sea.
        ["landfall"] = Fill("$b", "M20.400 57Q46 42 75.600 57A29 29 0 0 1 20.400 57z") + Pole(43, 53, 23) + Fill("$a", "M43 23L70 32.500 43 42z") + Sea(64),
        // One half under water, the other one dry.
        ["both-tides"] = Fill("$s", "M20.800 38q3.400-5 6.800 0t6.800 0 6.800 0 6.800 0V77A29 29 0 0 1 20.800 38z") + Stroke("$w", 2.6f, "M21 38q3.400-5 6.800 0t6.800 0 6.800 0 6.600 0") + Fill("$b", "M48 65Q60 61 71.500 65A29 29 0 0 1 48 77z") + Stroke("$a", 2.4f, "M48 20V76") +
            Fill("$a", "M34.500 44L43 54H37.500V69H31.500V54H26z") + Fill("$a", "M61.500 58L53 48H58.500V31H64.500V48H70z"),
        // Two flags that differ, side by side.
        ["two-flags"] = Stroke("$a", 3, "M50 73L42 24M46 73L54 24") + Fill("$a", "M42 25L23.500 29.500 29.500 36.500 26 45 45 42z") + Fill("$b", "M54.300 24L74 35 51.500 42z"),
        // A vent, and the tide that goes round it.
        ["turn-of-the-tide"] = Fill("$b", "M36 63L43.500 49H52.500L60 63z") + Fill("$a", "M48 47C39 42 48 38 45 30 55 34 57 42 48 47z") +
            Stroke("$w", 4, "M26 45A22.500 22.500 0 0 1 68.500 39.500") + Fill("$w", "M62 41L75 36.500 71 49z") + Stroke("$a", 4, "M70 51A22.500 22.500 0 0 1 27.500 56.500") + Fill("$a", "M34 55L21 59.500 25 47z"),
        // A wreck, and a shell in front of it.
        ["beachcomber"] = $"<g transform='rotate(-15 42 42)'>{Fill("$b", "M22 50L26 41H61L66 50 60 58H28z")}{Fill("$b", "M33 40L36 29H49L52 40z")}{Stroke("$b", 3.6f, "M50 34H61L64 29")}{Dots("$d", 2.6f, (30, 51.5f), (38, 51.5f), (46, 51.5f))}</g>" +
            Edge("M57 75L50 70C36 62 39 45 57 43 75 45 78 62 64 70z") + Fill("$a", "M57 75L50 70C36 62 39 45 57 43 75 45 78 62 64 70z") + Stroke("$d", 1.8f, "M55.500 69L45 53M56.500 68L52 47.500M57.500 68L62 47.500M58.500 69L69 53"),
        // A factory and the spanner of the engineers.
        ["new-owner"] = Fill("$b", "M26 66V42L37 50V42L48 50V42L57 48V28H65V66z") + Fill("$d", "M31 54h6v5h-6zM42 54h6v5h-6z") + $"<g transform='rotate(45 48 48)'>{Edge(Spanner)}{Fill("$a", Spanner)}</g>",

        // Two boots above the water.
        ["dry-boots"] = $"<g transform='translate(15 -4)'>{Fill("$b", Boot)}</g><g transform='translate(-3 0)'>{Edge(Boot)}{Fill("$a", Boot)}{Stroke("$d", 1.8f, "M30 34H43M30 58.500H55")}</g>" + Sea(68),
        // A wave that takes a tank.
        ["sea-as-ally"] = Fill("$s", Curl) + Stroke("$w", 3, "M21 58C23 39 34 26 50 26 63 26 70 35 67 45 64 38 58 35 53 38 47 42 46 52 51 61") + $"<g transform='rotate(24 62 56)'>{Fill("$a", "M50 58L54 51H70L74 58 71 63H53z")}{Fill("$a", "M56 50L58 44H66L67 50z")}{Stroke("$a", 2.8f, "M58 47H50")}</g>" + Sea(65),
        // A ship at Flood and a tank at Ebb.
        ["sand-and-sea"] = Fill("$a", "M27 36H69L63.500 45H33z") + Fill("$a", "M38 35V30H45V23H51V30H60V35z") + Fill("$s", "M20 43q4.670-5 9.330 0t9.330 0 9.330 0 9.330 0 9.330 0 9.350 0V49H20z") + Stroke("$w", 2.4f, "M20.500 43q4.670-5 9.330 0t9.330 0 9.330 0 9.330 0 9.330 0 8.500 0") +
            Fill("$b", "M24 65H72A29 29 0 0 1 24 65z") + Fill("$a", "M31 61L34.500 57H61.500L65 61 61.500 67H34.500z") + Fill("$a", "M40 56L42 51H53L55 56z") + Stroke("$a", 2.6f, "M54 53H66"),
        // A works on legs, over the sea.
        ["above-the-waves"] = Stroke("$b", 4.4f, "M32 50V67M48 50V72M64 50V67") + Fill("$a", "M25 44H71V50H25z") + Fill("$a", "M31 43V34H45V43z") + Fill("$a", "M49 43V24H60V43z") + Fill("$d", "M34.500 37h7v3h-7zM52 28h5v4h-5zM52 35h5v4h-5z") + Sea(62),
        // A driver with his goggles, and three levels.
        ["old-hands"] = Fill("$b", "M38 38H58V46C58 52 53 55 48 55S38 52 38 46z") + Fill("$a", "M32 41C32 18 64 18 64 41V49H58V38H38V49H32z") + $"<rect x='36.500' y='34' width='23' height='9.500' rx='4.500' fill='$w' stroke='$d' stroke-width='1.800'/>" + Stroke("$d", 1.8f, "M48 34V43.500") +
            Stroke("$a", 3.4f, "M33 57L48 63 63 57M36 63.500L48 68.500 60 63.500M39.500 70L48 73.500 56.500 70"),
        // A chart with five places on it.
        ["five-shores"] = Fill("$b", "M25 35L40 29 56 35 71 29V61L56 67 40 61 25 67z") + Fill("$d", "M40 29L56 35V67L40 61z", 0.28f) + "<path d='M32.500 56L37 42.500 49 53 61 58 64 41' fill='none' stroke='$d' stroke-width='2' stroke-dasharray='3 2.500'/>" +
            Dots("$a", 4.4f, (32.5f, 56), (37, 42.5f), (49, 53), (61, 58), (64, 41)),

        // A drop that is as hard as a stone.
        ["hard-water"] = Fill("$a", "M48 20L31 47 48 42z") + Fill("$w", "M48 20L65 47 48 42z") + Fill("$w", "M31 47L48 42V75L34 63z", 0.8f) + Fill("$s", "M65 47L48 42V75L62 63z") + Fill("$a", "M31 47L48 54 34 63z", 0.55f) + Stroke("$a", 1.8f, "M48 20L65 47 62 63 48 75 34 63 31 47zM31 47L48 42 65 47M48 42V75"),
        // A rock with flags, and the sea around it.
        ["rock-in-the-surf"] = Pole(48, 40, 21) + Pole(33, 52, 33) + Pole(63, 52, 33) + Fill("$a", "M48 21L60 25.500 48 30z") + Fill("$a", "M33 33L43 37 33 41z") + Fill("$a", "M63 33L73 37 63 41z") + Fill("$b", "M23 66L32 47 40 51 48 36 57 50 64 46 73 66z") + Fill("$a", "M48 36L40 51 44 64 50 56z", 0.75f) + Sea(61),
        // A building breaks while the sea is in.
        ["high-water-raid"] = $"<g transform='rotate(15 58 56)'>{Fill("$b", "M46 68V36H51V40H56V36H61V40H66V36H71V68z")}{Fill("$d", "M57 40L62 47 57 51 62 60 53 52 58 47z")}</g>" + "<g transform='translate(3 3) scale(0.880)'>" + Fill("$a", "M41 20L44.500 30 53 24.500 50 34 60 36 51.500 41 56 50 46.500 46 42.500 55 38.500 46 29 49.500 33.500 41 24 37 34 34 30 25 38.500 30z") + Fill("$d", "M42 33L44 37 48 38 44.500 40.500 43 45 40.500 40.500 36.500 39 40.500 37z") + "</g>" + Sea(60),
        // A fish against the stream.
        ["against-the-current"] = Stroke("$w", 3.4f, "M43 22.500L29 38M74 47L58 64") + Fill("$w", "M22.500 45L24.500 33 33.500 41z") + Fill("$w", "M51 71.500L53 59.500 62.500 68z") +
            $"<g transform='rotate(-46 48 48)'>{Fill("$b", "M46 38L56 30 57 40zM45 57L54 65 55 56z")}{Fill("$a", "M29 48C38 35 60 35 70 48 60 61 38 61 29 48z")}{Fill("$a", "M34 48L19 37 23.500 48 19 59z")}{Stroke("$d", 1.8f, "M58 40Q53.500 48 58 56")}<circle cx='63' cy='45.500' r='2' fill='$d'/></g>",
        // A broken tower, and the flag still stands on it.
        ["from-the-ruins"] = Pole(40, 40, 20) + Fill("$a", "M40 20L60 27 40 34z") + Fill("$b", "M30 70V39H36V43H41V38H46L49 47 54 50 52 57 58 61V70z") + Stroke("$d", 1.7f, "M30 50H48M30 57H51M30 64H57M38 43V50M44 50V57M36 57V64M47 64V70") +
            Fill("$a", "M56 70L60 61 67 63 71 70zM22 70L25 64 31 65 33 70z") + Fill("$b", "M62 57L64 51 69 53 68 58z") + Stroke("$b", 3, "M25.500 70.500H70.500"),
        // Ten flags on two strings.
        ["ten-flags"] = Bunting(31, 27) + Bunting(51, 27),

        // The cap of an admiral.
        ["admiral"] = Fill("$a", "M22 39C27 24 69 24 74 39L65 49H31z") + Fill("$b", "M31 49H65V56H31z") + Fill("$a", "M29 57Q48 52 67 57 65 68 48 68T29 57z") + "<circle cx='48' cy='31.500' r='2.200' fill='none' stroke='$d' stroke-width='1.800'/>" + Stroke("$d", 2.2f, "M48 34V46M43.500 37H52.500M40.500 40Q41.500 46 48 46.500 54.500 46 55.500 40") + Wave(73),
        // A stopwatch with one Flood in it.
        ["second-flood"] = Fill("$a", "M44 20H52V24H50.500V29H45.500V24H44z") + Stroke("$a", 4, "M65 32L69 36") + Fill("$s", "M29 54q4.750-5 9.500 0t9.500 0 9.500 0 9.500 0A19.500 19.500 0 0 1 29 54z") + Stroke("$w", 2.4f, "M30 54q4.600-5 9 0t9 0 9 0 9 0") + "<circle cx='48' cy='51' r='21' fill='none' stroke='$a' stroke-width='4.400'/>" + Stroke("$b", 2, "M48 34V36.500M31 51H33.500M65 51H62.500") + Stroke("$a", 3.4f, "M48 51L56 39") + "<circle cx='48' cy='51' r='3' fill='$a'/>",
        // A tank behind a shield, and two Floods below.
        ["nothing-for-the-sea"] = Fill("$b", "M48 19L68 26V41C68 52 60 58 48 62 36 58 28 52 28 41V26z") + Stroke("$a", 3, "M48 20.500L66.500 27V41C66.500 51 59 56.500 48 60.500 37 56.500 29.500 51 29.500 41V27z") + Fill("$d", "M33.500 44L37 39H59L62.500 44 59 49H37z") + Fill("$d", "M41 38L43 32H52L54 38z") + Stroke("$d", 2.6f, "M53 34.500H62") + Wave(66.5f, 3) + Wave(73, 3),
        // A wall without a gap.
        ["not-one-stone"] = Fill("$a", "M26 66V31H34V37H42V31H54V37H62V31H70V66z") + Stroke("$d", 1.7f, "M26 44H70M26 51H70M26 58H70M34 37V44M48 37V44M62 37V44M41 44V51M55 44V51M34 51V58M62 51V58M41 58V66M55 58V66") + Fill("$b", "M43 66V56A5 5 0 0 1 53 56V66z") + Edge("M43 66V56A5 5 0 0 1 53 56V66", 1.6f),
        // Scales: two are more than one.
        ["two-to-one"] = Fill("$b", "M46 30H50V67H46z") + Fill("$b", "M36 72Q48 62 60 72z") + Stroke("$a", 3.6f, "M28 42L68 28") + "<circle cx='48' cy='35' r='3.600' fill='$a'/>" + Stroke("$b", 1.7f, "M28 42L20.500 56M28 42L35.500 56M68 28L60.500 43M68 28L75 43") + Fill("$a", "M19.500 56H37.500Q28.500 66 19.500 56z") + Fill("$a", "M59 43H76Q68 52 59 43z") + Dots("$w", 4.2f, (24.2f, 52), (32.8f, 52), (67.5f, 39)),
        // A ship over five waves.
        ["long-swell"] = Fill("$a", "M29 33H67L61 43H36z") + Fill("$a", "M40 32V26H47V20H52V26H58V32z") + Wave(46, 4) + Wave(53, 4, "$a") + Wave(60, 4) + Wave(67, 4, "$a") + Wave(73.5f, 3),
    };

    private const string Spanner = "M43.500 19V29H52.500V19A10.500 10.500 0 0 1 53 37.500V70A5 5 0 0 1 43 70V37.500A10.500 10.500 0 0 1 43.500 19z";
    private const string Boot = "M30 27H43V46C46 50 55 50 56 57V63H30z";
    private const string Curl = "M20 62C22 39 34 26 50 26 63 26 70 35 67 45 64 38 58 35 53 38 47 42 46 52 51 64z";

    // ---- Parts of them ----

    private static string N(float number) => number.ToString("0.###", CultureInfo.InvariantCulture);
    private static string Fill(string colour, string path, float strength = 1) => $"<path d='{path}' fill='{colour}'{(strength < 1 ? $" fill-opacity='{N(strength)}'" : "")}/>";
    private static string Stroke(string colour, float wide, string path) => $"<path d='{path}' fill='none' stroke='{colour}' stroke-width='{N(wide)}' stroke-linecap='round' stroke-linejoin='round'/>";
    /// <summary>A dark edge around something that lies over other parts.</summary>
    private static string Edge(string path, float wide = 4.4f) => Stroke("$d", wide, path);
    private static string Pole(float x, float foot, float top) => Stroke("$a", 2.8f, $"M{N(x)} {N(foot)}V{N(top)}");
    private static string Dots(string colour, float size, params (float X, float Y)[] at) => string.Concat(at.Select(p => $"<circle cx='{N(p.X)}' cy='{N(p.Y)}' r='{N(size)}' fill='{colour}' stroke='$d' stroke-width='1.500'/>"));
    private static float Half(float y, float radius) => MathF.Sqrt(Math.Max(0, radius * radius - (y - Middle) * (y - Middle)));

    /// <summary>A line of water from one side of the field to the other.</summary>
    private static string Wave(float y, float high = 3, string colour = "$w")
    {
        float half = Half(y, Field - 2.5f), step = 2 * half / Math.Max(3, MathF.Round(2 * half / 8.5f));
        return Stroke(colour, 2.8f, Crests(y, half, step, high));
    }

    private static string Crests(float y, float half, float step, float high)
    {
        string path = $"M{N(Middle - half)} {N(y)}q{N(step / 2)} {N(-high * 1.6f)} {N(step)} 0";
        for (int n = 1; n < (int)MathF.Round(2 * half / step); n++) path += $"t{N(step)} 0";
        return path;
    }

    /// <summary>The field is full of water up to this height.</summary>
    private static string Sea(float y)
    {
        float half = Half(y, Field), step = 2 * half / Math.Max(3, MathF.Round(2 * half / 9)), edge = Half(y, Field - 1.2f);
        return Fill("$s", $"{Crests(y, half, step, 3)}A{N(Field)} {N(Field)} 0 0 1 {N(Middle - half)} {N(y)}z") + Stroke("$w", 2.6f, Crests(y, edge, 2 * edge / MathF.Round(2 * half / step), 3));
    }

    /// <summary>Five small flags on a string.</summary>
    private static string Bunting(float y, float half)
    {
        half = Math.Min(half, Half(y, Field - 1));
        string flags = "";
        for (int n = -2; n <= 2; n++)
        {
            float x = Middle + n * half * 0.38f, hang = y + 7 - 7 * (x - Middle) * (x - Middle) / (half * half), wide = half * 0.165f;
            flags += Fill(n % 2 == 0 ? "$a" : "$b", $"M{N(x - wide)} {N(hang)}H{N(x + wide)}L{N(x)} {N(hang + 14)}z");
        }
        return flags + Stroke("$a", 1.8f, $"M{N(Middle - half)} {N(y)}Q{N(Middle)} {N(y + 14)} {N(Middle + half)} {N(y)}");
    }

    // ---- The bodies ----

    private static string Shade(string id, params (float At, string Colour)[] stops) => $"<linearGradient id='{id}' x1='0.150' y1='0' x2='0.850' y2='1'>{string.Concat(stops.Select(s => $"<stop offset='{N(s.At)}' stop-color='{s.Colour}'/>"))}</linearGradient>";
    private static string Ring(float radius, string fill, string stroke = "none", float wide = 0, string more = "") => $"<circle cx='48' cy='48' r='{N(radius)}' fill='{fill}' stroke='{stroke}' stroke-width='{N(wide)}' {more}/>";

    // Points on a circle, beginning at the top.
    private static (float X, float Y)[] Around(int count, float radius, float turn = 0) => [.. Enumerable.Range(0, count).Select(n => (n + turn) * MathF.Tau / count).Select(a => (Middle + radius * MathF.Sin(a), Middle - radius * MathF.Cos(a)))];
    private static string Closed(IEnumerable<(float X, float Y)> points) => "M" + string.Join("L", points.Select(p => $"{N(p.X)} {N(p.Y)}")) + "z";
    private static string Beads(int count, float radius, float size, string colour, float turn = 0) => string.Concat(Around(count, radius, turn).Select(p => $"<circle cx='{N(p.X)}' cy='{N(p.Y)}' r='{N(size)}' fill='{colour}'/>"));

    /// <summary>The outline of a rank.</summary>
    private static string Outline(MedalRank rank)
    {
        if (rank == MedalRank.Silver) return Closed(Around(8, 47.6f, 0.5f));
        if (rank == MedalRank.Gold) return Closed(Around(16, 47).Zip(Around(16, 38.5f, 0.5f), (far, near) => new[] { far, near }).SelectMany(p => p));
        if (rank == MedalRank.Pearl)
        {
            (float X, float Y)[] notches = Around(8, 39.4f, 0.5f);
            return $"M{N(notches[7].X)} {N(notches[7].Y)}" + string.Concat(notches.Select(p => $"A17 17 0 0 1 {N(p.X)} {N(p.Y)}")) + "z";
        }
        return "M48 2.500A45.500 45.500 0 1 1 47.990 2.500z";
    }

    private static string Body(MedalRank rank, bool won)
    {
        string outline = Outline(rank);
        if (!won)
            return $"<defs>{Shade("m", (0, "#26353f"), (1, "#131c23"))}</defs><path d='{outline}' fill='url(#m)' stroke='#5b7280' stroke-width='2'/>" + Ring(33, "#0d151b", "#3c4f5b", 1.6f);
        string shadow = $"<g transform='translate(0.800 1.800)'>{Fill("#000", outline, 0.45f)}</g>";
        return shadow + rank switch
        {
            MedalRank.Silver => $"<defs>{Shade("m", (0, "#ffffff"), (0.35f, "#b4c3ce"), (0.65f, "#7e909d"), (1, "#c5d2da"))}{Shade("n", (0, "#6d7f8c"), (0.5f, "#dbe5eb"), (1, "#80919d"))}{Shade("f", (0, "#23527a"), (1, "#0b2136"))}</defs>" +
                $"<path d='{outline}' fill='url(#m)' stroke='#2c3a44' stroke-width='1.200'/><path d='{Closed(Around(8, 42.5f, 0.5f))}' fill='url(#n)' stroke='#53646f' stroke-width='1'/>" + Beads(8, 39, 2, "#4a5c68", 0.5f) + Ring(33.5f, "url(#m)", "#3a4a55", 1) + Ring(30.5f, "url(#f)", "#0a1a28", 1),
            MedalRank.Gold => $"<defs>{Shade("m", (0, "#fff3c0"), (0.4f, "#f0b63c"), (0.7f, "#a96f16"), (1, "#f3c55c"))}{Shade("n", (0, "#a86c12"), (0.5f, "#ffe08a"), (1, "#b0741a"))}{Shade("f", (0, "#13707f"), (1, "#052730"))}</defs>" +
                $"<path d='{outline}' fill='url(#m)' stroke='#4d3006' stroke-width='1.200' stroke-linejoin='round'/>" + Stroke("#7d5110", 0.9f, string.Concat(Around(16, 45).Zip(Around(16, 38), (far, near) => $"M{N(far.X)} {N(far.Y)}L{N(near.X)} {N(near.Y)}"))) + Ring(37.5f, "url(#n)", "#6b430a", 1) + Beads(28, 34.4f, 1.3f, "#6b430a") + Ring(31.5f, "url(#m)") + Ring(30, "url(#f)", "#3b2505", 1),
            MedalRank.Pearl => $"<defs>{Shade("m", (0, "#fff0b8"), (0.45f, "#eaa92f"), (0.75f, "#9c6514"), (1, "#f8cf6c"))}{Shade("n", (0, "#5d7687"), (0.45f, "#24343f"), (1, "#0d161c"))}{Shade("f", (0, "#ffffff"), (0.2f, "#fbe3ee"), (0.4f, "#d7f0ee"), (0.6f, "#efe2fa"), (0.8f, "#fdeed6"), (1, "#bfe0e8"))}</defs>" +
                $"<path d='{outline}' fill='url(#n)' stroke='url(#m)' stroke-width='3.200' stroke-linejoin='round'/>" + Beads(8, 40, 3.1f, "#0a1319") + Beads(8, 40, 2.5f, "#f4eef6") + Ring(33.5f, "url(#m)", "#33210a", 0.8f) + Ring(30.5f, "url(#f)", "#6b430a", 0.9f) +
                "<g fill='none' stroke='#fff' stroke-opacity='.75' stroke-width='1.600'><path d='M21 40Q40 24 70 30M19.500 52Q42 32 76 42M23 64Q46 42 76 56'/></g><g fill='none' stroke='#d99ac2' stroke-opacity='.30' stroke-width='1.600'><path d='M20 46Q41 28 74 36M21 58Q44 37 76.500 49'/></g>",
            _ => $"<defs>{Shade("m", (0, "#ffcfa0"), (0.4f, "#c0753d"), (0.7f, "#7a4320"), (1, "#c98350"))}{Shade("n", (0, "#6d3a1a"), (0.5f, "#d28d58"), (1, "#74401f"))}{Shade("f", (0, "#6b3b1f"), (1, "#2b1307"))}</defs>" +
                $"<path d='{outline}' fill='url(#m)' stroke='#371a09' stroke-width='1.200'/>" + Ring(41, "url(#n)", "#4a240f", 1) + Ring(37.2f, "none", "#4a240f", 5) + Ring(37.2f, "none", "#f0b586", 3.6f, "stroke-dasharray='4.600 1.893'") + Ring(33.5f, "url(#m)", "#4a240f", 1) + Ring(30.5f, "url(#f)", "#2a1206", 1),
        };
    }

    /// <summary>The inside of the picture of a medal, an SVG of 96 x 96. A medal that nobody has drawn is a plain disc of its rank.</summary>
    public static string Shapes(string id, MedalRank rank, bool won)
    {
        string motif = Motifs.GetValueOrDefault(id, "");
        Paint paint = won ? Metals[(int)rank] : Empty;
        string With(Paint p) => motif.Replace("$a", p.A).Replace("$b", p.B).Replace("$d", p.D).Replace("$w", p.W).Replace("$s", p.S);
        // Stamped metal: a shadow below, a light edge above.
        string low = won && rank == MedalRank.Pearl ? "#ffffff" : "#000000", high = won && rank == MedalRank.Pearl ? "#05141d" : "#ffffff";
        return Body(rank, won) + (motif == "" ? "" : $"<g transform='translate(0.700 1.300)' opacity='{(won ? ".55" : ".7")}'>{With(new(low, low, low, low, low))}</g>" + (won ? $"<g transform='translate(-0.300 -0.700)' opacity='.35'>{With(new(high, high, paint.D, high, paint.S))}</g>" : "") + With(paint));
    }

    private static readonly Dictionary<(string, MedalRank, bool, int), Texture2D> _made = [];

    /// <param name="points">How many points of the screen the picture will cover.</param>
    public static Texture2D Get(string id, MedalRank rank, bool won, int points)
    {
        points = Math.Clamp(points, 8, 1024);
        if (!Motifs.ContainsKey(id)) id = "";
        if (_made.TryGetValue((id, rank, won, points), out Texture2D? ready)) return ready;
        var image = new Image();
        image.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' width='96' height='96' viewBox='0 0 96 96'>{Shapes(id, rank, won)}</svg>", points / Side);
        return _made[(id, rank, won, points)] = ImageTexture.CreateFromImage(image);
    }

    public static bool Has(string id) => Motifs.ContainsKey(id);

    /// <summary>The colour of a rank for words and edges.</summary>
    public static Color Light(MedalRank rank) => rank switch { MedalRank.Bronze => new("eda06c"), MedalRank.Silver => new("ccdae3"), MedalRank.Gold => new("ffc74f"), _ => new("f3dcf2") };

    /// <param name="size">In units of the screen, like the place.</param>
    public static void Draw(Control on, string id, MedalRank rank, bool won, Vector2 middle, float size)
    {
        Transform2D screen = on.GetViewportTransform() * on.GetGlobalTransform();
        float scale = screen.Scale.X;
        int points = Mathf.RoundToInt(size * scale);
        // On whole points of the screen, so that nothing gets soft.
        Vector2 from = screen.AffineInverse() * (screen * (middle - Vector2.One * size / 2)).Round();
        on.DrawTextureRect(Get(id, rank, won, points), new Rect2(from, Vector2.One * points / scale), false);
    }
}

/// <summary>One medal, as large as its room. Without a medal it is the plain disc of a rank.</summary>
public sealed partial class MedalPicture(string id, MedalRank rank, bool won) : Control
{
    public MedalPicture(Medal medal, bool won) : this(medal.Id, medal.Rank, won) { }

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;
    public override void _Draw() => MedalArt.Draw(this, id, rank, won, Size / 2, Mathf.Min(Size.X, Size.Y));
}

/// <summary>Development only: all medals at three sizes, won and not won.</summary>
public sealed partial class MedalSheet : Control
{
    public override void _Ready() => SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("0b1a23"));
        for (int n = 0; n < Medal.All.Count; n++)
        {
            Medal medal = Medal.All[n];
            var at = new Vector2(20 + n % 6 * 318, 14 + n / 6 * 262);
            MedalArt.Draw(this, medal.Id, medal.Rank, true, at + new Vector2(76, 76), 144);
            MedalArt.Draw(this, medal.Id, medal.Rank, false, at + new Vector2(212, 52), 96);
            MedalArt.Draw(this, medal.Id, medal.Rank, true, at + new Vector2(180, 130), 40);
            MedalArt.Draw(this, medal.Id, medal.Rank, false, at + new Vector2(230, 130), 40);
            Look.Plain(this, at + new Vector2(0, 178), medal.Name, 18, Menu.Ink);
        }
    }
}
