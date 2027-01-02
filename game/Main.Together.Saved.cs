using Godot;
using TidebreakWars.Saves;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// A saved match goes on with the friends who were in it. Whoever opens it is the host, the others find it with COME BACK. docs/together.md
public partial class Main
{
    /// <summary>How long it is looked for a friend who has opened his save already, in ms.</summary>
    private const int LooksForFriend = 1500;
    private const int LooksFar = 7000;                              // the same, when he was in another house

    private async Task GoOnTogether(MatchState state, SavedBattle saved, Action<string> fail)
    {
        Session? session = null;
        try
        {
            // Both have a save. When the friend was quicker his match counts, or each would wait in his own.
            using (var search = new HouseSearch(Identity.Passport))
                for (ulong until = Time.GetTicksMsec() + LooksForFriend; Time.GetTicksMsec() < until;)
                {
                    search.Look();
                    if (search.Found.FirstOrDefault(i => i.Mine && i.Rules == Pack.Rules) is { } there)
                    {
                        _loading = false;
                        var page = new TogetherScreen();
                        ShowTogether(page);
                        Session his = await FarDoor.Join(there);
                        page.GoTo(() => his);
                        return;
                    }
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    if (!IsInstanceValid(this) || !IsInsideTree()) return;
                }
            // Friends far away had the same code. Whoever of them was quicker has the table open already.
            if (TableCode.Read(saved.Head.Code) is { } code)
            {
                Session far = FarDoor.Join(FarDoor.To(code));
                for (ulong until = Time.GetTicksMsec() + LooksFar; Time.GetTicksMsec() < until && far.Stage == Together.Stage.Knocking && far.AtDoor == null;)
                {
                    far.Look();
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    if (!IsInstanceValid(this) || !IsInsideTree()) { far.Dispose(); return; }
                }
                if (far.AtDoor != null || far.Stage is not (Together.Stage.Knocking or Together.Stage.Refused)) // he is asked, and the page says so
                {
                    _loading = false;
                    var page = new TogetherScreen();
                    ShowTogether(page);
                    page.GoTo(() => far);
                    return;
                }
                far.Dispose();
            }
            try { session = TogetherScreen.Ready(Session.GoOn(FarDoor.Table(UdpCarrier.AtUsualPort(), TableCode.Read(saved.Head.Code)), Identity.Passport, state.Match.Setup, saved.Head.Me, saved.Head.Friends!.Select(f => new Person(f.Player, f.Name, f.Print, Presence.Led, 0)), state.Match.World.Tick, clock: HandClock, version: Version)); }
            catch (System.Net.Sockets.SocketException) { _loading = false; fail(T("No network")); return; }
            session.Count(Evenings.Now, Evenings.All.FirstOrDefault());
            foreach (SavedFriend friend in saved.Head.Friends!) state.Match.StandAside((byte)friend.Player); // each waits for his own person: see Referee.Rests
            EndBattle();
            _staysTogether = true;
            Friends = session;
            _keeper?.QueueFree();
            AddChild(_keeper = new HouseKeeper(session));
            await Build(state.Match.Setup, () => state, saved, together: session, player: saved.Head.Me, persons: session.Persons.ToDictionary(p => p.Player, p => p.Name));
            if (!IsInstanceValid(this) || !IsInsideTree() || Friends != session) return;
            session.Loaded();
        }
        catch (Exception problem)
        {
            GD.PushError($"A saved match together could not be shown: {problem}");
            (_loading, _staysTogether) = (false, false);
            session?.Dispose();
            if (IsInstanceValid(this) && IsInsideTree()) fail(Saves.Shelf.Say(SaveTrouble.Damaged));
        }
        finally { _staysTogether = false; }
    }
}
