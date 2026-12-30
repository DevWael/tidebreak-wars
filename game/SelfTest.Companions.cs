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
        for (int p = 0; p < countries.Length; p++)
        {
            bool nato = Country.Find(countries[p])!.Union == Union.Nato;
            int home = world.Map.Home(p, Mover.Land);
            world.Add(world.Types.Find(nato ? "riflemen" : "conscripts"), (byte)p, home);
            world.Add(world.Types.Find(nato ? "halberd" : "bulwark"), (byte)p, home);
        }
        await Frames(4);
        // One of about four has it, and who that is does not matter. But never the wrong kind.
        (bool Foot, bool Wheels) Has(string country)
        {
            int player = Array.IndexOf(countries, country);
            var with = Enumerable.Range(0, world.Count).Where(i => battle.Now.Alive[i] && battle.Now.Player[i] == player && battle.CompanyAt(i) != Company.None).ToLookup(i => battle.Now.Kind[i] == Mover.Foot);
            return (with[true].Any(), with[false].Any());
        }
        await SoonIs(() => countries.All(c => c == "germany" || Has(c) != (false, false)), 5);
        string all = string.Join("; ", countries.Select(c => $"{c} {Has(c)}"));
        Check("dogs go with American squads, dragons with Chinese ones", Has("usa") == (true, false) && Has("china") == (true, false), all);
        Check("balloons, snow and falcons go with vehicles", Has("france") == (false, true) && Has("russia") == (false, true) && Has("iran") == (false, true), all);
        Check("an army that has its own things early goes alone", Has("germany") == (false, false), all);
        int[] balloons = [.. Enumerable.Range(0, world.Count).Where(i => battle.Now.Alive[i] && battle.CompanyAt(i) == Company.Balloons)];
        float near = balloons.SelectMany(a => balloons.Where(b => b > a).Select(b => battle.Now.Place[a].DistanceTo(battle.Now.Place[b]))).DefaultIfEmpty(999).Min();
        Check("of the balloons a few fly and not one for each", balloons.Length > 0 && near > 15, $"{balloons.Length}, {near:F0} m");
        // Many at once, one of them burning, and one that dies.
        byte usa = 0;
        int home_ = world.Map.Home(usa, Mover.Land), rifles = world.Types.Find("riflemen");
        int[] squads = [.. Enumerable.Range(0, 40).Select(n => world.Add(rifles, usa, home_ + (n % 8 - 4) * 5 + (n / 8) * 5 * world.Map.Width))];
        await Frames(30);
        int[] Dogs() => [.. Enumerable.Range(0, world.Count).Where(i => battle.Now.Alive[i] && battle.CompanyAt(i) == Company.Dogs)];
        Check("one dog for about four squads", await SoonIs(() => Dogs().Length is >= 4 and <= 12, 5), $"{Dogs().Length} for {squads.Length + 1} and those of the start");
        int[] dogs = Dogs();
        await battle.Rest();
        world.Health[dogs[0]] /= 4;
        world.Health[dogs[1]] = 1;
        world.Add(world.Types.Find("bulwark"), (byte)Array.IndexOf(countries, "russia"), world.CellOf(dogs[1]));
        Check("who burns goes alone, and with the dead his dog goes", await SoonIs(() => battle.CompanyAt(dogs[0]) == Company.None && !battle.Now.Alive[dogs[1]] && !battle.CarriesCompany(dogs[1]), 8), $"{battle.CompanyAt(dogs[0])}, {battle.Now.Alive[dogs[1]]}");
        main.ShowStart();
        await Frames(3);
    }
}
