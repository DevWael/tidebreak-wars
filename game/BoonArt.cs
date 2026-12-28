using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The pictures and the words of the powers of a commander. Each picture is a small scene drawn as shapes, so it is sharp at every size.</summary>
public static class BoonArt
{
    /// <summary>In the order of <see cref="BoonKind"/>.</summary>
    private static readonly (string Name, string About, string Helps)[] Words =
    [
        (N("Smoke"), N("Nobody on the ground sees through it"), N("Aircraft see into it")),
        (N("Repair drop"), N("Repairs all your units in the circle, and buildings by half as much"), N("It stays in one place")),
        (N("Air photo"), N("Shows everything in the circle. Units there take +25% damage"), N("Leave the circle")),
        (N("Hold the tide"), N("The sea stops for everybody"), N("It lasts 30 seconds")),
        (N("Paratroops"), N("Four squads jump there"), N("Turrets and tanks")),
        (N("Full speed"), N("Your units in the circle drive +40% and load twice as fast"), N("Step back until it is over")),
        (N("Power cut"), N("Enemy buildings in the circle stop, turrets too"), N("Units beside the turrets")),
    ];

    public static string NameOf(BoonKind kind) => T(Words[(int)kind].Name);
    public static string AboutOf(BoonKind kind) => T(Words[(int)kind].About);
    /// <summary>What an enemy does against it.</summary>
    public static string AnswerTo(BoonKind kind) => T(Words[(int)kind].Helps);

    /// <summary>The colour of its light, on the picture and on the map.</summary>
    public static Color ColourOf(BoonKind kind) => kind switch
    {
        BoonKind.Smoke => new("c9d2d6"), BoonKind.Repair => new("4fd0e0"), BoonKind.Photo => new("ffe08a"), BoonKind.Hold => new("8fe9ff"),
        BoonKind.Drop => new("f3c57a"), BoonKind.Rush => new("ff9b52"), _ => new("a99bff"),
    };

    private const int Wide = 96, High = 72;
    private const string Tank = "<path d='M0 9h26l3 4-4 6H4l-4-6zM5 7l3-5h9l2 2h13v2H20l1 3z'/>";
    private static string Sky(string top, string low) => $"<defs><linearGradient id='g' x1='0' y1='0' x2='0' y2='1'><stop offset='0' stop-color='{top}'/><stop offset='1' stop-color='{low}'/></linearGradient></defs><rect width='96' height='72' fill='url(#g)'/>";

