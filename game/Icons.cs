using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Small flat pictures for the screen, drawn as shapes so that they stay sharp at every size. They are white; the one who draws them picks the colour.</summary>
public static class Icons
{
    private const string Line = "fill='none' stroke='#fff' stroke-width='2.2' stroke-linecap='round' stroke-linejoin='round'";

    // Each one is the inside of an SVG picture of 24 x 24.
    private static readonly Dictionary<string, string> Shapes = new()
    {
        ["tank"] = "<path fill='#fff' d='M2 14.5h18.5l1.5 2-2.6 3.5H4.6L2 16.5zM5.5 13.3l1.6-4.1h7l1.2 1.2H23v1.7h-7.2l.3 1.2z'/>",
        ["hover"] = "<path fill='#fff' d='M1.5 16.5c0-1.6 1-2.6 2.6-2.6h2.2V7.6h3v2h4.4l2.6 4.3h3.4c1.8 0 2.8 1 2.8 2.6l-2 3H3.5z'/>",
        ["ship"] = "<path fill='#fff' d='M1 14.6h22L20 20H4.2zM6.6 13.4V10h3V6.4h1.6V3h1.4v3.4H14V10h3.6v3.4z'/>",
        ["move"] = $"<path {Line} d='M12 3v18M12 21l-5-5M12 21l5-5'/>",
        ["attack"] = $"<circle {Line} cx='12' cy='12' r='7'/><path {Line} d='M12 1.6v6M12 16.4v6M1.6 12h6M16.4 12h6'/>",
        ["fight"] = $"<path {Line} d='M4 5l8 7-8 7M12 5l8 7-8 7'/>",
        ["reverse"] = $"<path {Line} d='M20 18v-5c0-3-2-5-5-5H4M4 8l5-5M4 8l5 5'/>",
        ["home"] = $"<path {Line} d='M3 12l9-8 9 8M6 10v10h12V10'/>",
        ["scatter"] = $"<path {Line} d='M9 9L3 3M3 3v5M3 3h5M15 9l6-6M21 3v5M21 3h-5M9 15l-6 6M3 21v-5M3 21h5M15 15l6 6M21 21v-5M21 21h-5'/>",
        ["ability"] = "<path fill='#fff' d='M13.6 1.5L4.5 13.6h6L9 22.5l10-13h-6.4z'/>",
        ["stop"] = "<path fill='#fff' d='M8 2.5h8L21.5 8v8L16 21.5H8L2.5 16V8z'/>",
        ["wave"] = $"<path {Line} d='M2 8.5c2-2.6 4.6-2.6 6.6 0s4.6 2.6 6.6 0 4.6-2.6 6.8 0M2 15.5c2-2.6 4.6-2.6 6.6 0s4.6 2.6 6.6 0 4.6-2.6 6.8 0'/>",
        ["anchor"] = $"<circle {Line} cx='12' cy='5' r='2.4'/><path {Line} d='M12 7.4V21M7.5 11h9M3.5 14c.6 4.4 4 7 8.5 7s7.9-2.6 8.5-7'/>",
        ["wait"] = $"<path {Line} d='M6 2.5h12M6 21.5h12M7.5 2.5v4L12 12l4.5-5.5v-4M7.5 21.5v-4L12 12l4.5 5.5v4'/>",
        ["vent"] = "<path fill='#fff' d='M12 1.5c1 4 6 6.5 6 12a6 6 0 0 1-12 0c0-2.6 1.4-4 2.6-5.6.3 1.7 1 2.6 2 3.1C10 7.5 10.5 4 12 1.5z'/>",
        ["warning"] = $"<path {Line} d='M12 3l9.5 17h-19zM12 9.5v5M12 17.3v.2'/>",
        ["lost"] = $"<path {Line} d='M5 5l14 14M19 5L5 19'/>",
        ["arrive"] = $"<path {Line} d='M12 4v16M4 12h16'/>",
        ["pause"] = "<path fill='#fff' d='M5.5 3.5h4.5v17H5.5zM14 3.5h4.5v17H14z'/>",
        ["play"] = "<path fill='#fff' d='M6 3l14.5 9L6 21z'/>",
        ["slower"] = "<path fill='#fff' d='M11.5 4v16L2 12zM21.5 4v16L12 12z'/>",
        ["faster"] = "<path fill='#fff' d='M12.5 4v16L22 12zM2.5 4v16L12 12z'/>",
        ["menu"] = $"<path {Line} d='M4 6.5h16M4 12h16M4 17.5h16'/>",
        ["blocked"] = $"<circle {Line} cx='12' cy='12' r='9'/><path {Line} d='M5.8 5.8l12.4 12.4'/>",
        ["shield"] = $"<path {Line} d='M12 2.5l8 3v6c0 5-3.3 8.3-8 10-4.7-1.7-8-5-8-10v-6z'/>",
        ["chase"] = $"<path {Line} d='M4 20L20 4M20 4h-7M20 4v7M4 13v7h7'/>",
        ["silent"] = $"<circle {Line} cx='12' cy='12' r='7'/><path {Line} d='M3.5 20.5l17-17'/>",
        ["base"] = $"<path {Line} d='M3 21V11l6 3.5V11l6 3.5V4h5v17zM7 18h2M12 18h2'/>",
        ["person"] = "<path fill='#fff' d='M12 2.5a3.6 3.6 0 1 1 0 7.2 3.6 3.6 0 0 1 0-7.2zM5 21.5v-5c0-3.5 3-5.3 7-5.3s7 1.8 7 5.3v5z'/>",
        ["plane"] = "<path fill='#fff' d='M12 1.5l1.7 7.5 8.8 5v2.2l-8.6-2.4-.6 5 2.7 2v1.5L12 21.3l-4 1v-1.5l2.7-2-.6-5-8.6 2.4V14l8.8-5z'/>",
        ["repair"] = $"<path {Line} d='M20.5 6.5a5 5 0 0 1-6.7 6L7 19.3a2 2 0 0 1-2.8-2.8L11 9.7a5 5 0 0 1 6-6.7l-3 3 .6 2.9 2.9.6z'/>",
        ["sell"] = $"<circle {Line} cx='12' cy='12' r='9.5'/><path {Line} d='M12 5.5v13M15.3 8.7c-.8-1-1.9-1.3-3.3-1.3-1.9 0-3.2.9-3.2 2.3 0 3.2 6.6 1.5 6.6 4.7 0 1.5-1.4 2.3-3.3 2.3-1.6 0-2.8-.5-3.6-1.6'/>",
        ["lock"] = $"<path {Line} d='M5 11h14v10H5zM8 11V7.5a4 4 0 0 1 8 0V11'/>",
        ["flag"] = $"<path {Line} d='M6 22V3'/><path fill='#fff' d='M7 3.5h12l-3.5 4 3.5 4H7z'/>",
        ["legs"] = $"<path {Line} d='M3 9h18M6 9v7M12 9v7M18 9v7M2 19c2-2 4-2 6 0s4 2 6 0 4-2 8 0'/>",
        ["nuclear"] = "<circle fill='#fff' cx='12' cy='12' r='2.1'/><path fill='#fff' d='M9.9 8.4L7 3.3a10 10 0 0 1 10 0l-2.9 5.1a4.2 4.2 0 0 0-4.2 0zM16.2 12H22a10 10 0 0 1-5 8.7l-2.9-5.1a4.2 4.2 0 0 0 2.1-3.6zM7.8 12H2a10 10 0 0 0 5 8.7l2.9-5.1A4.2 4.2 0 0 1 7.8 12z'/>",
        ["hold"] = "<path fill='#fff' d='M12 2l10 10-10 10L2 12z'/>",
    };

