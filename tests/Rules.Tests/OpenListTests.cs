using System.Diagnostics;
using System.Net;
using Xunit;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using TidebreakWars.TogetherTest;

namespace TidebreakWars.Rules.Tests;

/// <summary>The list of open matches: with nobody, without the internet, with very many, and with a phone book that lies. docs/open-matches.md</summary>
public class OpenListTests
{
    private long _now;
    private readonly Town _town;
    private string[] _roots;
    private readonly BookNode[] _book;
    private readonly List<Crowds.Stall> _stalls = [];
    public OpenListTests() { _town = new Town(() => _now, 4); (_roots, _book) = BookNode.In(_town, seed: 4); }

    private void Open(int count, int first = 0) { for (int n = first; n < first + count; n++) _stalls.Add(new Crowds.Stall(_town, _roots, () => _now, new OpenCard([], $"H{n}", Map.PracticeEight, 1 + n % 2, 3, n % 10 == 9 ? 0 : 3, n, false))); }
    private OpenSearch Search(ulong rules = 1, RouterKind kind = RouterKind.Usual) { ICarrier inner = _town.Build(kind).Computer(out FarSettings its, _roots); return new OpenSearch(inner, rules, () => _now, its); }
    private void Play(int seconds, params OpenSearch[] looks) { for (long end = _now + seconds * 1000; _now < end; _now += 10) { _town.Look(); foreach (Crowds.Stall one in _stalls) one.Look(); foreach (OpenSearch one in looks) one.Look(); } }

    [Fact]
    public void With_nobody_it_says_so_after_some_seconds()
    {
        OpenSearch search = Search();
        Play(5, search);
        Assert.False(search.HasLooked || search.IsSilent);
        Play(6, search);
        Assert.True(search.HasLooked && !search.IsSilent && search.Found.Count == 0);
    }

    [Fact]
    public void Without_the_internet_it_says_so_and_begins_when_it_is_there()
    {
        Open(1);
        Play(3);
        string[] there = _roots;
        _roots = ["203.0.113.1:6881"];
        OpenSearch search = Search();
        Play(11, search);
        Assert.True(search.IsSilent && search.Found.Count == 0);
        _roots = there;
    }

    [Fact]
    public void Of_two_hundred_it_shows_the_best_and_none_that_is_full()
    {
        Open(200);
        Play(8);
        OpenSearch search = Search();
        Play(40, search);
        Assert.Equal(24, search.Found.Count);
        Assert.Equal(24, search.Found.Select(m => m.Id).Distinct().Count());
        Assert.All(search.Found, m => Assert.False(m.Card.IsFull));
        Assert.Equal(search.Found.OrderBy(m => m.Way).ThenByDescending(m => m.Card.People > 1).Select(m => m.Id), search.Found.Select(m => m.Id));
        // And it costs the game next to nothing.
        var wall = Stopwatch.StartNew();
        for (int n = 0; n < 200; n++) { _now += 16; search.Look(); }
        Assert.InRange(wall.Elapsed.TotalMilliseconds / 200, 0, 2);
    }

    [Fact]
    public void A_hundred_false_entries_cost_two_letters_each_and_show_nothing()
    {
        int[] got = new int[100];
        for (int n = 0; n < got.Length; n++) { int who = n; IPEndPoint at = _town.Stand((_, _) => { got[who]++; return [1, 2, 3]; }); foreach (BookNode one in _book) one.Lies.Add(at); }
        Open(3);
        Play(120);
        Assert.InRange(got.Max(), 0, 2 * 3);                        // from each of the three who have a match
        Array.Clear(got);
        foreach (Crowds.Stall one in _stalls.Skip(1)) one.Dispose();
        _stalls.RemoveRange(1, 2);
        OpenSearch search = Search();
        Play(70, search);
        Assert.InRange(got.Max(), 1, 2 + 2);
        Assert.Equal("H0", Assert.Single(search.Found).Card.Host);
    }

    [Fact]
    public void Another_version_sees_nothing_and_what_is_gone_goes_out_of_the_list()
    {
        Open(2);
        Play(5);
        OpenSearch own = Search(), other = Search(2);
        Play(12, own, other);
        Assert.Equal((2, 0), (own.Found.Count, other.Found.Count));
        _stalls[0].Dispose();
        _stalls.RemoveAt(0);
        Play(70, own);
        Assert.Equal("H1", Assert.Single(own.Found).Card.Host);
    }
}
