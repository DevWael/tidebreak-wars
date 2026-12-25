using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Who leads the army of a country: the portrait, or as long as there is none, a dark plate with the flag and the three stars of a general.
/// </summary>
public sealed partial class CommanderFace(Nation nation) : Control
{
    /// <summary>Off where the flag already stands beside it: then the plate has a figure in its place.</summary>
    public bool WithFlag { get; init; } = true;

    private static readonly Dictionary<string, Texture2D?> _portraits = [];

    /// <summary>The portrait of a country's commander, or nothing when there is none yet.</summary>
    public static Texture2D? Portrait(Nation nation)
    {
        if (_portraits.TryGetValue(nation.Id, out Texture2D? ready)) return ready;
        string file = $"res://assets/commanders/{nation.Id}.webp";
        return _portraits[nation.Id] = ResourceLoader.Exists(file) ? GD.Load<Texture2D>(file) : null;
    }

    public override void _Ready() => (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);
    public override void _Draw() => Draw(this, nation, new Rect2(Vector2.Zero, Size), 1, WithFlag);

    /// <summary>Draws it into a box of any shape. What calls it should use TextureFilter LinearWithMipmaps, so that small flags stay smooth.</summary>
    /// <param name="strength">0 is nothing, 1 is all of it: for a card that comes and goes.</param>
    public static new void Draw(CanvasItem on, Nation nation, Rect2 box, float strength = 1, bool flag = true)
    {
        var see = new Color(1, 1, 1, strength);
        if (Portrait(nation) is { } portrait)
        {
            Vector2 size = portrait.GetSize(), part = box.Size / Math.Max(box.Size.X / size.X, box.Size.Y / size.Y);
            // A face is in the upper part, so most of what does not fit goes away below.
            on.DrawTextureRectRegion(portrait, box, new Rect2((size - part) * new Vector2(0.5f, 0.15f), part), see);
        }
        else
        {
            Color above = new Color("1b3d50") * see, below = new Color("06121a") * see;
            on.DrawPolygon([box.Position, new Vector2(box.End.X, box.Position.Y), box.End, new Vector2(box.Position.X, box.End.Y)], [above, above, below, below]);
            // The flag, or somebody who cannot be made out yet, over the stars, both together in the middle.
            float star = Math.Min(box.Size.X * 0.17f, box.Size.Y * 0.18f), gap = star * 0.45f;
            Vector2 cloth = flag ? nation.Flag.GetSize() : Vector2.One;
            cloth *= Math.Min(box.Size.X * 0.76f / cloth.X, box.Size.Y * 0.56f / cloth.Y);
            var place = new Rect2(box.GetCenter() - new Vector2(cloth.X, cloth.Y + gap + star) / 2, cloth);
            if (flag)
            {
                on.DrawRect(place.Grow(1), new Color(0, 0, 0, 0.5f * strength));
                on.DrawTextureRect(nation.Flag, place, false, see);
            }
            else Look.Icon(on, "person", place.GetCenter(), place.Size.Y, new Color(new Color("7fa3b5"), strength));
            for (int n = -1; n <= 1; n++) Look.Relief(on, "best", new Vector2(box.GetCenter().X + n * star * 1.25f, place.End.Y + gap + star / 2), star, new Color(Look.Brass, strength));
        }
        on.DrawRect(box.Grow(-0.75f), new Color(new Color("8c7440"), strength), false, 1.5f);
    }
}
