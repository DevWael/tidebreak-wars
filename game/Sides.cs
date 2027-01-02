using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The shape that stands for a team wherever its colour alone would say who it is.</summary>
public enum Sign { Circle, Diamond, Triangle, Star, Cross, Square, Hexagon, Bars }

/// <summary>
/// How the players and teams of the match look and what they are called, as the person at the screen sees it. The colour says
/// which player it is, the sign which team: his own team is always a circle. Colours, signs and why: docs/teams.md.
/// </summary>
public static class Sides
{
    /// <summary>How many colours there are to choose from: one for each player.</summary>
    public const int Colours = World.MostPlayers;
    public static readonly string[] ColourNames = [N("Blue"), N("Red"), N("Yellow"), N("Purple"), N("Mint"), N("Green"), N("Pink"), N("Brown")];
    /// <summary>In place of the colour of an ally, when the settings want blue, green and red. It is behind those that can be chosen.</summary>
    private const int Friend = Colours, Me = 0, Foe = 1;

    private static readonly int[] _cool = [0, 4, 5, 3, 7, 6, 2, 1], _warm = [1, 2, 6, 7, 3, 5, 4, 0];

    /// <summary>For the screen, for paint on hulls and walls, and for beams and rings of light.</summary>
    private static readonly Color[] Flat = [new("5aa9ee"), new("ef6b57"), new("e9d11a"), new("7b57e6"), new("42e6b5"), new("2b6b48"), new("cc2979"), new("956709"), new("6fe08a")];
    private static readonly Color[] Coats = [new("1c56b4"), new("b02a1a"), new("f0e005"), new("431758"), new("18f1bc"), new("398e6a"), new("ff75f3"), new("b38221"), new("4fd84a")];
    private static readonly Color[] CoatsAsLight = [.. Coats.Select(c => c.SrgbToLinear())]; // asked for each unit in each picture
    private static readonly Color[] Lights = [new("2480ff"), new("ff3a1e"), new("fff025"), new("5d248c"), new("19f9bd"), new("1b5b46"), new("e695cf"), new("8c3300"), new("30ff50")];

    private static MatchSetup _setup = MatchSetup.Duel(0);
    private static readonly int[] _colour = new int[World.MostPlayers]; // of each player, its place in the lists above
    private static readonly int[] _sign = new int[World.MostPlayers], _lead = new int[World.MostPlayers]; // of each side: its sign, and the player whose colour it has

    /// <summary>In a match together: the names of the persons by their numbers. Otherwise it is empty.</summary>
    public static IReadOnlyDictionary<int, string> Persons { get; set; } = new Dictionary<int, string>();
    public static string? PersonOf(int player) => Persons.GetValueOrDefault(player);

    /// <summary>How many teams there are, and which one is that of the player.</summary>
    public static int Count { get; private set; } = 2;
    public static int Own { get; private set; }
    /// <summary>With more than two teams the screen says which enemy it means. With two everything is "the enemy".</summary>
    public static bool Many => Count > 2;
    public static bool HasAllies => _setup.Players.Count(p => p.Side == Own) > 1;

    static Sides() => Choose(_setup);

    public static void Choose(MatchSetup setup)
    {
        _setup = setup;
        PlayerSetup[] players = setup.Players;
        Own = players[Battle.Player].Side;
        Count = Math.Max(2, players.Max(p => p.Side) + 1);
        int next = 1;
        for (int side = 0; side < _sign.Length; side++)
        {
            _sign[side] = side == Own ? 0 : Math.Min(next++, _sign.Length - 1);
            _lead[side] = side == Own ? Battle.Player : Array.FindIndex(players, p => p.Side == side);
        }
        Array.Fill(_colour, -1);
        for (int p = 0; p < players.Length; p++) if (players[p].Colour is { } wanted && wanted is >= 0 and < Colours && !_colour.Contains(wanted)) _colour[p] = wanted;
        // Who has not chosen gets what is left, your side the cool colours first and the others the warm ones, so that a friend is never amber beside a yellow enemy: first you, then one of each enemy team, then the others.
        foreach (int p in Enumerable.Range(0, players.Length).OrderBy(p => p == Battle.Player ? 0 : _lead[players[p].Side] == p ? 1 : 2))
            if (_colour[p] < 0) _colour[p] = (players[p].Side == Own ? _cool : _warm).First(c => !_colour.Contains(c));
    }

    /// <summary>Which of the colours a player has on the screen now. The switch in the settings works at once, also in the middle of a match. On the map of the conquest everybody keeps his own: there several enemies stand beside each other.</summary>
    private static int Look(int player) => !Settings.Has(Habit.PlainSides) || Paint.Calm ? _colour[player] : player == Battle.Player ? Me : SideOf(player) == Own ? Friend : Foe;
    private static int LookOf(int side) => _lead[side] < 0 ? Math.Min(side, Colours - 1) : Look(_lead[side]);

