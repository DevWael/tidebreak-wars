using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>
/// Does the work of a match before anybody presses START: while the player looks at the menu, the land of the map that is chosen
/// is worked out and the models come from the disk. Nothing here is needed: whoever starts at once waits for what is under way
/// and does the rest as before. See docs/quick.md.
/// </summary>
public static partial class Ahead
{
    private static readonly System.Threading.Lock _door = new();
    private static (string Map, SeaSpeed Sea, bool Race)? _wanted;
    private static bool _works;
    private static readonly System.Threading.Lock _work = new(); // held while a map is prepared

    /// <summary>The next match will probably be on this map. While the player goes through the maps only the last one counts, so there is never more than one under way.</summary>
    /// <param name="race">For a race for vents, which needs the land of the normal tide too.</param>
    public static void Want(string map, SeaSpeed sea, bool race = false)
    {
        lock (_door)
        {
            _wanted = (map, sea, race);
            if (_works) return;
            _works = true;
        }
        Beside.Run(Work);
    }

    /// <summary>
    /// A match begins: from now on only its own ground may be made, because only one is kept. Waits for the step that is under
    /// way, so call it beside the drawing. When it is the right map that is no time lost.
    /// </summary>
    public static void Finish(string map, SeaSpeed sea)
    {
        lock (_door) if (_wanted is not { } one || (one.Map, one.Sea) != (map, sea)) _wanted = null;
        CoastWork.Stop(); // a coast that is under way is that of the match: it waits for it, and does not draw it twice
        lock (_work) { }
        lock (_door) _wanted = null;
        CoastWork.Stop(); // it may have asked once more meanwhile
        NewCoast.Coast.KeepOnly(map);
    }

    /// <summary>Whether nothing is being prepared, for the watch over the time of loading.</summary>
    public static bool IsIdle { get { lock (_door) return !_works; } }

    private static async Task Work()
    {
        while (true)
        {
            await Task.Delay(250); // somebody who goes through the maps passes most of them quickly
            (Map Map, Landscape Land)? done = null; // the things themselves: to ask for them again later could push out those of a match that has begun
            string? first;
            lock (_door)
            {
                if (Beside.Ends) { _works = false; return; }
                first = _wanted?.Map;
            }
            if (first != null && !CoastWork.Want(first, CoastWork.Page.Match)) continue; // while the player presses on, only the last one is drawn
            lock (_work)
            {
                (string map, SeaSpeed sea, bool race) next;
                lock (_door)
                {
                    if (Beside.Ends || _wanted is not { } wanted) { _works = false; return; }
                    next = wanted;
                }
                try
                {
                    Parallel.Invoke(() => Landscape.Of(next.map).Prepare(), () => Map.GetReady(next.map, next.sea), () => { if (next.race) Map.GetReady(next.map, SeaSpeed.Normal); },
                        () => { if (WildPlan.IsThere(next.map)) WildPlan.Of(MapFile.Plan(next.map).Id); }); // what its land can do is looked for once
                    if (Counts()) Saves.WarmUp();
                    if (Counts()) done = (Map.GetReady(next.map, next.sea), Landscape.Of(next.map));
                }
                catch (Exception problem) { if (!Beside.Ends) GD.PushWarning($"{next.map} could not be prepared: {problem.Message}"); } // the match itself will say what is wrong
                lock (_door) if (_wanted == next) _wanted = null;

                bool Counts() { lock (_door) return _wanted == next; }
            }
            // The villages last, and a match does not wait for them: the way in passes them only when they are known (Battle.Overture.cs).
            if (done is not { } ready) continue;
            if (!_tried) TryOne(ready.Map);
            try { LifeView.WorkOut(ready.Map, ready.Land); }
            catch (Exception problem) { GD.PushWarning($"{ready.Map.Title} has no life yet: {problem.Message}"); } // no text
        }
    }

    private static bool _tried;

