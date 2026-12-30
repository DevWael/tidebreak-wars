using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

public class EngineerTests
{
    private readonly Match _match = new(Today.Bases(5));
    private World World => _match.World;
    private static readonly int Home = Today.Home(0, Mover.Land);
    private int Type(string id) => World.Types.Find(id);
    private void Run(double seconds, Action? each = null) { for (int t = 0; t < seconds * Tide.TicksPerSecond; t++) { _match.Step(); each?.Invoke(); } }
    private int Full(int unit) => World.TypeOf(unit).Health * 100;

    /// <summary>A hangar of the enemy beside the base of the player, and a crew near it.</summary>
    private (int Hangar, int Crew) Meet(int percent)
    {
        int hangar = World.Add(Type("war-hangar"), 1, Home - 22 * Grid.Width), crew = World.Add(Type("engineers"), 0, Home - 12 * Grid.Width);
        for (int i = 0; i < World.Count; i++) World.Stances[i] = Stance.HoldFire; // nobody else has a part in this
        World.Health[hangar] = Full(hangar) / 100 * percent;
        Run(0.2);
        _match.Give(new Command(0, OrderKind.Attack, -1, World.IdOf(hangar), [World.IdOf(crew)]));
        return (hangar, crew);
    }

    [Fact]
    public void A_crew_takes_a_weak_building_and_stays_in_it()
    {
        (int hangar, int crew) = Meet(40);
        int health = World.Health[hangar];
        _match.Players[1].Queue.Add(new Job(Type("halberd"), World.IdOf(hangar), 400));
        int money = _match.Players[1].Money;
        World.KeepEvents = true;
        Run(12);
        Assert.False(World.Alive[crew]);
        int ours = Enumerable.Range(0, World.Count).Single(i => World.Alive[i] && World.Player[i] == 0 && World.Type[i] == Type("war-hangar"));
        Assert.Equal(health, World.Health[ours]);
        Assert.Contains(World.Events, e => e.Kind == EventKind.Captured && e.Unit == hangar);
        Assert.Contains(World.Events, e => e.Kind == EventKind.Capturing && e.Unit == hangar);
        Assert.Empty(_match.Players[1].Queue);
        Assert.True(_match.Players[1].Money >= money + 400);
        Assert.Equal(0, World.LostInBattle[0] + World.LostInBattle[1]);
    }

    [Fact]
    public void A_healthy_building_cannot_be_taken()
    {
        (int hangar, int crew) = Meet(80);
        Run(15);
        Assert.True(World.Alive[crew] && World.Alive[hangar]);
        Assert.Equal(1, World.Player[hangar]);
        World.Health[hangar] = Full(hangar) / 3; // now it can, and the crew is still waiting there
        Run(6);
        Assert.False(World.Alive[crew] || World.Alive[hangar]);
    }

    [Fact]
    public void An_idle_crew_repairs_what_is_near_and_goes_back()
    {
        int crew = World.Add(Type("engineers"), 0, Home + 14 * Grid.Width), tank = World.Add(Type("halberd"), 0, Home + 20 * Grid.Width);
        Run(2);
        int x = World.X[crew], y = World.Y[crew];
        World.Stances[tank] = Stance.HoldGround;
        World.Health[tank] = Full(tank) / 2;
        World.Auto[crew] = false;
        Run(25);
        Assert.Equal(Full(tank), World.Health[tank]);
        Run(12);
        Assert.True(Math.Abs(World.X[crew] - x) + Math.Abs(World.Y[crew] - y) < 9000);
    }

    [Fact]
    public void The_field_workshop_repairs_everything_near()
    {
        int crew = World.Add(Type("engineers"), 0, Home + 16 * Grid.Width);
        int[] tanks = [.. Enumerable.Range(0, 3).Select(n => World.Add(Type("halberd"), 0, Home + 20 * Grid.Width + n * 6 - 6))];
        foreach (int tank in tanks) World.Health[tank] = Full(tank) / 2;
        World.Auto[crew] = false;
        World.Stances[crew] = Stance.HoldFire;
        _match.Give(new Command(0, OrderKind.Ability, -1, -1, [World.IdOf(crew)]));
        Run(8.5);
        Assert.All(tanks, tank => Assert.InRange(World.Health[tank], Full(tank) * 8 / 10, Full(tank) * 98 / 100)); // 4% a second, and the hangar is not there to help
    }

