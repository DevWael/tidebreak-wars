using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// A commander of the enemy speaks: his picture or flag, his name and his words, in the lower left corner. There it is far
/// from the clocks, the news and the map, and when the unit card needs that corner it stands above it. A click takes it away.
/// </summary>
public sealed partial class CommanderCard(Hud hud) : HudPart(hud)
{
    public const float WideCard = 460;
    private const float Side = 16, Pad = 12, Face = 108, Lowest = 144, LineHigh = 26;
    private const int Letter = Kit.Small;

    /// <summary>The card as it is drawn now, for the self-test.</summary>
    public Rect2? Box { get; private set; }

    protected override void Paint(Snapshot now)
    {
        Box = null;
        if (Battle.Spoken is not { } speech) return;
        float age = (float)(Battle.Seconds - speech.From), strength = Mathf.Clamp(Math.Min(age / 0.2f, (float)(speech.Until - Battle.Seconds) / 0.6f), 0, 1), high = HighOf(Words(speech.Line));
        Rect2 units = Hud.Part<SelectionPanel>().Card;
        float foot = Battle.Selected.Count == 0 && Hud.Part<GroupBar>().Tabs.Count == 0 ? Size.Y - 12 : units.Position.Y - GroupBar.High - 9;
        // The first keys to know stand there in the first match, and what the mouse does while an order waits for a place.
        if (Hud.Part<SelectionPanel>().Strip is { } strip && strip.Position.X < Side + WideCard + 8 && strip.End.Y > foot - high) foot = Math.Min(foot, strip.Position.Y - 8);
        var box = new Rect2(Side - (1 - Mathf.Clamp(age / 0.2f, 0, 1)) * 60, foot - high, WideCard, high);
        // Never over the panels at the upper left.
        if (Hud.LeftBottom > box.Position.Y - 6) box.Position += new Vector2(WideCard + 12, 0);
        Show(this, box, speech, Sides.ColourOf(speech.Player), strength, Battle.Commanders.Speaks != "" && !Battle.Paused ? (float)Battle.Seconds : null, Sides.Many ? Sides.SideOf(speech.Player) : -1, age);
        Button(box, _ => Battle.DropSpeech());
        Box = box;
    }

    /// <summary>How high a card has to be for its words.</summary>
    public static float HighOf(string text) => Math.Max(Lowest, 2 * Pad + 30 + Lines(text).Count * LineHigh);

    /// <summary>How many lines his words need: three are read at a glance.</summary>
    public static int LinesOf(string text) => Lines(text).Count;

    /// <summary>What a commander says, in the language of the texts.</summary>
    public static string Words(Commanders.Line line) => Language.Said(line.File) ?? T(line.Text);

    /// <summary>The words in lines that fit beside the picture.</summary>
    internal static List<string> Lines(string text, float room = WideCard - 2 * Pad - Face - 14, int letter = Letter)
    {
        var lines = new List<string>();
        text = Shown(text);
        bool spaces = text.Contains(' ') || !text.Any(c => c >= '\u2E80'); // a single word stays whole. Chinese and Japanese have none and breaks between any two letters, but never before a stop or a small kana
        foreach (string word in spaces ? text.Split(' ') : [.. System.Text.RegularExpressions.Regex.Matches(text, "[“（《「『]*.[，。！？：；、）》”…」』ーぁぃぅぇぉっゃゅょァィゥェォッャュョ]*").Select(m => m.Value)])
            if (lines.Count > 0 && Wide(lines[^1] + (spaces ? " " : "") + word, letter, Strong) <= room) lines[^1] += (spaces ? " " : "") + word;
            else lines.Add(Language.Begin(word));
        return lines;
    }

