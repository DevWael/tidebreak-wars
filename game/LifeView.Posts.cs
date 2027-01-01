using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Who works in a base has the body of a soldier (Posts.cs) and wears the colour of his side. Everybody else on the map stays one of the small people of LifeModels.
// What he does was always told by four numbers: how far he is in his step, how far he steps, how far he lifts his arms, and how far they work. Here they become a movement.
public sealed partial class LifeView
{
    private readonly Posts _posts;
    private Color _coat;      // of the base whose people are drawn now
    private bool _old, _drills;
    private int _hand;        // the number of the next one of them

    private Posts PostsFor(Battle battle, Landscape land)
    {
        // Only those who can come: a side of NATO and one of the Soviet Union have workers, gunners and guards of their own.
        bool[] has = new bool[2];
        foreach (PlayerSetup player in battle.Match.Setup.Players) has[Country.Find(player.Country)?.Index >= 5 ? 1 : 0] = true;
        var kinds = new List<CrewKind>();
        if (has[0]) kinds.AddRange([CrewKind.Worker, CrewKind.Gunner, CrewKind.Guard]);
        if (has[1]) kinds.AddRange([CrewKind.Smith, CrewKind.Kanonier, CrewKind.Conscript]);
        if (!has[0] && !has[1]) kinds.Add(CrewKind.Worker);
        kinds.Add(CrewKind.Medic);
        return new Posts(this, Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(740, 120, 680)), [.. kinds]);
    }

    private void BeginPosts()
    {
        _posts.Begin(_battle.Camera.GlobalPosition, _crowd.Points, _time);
    }

    /// <summary>From now on the people of this building or machine are drawn.</summary>
    private void Serves(int slot, int first = 0)
    {
        Snapshot now = _moment.Now;
        UnitType type = _battle.Match.World.Types[now.Type[slot]];
        (_coat, _hand) = (Paint.Of(now.Team[slot], now.Player[slot]), slot * 64 + first);
        _old = Posts.Under(type.IsBuilding && BuildingModels.IsBrick(type) ? CrewKind.Smith : CrewKind.Worker, _coat) == CrewKind.Smith;
    }

    private static bool HasBody(LifeKind kind) => kind is LifeKind.Worker or LifeKind.Man or LifeKind.Pilot or LifeKind.Cook;

    /// <summary>Who cannot stand there keeps his number: or all after him would have the one of somebody else, and begin their movement anew.</summary>
    private bool Missing(LifeKind kind) { if (HasBody(kind)) _hand++; return false; }

    private void Put(LifeKind kind, in Transform3D where, Color dye, float bend = 0, float phase = 0, float stride = 0, float lift = 0, float work = 0)
    {
        if (!HasBody(kind)) { _crowd.Put(kind, where, dye, bend, phase, stride, lift, work); return; }
        int key = _hand++;
        if (!_crowd.Sees(where.Origin, 2.4f)) return;
        // Whoever exercises, shouts at them or flies carries no rifle.
        CrewKind who = kind == LifeKind.Cook ? CrewKind.Medic : kind == LifeKind.Man && !_drills ? _old ? CrewKind.Conscript : CrewKind.Guard : kind == LifeKind.Worker ? _old ? CrewKind.Smith : CrewKind.Worker : _old ? CrewKind.Kanonier : CrewKind.Gunner;
        if (!_posts.Knows(who)) who = _posts.Knows(CrewKind.Worker) ? CrewKind.Worker : CrewKind.Smith; // nobody's
        float high = where.Basis.Y.Length() / Tall * 1.16f; // his model is higher than that of the small people
        string move;
        float part;
        if (stride > 0.05f)
        {
            move = stride > 0.6f ? "run" : lift > 1 && kind == LifeKind.Worker ? "carry" : "walk"; // no text
            part = phase / 3.9f / (Posts.Of(who, move).Stride * high);
        }
        else
        {
            float luck = Luck(key), now = _time + luck * 40;
            if (who is CrewKind.Guard or CrewKind.Conscript) move = Luck(key + (int)(now / 14)) switch { < 0.4f => "look", < 0.55f => "fiddle", _ => "idle" }; // no text
            else if (_drills && lift + bend > 0.0001f) (move, now) = ("stretch", _time); // all together // no text
            else if (lift > 2) move = "points"; // no text
            else if (lift > 1 && work < 0.1f) move = "weld"; // no text
            else if (lift > 0.75f && work > 0.15f) move = "hammers"; // no text
            else move = Luck(key + (int)(now / 15)) switch { < 0.22f => "rubs", < 0.45f => "points", _ => "stand" }; // no text
            part = now / Posts.Of(who, move).Seconds;
        }
        _posts.Put(who, key, where with { Basis = where.Basis.Orthonormalized() * Basis.FromScale(Vector3.One * high) }, move, part - MathF.Floor(part), _coat);
    }

    private static float Luck(int seed) { float s = Mathf.Sin(seed * 12.9898f) * 43758.547f; return s - MathF.Floor(s); }
}
