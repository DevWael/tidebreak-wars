using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// People on roofs, walls and decks: LifeView.Bases.cs has those who walk on the ground beside a building. They stand where the model has room for them, on land, on legs and on the water.
public sealed partial class LifeView
{
    /// <param name="From">On the model, in m.</param>
    /// <param name="To">He goes to and fro between both. The same place: he stands there and works.</param>
    /// <param name="Turn">Where he looks while he stands.</param>
    private readonly record struct Hand(LifeKind Kind, Vector3 From, Vector3 To, float Turn = 0, bool Welds = false);

    private static readonly Dictionary<string, Hand[]> Hands = new()
    {
        ["concord-navalyard"] = [new(LifeKind.Worker, new(-9, 2.6f, 4), new(-9, 2.6f, -5)), new(LifeKind.Worker, new(8.6f, 2.6f, 10), new(8.6f, 2.6f, 1)), new(LifeKind.Worker, new(-7, 2.8f, -6), new(4, 2.8f, -6)), new(LifeKind.Worker, new(-7.9f, 2.8f, 7.5f), new(-7.9f, 2.8f, 7.5f), 1.57f, true), new(LifeKind.Worker, new(7.9f, 2.8f, 4), new(7.9f, 2.8f, 4), -1.57f, true)],
        ["ironward-drydock"] = [new(LifeKind.Worker, new(-13.5f, 3, 8), new(-12.5f, 3, -3)), new(LifeKind.Worker, new(9, 3, 5), new(9, 3, -3)), new(LifeKind.Worker, new(-6, 3.2f, -3.5f), new(5, 3.2f, -3.5f)), new(LifeKind.Worker, new(-7, 3.2f, 6.6f), new(-7, 3.2f, 6.6f), 1.57f, true), new(LifeKind.Worker, new(7, 3.2f, 7), new(7, 3.2f, 7), -1.57f, true)],
        ["ironward-bastion"] = [new(LifeKind.Man, new(-5.3f, 7.3f, 9.5f), new(-1.5f, 7.3f, 9.5f))],
        ["concord-hq"] = [new(LifeKind.Pilot, new(8.6f, 0.6f, 10.4f), new(12, 0.6f, 10.4f)), new(LifeKind.Worker, new(8.1f, 5, -2), new(8.1f, 5, 4))],
        ["concord-barracks"] = [new(LifeKind.Man, new(-0.9f, 4.6f, 0.3f), new(3.7f, 4.6f, 0.3f))],
        ["ironward-hall"] = [new(LifeKind.Man, new(-8, 0.5f, 5.9f), new(-2.4f, 0.5f, 5.9f)), new(LifeKind.Man, new(8, 0.5f, 5.9f), new(2.4f, 0.5f, 5.9f))],
        ["concord-hangar"] = [new(LifeKind.Worker, new(3.4f, 0.4f, 11.2f), new(-6, 0.4f, 11.2f))],
        ["ironward-foundry"] = [new(LifeKind.Worker, new(-5.3f, 7.8f, 1.5f), new(-5.3f, 7.8f, 3.7f))],
        ["concord-goldworks"] = [new(LifeKind.Worker, new(5, 0.1f, 1), new(5, 0.1f, 7))],
        ["ironward-goldworks"] = [new(LifeKind.Worker, new(-9, 2.2f, 1.2f), new(-9, 2.2f, 2.8f))],
    };

