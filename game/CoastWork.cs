using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Draws coasts beside the menu: the land and its picture. It takes some seconds, so whoever shows a coast says which one he wants, shows a
/// <see cref="CoastSign"/> until it is ready, and asks again with the next picture. What nobody wants any more is left out.
/// </summary>
public static class CoastWork
{
    /// <summary>For whom: each wants one coast at a time.</summary>
    public enum Page { Match, List, Day }

    // The one under way cannot be stopped. So that a player who presses on does not wait for it, the next one begins beside it.
    private const int AtOnce = 2;
    private static readonly System.Threading.Lock _door = new();
    private static readonly Dictionary<Page, int> _wanted = [];
    private static readonly HashSet<int> _drawn = [], _failed = [], _measured = [];
    private static readonly Dictionary<int, ulong> _prints = [];
    private static int _workers;

    /// <summary>Whether everything that the menu shows of this map is there. Only a coast has to be drawn first.</summary>
    public static bool IsReady(string title) => CoastKey.Of(title) is null || MapFile.PlanIfReady(title) != null && MapCard.HasCoast(title);

    /// <summary>Asks for a coast. Whatever this page wanted before is of no use any more. Other maps need nothing.</summary>
    /// <returns>Whether it is ready.</returns>
    public static bool Want(string title, Page page)
    {
        lock (_door)
        {
            if (CoastKey.Of(title) is not { } number || IsReady(title)) { _wanted.Remove(page); return true; }
            _wanted[page] = number;
            if (_drawn.Contains(number) || _failed.Contains(number) || _workers >= AtOnce) return false;
            _workers++;
        }
        Beside.Run(Work);
        return false;
    }

    /// <summary>A match begins: what is not begun yet is not drawn any more.</summary>
    public static void Stop() { lock (_door) { _wanted.Clear(); _failed.Clear(); } }

    /// <summary>A page closes: nobody waits for its coast any more.</summary>
    public static void Leave(string title, Page page) { lock (_door) if (_wanted.TryGetValue(page, out int number) && number == CoastKey.Of(title)) _wanted.Remove(page); }

    /// <summary>What tells the land of this coast from any other land, for a match together: see <see cref="Coast.Print"/>. Nothing while it is not drawn yet.</summary>
    public static ulong? PrintOf(string title)
    {
        if (CoastKey.Of(title) is not { } number) return null;
        lock (_door)
        {
            if (_prints.TryGetValue(number, out ulong print)) return print;
            if (MapFile.PlanIfReady(title) == null || !_measured.Add(number)) return null;
        }
        // It was drawn for another page, or for a match.
        Beside.Run(() =>
        {
            try { KeepPrint(number); }
            catch (Exception problem) { if (!Beside.Ends) GD.PushWarning($"{title} could not be measured: {problem.Message}"); }
            finally { lock (_door) _measured.Remove(number); }
        });
        return null;
    }

    private static void KeepPrint(int number)
    {
        ulong print = NewCoast.Coast.Of(CoastKey.TitleOf(number)).Print();
        lock (_door) _prints[number] = print;
    }

    private static async Task Work()
    {
        bool drew = false;
        while (true)
        {
            await Task.Delay(150); // somebody who presses on passes most of them quickly
            int number;
            lock (_door)
            {
                number = Beside.Ends ? 0 : _wanted.Values.FirstOrDefault(n => !_drawn.Contains(n) && !_failed.Contains(n) && !IsReady(CoastKey.TitleOf(n)));
                if (number == 0)
                {
                    // Drawing leaves some hundred MB behind that nobody needs any more.
                    if (--_workers == 0 && drew && !Beside.Ends) GC.Collect(2, GCCollectionMode.Forced, blocking: false);
                    return;
                }
                _drawn.Add(number);
            }
            drew = true;
            string title = CoastKey.TitleOf(number);
            try
            {
                MapFile.Plan(title);
                KeepPrint(number);
                if (IsWanted()) MapCard.PrepareCoast(title);
            }
            catch (Exception problem)
            {
                if (!Beside.Ends) GD.PushWarning($"{title} could not be drawn: {problem.Message}"); // the match itself will say what is wrong
                lock (_door) _failed.Add(number);
            }
            lock (_door)
            {
                _drawn.Remove(number);
                foreach (Page page in _wanted.Where(w => w.Value == number).Select(w => w.Key).ToArray()) _wanted.Remove(page); // it is there, and must not be drawn again when others have pushed it out
            }

            bool IsWanted() { lock (_door) return _wanted.ContainsValue(number); }
        }
    }
}

