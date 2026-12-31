using System.Text.RegularExpressions;

namespace TidebreakWars.Game;

// Hundreds of lines of the game say what the mouse does: "Click a place", "Right-click: cancel". While the controller is in use
// the sign of its button stands there instead. That happens at the last step before a text is shown, for every language, so a
// new text needs nothing of its own. Only a page about the mouse itself keeps the words: see KeepMouse.
public static partial class Pad
{
    // two: a double click. right: the right button, and what stands before the name of the button in the middle of a sentence.
    // one: a click. mouse: the mouse itself. more: the key that adds something.
    private static readonly Dictionary<string, string> _words = new() // no text
    {
        ["en"] = @"(?<two>\b(double-click|click twice))|(?<right>\b(a )?right-click(s\b)?)|(?<one>\b(a )?(left-)?click(s\b)?)|(?<mouse>\b(the |your )?mouse\b)", // no text
        ["ar"] = @"(?<two>نقرت(ان|ين))|(?<right>انقر (?<what>[^.،:]{1,30}?) بالزر الأيمن|(انقر )?ب?الزر الأيمن)|(?<one>ب?الزر الأيسر|انقر|ب?نقرة)|(?<mouse>الفأرة)", // no text
        ["es"] = @"(?<two>\bdoble clic\b)|(?<right>\b(haz |un )?clic derecho\b)|(?<one>\b(haz |un )?clic( izquierdo)?\b)|(?<mouse>\b(el |tu )?mouse\b)", // no text
        ["pt"] = @"(?<two>\b(dois cliques|clique duplo|duplo clique)\b)|(?<right>\bclique (?<what>[^.,:]{1,30}?) com o botão direito\b|\b(clique com )?(o )?botão direito\b)|(?<one>\b(um )?cli(que|car)\b)|(?<mouse>\b(o )?mouse\b)", // no text
        ["tr"] = @"(?<two>\bçift tık(la\w*)?\b)|(?<right>\bsağ tık(la\w*)?\b)|(?<one>\b(sol )?tık(la\w*)?\b)|(?<mouse>\bfare(y\w*|n\w*)?\b)", // no text
        ["zh"] = @"(?<two>双击)|(?<right>(?<!左)右键(点击|单击)?)|(?<one>左键(点击|单击)?|点击|单击)|(?<mouse>鼠标)", // no text
        ["de"] = @"(?<two>\bdoppelklick\b)|(?<right>\b(ein(en|em)? )?rechtsklick\b)|(?<one>\bklick(e)? (?<what>[^.,:]{1,30}?) an\b|\ban(zu)?klicken\b|\b(ein(en|em)? )?(links)?klick(en|e)?\b)|(?<mouse>\b(die |der |deiner |deine )?maus\b)", // no text
        ["fr"] = @"(?<two>\bdouble-clic\b)|(?<right>\b(un )?clic droit\b)|(?<one>\b(un |au )?clic( gauche)?\b|\bcliquez\b)|(?<mouse>\b(la |votre )?souris\b)", // no text
        ["ru"] = @"(?<two>\b(два клика|двойной клик)\b)|(?<right>\bправ(ый|ым) клик(ом)?\b)|(?<one>\b(левый )?клик(ом|ните|нуть)?\b)|(?<mouse>\b(вашей )?мыш(ь|ью|и|кой|ка)\b)", // no text
        ["uk"] = @"(?<two>\b(два кліки|подвійний клік)\b)|(?<right>\bправ(ий|им) клік(ом)?\b|\bправою клацніть\b)|(?<one>\b(лівий )?клік(ом)?\b|\bклацн(іть|ути)\b)|(?<mouse>\b(миш(а|ею|у|і)|мишк(а|ою))\b)", // no text
        ["ja"] = @"(?<two>ダブルクリック)|(?<right>右クリック)|(?<one>左?クリック)|(?<mouse>マウス)", // no text
        ["ko"] = @"(?<two>두 번 클릭|더블 ?클릭)|(?<right>오른쪽 클릭(하십시오)?)|(?<one>(왼쪽 )?클릭(하십시오)?)|(?<mouse>마우스)", // no text
        ["fa"] = @"(?<two>\bدو کلیک\b)|(?<right>\bراست\u200C?کلیک( کنید)?)|(?<one>\b(یک )?کلیک( چپ)?( کنید)?)|(?<mouse>\bماوس( شما)?\b)", // no text
    };

    private static readonly Dictionary<string, Regex> _made = [];

    /// <summary>What is made now is about the mouse and the keyboard, such as the list of all keys. There the words stay.</summary>
    public static bool KeepMouse { get => field || MousePage; set; }
    /// <summary>The page for the mouse is open: its lists and its picture are written anew all the time.</summary>
    internal static bool MousePage { get; set; }

    /// <summary>The same text with the signs of the buttons in the place of what the mouse does.</summary>
    public static string Words(string text)
    {
        if (!InUse || KeepMouse || text == "") return text;
        string id = Language.Now.Id;
        if (!_made.TryGetValue(id, out Regex? words))
            _made[id] = words = new Regex((_words.TryGetValue(id, out string? own) ? own + "|" : "") + (id == "en" ? "" : _words["en"] + "|") + @"(?<more>\bShift(?=\u2069?\s*[:：]))", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture | RegexOptions.Compiled); // no text
        return words.Replace(text, m =>
        {
            string sign = m.Groups["two"].Success ? Sign(PadKey.Choose) + Sign(PadKey.Choose) : m.Groups["right"].Success ? Sign(PadKey.Order) : m.Groups["one"].Success ? Sign(PadKey.Choose) // no text
                : m.Groups["more"].Success ? Sign(PadKey.Orders) : SwapSticks ? RightStick : LeftStick; // no text
            return Language.Apart(sign) + (m.Groups["what"] is { Success: true } what ? " " + what.Value : ""); // no text
        });
    }
}
