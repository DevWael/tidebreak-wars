using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What soldiers do besides walking and shooting, for the eye alone: see UnitModels.Soldiers.cs.
public partial class Battle
{
    /// <summary>Tells the drawing what a squad does now. Before it is drawn.</summary>
    private bool HacksNow(int i) { foreach (HackView hack in Now.Hacks) if (hack.Hacker == i) return true; return false; }
    private bool CharmsNow(int i) { foreach (CharmView charm in Now.Charms) if (charm.By == i) return true; return false; }

    private void SayDeed(int i, UnitType type, Vector3 place, int target)
    {
        if (_cameFrom[i] is >= 0 and var ferry && Now.Alive[ferry]) _units.Hang(i, PlaceOf(ferry) + Vector3.Up * 0.4f);
        bool still = !Now.Moving[i];
        int work = still && type.Repairs ? Match.World.HandsOn(i) : -1;
        Deed deed = Now.Crosses[i] == Crossing.Leap ? Deed.Flies
            : Now.Swims[i] && !Now.OnIce[i] ? Deed.Swims
            : Now.Winner >= 0 && Now.Winner == Now.Team[i] && still && Cheers ? Deed.Cheers
            : target < 0 && still && Joy is { Left: > 0 } && Now.Team[i] == Side && !Now.Active[i] ? Deed.Cheers
            : type.ComesBack && still && Bows(i) ? Deed.Cheers
            : type.Repairs ? still && (Now.Active[i] || work >= 0 || Match.World.Order[i] == OrderKind.LayMines) ? Deed.Works : Deed.None
            : Now.Locked[i] || Now.Lies[i] && type.Still > 0 ? Deed.LiesLow
            : Now.Active[i] || type.Hacks > 0 && HacksNow(i) || type.Robs && Now.Robbery[i] > 0 || type.Charms > 0 && CharmsNow(i) ? Deed.Special
            : Deed.None;
        float rise = 0;
        if (target >= 0 && target < Now.Count && Now.Alive[target])
        {
            Vector3 to = Now.Place[target];
            rise = Mathf.Atan2(to.Y - place.Y, Math.Max(1, new Vector2(to.X - place.X, to.Z - place.Z).Length()));
        }
        if (deed == Deed.Flies) rise = Now.Crossed[i]; // how far he is on his leap: UnitModels.Leaps.cs
        _units.Say(i, deed, rise, deed == Deed.Works && work >= 0 ? Now.Place[work] : null);
    }

    private readonly int[] _cameFrom = new int[Snapshot.Capacity]; // the transport that a squad got out of

    /// <summary>Somebody gets out: from a ship he jumps, from a helicopter he slides down a rope.</summary>
    private void GetOut(Event happened)
    {
        _cameFrom[happened.Unit] = happened.Other;
        _units.GetOut(happened.Unit, onRopes: happened.Other >= 0 && Now.Alive[happened.Other] && Now.Kind[happened.Other] == Mover.Air && Match.World.Types[Now.Type[happened.Unit]].Crosses != Crossing.Leap);
    }

    /// <summary>The ropes of those who come down, and the sparks of those who work.</summary>
    private void DrawWork(int i, UnitType type, float delta)
    {
        if (_units.IsOnRopes(i)) foreach ((Vector3 top, Vector3 end) in _units.RopesOf(i, type)) _domes.Cable(top, end, 0.05f);
        if (type.Repairs && _zoom < 160 && _units.ToolOf(i, type) is { } tool) _effects.Spark(tool, delta);
    }
}