    /// <summary>Who came with docs/bases-work.md: guards on walls, a crew around the great bomber, nurses.</summary>
    private static readonly Dictionary<string, Hand[]> More = new()
    {
        ["ironward-bastion"] = [new(LifeKind.Man, new(-4.2f, 7.3f, -9.6f), new(-2.2f, 7.3f, -9.6f)), new(LifeKind.Man, new(9.8f, 7.3f, 4.4f), new(9.8f, 7.3f, 2.2f)), new(LifeKind.Man, new(-9.8f, 7.3f, 2.2f), new(-9.8f, 7.3f, 4.4f)), new(LifeKind.Man, new(4.9f, 7.3f, 9.3f), new(1.6f, 7.3f, 9.3f))],
        ["concord-hq"] = [new(LifeKind.Worker, new(-4, 5, 7.6f), new(4, 5, 7.6f)), new(LifeKind.Man, new(1.6f, 0.8f, 11.6f), new(8.2f, 0.8f, 11.6f))],
        ["ironward-mast"] = [new(LifeKind.Man, new(3.8f, 24.7f, -1.4f), new(3.8f, 24.7f, 1.4f)), new(LifeKind.Man, new(-3.8f, 24.7f, 1.4f), new(-3.8f, 24.7f, -1.4f))],
        ["concord-airfield"] = [new(LifeKind.Worker, new(-6, 0.5f, 5.6f), new(6, 0.5f, 5.6f)), new(LifeKind.Worker, new(6.2f, 0.5f, 3), new(6.2f, 0.5f, -2.6f)), new(LifeKind.Pilot, new(-12, 0.5f, -6.3f), new(-3, 0.5f, -6.3f))],
        ["concord-hangar"] = [new(LifeKind.Worker, new(5.5f, 0.4f, 10.1f), new(8.5f, 0.4f, 10.1f))],
        ["ironward-foundry"] = [new(LifeKind.Worker, new(-6.9f, 0.6f, 9.6f), new(-1.9f, 0.6f, 9.9f)), new(LifeKind.Worker, new(6.5f, 0.6f, 9.8f), new(11.6f, 0.6f, 9.8f))],
        ["concord-oilworks"] = [new(LifeKind.Worker, new(2.6f, 0.4f, 2.6f), new(2.6f, 0.4f, -2)), new(LifeKind.Worker, new(-7, 0.4f, 0), new(-2, 0.4f, 0))],
        ["oil-rig"] = [new(LifeKind.Worker, new(2.4f, 5.3f, 0.8f), new(2.4f, 5.3f, -3.6f)), new(LifeKind.Worker, new(-3.6f, 5.3f, 1.4f), new(-3.6f, 5.3f, -3.4f))],
        ["field-hospital"] = [new(LifeKind.Cook, new(1.9f, 0.3f, 5.1f), new(5.9f, 0.3f, 1.8f)), new(LifeKind.Cook, new(-1.9f, 0.3f, 5.1f), new(-6.5f, 0.3f, 1)), new(LifeKind.Man, new(-3.4f, 0.3f, 4.6f), new(-4.6f, 0.3f, 4))],
        ["bomber-base"] = [new(LifeKind.Worker, new(-3.9f, 0.4f, 10.4f), new(-3.9f, 0.4f, -7)), new(LifeKind.Worker, new(3.9f, 0.4f, -7), new(3.9f, 0.4f, 10.4f)), new(LifeKind.Pilot, new(-5.8f, 0.4f, 12), new(6, 0.4f, 12)), new(LifeKind.Worker, new(-6.5f, 0.4f, 8), new(-6.5f, 0.4f, 3.4f)), new(LifeKind.Worker, new(11, 0.4f, -3), new(6.4f, 0.4f, -1))],
        ["missile-silo"] = [new(LifeKind.Worker, new(-5, 2.6f, -0.8f), new(-5, 2.6f, 1.4f)), new(LifeKind.Man, new(5, 2.6f, 1.2f), new(5, 2.6f, -1.2f))],
        ["casting-pit"] = [new(LifeKind.Worker, new(-10.6f, 0.5f, -2), new(-10.6f, 0.5f, 3)), new(LifeKind.Worker, new(10.6f, 0.5f, 3), new(10.6f, 0.5f, -2))],
        ["deep-cradle"] = [new(LifeKind.Worker, new(-4, 0.4f, 11.6f), new(4, 0.4f, 11.6f)), new(LifeKind.Worker, new(8.4f, 0.4f, -8.4f), new(3, 0.4f, -11.4f))],
    };

    /// <summary>Everybody who works on a building itself.</summary>
    private void Deck(UnitType type, bool works)
    {
        Hands.TryGetValue(type.Model, out Hand[]? hands);
        Hand[]? more = null;
        if (BuildingLife.Rich && _moment.Zoom < 260 && !(works && type.Role is (Role.Silo or Role.NationalWeapon))) // nobody stands on a lid that opens
             More.TryGetValue(type.Model, out more);
        if (hands == null && more == null) return;
        (Transform3D where, _) = _battle.Buildings.LastOf(_site.Slot);
        if (where.Basis.Determinant() == 0 || where.Origin.DistanceTo(_site.Place) > 20) return;
        int first = hands?.Length ?? 0, all_ = first + (more?.Length ?? 0);
        for (int n = 0; n < all_ && n < all_ * _site.Ease; n++)
        {
            Hand hand = n < first ? hands![n] : more![n - first];
            float far = hand.From.DistanceTo(hand.To), clock = Clock(n * 0.31f), pace = works ? 1.5f : 0.9f;
            Color dye = hand.Kind == LifeKind.Cook ? White : hand.Kind == LifeKind.Man ? Olive : _overall[(n + _site.Slot) % 4];
            if (far < 0.2f)
            {
                bool sparks = works && hand.Welds && Mathf.Sin(clock * 0.9f) > -0.4f;
                Vector3 at = where * hand.From;
                Put(hand.Kind, new Transform3D(new Basis(Vector3.Up, where.Basis.GetEuler().Y + hand.Turn).Scaled(Vector3.One * Tall), at), dye, sparks ? 0.35f : 0, clock * 2, 0, sparks ? 1.1f : 0.2f, sparks ? 0.05f : 0.2f);
                if (sparks) _effects.Seam(at + where.Basis * new Vector3(Mathf.Sin(hand.Turn), 0, Mathf.Cos(hand.Turn)) * 0.8f + Vector3.Up * 1.0f, _site.Delta);
            }
            else
            {
                float walk = far / pace, rest = works ? 2.5f : 6, all = 2 * (walk + rest), now = clock % all;
                bool back = now > walk + rest, moves = (back ? now - walk - rest : now) < walk;
                float gone = Math.Clamp((back ? now - walk - rest : now) / walk, 0, 1);
                Vector3 way = back ? hand.From - hand.To : hand.To - hand.From, at = (back ? hand.To : hand.From) + way * gone;
                Put(hand.Kind, new Transform3D(new Basis(Vector3.Up, where.Basis.GetEuler().Y + Mathf.Atan2(way.X, way.Z) + (moves ? 0 : 1.6f)).Scaled(Vector3.One * Tall), where * at), dye, 0, moves ? gone * far * 3.9f : clock, moves ? 0.46f : 0, moves ? 0 : 0.3f, moves ? 0 : 0.15f);
            }
            AtWork++;
        }
    }

