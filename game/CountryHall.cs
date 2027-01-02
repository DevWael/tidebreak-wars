using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The choice of the own country: its army large in the light it fights in, what it is best at as a sign, what one can feel of it, and everything that only
/// it has. Nothing of it has to be read. The pictures come from the game itself: tools/country_art.sh. docs/ten-countries.md
/// </summary>
public sealed partial class CountryHall : Control
{
    private const string Path = "res://assets/menu/army-{0}.webp"; // no text
    private const float Turning = 0.28f; // seconds from one army to the next

    // Asked for when the page opens, and kept from then on: whoever goes over ten flags sees ten armies at once.
    private static readonly Dictionary<string, Texture2D> _armies = [];
    private static readonly HashSet<string> _asked = [];

    private Nation? _now, _before;
    private float _turn = 1, _time;

    /// <summary>For the self-test: whom it shows, and whether his army is there.</summary>
    internal Nation? Shows => _now;
    internal bool Ready_ => _now != null && _armies.ContainsKey(_now.Id);

    /// <summary>Asks for all ten pictures on another thread, the own one first. The page before a match does it when it opens, long before somebody presses on his country.</summary>
    public static void Prepare()
    {
        foreach (Nation nation in Nation.All.OrderBy(n => n.Id != MatchChoice.Country))
            if (string.Format(Path, nation.Id) is var file && !_armies.ContainsKey(nation.Id) && !_asked.Contains(nation.Id) && ResourceLoader.Exists(file) && ResourceLoader.LoadThreadedRequest(file) == Error.Ok) _asked.Add(nation.Id);
    }

    internal static Texture2D? ArmyOf(Nation nation)
    {
        if (_armies.TryGetValue(nation.Id, out Texture2D? ready)) return ready;
        string file = string.Format(Path, nation.Id);
        if (!_asked.Contains(nation.Id) || ResourceLoader.LoadThreadedGetStatus(file) != ResourceLoader.ThreadLoadStatus.Loaded) return null;
        _asked.Remove(nation.Id);
        return _armies[nation.Id] = (Texture2D)ResourceLoader.LoadThreadedGet(file);
    }

    public void Show(Nation nation)
    {
        if (_now == nation) return;
        (_before, _now, _turn) = (_now, nation, _now == null ? 1 : 0);
        QueueRedraw();
    }

