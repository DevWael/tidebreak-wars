using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The window of the rules: what kind of match it is, what the coast does, and what everybody can build and use.
public abstract partial class SidesScreen
{
    private static string WordOf(WeatherChoice weather) => weather switch { WeatherChoice.None => T("None", "weather"), WeatherChoice.Sometimes => T("Sometimes", "weather"), _ => T("Often", "weather") };

    /// <summary>The rules as they were chosen, each with its keys. What kind of match it is comes first, because it says which of the others count.</summary>
    private void FillRules(VBoxContainer body)
    {
        foreach (Node old in body.GetChildren()) { body.RemoveChild(old); old.QueueFree(); }
        Kind[] kinds = KindsNow;
        _kindsThere = string.Join(' ', kinds);
        Menu.Rule(body, "RuleKind", T("Match"), [.. kinds.Select(k => k.Name)], Array.FindIndex(kinds, k => k.Now), 0, n => GD.Load<Texture2D>($"res://assets/menu/{PictureOf(kinds[n].Id)}.webp"), n => { if (_ruled) TakeRules(); _ruled = false; kinds[n].Take(); }, ids: [.. kinds.Select(k => k.Id)]); // no text
        if (!HasRules) { if (Menu.Foot(body).GetNodeOrNull<Button>("Normal") is { } key) key.Visible = false; return; } // no text
        bool bases = MatchChoice.Bases, room = MatchChoice.HasPlaces;
        string away = T("Not in this match"), battle = bases ? "" : away;
        bool one = MatchChoice.Isle || MatchChoice.Survival;
        HBoxContainer both = Menu.Row(body, 16), foot = Menu.Foot(body);
        VBoxContainer land = Half(), war = Half();
        // The coast: what the sea, the sky and the land do.
        var seas = MatchChoice.Seas;
        Menu.Rule(land, "RuleSea", T("Speed of the sea"), [.. seas.Select(s => s.About == "" ? T(s.Name) : Menu.Facts(T(s.Name), T(s.About)))], Array.FindIndex(seas, s => s.Speed == MatchChoice.Sea), Array.FindIndex(seas, s => s.Speed == MatchChoice.UsualSea),
            n => View(seas[n].Speed switch { SeaSpeed.LowWater => "low", SeaSpeed.HighWater => "high", SeaSpeed.Normal => "tide-4", SeaSpeed.Slow => "tide-3", _ => "tide" }), n => { MatchChoice.SetSea(seas[n].Speed); Did(); }, MatchChoice.Isle ? away : ""); // no text
        Menu.Rule(land, "RuleWeather", T("Weather"), [.. Enum.GetValues<WeatherChoice>().Select(WordOf)], (int)MatchChoice.Weather, (int)WeatherChoice.Sometimes, n => View(n == 0 ? "known" : n == 1 ? "rain" : "storm"), n => { MatchChoice.SetWeather((WeatherChoice)n); Did(); }); // no text
        Menu.Rule(land, "RuleDay", T("Time of day"), [.. Enum.GetValues<DayChoice>().Select(d => DaySign.NameOf(d))], (int)MatchChoice.Day, (int)DayChoice.Day, n => View((DayChoice)n switch { DayChoice.Night => "night", DayChoice.Dusk => "dusk", DayChoice.Changing => "changing", _ => "day" }), n => { MatchChoice.SetDay((DayChoice)n); Did(); }); // no text
        Menu.Rule(land, "RuleMap", T("Map open"), ["", ""], MatchChoice.MapKnown ? 1 : 0, 0, n => View(n == 0 ? "hidden" : "known"), n => { MatchChoice.SetMapKnown(n == 1); Did(); }); // no text
        Menu.Rule(land, "RuleWild", T("Wild land"), ["", ""], MatchChoice.Wild ? 1 : 0, 1, _ => View("wild"), n => { MatchChoice.SetWild(n == 1); Did(); }, MatchChoice.HasWild ? "" : one ? away : bases ? T("Not on this map") : T("Only with bases")); // no text
        // The war: what everybody can build and use.
        Menu.Rule(war, "RuleMoney", T("Unlimited money"), ["", ""], MatchChoice.UnlimitedMoney ? 1 : 0, 0, _ => View("gold"), n => { MatchChoice.SetUnlimitedMoney(n == 1); Did(); }, battle); // no text
        // Only what is fair can be chosen: "no nuclear missiles" makes sense when every country has a weapon of its own.
        MassWeapons[] arms = Nation.All.All(n => n.Armed) ? [MassWeapons.All, MassWeapons.National, MassWeapons.None] : [MassWeapons.All, MassWeapons.None];
        Menu.Rule(war, "RuleWeapons", T("Big weapons"), [.. arms.Select(a => a switch { MassWeapons.All => arms.Length > 2 ? T("All", "weapons") : T("Allowed"), MassWeapons.National => T("No nuclear missiles"), _ => T("None", "weapons") })], Math.Max(0, Array.IndexOf(arms, MatchChoice.Weapons)), 0,
            n => View(arms[n] == MassWeapons.National ? "beam" : "weapons"), n => { MatchChoice.SetWeapons(arms[n]); Did(); }, battle); // no text
        Menu.Rule(war, "RulePowers", T("Powers"), ["", ""], MatchChoice.Boons ? 1 : 0, 1, _ => BoonArt.Of(BoonKind.Drop), n => { MatchChoice.SetBoons(n == 1); Did(); }, battle); // no text
        Menu.Rule(war, "RuleGiants", T("Giants"), ["", ""], MatchChoice.Giants ? 1 : 0, 1, _ => View("giants"), n => { MatchChoice.SetGiants(n == 1); Did(); }, battle); // no text
        Menu.Rule(war, "RulePlaces", T("Places to capture"), ["", ""], MatchChoice.Places ? 1 : 0, 1, _ => View("places"), n => { MatchChoice.SetPlaces(n == 1); Did(); }, room ? "" : MatchChoice.Isle ? away : bases ? T("Only on the large maps") : T("Only with bases")); // no text

        if (!foot.HasNode("Normal")) // no text
        {
            Menu.BackToNormal(foot, () => { MatchChoice.SetUsualRules(); FillRules(body); _ruled = true; });
            foot.MoveChild(foot.GetNode("Normal"), 0); // no text
        }
        Seen();

        void Did() { _ruled = true; Seen(); }

        // Only what can be seen here as changed can be turned back.
        void Seen() => foot.GetNode<Button>("Normal").Visible = MatchChoice.Sea != MatchChoice.UsualSea && !MatchChoice.Isle || MatchChoice.Weather != WeatherChoice.Sometimes || MatchChoice.Day != DayChoice.Day || MatchChoice.MapKnown || MatchChoice.HasWild && !MatchChoice.Wild // no text
            || bases && (MatchChoice.UnlimitedMoney || MatchChoice.Weapons != MassWeapons.All || !MatchChoice.Boons || !MatchChoice.Giants) || room && !MatchChoice.Places;

        VBoxContainer Half() { VBoxContainer half = Menu.Column(both, 8, true); half.CustomMinimumSize = new Vector2(100, 0); return half; }
        static Texture2D View(string name) => GD.Load<Texture2D>($"res://assets/menu/rule-{name}.webp");
    }
}