/// <summary>A coast is being drawn: a line goes around land that nobody has seen yet, as if on a chart, until the picture is there.</summary>
public sealed partial class CoastSign : Control
{
    private double _clock;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        ClipContents = true;
    }

    public override void _Process(double delta) { if (IsVisibleInTree()) { _clock += delta; QueueRedraw(); } }

    public override void _Draw() => Chart(this, new Rect2(Vector2.Zero, Size), _clock);

    /// <summary>The chart of a coast that nobody knows.</summary>
    /// <param name="clock">In seconds, or nothing when no pen goes over it: then all lines are there.</param>
    public static void Chart(CanvasItem on, Rect2 box, double? clock)
    {
        on.DrawRect(box, new Color("0b2a40"));
        if (Math.Min(box.Size.X, box.Size.Y) < 6) return; // a tile that has no size yet: the lines would never end
        float room = Math.Min(box.Size.X, box.Size.Y), side = room / 6;
        Vector2 middle = box.GetCenter();
        var thin = new Color(0.55f, 0.78f, 0.90f, 0.10f);
        for (float x = box.Position.X + box.Size.X / 2 % side; x < box.End.X; x += side) on.DrawLine(new Vector2(x, box.Position.Y), new Vector2(x, box.End.Y), thin, 1);
        for (float y = box.Position.Y + box.Size.Y / 2 % side; y < box.End.Y; y += side) on.DrawLine(new Vector2(box.Position.X, y), new Vector2(box.End.X, y), thin, 1);
        // Three lines of equal height. The pen is at another place on each, and behind it the ink fades slowly.
        int steps = room < 120 ? 48 : 120;
        for (int ring = 0; ring < 3; ring++)
        {
            float pen = (float)((clock ?? 0) / 5 + ring * 0.34) % 1;
            Vector2 At(int step)
            {
                float turn = step * Mathf.Tau / steps;
                float wide = 1 + 0.16f * Mathf.Sin(2 * turn + 0.8f) + 0.10f * Mathf.Sin(3 * turn + 2.1f) + 0.06f * Mathf.Sin(5 * turn + 4 + ring) + 0.035f * Mathf.Sin(9 * turn + 1);
                return middle + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * room * (0.36f - 0.095f * ring) * wide;
            }
            for (int step = 0; step < steps; step++)
            {
                float behind = Mathf.PosMod(pen - (step + 1f) / steps, 1), ink = clock == null ? 0.75f : 0.16f + 0.75f * Mathf.Pow(1 - behind, 3);
                on.DrawLine(At(step), At(step + 1), new Color(ring == 0 ? new Color("e9d9ae") : Menu.Sea, ink * (1 - 0.2f * ring)), ring == 0 ? 2.4f : 1.5f, true);
            }
        }
    }
}

/// <summary>The picture of a map from above. That of a coast comes when it is drawn, and until then the sign stands in its place.</summary>
public sealed partial class MapPicture : TextureRect
{
    private static readonly Dictionary<string, Texture2D> _made = [];
    private readonly string _title;
    private readonly CoastWork.Page _page;
    private readonly float _level;
    private Task<Image>? _work;
    private bool _waited;

    /// <param name="title">Of a map that this version knows.</param>
    /// <param name="level">The height of the sea, as in <see cref="MapCard.Paint"/>.</param>
    public MapPicture(string title, CoastWork.Page page, float level = 1.5f)
    {
        (_title, _page, _level) = (title, page, level);
        (ExpandMode, StretchMode, TextureFilter, MouseFilter) = (ExpandModeEnum.IgnoreSize, StretchModeEnum.KeepAspectCentered, TextureFilterEnum.LinearWithMipmaps, MouseFilterEnum.Ignore);
    }

    public override void _Ready()
    {
        if (Take()) return;
        AddChild(new CoastSign());
    }

    public override void _Process(double delta)
    {
        if (Texture != null) { if ((SelfModulate = new Color(1, 1, 1, Math.Min(1, SelfModulate.A + (float)delta / 0.16f))).A >= 1) SetProcess(false); return; }
        if (!Take()) { _waited = true; return; }
        foreach (Node sign in GetChildren().Where(c => c is CoastSign)) sign.QueueFree();
    }

    public override void _ExitTree() => CoastWork.Leave(_title, _page);

    private bool Take()
    {
        string key = $"{_title} {_level}"; // no text
        if (!_made.TryGetValue(key, out Texture2D? picture))
        {
            if (!CoastWork.Want(_title, _page)) return false;
            string id = MapFile.Plan(_title).Id;
            if (!Soft.AtOnce)
            {
                _work ??= Beside.Run(() => MapCard.Paint(id, _level));
                if (!_work.IsCompleted) return false;
            }
            if (_made.Count > 12) _made.Clear(); // those of coasts would become more and more
            _made[key] = picture = Handed.Texture(_work?.Result ?? MapCard.Paint(id, _level));
            _work = null;
        }
        Texture = picture;
        if (_waited) SelfModulate = new Color(1, 1, 1, 0); else SetProcess(false); // it comes softly
        return true;
    }
}
