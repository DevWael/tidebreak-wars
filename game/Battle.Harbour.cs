using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The harbour as the screen shows it: a copy, because the rules work beside the drawing. Everybody knows all of it.</summary>
/// <param name="Next">The cell it moves to, or -1 while nothing is announced.</param>
/// <param name="MovesIn">Ticks until it moves.</param>
/// <param name="Held">How long each side has held it, in ticks.</param>
public sealed record HarbourView(int Cell, int Next, int MovesIn, int Holder, int Taker, float Taken, bool Contested, int[] Held)
{
    public static HarbourView? Of(Match match) => match.Harbour is not { } harbour ? null
        : new(harbour.Cell, harbour.NextCell, Math.Max(0, harbour.MovesAt - match.World.Tick), harbour.Holder, harbour.Taker, harbour.Taken / (float)Match.CaptureTime, harbour.Contested, [.. harbour.Held]);
}

// King of the harbour: the harbours on the ground, and the few things that are news. The rules are in Match.Harbour.cs.
public partial class Battle
{
    private const int NearlyKing = 9 * 60 * Tide.TicksPerSecond;
    private HarbourMark[] _harbours = [];

    /// <summary>For the self-test: what each harbour shows.</summary>
    public string[] HarbourStates => [.. _harbours.Select(h => h.State)];

    private void SetUpHarbour()
    {
        if (Match.Harbour is not { } harbour) return;
        ShaderMaterial buoys = Scenery.Paint("buoy");
        _harbours = [.. harbour.Places.Select(cell => new HarbourMark(Snapshot.OnGround(Map, cell), _terrain.Land, buoys))];
        foreach (HarbourMark mark in _harbours) AddChild(mark);
    }

    private void DrawHarbour(float level)
    {
        if (Now.Harbour is not { } harbour) return;
        for (int n = 0; n < _harbours.Length; n++)
        {
            int cell = Match.Harbour!.Places[n];
            bool counts = harbour.Cell == cell;
            _harbours[n].Show(harbour, counts, harbour.Next == cell, level, _clock);
            if (counts && harbour.Holder >= 0 && _finale is not { Raised: true }) _flags.Draw(Sides.NationsOf(harbour.Holder).FirstOrDefault(), _harbours[n].FlagPole, 1.5f);
        }
    }

    /// <summary>What is about the own side has a ring on the small map and a sound. The clocks at the top say the rest.</summary>
    private void ReactToHarbour(Event happened)
    {
        var place = new Vector3(happened.X / 1000f, 0, happened.Y / 1000f);
        switch (happened.Kind)
        {
            case EventKind.HarbourMoves:
                Announced?.Invoke(T("The harbour moves in 2 minutes"), Look.Gold);
                Alerts.Add(AlertKind.Harbour, place).Text = T("The harbour moves");
                _sounds.Play("alert");
                break;
            case EventKind.HarbourMoved:
                Alerts.Add(AlertKind.Harbour, place).Text = T("The new harbour");
                _sounds.Play("alert");
                break;
            case EventKind.HarbourTaken when !Watching && (happened.Other == Side || happened.Unit == Side):
                bool ours = happened.Other == Side;
                Alerts.Add(AlertKind.Harbour, place, side: happened.Other).Text = ours ? T("You hold the harbour") : T($"{Sides.Enemy(happened.Other)} took the harbour");
                _sounds.Play(ours ? "taken" : "lost");
                if (ours) _sounds.PlayAt("capture", place);
                _sounds.Excite(0.15f);
                break;
        }
    }

    /// <summary>Somebody needs only one more minute.</summary>
    private void TellHarbour()
    {
        if (Now.Harbour is not { } now || _before.Harbour is not { } before || Now.PlayerOut) return;
        for (int side = 0; side < now.Held.Length; side++)
            if (before.Held[side] < NearlyKing && now.Held[side] >= NearlyKing) _sounds.Voices.Announce(side == Side ? "winning" : "losing");
        // Enemies at the own harbour, when he looks somewhere else.
        if (!now.Contested || before.Contested || now.Holder != Side) return;
        Vector3 spot = GroundOf(now.Cell);
        if (OnScreen(spot) || Alerts.Has(AlertKind.Harbour, spot)) return;
        Alerts.Add(AlertKind.Harbour, spot, side: now.Taker).Text = T("Enemies at the harbour");
        _sounds.Play("alert");
    }
}
