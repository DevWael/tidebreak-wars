using Godot;

namespace TidebreakWars.Game;

// Words that only a match brings are on no page that the parts languages 1 to 4 turn to. The parts that come by there look at them in the longest languages, with the largest letters.
public partial class SelfTest
{
    /// <param name="show">Brings the words again: a page keeps the language in which it was made.</param>
    /// <param name="faults">What else is wrong, or null for a page of keys and labels.</param>
    private async Task InTongues(string what, Func<Task> show, Func<string>? faults = null)
    {
        Language.Tongue spoken = Language.Now;
        int before = Video.Get(Setting.InterfaceSize);
        Video.Set(Setting.InterfaceSize, 4);
        foreach (string id in (string[])["en", "ar", "de", "ru"])
        {
            Language.Use(Language.Find(id)!);
            await show();
            string wrong = faults?.Invoke() ?? string.Join("\n     ", Outside().Distinct().Take(8));
            bool stands = faults != null || Fits() && Inside();
            Shoot($"{what}-{id}");
            Check($"{what} has room in {Language.Now.English} with the largest letters", wrong == "" && stands, "\n     " + wrong);
        }
        Language.Use(spoken);
        Video.Set(Setting.InterfaceSize, before);
        await show();
    }
}