    private static readonly Dictionary<(string, int), Texture2D> _made = [];

    /// <param name="points">How many points of the screen the picture will cover.</param>
    public static Texture2D Get(string name, int points)
    {
        points = Math.Clamp((points + 3) / 4 * 4, 8, 256);
        if (_made.TryGetValue((name, points), out Texture2D? ready)) return ready;
        return _made[(name, points)] = ImageTexture.CreateFromImage(Drawn(Shapes[name], points));
    }

    public static IEnumerable<string> Names => Shapes.Keys;
    public static string Shape(string name) => Shapes[name];

    /// <summary>Turns the inside of an SVG picture of 24 x 24 into an image.</summary>
    public static Image Drawn(string shapes, int points)
    {
        var image = new Image();
        image.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' width='24' height='24' viewBox='0 0 24 24'>{shapes}</svg>", points / 24f);
        return image;
    }

    /// <summary>The picture of a type of unit.</summary>
    public static string Of(UnitType type) => type.Mover switch { Mover.Fixed => type.Damage > 0 ? "shield" : "base", Mover.Land => "tank", Mover.Hover => "hover", Mover.Foot => "person", Mover.Air => "plane", _ => "ship" };

    public static string Of(OrderKind kind) => kind switch
    {
        OrderKind.AttackMove => "fight", OrderKind.Attack or OrderKind.ForceFire => "attack", OrderKind.Reverse => "reverse",
        OrderKind.Retreat => "home", OrderKind.Scatter => "scatter", OrderKind.Ability => "ability", OrderKind.AwaitTide => "wave", _ => "move",
    };
}
