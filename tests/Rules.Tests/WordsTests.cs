using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The words on the cards of the build menu are short, and they say what the tables say.</summary>
public class WordsTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static readonly (string Name, Armour Armour)[] Names = [("soldiers", Armour.Infantry), ("vehicles", Armour.Light), ("tanks", Armour.Heavy), ("ships", Armour.Hull), ("aircraft", Armour.Air)];

    [Fact]
    public void Everything_that_can_be_built_says_what_it_does_and_everything_armed_what_it_is_strong_against()
    {
        foreach (UnitType type in Types.All.Where(t => t.Tab != Tab.None))
        {
            Assert.False(type.Job == "", type.Id);
            if (type.Damage > 0) Assert.False(type.Strong == "", type.Id);
        }
    }

    [Fact]
    public void Nothing_is_strong_against_what_it_cannot_attack_or_what_it_is_weak_against()
    {
        foreach (UnitType type in Types.All.Where(t => t.Damage > 0))
        {
            string[] strong = List(type.Strong), weak = List(type.Weak), never = List(type.CannotAttack);
            Assert.False(strong.Intersect(weak).Any(), $"{type.Id}: both strong and weak");
            Assert.False(strong.Intersect(never).Any() || weak.Intersect(never).Any(), $"{type.Id}: named although it cannot attack it");
            foreach ((string name, Armour armour) in Names) if (strong.Contains(name)) Assert.True(type.Hits[(int)armour] > 0, $"{type.Id} cannot hit {name}");
        }
    }

    [Theory]
    [InlineData("halberd", "aircraft")]
    [InlineData("skyguard", "anything on the ground")]
    [InlineData("harpoon-pier", "anything that is not a ship")]
    [InlineData("carrier-hunter", "soldiers, aircraft")]
    [InlineData("riflemen", "")]
    [InlineData("engineers", "")]
    [InlineData("sky-carrier", "")]
    public void The_card_says_what_cannot_be_attacked(string id, string names) => Assert.Equal(names, Types[Types.Find(id)].CannotAttack);

    private static string[] List(string names) => names.ToLowerInvariant().Split(", ", StringSplitOptions.RemoveEmptyEntries);
}
