namespace TidebreakWars.Game;

/// <summary>
/// What a coast that the game has drawn is called: three syllables, made from its number. They were picked by hand: easy to say, no real place, and nothing
/// bad in any language of the game. Everybody reads the name in his own letters. It needs nothing of Godot, so the tests of the rules look at it too.
/// </summary>
public static class CoastName
{
    /// <summary>One syllable: in Latin, Arabic and Russian letters, and in Japanese, Korean and Chinese.</summary>
    private readonly record struct Part(string Latin, string Arabic, string Russian, string Japanese, string Korean, string Chinese);

    // tools/fonts.py reads this file, so the fonts have these letters.
    private static readonly Part[]
        First =
        [
            new("Bel", "بيل", "Бел", "ベル", "벨", "贝尔"), new("Dor", "دور", "Дор", "ドル", "도르", "多尔"), new("Hal", "هال", "Хал", "ハル", "할", "哈尔"), new("Tal", "تال", "Тал", "タル", "탈", "塔尔"),
            new("Tor", "تور", "Тор", "トル", "토르", "托尔"), new("Val", "فال", "Вал", "ヴァル", "발", "瓦尔"), new("Ver", "فير", "Вер", "ヴェル", "베르", "韦尔"), new("Sol", "سول", "Сол", "ソル", "솔", "索尔"),
            new("Sar", "سار", "Сар", "サル", "사르", "萨尔"), new("Sel", "سيل", "Сел", "セル", "세르", "塞尔"), new("Lor", "لور", "Лор", "ロル", "로르", "洛尔"), new("Lan", "لان", "Лан", "ラン", "란", "兰"),
            new("Mel", "ميل", "Мел", "メル", "멜", "梅尔"), new("Nor", "نور", "Нор", "ノル", "노르", "诺尔"), new("Kor", "كور", "Кор", "コル", "코르", "科尔"), new("Kel", "كيل", "Кел", "ケル", "케르", "克尔"),
            new("Tam", "تام", "Там", "タム", "탐", "塔姆"), new("Dal", "دال", "Дал", "ダル", "달", "达尔"), new("Ren", "رين", "Рен", "レン", "렌", "伦"), new("Lin", "لين", "Лин", "リン", "린", "林"), new("Ven", "فين", "Вен", "ヴェン", "벤", "文"),
        ],
        Middle =
        [
            new("da", "دا", "да", "ダ", "다", "达"), new("de", "دي", "де", "デ", "데", "德"), new("do", "دو", "до", "ド", "도", "多"), new("li", "لي", "ли", "リ", "리", "利"), new("lo", "لو", "ло", "ロ", "로", "洛"),
            new("mi", "مي", "ми", "ミ", "미", "米"), new("mo", "مو", "мо", "モ", "모", "摩"), new("na", "نا", "на", "ナ", "나", "纳"), new("no", "نو", "но", "ノ", "노", "诺"), new("ri", "ري", "ри", "リ", "리", "里"),
            new("ro", "رو", "ро", "ロ", "로", "罗"), new("va", "فا", "ва", "ヴァ", "바", "瓦"), new("ve", "في", "ве", "ヴェ", "베", "韦"),
        ],
        Last =
        [
            new("ra", "را", "ра", "ラ", "라", "拉"), new("na", "نا", "на", "ナ", "나", "娜"), new("la", "لا", "ла", "ラ", "라", "拉"), new("ria", "ريا", "рия", "リア", "리아", "里亚"), new("nia", "نيا", "ния", "ニア", "니아", "尼亚"),
            new("dia", "ديا", "дия", "ディア", "디아", "迪亚"), new("dor", "دور", "дор", "ドル", "도르", "多尔"), new("den", "دن", "ден", "デン", "덴", "登"), new("lan", "لان", "лан", "ラン", "란", "兰"), new("len", "لين", "лен", "レン", "렌", "伦"),
            new("mar", "مار", "мар", "マル", "마르", "马尔"), new("mir", "مير", "мир", "ミル", "미르", "米尔"), new("nor", "نور", "нор", "ノル", "노르", "诺尔"), new("ran", "ران", "ран", "ラン", "란", "兰"), new("ven", "فين", "вен", "ヴェン", "벤", "文"),
            new("ta", "تا", "та", "タ", "타", "塔"),
        ];

    /// <summary>Real places: all names were compared with a list of the cities of the world.</summary>
    private static readonly HashSet<string> Places = ["Belmira", "Belvata", "Halvara", "Talmina", "Tordera", "Tordomar", "Tornala", "Tornata", "Verdena", "Sardara", "Sardana", "Sardaran", "Sarlota", "Selvana", "Selvania", "Landana", "Landona", "Meldona", "Meldola", "Norlina", "Lindena", "Lindela", "Vendena", "Valmira", "Valmoria"]; // no text
    /// <summary>What is rude or sad somewhere, wherever it stands in a name: lists of bad words of 25 languages were laid beside all names.</summary>
    private static readonly string[] Never = ["mota", "vadia", "rola", "mona"]; // no text

    /// <summary>All names. No syllable begins with the letter with which the one before it begins or ends: nobody can say "Lorroran".</summary>
    private static readonly Part[][] Every = [.. from a in First from b in Middle from c in Last where b.Latin[0] != a.Latin[^1] && b.Latin[0] != char.ToLowerInvariant(a.Latin[0]) && c.Latin[0] != b.Latin[0] && a.Latin + b.Latin + c.Latin is var name && !Places.Contains(name) && !Never.Any(name.Contains) select new[] { a, b, c }];

    public static int Count => Every.Length;

    /// <summary>The name of a coast. Coasts whose numbers are near each other never share one.</summary>
    /// <param name="language">As in <see cref="Language.All"/>.</param>
    public static string Of(int number, string language = "en")
    {
        Part[] parts = Every[(int)(((long)number * 1597 + 700) % Every.Length)]; // a prime number: all names come once before one comes again
        return string.Concat(parts.Select(p => language switch
        {
            "ar" => p.Arabic,
            "fa" => p.Arabic.Replace('ي', 'ی').Replace('ك', 'ک').Replace('ف', 'و'),
            "ru" => p.Russian,
            "uk" => p.Russian.Replace('и', 'і'),
            "ja" => p.Japanese,
            "ko" => p.Korean,
            "zh" => p.Chinese,
            _ => p.Latin,
        }));
    }
}
