using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The own look of five armies: what goes with the units that everybody has. docs/ten-countries.md
public partial class SelfTest
{
    private async Task CheckCompanies()
    {
        string[] countries = ["usa", "france", "germany", "russia", "china", "iran"];
        MatchSetup setup = MatchSetup.Teams(Seed, "Storm Coast", "3v3", BotLevel.Easy);
        Battle battle = main.StartMatch(setup with { Players = [.. setup.Players.Select((p, n) => p with { Country = countries[n], Bonus = Country.Find(countries[n])!.Bonus })] }, open: true);
        await Frames(4);
        HideWorld(battle);
        World world = battle.Match.World;
        await battle.Rest();
        var own = new List<(string Country, int Foot, int Tank)>();
        for (int p = 0; p < countries.Length; p++)
        {
            bool nato = Country.Find(countries[p])!.Union == Union.Nato;
            int home = world.Map.Home(p, Mover.Land);
            own.Add((countries[p], world.Add(world.Types.Find(nato ? "riflemen" : "conscripts"), (byte)p, home), world.Add(world.Types.Find(nato ? "halberd" : "bulwark"), (byte)p, home)));
        }
        await Frames(4);
        await SoonIs(() => own.All(o => o.Country == "germany" || battle.CompanyAt(o.Foot) != Company.None || battle.CompanyAt(o.Tank) != Company.None), 5);
        (Company, Company) Has(string country) => own.Where(o => o.Country == country).Select(o => (battle.CompanyAt(o.Foot), battle.CompanyAt(o.Tank))).Single();
        string all = string.Join("; ", countries.Select(c => $"{c} {Has(c)}"));
        Check("dogs go with American squads, dragons with Chinese ones", Has("usa") == (Company.Dogs, Company.None) && Has("china") == (Company.Dragons, Company.None), all);
        Check("balloons, snow and falcons go with vehicles", Has("france").Item1 == Company.None && Has("russia") == (Company.None, Company.Snow) && Has("iran") == (Company.None, Company.Falcons), all);
        Check("an army that has its own things early goes alone", Has("germany") == (Company.None, Company.None), all);
        int[] balloons = [.. Enumerable.Range(0, world.Count).Where(i => battle.Now.Alive[i] && battle.CompanyAt(i) == Company.Balloons)];
        float near = balloons.SelectMany(a => balloons.Where(b => b > a).Select(b => battle.Now.Place[a].DistanceTo(battle.Now.Place[b]))).DefaultIfEmpty(999).Min();
        Check("of the balloons a few fly and not one for each", balloons.Length > 0 && near > 15, $"{balloons.Length}, {near:F0} m");
        main.ShowStart();
        await Frames(3);
    }
}
