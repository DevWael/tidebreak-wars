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
        ["ironward-bastion"] = [new(LifeKind.Man, new(-6.3f, 7.3f, 5), new(-2.5f, 7.3f, 5)), new(LifeKind.Man, new(-13.9f, 0.6f, -8), new(-13.9f, 0.6f, 8)), new(LifeKind.Man, new(13.9f, 0.6f, 8), new(13.9f, 0.6f, -6))],
        ["concord-hq"] = [new(LifeKind.Pilot, new(8.6f, 0.6f, 10.4f), new(12, 0.6f, 10.4f)), new(LifeKind.Worker, new(8.1f, 5, -2), new(8.1f, 5, 4)), new(LifeKind.Worker, new(-10.1f, 0.6f, 8), new(-10.1f, 0.6f, -6)), new(LifeKind.Worker, new(11.9f, 0.6f, -8), new(11.9f, 0.6f, 5))],
        ["concord-barracks"] = [new(LifeKind.Man, new(-0.9f, 4.6f, 0.3f), new(3.7f, 4.6f, 0.3f))],
        ["ironward-hall"] = [new(LifeKind.Man, new(-8, 0.5f, 5.9f), new(-2.4f, 0.5f, 5.9f)), new(LifeKind.Man, new(8, 0.5f, 5.9f), new(2.4f, 0.5f, 5.9f)), new(LifeKind.Man, new(-8.5f, 0.5f, 3.5f), new(-8.5f, 0.5f, -5.5f)), new(LifeKind.Man, new(8.5f, 0.5f, -5.5f), new(8.5f, 0.5f, 2.5f))],
        ["concord-hangar"] = [new(LifeKind.Worker, new(3.4f, 0.4f, 11.2f), new(-6, 0.4f, 11.2f)), new(LifeKind.Worker, new(-7.4f, 0.4f, -9), new(-7.4f, 0.4f, 4)), new(LifeKind.Worker, new(8.4f, 0.4f, 8), new(8.4f, 0.4f, -4))],
        ["ironward-foundry"] = [new(LifeKind.Worker, new(-5.3f, 7.8f, 1.5f), new(-5.3f, 7.8f, 3.7f)), new(LifeKind.Worker, new(-13.9f, 0.6f, -8), new(-13.9f, 0.6f, 8)), new(LifeKind.Worker, new(8, 0.6f, -9.9f), new(-6, 0.6f, -9.9f))],
        ["concord-goldworks"] = [new(LifeKind.Worker, new(5, 0.1f, 1), new(5, 0.1f, 7)), new(LifeKind.Worker, new(-10, 0.4f, -2), new(-10, 0.4f, 7.5f)), new(LifeKind.Worker, new(10.4f, 0.4f, -7), new(10.4f, 0.4f, 0))],
        ["ironward-goldworks"] = [new(LifeKind.Worker, new(-9, 2.2f, 1.2f), new(-9, 2.2f, 2.8f)), new(LifeKind.Worker, new(8, 0.5f, -7.9f), new(-6, 0.5f, -7.9f)), new(LifeKind.Worker, new(11.3f, 0.5f, -4.8f), new(11.3f, 0.5f, 0.3f))],
        ["concord-power"] = [new(LifeKind.Worker, new(-3.9f, 0.4f, -2), new(-3.9f, 0.4f, 1)), new(LifeKind.Worker, new(3.5f, 0.4f, 3.4f), new(-1, 0.4f, 3.4f))],
        ["concord-radar"] = [new(LifeKind.Worker, new(-2, 0.4f, -3.4f), new(-2, 0.4f, 3.2f))],
        ["concord-airfield"] = [new(LifeKind.Worker, new(-14, 0.5f, 4.9f), new(-4, 0.5f, 4.9f)), new(LifeKind.Worker, new(19.4f, 0.5f, -5), new(19.4f, 0.5f, 5))],
        ["concord-oilworks"] = [new(LifeKind.Worker, new(8.4f, 0.4f, -2), new(8.4f, 0.4f, 0.8f)), new(LifeKind.Worker, new(-5, 0.4f, -6.4f), new(1.5f, 0.4f, -6.4f))],
        ["ironward-furnace"] = [new(LifeKind.Worker, new(-6.5f, 0.5f, -5), new(-6.5f, 0.5f, 2.2f)), new(LifeKind.Worker, new(6.5f, 0.5f, 1.2f), new(6.5f, 0.5f, -5))],
        ["ironward-techworks"] = [new(LifeKind.Worker, new(-8.3f, 0.5f, -5), new(-8.3f, 0.5f, 5)), new(LifeKind.Worker, new(6.9f, 0.5f, 5.5f), new(6.9f, 0.5f, -5.5f))],
        ["ironward-oilworks"] = [new(LifeKind.Worker, new(7.1f, 0.5f, 5), new(7.1f, 0.5f, -6)), new(LifeKind.Worker, new(-9.3f, 0.5f, -5.2f), new(-9.3f, 0.5f, 1.8f))],
        ["ironward-mast"] = [new(LifeKind.Worker, new(8.4f, 0.6f, -6), new(8.4f, 0.6f, 6))],
    };

    /// <summary>Everybody who works on a building itself.</summary>
    private void Deck(UnitType type, bool works)
    {
        if (!Hands.TryGetValue(type.Model, out Hand[]? hands)) return;
        (Transform3D where, _) = _battle.Buildings.LastOf(_site.Slot);
        if (where.Basis.Determinant() == 0 || where.Origin.DistanceTo(_site.Place) > 20) return;
        for (int n = 0; n < hands.Length && n < hands.Length * _site.Ease; n++)
        {
            Hand hand = hands[n];
            float far = hand.From.DistanceTo(hand.To), clock = Clock(n * 0.31f), pace = works ? 1.5f : 0.9f;
            Color dye = hand.Kind == LifeKind.Man ? Olive : _overall[(n + _site.Slot) % 4];
            if (far < 0.2f)
            {
                bool sparks = works && hand.Welds && Mathf.Sin(clock * 0.9f) > -0.4f;
                Vector3 at = where * hand.From;
                _crowd.Put(hand.Kind, new Transform3D(new Basis(Vector3.Up, where.Basis.GetEuler().Y + hand.Turn).Scaled(Vector3.One * Tall), at), dye, sparks ? 0.35f : 0, clock * 2, 0, sparks ? 1.1f : 0.2f, sparks ? 0.05f : 0.2f);
                if (sparks) _effects.Seam(at + where.Basis * new Vector3(Mathf.Sin(hand.Turn), 0, Mathf.Cos(hand.Turn)) * 0.8f + Vector3.Up * 1.0f, _site.Delta);
            }
            else
            {
                float walk = far / pace, rest = works ? 2.5f : 6, all = 2 * (walk + rest), now = clock % all;
                bool back = now > walk + rest, moves = (back ? now - walk - rest : now) < walk;
                float gone = Math.Clamp((back ? now - walk - rest : now) / walk, 0, 1);
                Vector3 way = back ? hand.From - hand.To : hand.To - hand.From, at = (back ? hand.To : hand.From) + way * gone;
                _crowd.Put(hand.Kind, new Transform3D(new Basis(Vector3.Up, where.Basis.GetEuler().Y + Mathf.Atan2(way.X, way.Z) + (moves ? 0 : 1.6f)).Scaled(Vector3.One * Tall), where * at), dye, 0, moves ? gone * far * 3.9f : clock, moves ? 0.46f : 0, moves ? 0 : 0.3f, moves ? 0 : 0.15f);
            }
            AtWork++;
        }
    }
}