    /// <summary>
    /// The first match of the program is slower to begin than all others: tables are read, and each piece of the program is used for the first time. So one begins
    /// for nothing. A real one that begins meanwhile does not wait for it, and both share what follows from the land.
    /// </summary>
    private static void TryOne(Map map)
    {
        _tried = true;
        try { _ = new Match(MatchSetup.Bases(1, BotLevel.Medium, BotLevel.Medium) with { Map = map.Title, Sea = map.Clock.Speed, Landmarks = true, Giants = true, Boons = true, Wild = true }); }
        catch (Exception problem) { GD.PushWarning($"No match could begin on {map.Title}: {problem.Message}"); } // no text
    }

    // What a match has loaded stays: it is the same for every match, and most of it is needed again at once.
    private static readonly Dictionary<string, Resource> _kept = [];
    private static readonly HashSet<string> _asked = [];

    /// <summary>How many files were loaded so: see SelfTest.Loading.cs.</summary>
    public static int FromDisk { get; private set; }

    /// <summary>A file of the game that every match needs, from the disk the first time only.</summary>
    public static T Load<T>(string file) where T : Resource
    {
        if (_kept.TryGetValue(file, out Resource? known)) return (T)known;
        T found = _asked.Contains(file) ? (T)ResourceLoader.LoadThreadedGet(file) : GD.Load<T>(file);
        _kept[file] = found;
        FromDisk++;
        return found;
    }

    /// <summary>Whether files that were asked for have come, so that <see cref="Load"/> takes no time.</summary>
    public static bool Has(IEnumerable<string> files) => files.All(f => _kept.ContainsKey(f) || _asked.Contains(f) && ResourceLoader.LoadThreadedGetStatus(f) != ResourceLoader.ThreadLoadStatus.InProgress);

    /// <summary>These files are given back.</summary>
    public static void Drop(IEnumerable<string> files)
    {
        foreach (string file in files) { if (_kept.Remove(file, out Resource? old)) old.Dispose(); _asked.Remove(file); }
    }

    /// <summary>A match begins with these models: what the last one had besides goes, or the memory would fill with every country that ever played.</summary>
    public static void KeepOnly(HashSet<string> models)
    {
        foreach (string file in _kept.Keys.Where(f => Cast.ModelIn(f) is { } model && !models.Contains(model)).ToArray()) { _kept.Remove(file, out Resource? old); _asked.Remove(file); old?.Dispose(); }
        // And what the menu has asked for, for a country that the player did not take in the end.
        foreach (string file in _asked.Where(f => !_kept.ContainsKey(f) && Cast.ModelIn(f) is { } model && !models.Contains(model) && ResourceLoader.LoadThreadedGetStatus(f) == ResourceLoader.ThreadLoadStatus.Loaded).ToArray()) { ResourceLoader.LoadThreadedGet(file)?.Dispose(); _asked.Remove(file); }
        UnitModels.KeepOnly(models);
        (_next, _shapes, _picture) = (null, null, null);
        Leave();
    }

    /// <summary>These files will be needed soon: they come from the disk beside the drawing.</summary>
    public static void Ask(IEnumerable<string> files)
    {
        foreach (string file in files) if (!_kept.ContainsKey(file) && _asked.Add(file) && ResourceLoader.LoadThreadedRequest(file) != Error.Ok) _asked.Remove(file);
    }

    /// <summary>Begins to load them beside the menu, a few with each picture so that the menu does not stop.</summary>
    /// <returns>Whether there is more.</returns>
    public static bool LoadMore(int count)
    {
        if (_next == null || _next.Count == 0 && _players != PlayersNow())
        {
            (_players, _shapes) = (PlayersNow(), null);
            HashSet<string> expected = Cast.Expected(Catalogue.Standard);
            _next = new Queue<string>(UnitModels.AllFiles.Concat(BuildingModels.AllFiles).Distinct().Where(f => expected.Contains(Cast.ModelIn(f)!)).Concat(Sounds.ShortOnes));
        }
        while (count > 0 && _next.TryDequeue(out string? file))
        {
            if (_kept.ContainsKey(file) || !_asked.Add(file)) continue;
            if (ResourceLoader.LoadThreadedRequest(file) != Error.Ok) _asked.Remove(file);
            if (!file.StartsWith("res://sounds/")) count--; // a sound is small // no text
        }
        return _next.Count > 0;
    }

    private static Queue<string>? _next; // what the menu still has to load
}
