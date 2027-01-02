using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the pages of the menu need from the disk, or have to add up first. It is asked for while the player looks at the first screen, page after page, and that under the mouse before all others.
// Nothing of it needs a hand that rests: with each picture there is one wish, and all the work is done beside the drawing. docs/smooth.md
public static partial class Ahead
{
    private static List<(string Page, Action Ask)>? _wishes;
    private static readonly List<Func<bool>> _comes = []; // work beside the drawing whose end somebody waits for

    // The map of the conquest is the largest page: a land, some twenty models and their paint, more than all the other pages together. So only its shaders come ahead for everybody. The rest waits
    // until somebody points at the word, or has a war to go on with: mostly it is there before he has pressed. Each thing is a step of its own.
    private static IEnumerable<(string, Action)> CoastSteps()
    {
        War war = Conquests.Current ?? CoastScreen.Offer();
        string[] files = CoastView.FilesAhead(war);
        foreach (string[] few in files.Chunk(8)) yield return (CoastWhen, () => Ask(few));
        foreach (string file in files) yield return (CoastWhen, () => _comes.Add(() => { if (!Has([file])) return false; if (file.EndsWith(".glb")) UnitModels.LoadLevels(file); else Load<Resource>(file); return true; })); // no text
        foreach (Action step in CoastView.PartsAhead(war)) yield return (CoastWhen, () => _comes.Add(() => { if (!files.All(_kept.ContainsKey)) return false; step(); return true; }));
        yield return (CoastWhen, () => _comes.Add(() => CoastReady = files.All(_kept.ContainsKey)));
    }

    private static string CoastWhen => Conquests.Current is { Over: false } ? "conquest" : Before; // no text
    private const string Before = "conquest, when the mouse is there"; // no text

    /// <summary>Whether the map of the conquest opens without a stop.</summary>
    internal static bool CoastReady { get; private set; }
    /// <summary>Somebody waits for it: nothing else comes before it.</summary>
    internal static void CoastFirst()
    {
        Rehearsal.First("conquest"); // no text
        for (long began = System.Diagnostics.Stopwatch.GetTimestamp(); !CoastReady && System.Diagnostics.Stopwatch.GetElapsedTime(began).TotalMilliseconds < 2 * MostOfAPicture;) { int left = _wishes?.Count ?? 0, comes = _comes.Count; PagesMore(); if (_wishes?.Count == left && _comes.Count == comes) break; }
    }

    // A match has sent the models away: the next menu asks for them once more.
    private static void ForgetPages()
    {
        (_wishes, CoastReady) = (null, false);
        _comes.Clear();
        CoastView.LetGo();
    }

    private static void PagesMore()
    {
        if (IntroduceOne() && Rehearsal.Wanted == null) return; // both would be too much for one picture, except for somebody who is about to press
        if (Soft.AtOnce) return;
        _wishes ??= [.. Wishes()];
        // In their order, and no more of them than one picture has room for.
        long began = System.Diagnostics.Stopwatch.GetTimestamp();
        for (int n = 0; n < _comes.Count && System.Diagnostics.Stopwatch.GetElapsedTime(began).TotalMilliseconds < MostOfAPicture;)
        {
            bool over = true; // also when it went wrong: then the page does it itself
            try { over = _comes[n](); }
            catch (Exception problem) { GD.PushWarning($"A page could not be prepared: {problem.Message}"); } // no text
            if (over) _comes.RemoveAt(n); else n++;
        }
        if (_wishes.Count == 0) return;
        string? page = Rehearsal.Wanted;
        int next = page == null ? -1 : _wishes.FindIndex(w => w.Page == page || page == "conquest" && w.Page == Before); // no text
        if (next < 0) next = _wishes.FindIndex(w => w.Page != Before);
        if (next < 0) return;
        Action ask = _wishes[next].Ask;
        _wishes.RemoveAt(next);
        try { ask(); }
        catch (Exception problem) { GD.PushWarning($"A page could not be prepared: {problem.Message}"); } // no text; it does it itself
    }

    // Done beside the drawing, and what has to follow on this thread.
    private static void Then<T>(Func<T> work, Action<T> done)
    {
        Task<T> task = Beside.Run(work);
        _comes.Add(() => { if (!task.IsCompleted) return false; if (task.IsCompletedSuccessfully) done(task.Result); return true; });
    }

    private static IEnumerable<(string Page, Action Ask)> Wishes()
    {
        yield return ("start", () => { if (MapFile.Knows(MatchChoice.Map) && CoastWork.IsReady(MatchChoice.Map)) Then(() => SidesScreen.PaintAhead(MapFile.Plan(MatchChoice.Map).Id), SidesScreen.LayAhead); }); // no text
        foreach (string id in PlayersNow().Split(' ').Append(MatchChoice.Country)) if (id != "" && id != MatchChoice.Any) yield return ("start", () => FaceArt.Of(id)?.Ask()); // no text
        foreach (Nation nation in Nation.All) yield return ("start", () => { if (nation.Own is { } own) Look.AskPortrait(own); }); // no text
        yield return ("start", () => { foreach (UnitType own in Nation.Find(MatchChoice.Country)!.OwnThings) Look.AskPortrait(own); }); // no text
        yield return ("missions", () => Handed.PictureSoon("above")); // no text
        yield return ("missions", () => Handed.PictureSoon(MissionScreen.PictureOf(Campaign.Next))); // no text
        yield return ("missions", () => { foreach (string who in Campaign.Next.Briefing.Select(l => l.Who).Distinct()) FaceArt.Of(who)?.Ask(); }); // no text
        foreach (Action step in CoastView.ShadersAhead()) yield return ("conquest", step); // no text
        yield return (CoastWhen, () => Then(CoastLand.Get, _ => _wishes?.InsertRange(0, CoastSteps())));
        yield return ("rivals", () => Handed.PictureSoon("defeat")); // no text
        foreach (Nation nation in Nation.All) yield return ("rivals", () => FaceArt.Of(nation.Id)?.Ask()); // no text
        yield return ("settings", () => Handed.PictureSoon("flood")); // no text
        yield return ("settings", () => Handed.PictureSoon("home")); // no text
        yield return ("kept", () => Handed.PictureSoon("ebb")); // no text
        foreach (string rule in ResourceLoader.ListDirectory("res://assets/menu").Where(f => f.StartsWith("rule-") && f.EndsWith(".webp"))) yield return ("start", () => Handed.PictureSoon(rule[..^5])); // no text
        foreach (TidePhase phase in Enum.GetValues<TidePhase>()) yield return ("help", () => Handed.PictureSoon($"tide-{phase.ToString().ToLowerInvariant()}")); // no text
        yield return ("help", () => { foreach (UnitType type in HelpScreen.Shows) Look.AskPortrait(type); }); // no text
        yield return ("together", () => Handed.PictureSoon("victory")); // no text
        foreach (MapPlan plan in MatchChoice.Open) yield return ("start", () => MapCard.Tile(plan.Id)); // no text
    }
}