    [Fact]
    public void A_captured_extractor_brings_its_vent()
    {
        int vent = 3, cell = World.Map.Vents[vent].Cell;
        int extractor = World.Add(Type("brine-extractor"), 1, cell), crew = World.Add(Type("engineers"), 0, cell + 8 * Grid.Width);
        _match.Owner[vent] = 1;
        World.Health[extractor] = Full(extractor) / 4;
        Run(0.2);
        _match.Give(new Command(0, OrderKind.Attack, -1, World.IdOf(extractor), [World.IdOf(crew)]));
        Run(10);
        Assert.Equal(0, _match.Owner[vent]);
        Assert.Equal(0, World.Player[_match.Extractors[vent]]);
    }

    public static TheoryData<string> Takeable()
    {
        var all = new TheoryData<string>();
        World world = new Match(Today.Bases(5)).World;
        foreach (UnitType type in world.Types.All) if (type is { IsBuilding: true, IsOfPlace: false, Role: not Role.None }) all.Add(type.Id);
        return all;
    }

    /// <summary>However large it is: a crew finds a place at each building of both unions from which it reaches it, on whatever side it comes.</summary>
    [Theory]
    [MemberData(nameof(Takeable))]
    public void Every_building_can_be_taken(string id)
    {
        int type = Type(id);
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && !World.TypeOf(i).IsCore) World.Remove(i);
        int place = PlaceFor(type);
        Assert.True(place >= 0, "no place for it");
        HashSet<int> bases = [.. Enumerable.Range(0, World.Count).Where(i => World.Alive[i]).Select(World.IdOf)];
        int tried = 0;
        World.Add(Type("gull"), 0, place);         // so that no hill hides it
        foreach ((int across, int down) in new[] { (22, 0), (-22, 0), (0, 22), (0, -22), (16, 16), (-16, 15) })
        {
            int from = place + across + down * Grid.Width;
            if (from < 0 || !World.Map.Has(from) || !World.Map.CanPark(Mover.Foot, from) || World.Map.Region(Mover.Foot, from) != World.Map.Region(Mover.Foot, Home)) continue;
            int building = World.Add(type, 1, place), crew = World.Add(Type("engineers"), 0, from);
            for (int i = 0; i < World.Count; i++) World.Stances[i] = Stance.HoldFire;
            World.Health[building] = Full(building) / 100 * 15;
            Run(0.2);
            int id0 = World.IdOf(crew);
            for (int t = 0; t < 60 * Tide.TicksPerSecond && World.SlotOf(id0) >= 0 && World.Alive[crew]; t++)
            {
                if (t % 20 == 0 && World.Order[crew] == OrderKind.None) _match.Give(new Command(0, OrderKind.Attack, -1, World.IdOf(building), [World.IdOf(crew)]));
                World.Health[crew] = Full(crew);
                World.Health[building] = Math.Min(World.Health[building], Full(building) / 100 * 15);
                _match.Step();
            }
            Assert.False(World.Alive[crew], $"from {across}, {down}: the crew stands {Math.Sqrt(World.DistanceBetween(crew, building)) / 1000:F1} m away, order {World.Order[crew]}, sees {World.Views[0].CanSee(building)}");
            for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Type[i] == type && !bases.Contains(World.IdOf(i))) World.Remove(i);
            Run(1);
            tried++;
        }
        Assert.True(tried > 0, "nobody could come from anywhere");
    }

    private int PlaceFor(int type)
    {
        if (World.Types[type].Role == Role.Extractor) return World.Map.Vents.Select(v => v.Cell).First(c => World.Map.Region(Mover.Foot, c + 12) == World.Map.Region(Mover.Foot, Home) && !World.Map.IsClosed(Mover.Land, c, World.Tick));
        for (int ring = 16; ring < 90; ring++)
            for (int n = 0; n < 32; n++)
            {
                int cell = Home + (int)(ring * Math.Cos(n * Math.PI / 16)) + (int)(ring * Math.Sin(n * Math.PI / 16)) * Grid.Width;
                if (cell >= 0 && World.Map.Has(cell) && _match.CheckPlace(0, type, cell, false) == Site.Fine) return cell;
            }
        return -1;
    }
}
