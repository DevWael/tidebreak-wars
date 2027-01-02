using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// The war for the coast at the table: instead of the chairs everybody sees the map. CoastScreen.Friends.cs, docs/war-together.md
public sealed partial class TogetherScreen
{
    private CoastScreen? _warMap;
    private Alliance? _onMap, _written;

    /// <summary>The coast is won: time for other music.</summary>
    public event Action? Triumph;
    internal CoastScreen? OnCoast => _warMap;

    private bool AtWar => AtTable && _session!.Table!.War != null && _session.War != null;

    /// <summary>The war that goes on, or a new one.</summary>
    private void OpenWar()
    {
        if (_session != null || _finds) return;
        (_said, _sat) = ("", true);
        try { TakeSession(Session.Host(FarDoor.Table(UdpCarrier.AtUsualPort()), Identity.Passport, WarTable(Wars.Newest ?? NewWar(MatchChoice.Level)), clock: Main.HandClock, version: Main.Version)); }
        catch (System.Net.Sockets.SocketException) { _said = T("No network"); ShowFoot(); return; }
        Callable.From(Rebuild).CallDeferred();
    }

    private static ulong WarSeed() => SelfTest.Started || OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--war-show=") || a.StartsWith("--screens=")) ? 7 : (ulong)Time.GetUnixTimeFromSystem(); // no text
    private static Alliance NewWar(BotLevel level, ulong seed = 0) => Alliance.Begin(seed == 0 ? WarSeed() : seed, MatchChoice.Country, level);
    internal static Table WarTable(Alliance war) => Table.OfWar(war, new Chair(ChairKind.Open, 0, MatchChoice.Country, MatchChoice.Colour));

    /// <summary>What every session of the game needs from it.</summary>
    internal static Session Ready(Session session)
    {
        (session.Lands, session.KeptWar, session.Seats) = (CoastWork.PrintOf, Wars.Of, Wars.Seats);
        session.Breathe();
        return session;
    }

    private void TakeSession(Session session) => (_session, _dealt) = (Ready(session), false);

    /// <summary>Instead of the page with the chairs.</summary>
    private void BuildCoast()
    {
        _shown = _session!.Table;
        _onMap = _session.War;
        Wars.Keep(_written = _onMap!); // also when the host had counted the round and this computer had not
        AddChild(_warMap = CoastScreen.Of(_session, () => CodeShown));
        _warMap.Closed += Leave;
        _warMap.Triumph += () => Triumph?.Invoke();
        _warMap.CountryWanted += _ => PickCountry(T("Your country"), false, Mine.Country, id => { Wish(_session!.Mine with { Country = id }); MatchChoice.SetCountry(id); Close(); }, _onMap!.IsEnemy);
        _warMap.ColourWanted += under => OpenList(under, T("Your colour"), 3,
        [
            .. Enumerable.Range(0, Sides.Colours).Select(c => (c, Holder: Array.Find(_shown!.Chairs, o => o.Plays && o.Colour == c), Power: _onMap!.IsTaken(c))).Select(o => ($"Pick{o.c}", Sides.ColourNames[o.c], o.Holder != null && o.Holder != Mine ? o.Holder.Name : o.Power ? T("Enemy") : "", !o.Power && (o.Holder == null || o.Holder == Mine), Mine.Colour == o.c, // no text
                (Action<CanvasItem, Rect2>)((on, room) => PaintColour(on, room, o.c)), (Action)(() => { CloseList(); Wish(_session!.Mine with { Colour = o.c }); }))),
        ]);
        _warMap.WarWanted += (id, level) =>
        {
            if (_onMap != null && (id == 0 || _onMap.Rounds.Count == 0)) Wars.Drop(_onMap.Id); // it is won, and its story was seen; or nothing was decided in it yet
            _session.SetWar(NewWar(level, id));
        };
    }

    /// <summary>The table is that of a war. The map is built anew only for another war or another round.</summary>
    private bool FollowWar()
    {
        if (!AtWar) { _warMap = null; return false; }
        Alliance war = _session!.War!;
        if (!ReferenceEquals(war, _written)) Wars.Keep(_written = war);
        _shown = _session.Table;
        if (_warMap == null) { Callable.From(Rebuild).CallDeferred(); _onMap = war; return true; }
        if (!ReferenceEquals(war, _onMap)) { _onMap = war; if (!_warMap.TakesLevel(war)) { Callable.From(Rebuild).CallDeferred(); return true; } }
        _warMap.FriendsChanged();
        return true;
    }
}
