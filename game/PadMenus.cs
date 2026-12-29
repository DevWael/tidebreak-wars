using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The way of the cross through a menu. It looks at what is on the screen, so a new screen needs nothing of its own: whatever a
/// click would reach is a place to go to, and right is always what stands at the right, also in Arabic.
/// </summary>
public static class PadMenus
{
    /// <summary>A row of buttons that turn the pages of a screen gets this note, for the shoulder buttons.</summary>
    public const string Tabs = "pages";
    /// <summary>The one thing to do on a screen gets this note. The way begins there.</summary>
    public const string Main = "main";
    /// <summary>What is chosen in an open list. The way begins there.</summary>
    public const string Now = "now";

    public readonly record struct Place(Control On, Rect2 Box, ScrollContainer? List);

    // Everything that can be hit, in the order in which it is drawn. Clip: what of it can be seen.
    private readonly record struct Layer(Control On, Rect2 Box, Rect2 Clip, int Height);

    private static List<Layer> Layers(Viewport screen)
    {
        var found = new List<Layer>();
        Visit(screen, screen.GetVisibleRect(), 0);
        return [.. found.OrderBy(l => l.Height)]; // stable: within one height the later ones lie on top

        void Visit(Node node, Rect2 clip, int height)
        {
            foreach (Node child in node.GetChildren())
            {
                if (child.IsQueuedForDeletion() || child is PadHand or Node3D && child is not Battle) continue;
                if (child is CanvasLayer layer) { if (layer.Visible) Visit(child, screen.GetVisibleRect(), layer.Layer); continue; }
                if (child is not Control part) { Visit(child, clip, height); continue; }
                if (!part.Visible) continue;
                if (part.MouseFilter != Control.MouseFilterEnum.Ignore) found.Add(new Layer(part, part.GetGlobalRect(), clip, height));
                Visit(part, part is ScrollContainer || part.ClipContents ? clip.Intersection(part.GetGlobalRect()) : clip, height);
            }
        }
    }

    // A field for a name is none: a controller has no letters, and the name in it is a good one already.
    private static bool IsPlace(Control part) => part switch { BaseButton button => !button.Disabled, Slider slider => slider.Editable, _ => false };

    private static ScrollContainer? ListOf(Control part)
    {
        for (Node? node = part.GetParent(); node != null; node = node.GetParent()) if (node is ScrollContainer list) return list;
        return null;
    }

    /// <summary>Everything a click could reach now. What a list hides below its edge belongs to it.</summary>
    public static List<Place> Find(Viewport screen)
    {
        List<Layer> layers = Layers(screen);
        var places = new List<Place>();
        foreach ((Control part, Rect2 box, Rect2 clip, _) in layers)
        {
            if (!IsPlace(part)) continue;
            ScrollContainer? list = ListOf(part);
            Control asked = clip.HasPoint(box.GetCenter()) ? part : list ?? part;
            Vector2 at = asked.GetGlobalRect().GetCenter();
            if (asked == part && !clip.HasPoint(at)) continue;
            int top = layers.FindLastIndex(l => l.Clip.HasPoint(at) && l.Box.HasPoint(at));
            if (top < 0 || layers[top].On is var over && over != asked && !asked.IsAncestorOf(over) && !(asked is ScrollContainer && over.IsAncestorOf(asked))) continue;
            places.Add(new Place(part, box, list));
        }
        return places;
    }

    /// <summary>What stands under a point.</summary>
    public static Place? Under(List<Place> places, Vector2 at) => places.FindLast(p => p.Box.HasPoint(at)) is { On: not null } found ? found : null;

    /// <summary>What stands closest to a point.</summary>
    public static Place? Near(List<Place> places, Vector2 at) => places.Count == 0 ? null : places.MinBy(p => at.DistanceTo(at.Clamp(p.Box.Position, p.Box.End)));

    /// <summary>The number of things that lie over the whole screen: a window over a menu is one more.</summary>
    public static int Depth(Viewport screen)
    {
        Vector2 all = screen.GetVisibleRect().Size * 0.98f;
        return Layers(screen).Count(l => l.On.MouseFilter == Control.MouseFilterEnum.Stop && l.Box.Size.X >= all.X && l.Box.Size.Y >= all.Y);
    }

    /// <summary>Where a person looks first: the main button, or the first one of the page.</summary>
    public static Place? First(List<Place> places) => places.Count == 0 ? null
        : places.FirstOrDefault(p => p.On.HasMeta(Now)) is { On: not null } now ? now
        : places.FirstOrDefault(p => p.On.HasMeta(Main)) is { On: not null } main ? main
        : places.FirstOrDefault(p => p.On.GetParent()?.HasMeta(Tabs) != true) is { On: not null } first ? first : places[0];

    /// <summary>The next one from a place: straight on goes before near.</summary>
    public static Place? Next(List<Place> places, Rect2 from, Control? not, Vector2I way)
    {
        Place? best = null;
        float least = float.MaxValue;
        bool across = way.X != 0;
        foreach (Place place in places)
        {
            if (place.On == not) continue;
            Rect2 box = place.Box;
            Vector2 move = box.GetCenter() - from.GetCenter();
            float centre = across ? move.X * way.X : move.Y * way.Y;
            // How far it is from edge to edge, and how far beside the way.
            float ahead = across ? way.X > 0 ? box.Position.X - from.End.X : from.Position.X - box.End.X : way.Y > 0 ? box.Position.Y - from.End.Y : from.Position.Y - box.End.Y;
            if (centre < 1 || ahead < -Math.Min(across ? box.Size.X : box.Size.Y, across ? from.Size.X : from.Size.Y) / 2) continue;
            float beside = across ? Gap(box.Position.Y, box.End.Y, from.Position.Y, from.End.Y) : Gap(box.Position.X, box.End.X, from.Position.X, from.End.X);
            float off = Math.Abs(across ? move.Y : move.X);
            // From left to right only within about one line; up and down also to what stands a little aside.
            float far = Math.Max(0, ahead) + beside * (across ? 5 : 2) + off * 0.15f;
            if (far >= least) continue;
            (best, least) = (place, far);
        }
        return best;

        static float Gap(float a, float b, float c, float d) => Math.Max(0, Math.Max(a - d, c - b));
    }

    /// <summary>The next page of a screen that has some, or null.</summary>
    public static Control? Page(List<Place> places, int step)
    {
        Button[] row = [.. places.Select(p => p.On).OfType<Button>().Where(b => b.GetParent().HasMeta(Tabs) && b.ToggleMode).OrderBy(b => b.GlobalPosition.X)];
        int now = Array.FindIndex(row, b => b.ButtonPressed);
        return row.Length < 2 || now < 0 ? null : row[(now + step + row.Length) % row.Length];
    }
}
