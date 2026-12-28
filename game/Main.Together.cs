using TidebreakWars.Together;

namespace TidebreakWars.Game;

public partial class Main
{
    private void RunTogether(Session session) { session.Dispose(); ShowTogether(Refusal.NoAnswer); }
}