    /// <summary>Draws a card, here, on the result and in the settings.</summary>
    /// <param name="voice">While he is heard: a clock for the bars beside his name.</param>
    /// <param name="age">For how many seconds he has been speaking: his face follows his words. Without it he looks at once as he feels.</param>
    /// <param name="side">With several enemies: whose sign stands before the name. A country can play for two of them.</param>
    public static void Show(CanvasItem on, Rect2 box, Battle.Speech speech, Color colour, float strength = 1, float? voice = null, int side = -1, float? age = null)
    {
        Look.Box(on, box, strength);
        Turn(on, box);
        // Red at the edge, as all news from the enemy.
        on.DrawRect(new Rect2(box.Position + new Vector2(3, 24), 3, box.Size.Y - 48), new Color(colour, strength));
        var face = new Rect2(box.Position + new Vector2(Pad, Pad), Face, box.Size.Y - 2 * Pad);
        CommanderFace.Draw(on, speech.Nation, face, strength, young: Machines.IsYoung(speech.Commander), look: new(speech.Mood, age is { } since ? Mathf.SmoothStep(0.35f, 0.8f, since) : 1, voice != null), light: Machines.IsLight(speech.Commander), who: speech.Commander.Country);
        float x = face.End.X + 14, step = LineHigh;
        List<string> lines = Lines(Words(speech.Line), WideCard - 2 * Pad - Face - 14, Letter);
        // Name and words stand in the middle beside the picture.
        float y = box.Position.Y + 19 + Math.Max(Pad, (box.Size.Y - 26 - lines.Count * step) / 2 - 4);
        if (side >= 0) Sides.Draw(on, new Vector2(x + 8, y - 8), 8, side, strength);
        Plain(on, new Vector2(x + (side >= 0 ? 24 : 0), y), T(speech.Commander.Name), Kit.Text, new Color(colour.Lightened(0.25f), strength), font: Title);
        float end = box.End.X - Pad - 6;
        // The flag stands beside the name when a portrait has its place.
        if (speech.Nation is { } nation && CommanderFace.Portrait(nation) != null)
        {
            Vector2 flag = nation.Flag.GetSize() * (20 / nation.Flag.GetSize().Y);
            Look.Unmirrored(on, nation.Flag, new Rect2(end - flag.X, y - 17, flag), new Color(1, 1, 1, strength));
            end -= flag.X + 12;
        }
        for (int n = 0; n < 5 && voice != null; n++)
        {
            float loud = 5 + 13 * Mathf.Abs(Mathf.Sin(voice.Value * (5 + n * 0.9f) + n * 1.7f));
            on.DrawRect(new Rect2(end - 32 + n * 7, y - 7 - loud / 2, 4, loud), new Color(Sea, strength));
        }
        if (speech.To != "")
        {
            // Words for one of two persons: his name follows an arrow, behind that of the speaker.
            float after = x + (side >= 0 ? 24 : 0) + Wide(T(speech.Commander.Name), Kit.Text, Title) + 8, room = end - 40 - after - 20;
            Icon(on, "right", new Vector2(after + 8, y - 8), 17, new Color(Kit.Quiet, strength)); // no text
            if (room > 30) Plain(on, new Vector2(after + 20, y), speech.To, Menu.Letters(speech.To, Kit.Small, room, Title), new Color(Kit.Quiet, strength), font: Title);
        }
        foreach (string line in lines) Plain(on, new Vector2(x, y += step), line, Letter, new Color(Ink, strength), font: Strong);
        Straight(on);
    }
}

/// <summary>The last word of a commander, as the head of the table at the end: his face and his words, and beside them how it stands between him and the player.</summary>
public sealed partial class LastWordCard(Battle.Speech speech, CommanderVoice voice) : Control
{
    private double _age = -0.2; // the word VICTORY comes first
    private const float Score = 150, SaysWide = 440;

    /// <summary>The matches between him and the player, this one included, and what he says about it.</summary>
    public (Record.Rivalry Rivalry, string Says)? Rival { get; init; }
    /// <summary>Those words as they are drawn, for the self-test.</summary>
    public string Says => Rival?.Says ?? "";

