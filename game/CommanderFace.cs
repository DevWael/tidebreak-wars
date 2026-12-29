using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Who leads the army of a country: the portrait, or as long as there is none, a dark plate with the flag and the three stars of a general.
/// </summary>
public sealed partial class CommanderFace(Nation nation) : Control
{
    /// <summary>Off where the flag already stands beside it: then the plate has a figure in its place.</summary>
    public bool WithFlag { get; init; } = true;

    /// <summary>How he looks. It can change while it is on the screen.</summary>
    public FaceLook Look { get; set; }

    /// <summary>The portrait of a country's commander, or nothing when there is none yet.</summary>
    public static Texture2D? Portrait(Nation nation) => FaceArt.Of(nation.Id)?.Whole;

    public override void _Ready() => (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);
    public override void _Draw() => Draw(this, nation, new Rect2(Vector2.Zero, Size), 1, WithFlag, look: Look);
    public override void _Process(double delta) => QueueRedraw(); // he breathes

    /// <summary>Draws it into a box of any shape. What calls it should use TextureFilter LinearWithMipmaps, so that small flags stay smooth.</summary>
    /// <param name="who">His id, for people without a country.</param>
    /// <param name="strength">0 is nothing, 1 is all of it: for a card that comes and goes.</param>
    public static new void Draw(CanvasItem on, Nation? nation, Rect2 box, float strength = 1, bool flag = true, bool young = false, FaceLook look = default, bool light = false, string? who = null)
    {
        if (Machines.IsPerson(who) && FaceArt.Of(who!) is { } person)
        {
            person.Draw(on, box, strength, look);
            on.DrawRect(box.Grow(-0.75f), new Color(new Color("8c7440"), strength), false, 1.5f);
            return;
        }
        if (light) { LightFace.Draw(on, box, strength); return; }
        var see = new Color(1, 1, 1, strength);
        if (nation == null) DrawMachine(on, box, strength, young, look);
        else if (FaceArt.Of(nation.Id) is { } art) art.Draw(on, box, strength, look);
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
                Game.Look.Unmirrored(on, nation.Flag, place, see);
            }
            else Game.Look.Icon(on, "person", place.GetCenter(), place.Size.Y, new Color(new Color("7fa3b5"), strength));
            for (int n = -1; n <= 1; n++) Game.Look.Relief(on, "best", new Vector2(box.GetCenter().X + n * star * 1.25f, place.End.Y + gap + star / 2), star, new Color(Game.Look.Brass, strength));
        }
        on.DrawRect(box.Grow(-0.75f), new Color(new Color("8c7440"), strength), false, 1.5f);
    }

    /// <summary>Station Nine: an old round screen with one line that never rests, and the number under it. Station Ten is the same model, new: it glows, looks about, and its line runs the wrong way and too fast.</summary>
    private static void DrawMachine(CanvasItem on, Rect2 box, float strength, bool young, FaceLook look)
    {
        FaceArt? art = FaceArt.Of(young ? "ten" : "nine"); // no text
        float clock = Time.GetTicksMsec() / 1000f, reach = Math.Min(box.Size.X, box.Size.Y * 0.72f) * 0.42f;
        var middle = new Vector2(box.GetCenter().X, box.Position.Y + reach + box.Size.Y * 0.09f);
        Color above = new("33413c", strength), below = new("141c1a", strength), glow = new(young ? "7ff0c8" : "f3c64b", strength);
        if (art != null)
        {
            // Its body is a picture, and only its screen lives.
            art.Draw(on, box, strength, default);
            (middle, reach) = art.ScreenIn(box);
            middle = Game.Look.Seen(new Rect2(middle, Vector2.Zero)).Position; // the picture is never mirrored, and so its screen is not
            if (Game.Look.Turned(on)) on.DrawSetTransformMatrix(Transform2D.Identity);
            on.DrawCircle(middle, reach * 0.97f, new Color(glow, 0.07f * strength), true, -1, true);
        }
        else
        {
            on.DrawPolygon([box.Position, new Vector2(box.End.X, box.Position.Y), box.End, new Vector2(box.Position.X, box.End.Y)], [above, above, below, below]);
            on.DrawCircle(middle, reach * 1.14f, new Color("0b100f", strength), true, -1, true);
            on.DrawCircle(middle, reach, new Color(young ? "08302a" : "2a2408", strength), true, -1, true);
            on.DrawArc(middle, reach * 1.08f, 0, Mathf.Tau, 40, new Color("8c7440", strength), 2, true);
        }
        for (int ring = 1; ring < 3; ring++) on.DrawArc(middle, reach * ring / 3, 0, Mathf.Tau, 32, new Color(glow, 0.22f * strength), 1, true);
        for (int n = 0; n < 9; n++) on.DrawLine(middle, middle + Vector2.FromAngle(young ? n * 0.09f - clock * 3.4f : clock * 1.6f - n * 0.09f) * reach * 0.96f, new Color(glow, (0.75f - n * 0.08f) * strength), 2, true);
        if (young)
        {
            // Two eyes that look from side to side and blink now and then.
            float shut = clock % 3.7f < 0.14f ? 0.12f : look.Mood == FaceMood.Beaten ? 0.62f : 1, shift = Mathf.Sin(clock * 0.9f) * Mathf.Sin(clock * 0.37f) * reach * 0.16f;
            foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            {
                if (look.Mood == FaceMood.Content && shut > 0.5f) { on.DrawArc(middle + new Vector2(side * reach * 0.34f + shift, 0), reach * 0.19f, Mathf.Pi + 0.25f, Mathf.Tau - 0.25f, 14, glow, Math.Max(2, reach * 0.09f), true); continue; } // eyes that laugh
                Vector2 eye = middle + new Vector2(side * reach * 0.34f + shift, -reach * 0.08f);
                on.DrawColoredPolygon([.. Enumerable.Range(0, 20).Select(n => eye + Vector2.FromAngle(n * Mathf.Tau / 20) * reach * 0.17f * new Vector2(1, shut))], glow);
            }
            float say = look.Talks ? 0.10f * Mathf.Abs(Mathf.Sin(clock * 13)) : 0;
            if (look.Mood == FaceMood.Beaten) on.DrawArc(middle + new Vector2(shift, reach * 0.62f), reach * 0.24f, Mathf.Pi + 0.6f, Mathf.Tau - 0.6f, 14, glow, Math.Max(2, reach * 0.07f), true);
            else on.DrawArc(middle + new Vector2(shift, reach * 0.12f), reach * 0.34f, 0.5f, Mathf.Pi - 0.5f, 16, glow, Math.Max(2, reach * (0.07f + say)), true);
        }
        else on.DrawCircle(middle, reach * 0.09f, glow, true, -1, true);
        if (art != null) { Game.Look.Again(on); on.DrawRect(box.Grow(-0.75f), new Color(new Color("8c7440"), strength), false, 1.5f); return; }
        int size = (int)Math.Max(12, box.Size.Y * 0.2f);
        Game.Look.Plain(on, new Vector2(middle.X, box.End.Y - box.Size.Y * 0.05f), young ? "10" : "9", size, glow, HorizontalAlignment.Center, Game.Look.Title); // no text
    }
}
