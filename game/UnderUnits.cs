using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The soft dark ground under machines and soldiers, and the pale water around hulls: under_unit.gdshader. The rules know nothing of it.
/// From the usual height a hull in the colour of the ground was hard to find, and this is what parts the two everywhere: docs/clear-two.md.
/// </summary>
public sealed partial class UnderUnits : Node3D
{
    private readonly Throng _land, _sea;

    public UnderUnits(Landscape? land)
    {
        Aabb field = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(740, 180, 676));
        _land = Of(false, -2); // below smoke, rings and foam
        _sea = Of(true, 1);

        Throng Of(bool sea, int order)
        {
            var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://under_unit.gdshader"), RenderPriority = order };
            paint.SetShaderParameter("sea", sea);
            if (sea) paint.SetShaderParameter("sea_foam", GD.Load<Texture2D>("res://assets/terrain/sea_foam.webp"));
            return Throng.Under(this, new PlaneMesh { Size = Vector2.One }, paint, field, GeometryInstance3D.ShadowCastingSetting.Off);
        }
    }

    public void Begin() { _land.Begin(); _sea.Begin(); }

    /// <param name="wide">Half the width of the body, in m.</param>
    /// <param name="half">Half its length.</param>
    /// <param name="reach">How far it goes beyond the body.</param>
    /// <param name="who">The number of the unit, by which it is known in the next picture.</param>
    public void Put(int who, bool sea, Vector3 place, in Basis turn, float wide, float half, float reach, float strong) =>
        _all.Add(new Piece(who, sea, place, turn * Basis.FromScale(new Vector3(2 * (wide + reach), 1, 2 * (half + reach))), new Color(wide, half, reach, strong), (wide + half) / 2 + reach));

    private readonly record struct Piece(int Who, bool Sea, Vector3 Place, Basis Turn, Color Body, float Round);
    private readonly List<Piece> _all = [];
    private const float Square = 12;     // m
    private const int Squares = 1024;    // places for squares of the ground. Two far from each other may share one
    private readonly int[] _first = new int[Squares];
    private int[] _next = new int[256];
    private float[] _over = [];          // how much lies over each unit's piece. Asked anew every eighth picture, each unit in its turn
    private int _pictures;

    private static int SquareOf(int x, int z) => (x * 73 + z * 419) & (Squares - 1);

    /// <summary>Where many stand close together their shades would add up to one black patch. So each gives as much less as others lie over it, and together they are about as dark as one.</summary>
    public void End()
    {
        Span<Piece> all = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_all);
        if (_next.Length < all.Length) _next = new int[all.Length * 2];
        Array.Fill(_first, -1);
        _pictures++;
        foreach (ref readonly Piece one in all)
            if (one.Who >= _over.Length)
            {
                int known = _over.Length;
                Array.Resize(ref _over, one.Who + 256);
                Array.Fill(_over, -1, known, _over.Length - known);
            }
        for (int n = 0; n < all.Length; n++)
        {
            int at = SquareOf(Mathf.FloorToInt(all[n].Place.X / Square), Mathf.FloorToInt(all[n].Place.Z / Square));
            (_next[n], _first[at]) = (_first[at], n);
        }
        for (int n = 0; n < all.Length; n++)
        {
            ref Piece one = ref all[n];
            if (_over[one.Who] >= 0 && (one.Who + _pictures & 7) != 0)
            {
                Lay(one, _over[one.Who]);
                continue;
            }
            float over = 0;
            int x = Mathf.FloorToInt(one.Place.X / Square), z = Mathf.FloorToInt(one.Place.Z / Square);
            for (int k = 0; k < 9; k++)
                for (int m = _first[SquareOf(x + k % 3 - 1, z + k / 3 - 1)]; m >= 0; m = _next[m])
                {
                    if (m == n || all[m].Sea != one.Sea) continue;
                    float off = one.Place.X - all[m].Place.X, down = one.Place.Z - all[m].Place.Z, both = Math.Min(one.Round + all[m].Round, Square), far = off * off + down * down;
                    if (far < both * both) over += (1 - MathF.Sqrt(far) / both) * all[m].Body.A;
                }
            Lay(one, _over[one.Who] = over);
        }
        _all.Clear();
        _land.End();
        _sea.End();

        void Lay(in Piece one, float over) => (one.Sea ? _sea : _land).Put(new Transform3D(one.Turn, one.Place), default, one.Body with { A = one.Body.A / (1 + 1.3f * over) });
    }
}

public partial class Battle
{
    private UnderUnits _under = null!;

    /// <summary>Who stands on the land darkens it, and who swims or wades deep makes the water pale. Not in the air, and not under the sea.</summary>
    private void Parts(int i, UnitType type, Vector3 place, float heading, in Basis turn, float level)
    {
        float ground = _terrain.Land.HeightAt(place.X, place.Z), half = UnitModels.LengthOf(type) * 0.5f, deep = level - ground;
        bool foot = Now.Kind[i] == Mover.Foot;
        if (deep > 0.5f)
        {
            if (place.Y > level + 1.5f || Now.Depths[i] == Depth.Under || type.IsSnare || Now.OnIce[i]) return;
            (float wide, float along) = foot ? (half * 0.3f, half * 0.3f) : Now.Kind[i] == Mover.Ship ? (_sailing.HullOf(type).Wide * 0.7f, half * 0.75f) : (half * 0.42f, half * 0.8f);
            // Of a machine that is under, one sees the hull through the water, as that of a submarine, and little foam lies over it.
            bool under = !foot && Now.Kind[i] != Mover.Ship && type.Figures <= 1 && level - place.Y > UnitModels.HeightOf(type) * 0.35f && UnitModels.Has(type.Model);
            if (under) _sailing.Below(i, type, _units.PoseOf(i), level, Paint.Of(Now.Team[i], Now.Player[i]) with { A = 1 });
            _under.Put(i, true, new Vector3(place.X, level + 0.06f, place.Z), new Basis(Vector3.Up, heading), wide, along, foot ? 2.2f : 1.8f + half * 0.35f, foot ? 0.5f : under ? 0.30f : 0.75f);
        }
        else if (place.Y > ground + 2.5f) return;
        else if (foot) _under.Put(i, false, place, turn, half * 0.3f, half * 0.3f, 2.3f, 0.44f);
        else _under.Put(i, false, place, turn, half * 0.42f, half * 0.85f, 1.4f + half * 0.50f, 0.80f);
    }
}