    /// <summary>The colour of a team is that of its first player, and of your own team it is yours.</summary>
    public static Color Colour(int side) => Flat[LookOf(side)];
    public static Color Light(int side) => Lights[LookOf(side)];
    public static Sign SignOf(int side) => (Sign)_sign[side];

    /// <summary>Mint: ships of this colour are lost in the surf.</summary>
    public static bool IsLikeTheSea(int colour) => colour == 4;
    public static bool IsBlue(int player) => Look(player) == 0;
    public static Color ColourOf(int player) => Flat[Look(player)];
    public static Color LightOf(int player) => Lights[Look(player)];
    public static Color CoatOf(int side, int player) => Coats[player < _setup.Players.Length && SideOf(player) == side ? Look(player) : LookOf(side)];
    /// <summary>The same as light, for the shaders.</summary>
    public static Color CoatLight(int side, int player) => CoatsAsLight[player < _setup.Players.Length && SideOf(player) == side ? Look(player) : LookOf(side)];
    /// <summary>The paint of a colour, whoever plays with it.</summary>
    public static Color CoatOf(int colour) => Coats[colour];
    /// <summary>One of the colours that can be chosen, or the green of <see cref="Colours"/>, for menus. Whatever comes out of a file is no fault.</summary>
    public static Color Shade(int colour) => Flat[Math.Clamp(colour, 0, Friend)];

    /// <summary>How different two colours look on the small map: 0 for the same, about 0.5 for blue and yellow.</summary>
    public static double Apart(int one, int other)
    {
        (double l1, double a1, double b1) = Lab(Shade(one));
        (double l2, double a2, double b2) = Lab(Shade(other));
        return Math.Sqrt((l1 - l2) * (l1 - l2) * 0.1 + (a1 - a2) * (a1 - a2) + (b1 - b2) * (b1 - b2)); // small marks of one hue are hard to tell apart, however light one of them is

        // Oklab, where the same distance looks the same everywhere.
        static (double, double, double) Lab(Color c)
        {
            c = c.SrgbToLinear();
            double l = Math.Cbrt(0.4122 * c.R + 0.5363 * c.G + 0.0515 * c.B), m = Math.Cbrt(0.2119 * c.R + 0.6807 * c.G + 0.1074 * c.B), s = Math.Cbrt(0.0883 * c.R + 0.2817 * c.G + 0.6300 * c.B);
            return (0.2105 * l + 0.7936 * m - 0.0041 * s, 1.9780 * l - 2.4286 * m + 0.4506 * s, 0.0259 * l + 0.7828 * m - 0.8087 * s);
        }
    }
    /// <summary>The same colour for letters on a dark ground: as light as it has to be.</summary>
    public static Color Ink(Color colour)
    {
        while (colour.Luminance < 0.54f) colour = colour.Lightened(0.08f);
        return colour;
    }

    public static int SideOf(int player) => _setup.Players[player].Side;

    // ---- Names ----

    /// <summary>In the order of the signs: as a name, and in small letters behind the name of a country.</summary>
    private static readonly string[] SignNames = [N("Circle"), N("Diamond"), N("Triangle"), N("Star"), N("Cross"), N("Square"), N("Hexagon"), N("Bars")];
    private static readonly string[] SignWords = [N("circle"), N("diamond"), N("triangle"), N("star"), N("cross"), N("square"), N("hexagon"), N("bars")];
    public static string SignName(int side) => T(SignNames[_sign[side]]);

    public static int[] PlayersOf(int side) => [.. Enumerable.Range(0, _setup.Players.Length).Where(p => SideOf(p) == side)];
    public static Nation? NationOf(int player) => Nation.Find(_setup.Players[player].Country);
    /// <summary>The countries of a team, in the order of its players.</summary>
    public static Nation[] NationsOf(int side) => [.. PlayersOf(side).Select(NationOf).OfType<Nation>()];

    /// <summary>"You", the country of a team of one, or "Team Star". A country that plays for two teams has the sign behind it.</summary>
    public static string Name(int side) => side == Own ? HasAllies ? T("Your team") : T("You") : FullName(side);

    /// <summary>The same with a name for the own team too.</summary>
    public static string FullName(int side)
    {
        if (_setup.Mission != null && side != Own) return T("The enemy");
        if (PlayersOf(side) is [var one] && Game.Persons.Of(one) is { } person) return person;
        if (PlayersOf(side) is not [var only] || NationOf(only) is not { } nation) return T($"Team {SignName(side)}");
        return _setup.Players.Count(p => p.Country == nation.Id) > 1 ? $"{T(nation.Name)} ({T(SignWords[_sign[side]])})" : T(nation.Name);
    }

