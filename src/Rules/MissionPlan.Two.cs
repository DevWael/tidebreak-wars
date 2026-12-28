using System.Text.Json;
using System.Text.Json.Nodes;

namespace TidebreakWars.Rules;

// Missions for two: docs/missions-together.md. The friend leads the partner of the story. Such a file says only what is different
// from the mission for one: the rest, and above all the story, is taken from there, so the two never grow apart.
public sealed partial record MissionPlan
{
    /// <summary>All missions for two persons, campaign by campaign. Not every mission is good for two, so the numbers have gaps.</summary>
    public static readonly MissionPlan[] Two = [.. typeof(MissionPlan).Assembly.GetManifestResourceNames().Where(n => n.StartsWith("together/") && n.EndsWith(".json"))
        .Select(n => ReadTwo(Catalogue.BuiltIn(n))).OrderBy(m => m.Campaign, StringComparer.Ordinal).ThenBy(m => m.Number)];

    public bool IsTwo => Friend > 0;

    /// <summary>Only its id: written out in full, the next one would name the one before, and that one the next.</summary>
    public override string ToString() => Id;

    /// <summary>How long it takes about, in minutes.</summary>
    public int MinutesAt(BotLevel level) => Lasts?.At(level) ?? Minutes;

    /// <summary>Whether a person leads this player.</summary>
    public bool IsPerson(int player) => player == 0 || IsTwo && player == Friend;

    /// <summary>The mission for two that is made from one, or null.</summary>
    public static MissionPlan? TwoOf(MissionPlan one) => Two.FirstOrDefault(m => m.Of == one.Id);

    /// <summary>The first one of its campaign that two can play, or the one before this.</summary>
    public MissionPlan? Before => Two.LastOrDefault(m => m.Campaign == Campaign && m.Number < Number);

    /// <summary>
    /// "of" names the mission for one. Goals and events with an id that is there take its place, others are added; "without" takes some away.
    /// Places are added one by one. Everything else replaces what was there.
    /// </summary>
    /// <param name="one">The text of the mission for one, or null for the one that is built in.</param>
    public static MissionPlan ReadTwo(string text, string? one = null)
    {
        var how = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip };
        JsonObject over = JsonNode.Parse(text, null, how)!.AsObject();
        string of = (string?)over["of"] ?? throw new FormatException("A mission for two says of which one it is made: Of is missing");
        one ??= typeof(MissionPlan).Assembly.GetManifestResourceNames().Where(n => n.StartsWith("missions/")).Select(Catalogue.BuiltIn).FirstOrDefault(t => (string?)JsonNode.Parse(t, null, how)!["id"] == of) ?? throw new FormatException($"There is no mission '{of}'");
        JsonObject plan = JsonNode.Parse(one, null, how)!.AsObject();
        string[] without = [.. (over["without"]?.AsArray() ?? []).Select(n => (string)n!)];
        over.Remove("without");
        HashSet<string> found = [];
        foreach (string part in (ReadOnlySpan<string>)["goals", "events"])
        {
            JsonArray all = plan[part]!.AsArray(), news = over[part]?.AsArray() ?? [];
            over.Remove(part);
            foreach (JsonNode? item in news.ToArray())
            {
                news.Remove(item);
                int at = Find(all, (string)item!["id"]!);
                if (at >= 0) all[at] = item; else all.Add(item);
            }
            foreach (string id in without) if (Find(all, id) is >= 0 and var gone) { all.RemoveAt(gone); found.Add(id); }
        }
        if (without.FirstOrDefault(id => !found.Contains(id)) is { } none) throw new FormatException($"The mission {over["id"]} is without '{none}', which is not there");
        foreach ((string name, JsonNode? place) in over["places"]?.AsObject().ToArray() ?? []) plan["places"]![name] = place!.DeepClone();
        over.Remove("places");
        foreach ((string name, JsonNode? value) in over.ToArray()) plan[name] = value?.DeepClone();
        return Read(plan.ToJsonString());

        static int Find(JsonArray all, string id) { for (int n = 0; n < all.Count; n++) if ((string?)all[n]!["id"] == id) return n; return -1; }
    }
}