    private static string Scene(BoonKind kind) => kind switch
    {
        BoonKind.Smoke => Sky("#4d626d", "#98a7a8") + "<path fill='#3d4a3c' d='M0 54h96v18H0z'/><g fill='#20302f' transform='translate(56 38)'>" + Tank + "</g>"
            + "<g fill='#c4cccd'><circle cx='12' cy='48' r='16'/><circle cx='32' cy='38' r='18'/><circle cx='50' cy='50' r='14'/></g><g fill='#e9eded'><circle cx='10' cy='42' r='11'/><circle cx='30' cy='31' r='12'/><circle cx='46' cy='45' r='9'/></g>",
        BoonKind.Repair => Sky("#1d5a4c", "#8ac79a") + "<path fill='#2f4a35' d='M0 58h96v14H0z'/><path fill='#f4efe0' d='M24 26c2-15 12-22 24-22s22 7 24 22c-5-4-11-4-16 0-5-4-11-4-16 0-5-4-11-4-16 0z'/><path stroke='#f4efe0' stroke-width='1.4' fill='none' d='M24 26l16 18M40 26l3 18M56 26l-3 18M72 26L56 44'/>"
            + "<path fill='#b9813d' d='M36 43h24v19H36z'/><path fill='#8a5c27' d='M36 43h24v4H36zM36 58h24v4H36z'/><path fill='#fff' d='M46 47h4v4h4v4h-4v4h-4v-4h-4v-4h4z'/>",
        BoonKind.Photo => Sky("#20313c", "#2b4652") + "<path fill='#5c7b56' d='M10 40l34-14 42 12-30 26z'/><path fill='#7c9a66' d='M22 42l22-9 28 8-20 16z'/><g fill='#2b3a33'><path d='M38 40h7v5h-7zM50 44h9v6h-9zM44 49h5v4h-5z'/></g><path fill='#ffe9a6' fill-opacity='.38' d='M48 4L10 40l46 24 30-26z'/>"
            + "<path fill='#eaf4f8' d='M46 2h5l2 7 17 7v4l-17-3-2 7h-5l-2-7-17 3v-4l17-7z'/><g fill='none' stroke='#fff' stroke-width='2.4'><path d='M6 14V6h8M82 6h8v8M90 58v8h-8M14 66H6v-8'/></g>",
        BoonKind.Hold => Sky("#0b3650", "#2aa3c9") + "<path fill='#0a5d83' d='M0 44c10-8 18-8 28 0s18 8 28 0 18-8 28 0 12 6 12 6v22H0z'/><path fill='none' stroke='#dffaff' stroke-width='3' stroke-linecap='round' d='M0 44c10-8 18-8 28 0s18 8 28 0 18-8 28 0c5 4 8 5 12 5'/>"
            + "<path fill='none' stroke='#8fe9ff' stroke-width='1.6' stroke-opacity='.8' d='M0 56c10-6 18-6 28 0s18 6 28 0 18-6 28 0 12 4 12 4'/><circle cx='48' cy='27' r='19' fill='#06202e' fill-opacity='.82' stroke='#dffaff' stroke-width='3'/><path fill='#dffaff' d='M40 17h6v20h-6zM50 17h6v20h-6z'/>",
        BoonKind.Drop => Sky("#d98a4a", "#f1c98c") + "<path fill='#5b4a34' d='M0 60h96v12H0z'/><path fill='#3c2c20' d='M2 10l24-2 6-6h5l-2 7 14 1c3 0 3 3 0 3l-14 1 2 7h-5l-6-6-24-2z'/>"
            + "<g><path fill='#f7f2e4' d='M18 38c1-9 7-13 13-13s12 4 13 13c-4-3-8-3-13 0-5-3-9-3-13 0zM52 30c1-10 8-15 16-15s15 5 16 15c-5-3-10-3-16 0-6-3-11-3-16 0z'/><path stroke='#f7f2e4' stroke-width='1' fill='none' d='M18 38l12 12M44 38L32 50M52 30l14 15M84 30L70 45'/><g fill='#2c2118'><circle cx='31' cy='50' r='2.600'/><path d='M28 53h6l1 8h-3l-1-3-1 3h-3z'/><circle cx='68' cy='45' r='3'/><path d='M64.500 48h7l1 10h-3.500l-1-4-1 4h-3.500z'/></g></g>",
        BoonKind.Rush => Sky("#5a1e12", "#e2702c") + "<path fill='#3a2014' d='M0 56h96v16H0z'/><g fill='#ffe2b8' fill-opacity='.75'><path d='M2 26h34v3H2zM10 36h24v3H10zM0 46h30v3H0z'/></g><g fill='#1f1410' transform='translate(36 26) scale(1.65)'>" + Tank + "</g><path fill='#fff0c8' d='M84 12L70 32h9l-6 16 17-22h-9z'/>",
        _ => Sky("#120f2c", "#3a3472") + "<path fill='#0b0a1a' d='M0 60h96v12H0z'/><path fill='#26224a' d='M8 34h22v26H8zM66 26h22v34H66z'/><g fill='#4b4582'><path d='M12 38h5v5h-5zM21 38h5v5h-5zM12 47h5v5h-5zM21 47h5v5h-5zM70 31h5v5h-5zM79 31h5v5h-5zM70 41h5v5h-5zM79 41h5v5h-5z'/></g>"
            + "<path fill='#c9c0ff' d='M54 4L34 36h12l-8 28 26-38H51z'/><path stroke='#ff7a66' stroke-width='5' stroke-linecap='round' d='M22 12l52 50'/>",
    };

    private static readonly Dictionary<BoonKind, Texture2D> _made = [];

    /// <summary>The picture, 4 to 3.</summary>
    public static Texture2D Of(BoonKind kind)
    {
        if (_made.TryGetValue(kind, out Texture2D? done)) return done;
        var image = new Image();
        image.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' width='{Wide}' height='{High}' viewBox='0 0 {Wide} {High}'>{Scene(kind)}</svg>", 4);
        image.GenerateMipmaps();
        return _made[kind] = ImageTexture.CreateFromImage(image);
    }
}