    /// <summary>The country of a player. When others have it too, his team or his place stands behind it.</summary>
    public static string PlayerName(int player)
    {
        int side = SideOf(player);
        if (Game.Persons.Of(player) is { } person) return person;
        if (NationOf(player) is not { } nation) return _setup.Mission != null ? MissionPlan.Find(_setup.Mission)?.Campaign != "xii" ? T("Station Nine") : _setup.Players[player].Side == 0 ? T("Sesame") : T("Head Office") : T($"Player {player + 1}");
        int[] same = [.. Enumerable.Range(0, _setup.Players.Length).Where(p => _setup.Players[p].Country == nation.Id)];
        return same.Length == 1 ? T(nation.Name) : same.Count(p => SideOf(p) == side) == 1 ? $"{T(nation.Name)} ({T(SignWords[_sign[side]])})" : T($"{nation.Name} (player {player + 1})");
    }

    /// <summary>The team at the start of a sentence: "The enemy" in a match of two.</summary>
    public static string Enemy(int side) => Many && side >= 0 ? FullName(side) : T("The enemy");
    /// <summary>The same in the middle of a sentence, and as the owner of something: "the enemy's", "France's". Other languages get the name alone, and their sentence says that it is the owner.</summary>
    public static string TheEnemy(int side) => Many && side >= 0 ? FullName(side) : T("the enemy");
    public static string Whose(int side) => TheEnemy(side) is var name && !Language.IsEnglish ? name : name.EndsWith('s') ? name + "'" : name + "'s";

    // ---- Signs ----

    /// <summary>The corners of a sign around a point. A circle and the bars are drawn in another way.</summary>
    private static Vector2[] Corners(Sign sign, Vector2 at, float reach)
    {
        Vector2 Turned(float part, float far = 1) => at + Vector2.FromAngle(part * Mathf.Tau - Mathf.Pi / 2) * reach * far;
        return sign switch
        {
            Sign.Diamond => [Turned(0), Turned(0.25f), Turned(0.5f), Turned(0.75f)],
            Sign.Triangle => [at + new Vector2(0, -reach * 1.05f), at + new Vector2(reach, reach * 0.78f), at + new Vector2(-reach, reach * 0.78f)],
            Sign.Star => [.. Enumerable.Range(0, 10).Select(n => Turned(n / 10f, n % 2 == 0 ? 1.15f : 0.5f))],
            Sign.Square => [at + new Vector2(-0.8f, -0.8f) * reach, at + new Vector2(0.8f, -0.8f) * reach, at + new Vector2(0.8f, 0.8f) * reach, at + new Vector2(-0.8f, 0.8f) * reach],
            Sign.Hexagon => [.. Enumerable.Range(0, 6).Select(n => at + Vector2.FromAngle(n * Mathf.Tau / 6) * reach)],
            _ => [],
        };
    }

    /// <summary>The sign of a team in its colour, with a dark edge so that it stands out from everything.</summary>
    public static void Draw(CanvasItem on, Vector2 at, float reach, int side, float strength = 1, Color? edge = null) => Draw(on, at, reach, SignOf(side), Colour(side) with { A = strength }, edge ?? new Color(0, 0.02f, 0.03f, 0.9f * strength));

    public static void Draw(CanvasItem on, Vector2 at, float reach, Sign sign, Color colour, Color edge)
    {
        const float rim = 1.6f;
        switch (sign)
        {
            case Sign.Circle:
                on.DrawCircle(at, reach * 0.88f + rim, edge, true, -1, true);
                on.DrawCircle(at, reach * 0.88f, colour, true, -1, true);
                break;
            case Sign.Cross or Sign.Bars:
                float thick = reach * 0.36f, far = reach * 0.95f;
                Rect2[] parts = sign == Sign.Cross
                    ? [new(at.X - far, at.Y - thick, far * 2, thick * 2), new(at.X - thick, at.Y - far, thick * 2, far * 2)]
                    : [new(at.X - far, at.Y - far, thick * 2, far * 2), new(at.X + far - thick * 2, at.Y - far, thick * 2, far * 2)];
                foreach (Rect2 part in parts) on.DrawRect(part.Grow(rim), edge);
                foreach (Rect2 part in parts) on.DrawRect(part, colour);
                break;
            default:
                Vector2[] corners = Corners(sign, at, reach);
                on.DrawPolyline([.. corners, corners[0], corners[1]], edge, rim * 2, true);
                on.DrawColoredPolygon(corners, colour);
                break;
        }
    }
}

/// <summary>The sign of a team in a menu.</summary>
public sealed partial class SignMark(int side, float reach = 9, Color? colour = null) : Control
{
    public override void _Ready() => (MouseFilter, CustomMinimumSize, SizeFlagsVertical) = (MouseFilterEnum.Ignore, new Vector2(reach * 2 + 6, reach * 2 + 6), SizeFlags.ShrinkCenter);
    public override void _Draw() => Sides.Draw(this, Size / 2, reach, Sides.SignOf(side), colour ?? Sides.Colour(side), new Color(0, 0.02f, 0.03f, 0.9f));
}