    /// <summary>Six soldiers in two rows before their house, and the one who shouts at them. They march up and down in step while others are trained, else they stretch their arms, all together.</summary>
    private void Drill(Color dress, float z, bool marches)
    {
        const float length = 6, pace = 1.4f, rest = 1.2f, leg = length / pace + rest;
        float clock = Clock(0), now = clock % (2 * leg), gone = Math.Min(now % leg, length / pace) * pace;
        bool back = now > leg, moves = marches && now % leg < length / pace;
        float x = marches ? (back ? length / 2 - gone : gone - length / 2) - 2 : -2;
        float heading = marches ? back ? -Mathf.Pi / 2 : Mathf.Pi / 2 : Mathf.Pi, lift = marches ? 0 : 0.75f + 0.75f * Mathf.Sin(clock * 1.9f), bend = marches ? 0 : 0.14f * Math.Max(0, -Mathf.Sin(clock * 1.9f));
        // While all is calm the ground is looked at once for all of them.
        bool calm = _site.Ease >= 0.98f;
        if (calm && !(IsFree(Spot(x, z + 0.7f)) && IsFree(Spot(-2, z + 0.7f)))) return;
        var turn = new Basis(Vector3.Up, _moment.Now.Heading[_site.Slot] + heading).Scaled(Vector3.One * Tall);
        _drills = true;
        for (int n = 0; n < 6; n++)
            if (calm) { Put(LifeKind.Man, new Transform3D(turn, Spot(x + n % 3 * 1.35f - 1.35f, z + n / 3 * 1.4f)), dress, bend, moves ? gone * 3.9f : 0, moves ? 0.6f : 0, lift, 0); AtWork++; }
            else Post(LifeKind.Man, x + n % 3 * 1.35f - 1.35f, z + n / 3 * 1.4f, heading, dress, bend, moves ? gone * 3.9f : 0, moves ? 0.6f : 0, lift, 0);
        Post(LifeKind.Man, marches ? 2.6f : -2, marches ? z + 0.7f : z - 2, marches ? -Mathf.Pi / 2 : 0, Dress, 0, clock, 0, Mathf.Sin(clock * 0.7f) > 0.3f ? 0.9f : 0.1f, 0.15f);
        _drills = false;
    }

    private static readonly Color Dress = new("3f4a5c");

    /// <summary>Somebody walks along each side of a building, a step away from its wall, and looks after it. Slowly while it waits.</summary>
    /// <param name="wide">Half of its ground, in m, as in ShowBases.</param>
    private void Rounds(UnitType type, float wide, float deep, bool works)
    {
        if (_moment.Zoom > 170) return; // from the usual height nobody sees them, and in a large base they cost a tenth of the work of a picture
        if (type.Role is Role.Turret or Role.AntiAir or Role.Defence || Math.Min(wide, deep) < 3.5f) return;
        float far = deep * 1.6f, pace = works ? 1.5f : 0.9f, walk = far / pace, rest = works ? 2 : 4, all = 2 * (walk + rest);
        for (int side = -1; side <= 1; side += 2)
        {
            float now = Clock(0.4f + side * 0.27f) % all;
            bool back = now > walk + rest, moves = (back ? now - walk - rest : now) < walk;
            float gone = Math.Clamp((back ? now - walk - rest : now) / walk, 0, 1), z = (back ? 0.5f - gone : gone - 0.5f) * far;
            LifeKind kind = BuildingModels.IsBrick(type) && type.Role is Role.Command or Role.Barracks ? LifeKind.Man : LifeKind.Worker;
            // Whoever rests turns to the wall.
            Post(kind, side * (wide + 1), z, moves ? back ? Mathf.Pi : 0 : -side * Mathf.Pi / 2, kind == LifeKind.Man ? Olive : _overall[(_site.Slot + side + 1) % 4], 0, moves ? gone * far * 3.9f : now, moves ? 0.55f : 0, 0, moves ? 0 : 0.2f);
        }
    }
}
