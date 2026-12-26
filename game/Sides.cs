using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The shape that stands for a team wherever its colour alone would say who it is.</summary>
public enum Sign { Circle, Diamond, Triangle, Star, Cross, Square, Hexagon, Bars }

/// <summary>
/// How the teams of the match look and what they are called, as the player sees it: his own team is always blue with a circle,
/// and in a match of two the other one is always red with a diamond. The order of the colours and why: docs/teams.md.
/// </summary>
public static class Sides
{
    /// <summary>For the screen, for paint on hulls and walls, and for beams and rings of light. The own team comes first.</summary>
    private static readonly Color[] Flat = [new("5aa9ee"), new("ef6b57"), new("e9d11a"), new("7b57e6"), new("42e6b5"), new("2b6b48"), new("cc2979"), new("956709")];
    private static readonly Color[] Coats = [new("1c56b4"), new("b02a1a"), new("f0e005"), new("431758"), new("18f1bc"), new("398e6a"), new("ff75f3"), new("b38221")];
    private static readonly Color[] Lights = [new("2480ff"), new("ff3a1e"), new("fff025"), new("5d248c"), new("19f9bd"), new("1b5b46"), new("e695cf"), new("8c3300")];
    // Allies are painted like the player, each in a blue of his own.
    private static readonly Color[] AllyFlat = [new("9fdcff"), new("6f7fe0"), new("d3e6ff"), new("3f9db8"), new("9aa7d8"), new("4a78c8"), new("8fb6c4")];
    private static readonly Color[] AllyCoats = [new("3fa9e0"), new("1a2a78"), new("9cc4ea"), new("0d6f8c"), new("6a78c0"), new("2f3f9c"), new("5f8398")];

    private static MatchSetup _setup = MatchSetup.Duel(0);
    private static readonly int[] _look = new int[World.MostPlayers]; // of each side, its place in the lists above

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
        Own = setup.Players[Battle.Player].Side;
        Count = Math.Max(2, setup.Players.Max(p => p.Side) + 1);
        int next = 1;
        for (int side = 0; side < _look.Length; side++) _look[side] = side == Own ? 0 : Math.Min(next++, Flat.Length - 1);
    }

    public static Color Colour(int side) => Flat[_look[side]];
    public static Color Coat(int side) => Coats[_look[side]];
    public static Color Light(int side) => Lights[_look[side]];
    public static Sign SignOf(int side) => (Sign)_look[side];

    /// <summary>The colour of a player: that of his team, but each ally has a blue of his own.</summary>
    public static Color ColourOf(int player) => Ally(player) is >= 0 and var n ? AllyFlat[n % AllyFlat.Length] : Colour(SideOf(player));
    public static Color CoatOf(int side, int player) => player < _setup.Players.Length && _setup.Players[player].Side == side && Ally(player) is >= 0 and var n ? AllyCoats[n % AllyCoats.Length] : Coat(side);

    public static int SideOf(int player) => _setup.Players[player].Side;
    /// <summary>Which of the allies he is, from 0 on, or -1 for the player himself and for enemies.</summary>
    private static int Ally(int player)
    {
        if (player == Battle.Player || player >= _setup.Players.Length || SideOf(player) != Own) return -1;
        int n = 0;
        for (int p = 0; p < player; p++) if (p != Battle.Player && SideOf(p) == Own) n++;
        return n;
    }

    // ---- Names ----

    public static int[] PlayersOf(int side) => [.. Enumerable.Range(0, _setup.Players.Length).Where(p => SideOf(p) == side)];
    public static Nation? NationOf(int player) => Nation.Find(_setup.Players[player].Country);
    /// <summary>The countries of a team, in the order of its players.</summary>
    public static Nation[] NationsOf(int side) => [.. PlayersOf(side).Select(NationOf).OfType<Nation>()];

    /// <summary>"You", the country of a team of one, or "Team Star". A country that plays for two teams has the sign behind it.</summary>
    public static string Name(int side) => side == Own ? HasAllies ? "Your team" : "You" : FullName(side);

    /// <summary>The same with a name for the own team too.</summary>
    public static string FullName(int side)
    {
        if (PlayersOf(side) is not [var only] || NationOf(only) is not { } nation) return $"Team {SignOf(side)}";
        return _setup.Players.Count(p => p.Country == nation.Id) > 1 ? $"{nation.Name} ({SignOf(side).ToString().ToLower()})" : nation.Name;
    }

    /// <summary>The country of a player. When others have it too, his team or his place stands behind it.</summary>
    public static string PlayerName(int player)
    {
        int side = SideOf(player);
        if (NationOf(player) is not { } nation) return $"Player {player + 1}";
        int[] same = [.. Enumerable.Range(0, _setup.Players.Length).Where(p => _setup.Players[p].Country == nation.Id)];
        return same.Length == 1 ? nation.Name : same.Count(p => SideOf(p) == side) == 1 ? $"{nation.Name} ({SignOf(side).ToString().ToLower()})" : $"{nation.Name} (player {player + 1})";
    }

    /// <summary>The team at the start of a sentence: "The enemy" in a match of two.</summary>
    public static string Enemy(int side) => Many && side >= 0 ? FullName(side) : "The enemy";
    /// <summary>The same in the middle of a sentence, and as the owner of something: "the enemy's", "France's".</summary>
    public static string TheEnemy(int side) => Many && side >= 0 ? FullName(side) : "the enemy";
    public static string Whose(int side) => TheEnemy(side) is var name && name.EndsWith('s') ? name + "'" : name + "'s";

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
public sealed partial class SignMark(int side, float reach = 9) : Control
{
    public override void _Ready() => (MouseFilter, CustomMinimumSize, SizeFlagsVertical) = (MouseFilterEnum.Ignore, new Vector2(reach * 2 + 6, reach * 2 + 6), SizeFlags.ShrinkCenter);
    public override void _Draw() => Sides.Draw(this, Size / 2, reach, side);
}