    public override void _Ready()
    {
        (MouseFilter, TextureFilter, ClipContents) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, true);
        Prepare();
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        _turn = Math.Min(1, _turn + (float)delta / Turning);
        QueueRedraw(); // the picture is never quite still
    }

    public override void _Draw()
    {
        if (_now == null) return;
        Look.Turn(this);
        var all = new Rect2(Vector2.Zero, Size);
        DrawRect(all, Menu.Dark);
        float turned = Mathf.SmoothStep(0, 1, _turn);
        if (_before != null && turned < 1) Army(_before, 1, 0);
        Army(_now, _before == null ? 1 : turned, 1 - turned);

        // Below it gets dark, so that the words stand clear on every army.
        Color deep = new(0.008f, 0.028f, 0.045f, 0.92f), none = new(deep, 0);
        float foot = Size.Y - 172;
        DrawPolygon([new(0, foot), new(Size.X, foot), Size, new(0, Size.Y)], [none, none, deep, deep]);

        // What it is best at: a sign that is seen before any word.
        const float sign = 92;
        var disc = new Vector2(24 + sign / 2, Size.Y - 24 - sign / 2);
        DrawCircle(disc, sign / 2, new Color(Kit.Ground, 0.92f), antialiased: true);
        DrawArc(disc, sign / 2, 0, Mathf.Tau, 64, Kit.Chosen, 3, true);
        Look.Icon(this, _now.Sign, disc, sign * 0.62f, Colors.White);

        float left = disc.X + sign / 2 + 20, half = Size.X * 0.52f;
        string name = Shown(_now.Name).Caps(), best = Shown(T(_now.Specialty));
        Look.Plain(this, new Vector2(left, disc.Y + 2), name, Menu.Letters(name, 60, half - left, Look.Title, true), Colors.White, font: Look.Title);
        Look.Plain(this, new Vector2(left, disc.Y + 38), best, Menu.Letters(best, Kit.Title, half - left, Look.Strong, true), Kit.Chosen, font: Look.Strong);

        // What one can feel, at the other end.
        IReadOnlyList<(string Icon, string Words)> gifts = _now.Gifts;
        float from = half + 24, y = disc.Y + (gifts.Count > 1 ? -20 : 0);
        foreach ((string icon, string words) in gifts.Take(2))
        {
            Look.Icon(this, icon, new Vector2(from + 14, y), 28, Kit.Chosen);
            string said = Shown(words);
            int size = Menu.Letters(said, Kit.Text, Size.X - from - 62, Look.Strong, true);
            Look.Plain(this, new Vector2(from + 40, y + size * 0.36f), said, size, Kit.Rest, font: Look.Strong);
            y += 40;
        }
        Look.Straight(this);
    }

    /// <param name="near">How much nearer than usual: the new one comes a step towards the player.</param>
    private void Army(Nation nation, float seen, float near)
    {
        if (ArmyOf(nation) is not { } picture)
        {
            if (nation.Own is { } own && Look.Portrait(own) is { } one) SetupScreen.Cover(this, one, new Rect2(Vector2.Zero, Size), new Color(1, 1, 1, seen));
            return;
        }
        // A slow way over the army, as if somebody walked along it.
        float grown = 1.035f + 0.05f * near + 0.012f * Mathf.Sin(_time * 0.21f);
        Vector2 size = Size * grown, slack = size - Size;
        var room = new Rect2(-slack / 2 + new Vector2(Mathf.Sin(_time * 0.16f) * slack.X * 0.45f, 0), size);
        SetupScreen.Cover(this, picture, room, new Color(1, 1, 1, seen));
    }
}

/// <summary>Everything that only one country has, as pictures beside each other with their names.</summary>
public sealed partial class OwnThings : Control
{
    private UnitType[] _all = [];
    /// <summary>For the self-test.</summary>
    internal IReadOnlyList<UnitType> All => _all;

    /// <param name="armed">Whether the big weapon can be built in this match.</param>
    public void Show(Nation nation, bool armed)
    {
        _all = [.. nation.OwnThings.Where(t => armed || t.Role != Role.NationalWeapon)];
        QueueRedraw();
    }

    public override void _Ready() => (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);

    public override void _Draw()
    {
        if (_all.Length == 0) return;
        Look.Turn(this);
        const float gap = 8;
        float wide = (Size.X - gap * (_all.Length - 1)) / _all.Length;
        int letters = Kit.Small;
        for (int n = 0; n < _all.Length; n++)
        {
            var box = new Rect2(n * (wide + gap), 0, wide, Size.Y);
            DrawRect(box, Kit.Ground);
            if (Look.Portrait(_all[n]) is { } picture) Look.Unmirrored(this, picture, box, Colors.White, Look.PartOf(_all[n], picture.GetSize(), box.Size));
            Color deep = new(0.008f, 0.028f, 0.045f, 0.9f), none = new(deep, 0);
            float foot = box.End.Y;
            DrawPolygon([new(box.Position.X, foot - 44), new(box.End.X, foot - 44), box.End, new(box.Position.X, foot)], [none, none, deep, deep]);
            string name = Shown(_all[n].Name);
            Look.Plain(this, new Vector2(box.GetCenter().X, foot - 9), name, Menu.Letters(name, letters, wide - 10, Look.Strong, true), Kit.Rest, HorizontalAlignment.Center, Look.Strong);
            DrawRect(box, new Color(Kit.Corner, 0.8f), false, 1);
        }
        Look.Straight(this);
    }
}