    public override void _Ready() => (MouseFilter, TextureFilter, CustomMinimumSize) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, new Vector2(0, Menu.Tight ? 104 : 128));

    public override void _Process(double delta) { _age += delta; QueueRedraw(); }

    public override void _Draw()
    {
        if (_age <= 0) return;
        float strength = Math.Min(1, (float)_age / 0.3f), high = Size.Y, right = Size.X;
        Turn(this);
        if (Rival is { } rival) { DrawRival(rival.Rivalry, rival.Says, Mathf.Clamp((float)_age * 2.5f - 1.2f, 0, 1)); right -= Score + (Says == "" ? 24 : SaysWide + 48); }
        // After a film the battle of the result is gone, and its voice with it.
        bool speaks = IsInstanceValid(voice) && voice.Speaks != "";
        var face = new Rect2(0, 0, high * 0.9f, high);
        CommanderFace.Draw(this, speech.Nation, face, strength, young: Machines.IsYoung(speech.Commander), look: new(speech.Mood, Mathf.SmoothStep(0.35f, 0.8f, (float)_age - 0.5f), speaks), light: Machines.IsLight(speech.Commander), who: speech.Commander.Country);
        float x = face.End.X + 24, room = right - x;
        const int step = 28;
        List<string> lines = CommanderCard.Lines(CommanderCard.Words(speech.Line), room, Kit.Text);
        float y = (high - 34 - lines.Count * step) / 2 + 26, at = x;
        if (Sides.Many) { Sides.Draw(this, new Vector2(at + 9, y - 10), 9, Sides.SideOf(speech.Player), strength); at += 28; }
        string name = T(speech.Commander.Name);
        Plain(this, new Vector2(at, y), name, Kit.Title, new Color(Sides.ColourOf(speech.Player).Lightened(0.25f), strength), font: Title);
        at += Wide(name, Kit.Title, Title) + 16;
        if (speech.Nation is { } nation && CommanderFace.Portrait(nation) != null)
        {
            Vector2 flag = nation.Flag.GetSize() * (22 / nation.Flag.GetSize().Y);
            Unmirrored(this, nation.Flag, new Rect2(at, y - 20, flag), new Color(1, 1, 1, strength));
            at += flag.X + 16;
        }
        for (int n = 0; n < 5 && speaks; n++)
        {
            float loud = 5 + 13 * Mathf.Abs(Mathf.Sin((float)_age * (5 + n * 0.9f) + n * 1.7f));
            DrawRect(new Rect2(at + n * 7, y - 9 - loud / 2, 4, loud), new Color(Kit.Chosen, strength));
        }
        if (speech.To != "") Plain(this, new Vector2(at + (speaks ? 48 : 0), y), speech.To, Kit.Text, new Color(Kit.Quiet, strength), font: Title); // words for one of two persons
        y += 6;
        foreach (string line in lines) Plain(this, new Vector2(x, y += step), line, Kit.Text, new Color(Kit.Rest, strength), font: Strong);
        Straight(this);
    }

    /// <summary>What he takes home, and the new score.</summary>
    private void DrawRival(Record.Rivalry rivalry, string says, float seen)
    {
        float high = Size.Y, left = Size.X - Score;
        DrawRect(new Rect2(left, 8, 2, high - 16), new Color(Line, Line.A * seen));
        if (says != "")
        {
            int letters = Kit.Text;
            while (letters > Least && Tall(letters) > high) letters--;
            DrawRect(new Rect2(left - SaysWide - 24, 8, 2, high - 16), new Color(Line, Line.A * seen));
            Lines(this, new Vector2(left - SaysWide, (high - Tall(letters)) / 2 + Strong.GetAscent(letters)), says, SaysWide - 24, letters, new Color(Kit.Rest, seen), font: Strong);
        }
        float middle = left + Score / 2 + 4, line = high / 2 + 17, bump = 1 + 0.35f * Mathf.Sin(Mathf.Clamp((float)_age * 2.5f - 1.6f, 0, 1) * Mathf.Pi);
        bool beaten = speech.Mood == FaceMood.Beaten;
        Plain(this, new Vector2(middle, line - 3), ":", Kit.Page, new Color(Kit.Quiet, seen), HorizontalAlignment.Center, Title); // no text
        // The number that has just become larger jumps once.
        Plain(this, new Vector2(middle - 12, line), $"{rivalry.Won}", (int)(Kit.Great * (beaten ? bump : 1)), new Color(RivalScore.Yours, seen), HorizontalAlignment.Right, Title);
        Plain(this, new Vector2(middle + 12, line), $"{rivalry.Lost}", (int)(Kit.Great * (beaten ? 1 : bump)), new Color(RivalScore.Theirs, seen), HorizontalAlignment.Left, Title);

        float Tall(int size) => Strong.GetMultilineStringSize(says, HorizontalAlignment.Left, SaysWide - 24, size).Y;
    }
}
