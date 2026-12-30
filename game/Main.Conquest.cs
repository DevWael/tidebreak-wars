using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The war for the coast: from the first screen to the map, into a match, and back.
public partial class Main
{
    /// <summary>The map. Without a war one begins there.</summary>
    internal CoastScreen ShowCoast()
    {
        EndBattle();
        MatchChoice.Load();
        _music.Set(Music.Mood.Menu);
        var screen = new CoastScreen(Conquests.Current);
        screen.Closed += ShowHome;
        screen.Changed += () => ShowCoast();
        screen.Fight += Fight;
        screen.Triumph += () => _music.Set(Music.Mood.Won);
        Show(screen); // Esc closes a panel of the map first: it listens itself
        if (Conquests.Current is { Over: false } war && war.Powers.Length > 1) Beside.Run(() => Landscape.Of(war.Fight is { } fight ? war.GroundOf(fight.Region) : MatchChoice.FirstMap));
        return screen;
    }

    /// <summary>Goes on with the match of this round, or begins it.</summary>
    private void Fight(War war)
    {
        if (Conquests.SaveOf(war) is { } file) Continue(file);
        else LoadMatch(SetupOf(war));
    }

    /// <summary>For development pictures: a war of some rounds, always the same one.</summary>
    private void PreviewCoast(string name)
    {
        if (name == "coast-new") { Conquests.Set(null); ShowCoast(); return; }
        War war = CoastSample.After(name switch { "coast-end" or "coast-won" => 60, "coast-last" or "coast-stand" => -1, "coast-night" => 7, _ => 5 }, name is "coast-defend" or "coast-left");
        if (name is not ("coast-news" or "coast-stand" or "coast-won")) war.News.Clear();
        if (name == "coast-continue") war.Choose(CoastSample.Best(war));
        Conquests.Set(war);
        if (war.Over && Image.LoadFromFile(ProjectSettings.GlobalizePath("res://../design/shots/tidy-triumph.jpg")) is { } sample) WarPicture.Keep(war.Seed, sample.SaveWebpToBuffer(true, 0.75f)); // no text
        CoastScreen screen = ShowCoast();
        if (name == "coast-attack") screen.Choose(CoastSample.Best(war));
        if (name == "coast-left") screen.Choose(Coast.Regions.First(r => war.Undefended(r.Number) != null).Number);
        if (name == "coast-defend") screen.Choose(war.Threat!.To);
        if (name == "coast-end") screen.Hurry();
        if (name == "coast-fallen") screen.Herald(Array.FindIndex(war.Powers, p => p.Fell > 0) is > 0 and var fell ? fell : 1);
    }

    /// <summary>The bases stand near each other, as in every match of two.</summary>
    internal static MatchSetup SetupOf(War war) => MatchChoice.Near(war.Setup());
}
