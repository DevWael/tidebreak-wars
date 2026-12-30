namespace TidebreakWars.Game;

// Nobody fights himself: the country of the player, and with it its commander, belongs to him alone. docs/ten-countries.md
public static partial class MatchChoice
{
    /// <summary>The country of a computer, or chance when it is that of the player: an old choice can still say so.</summary>
    private static string Other(string country) => country == Country ? Any : country;

    /// <summary>The player takes this country. Whoever had it gets the one that he leaves, so nothing has to be chosen again.</summary>
    private static void MakeRoom(string wanted)
    {
        if (wanted == Country) return;
        if (_enemy == wanted) _enemy = Country;
        for (int n = 0; n < _seats.Length; n++) if (_seats[n].Country == wanted) _seats[n] = _seats[n] with { Country = Country };
    }
}
