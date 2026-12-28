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
    public const float WideCard = 430;
    private const float Side = 16, Pad = 12, Face = 78, Least = 104, LineHigh = 24;
    private const int Letter = 19;

    /// <summary>The card as it is drawn now, for the self-test.</summary>
    public Rect2? Box { get; private set; }

    protected override void Paint(Snapshot now)
    {
        Box = null;
        if (Battle.Spoken is not { } speech) return;
        float age = (float)(Battle.Seconds - speech.From), strength = Mathf.Clamp(Math.Min(age / 0.2f, (float)(speech.Until - Battle.Seconds) / 0.6f), 0, 1), high = HighOf(Words(speech.Line));
        Rect2 units = Hud.Part<SelectionPanel>().Card;
        float foot = units.Position.X >= Side + WideCard + 8 ? Size.Y - 12 : units.Position.Y - GroupBar.High - 9;
        var box = new Rect2(Side - (1 - Mathf.Clamp(age / 0.2f, 0, 1)) * 60, foot - high, WideCard, high);
        // Never over the panels at the upper left.
        if (Hud.LeftBottom > box.Position.Y - 6) box.Position += new Vector2(WideCard + 12, 0);
        Show(this, box, speech, Sides.ColourOf(speech.Player), strength, Battle.Commanders.Speaks != "" ? (float)Battle.Seconds : null, Sides.Many ? Sides.SideOf(speech.Player) : -1);
        Button(box, _ => Battle.DropSpeech());
        Box = box;
    }

    /// <summary>How high a card has to be for its words.</summary>
    public static float HighOf(string text) => Math.Max(Least, 2 * Pad + 30 + Lines(text).Count * LineHigh);

    /// <summary>What a commander says, in the language of the texts.</summary>
    public static string Words(Commanders.Line line) => Language.Said(line.File) ?? T(line.Text);

    /// <summary>The words in lines that fit beside the picture.</summary>
    private static List<string> Lines(string text)
    {
        const float room = WideCard - 2 * Pad - Face - 14;
        var lines = new List<string>();
        text = Shown(text);
        bool spaces = text.Contains(' ') || !text.Any(c => c >= '\u2E80'); // a single word stays whole. Chinese and Japanese have none and breaks between any two letters, but never before a stop or a small kana
        foreach (string word in spaces ? text.Split(' ') : [.. System.Text.RegularExpressions.Regex.Matches(text, "[“（《「『]*.[，。！？：；、）》”…」』ーぁぃぅぇぉっゃゅょァィゥェォッャュョ]*").Select(m => m.Value)])
            if (lines.Count > 0 && Wide(lines[^1] + (spaces ? " " : "") + word, Letter, Strong) <= room) lines[^1] += (spaces ? " " : "") + word;
            else lines.Add(Language.Begin(word));
        return lines;
    }

    /// <summary>Draws a card, here, on the result and in the settings.</summary>
    /// <param name="voice">While he is heard: a clock for the bars beside his name.</param>
    /// <param name="side">With several enemies: whose sign stands before the name. A country can play for two of them.</param>
    public static void Show(CanvasItem on, Rect2 box, Battle.Speech speech, Color colour, float strength = 1, float? voice = null, int side = -1)
    {
        Look.Box(on, box, strength);
        Turn(on, box);
        // Red at the edge, as all news from the enemy.
        on.DrawRect(new Rect2(box.Position + new Vector2(3, 24), 3, box.Size.Y - 48), new Color(colour, strength));
        var face = new Rect2(box.Position + new Vector2(Pad, Pad), Face, box.Size.Y - 2 * Pad);
        CommanderFace.Draw(on, speech.Nation, face, strength, young: Machines.IsYoung(speech.Commander));
        float x = face.End.X + 14, y = box.Position.Y + Pad + 19;
        if (side >= 0) Sides.Draw(on, new Vector2(x + 8, y - 8), 8, side, strength);
        Plain(on, new Vector2(x + (side >= 0 ? 24 : 0), y), T(speech.Commander.Name), 22, new Color(colour.Lightened(0.25f), strength), font: Title);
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
        foreach (string line in Lines(Words(speech.Line))) Plain(on, new Vector2(x, y += LineHigh), line, Letter, new Color(Ink, strength), font: Strong);
        Straight(on);
    }
}

/// <summary>The last word of a commander, in the upper right corner of the result.</summary>
public sealed partial class LastWordCard(Battle.Speech speech) : Control
{
    private double _age = -0.2; // the word VICTORY comes first

    public override void _Ready()
    {
        (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
        (OffsetLeft, OffsetRight, OffsetTop, OffsetBottom) = (-CommanderCard.WideCard - 16, -16, 16, 16 + CommanderCard.HighOf(CommanderCard.Words(speech.Line)));
    }

    public override void _Process(double delta) { if (_age < 1) { _age += delta; QueueRedraw(); } }

    public override void _Draw() { if (_age > 0) CommanderCard.Show(this, new Rect2(Vector2.Zero, Size), speech, Sides.ColourOf(speech.Player), Math.Min(1, (float)_age / 0.3f), side: Sides.Many ? Sides.SideOf(speech.Player) : -1); }
}
