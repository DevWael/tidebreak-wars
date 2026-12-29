using Godot;
using TidebreakWars.Commanders;

namespace TidebreakWars.Game;

/// <summary>Development only: all faces on one page, each in all its moods, or in all sizes that a card can have. tools/screens.sh takes a picture of it with PARTS="faces,faces-cards".</summary>
public sealed partial class FacesPage(bool cards) : Control
{
    private static readonly FaceLook[] Looks = [default, new(Talks: true), new(FaceMood.Content, 1), new(FaceMood.Beaten, 1)];
    private static readonly string[] Everybody = [.. Commander.All.Select(c => c.Country), "nine", "ten", "eleven", "anisa", "awadein", "simsim", "karima"]; // no text

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("24333c"));
        if (cards) Cards(); else Moods();
    }

    // As many across as needed, and for each four moods.
    private void Moods()
    {
        int across = (Everybody.Length + 1) / 2;
        float wide = Size.X / across, high = Size.Y / 2, side = wide / 2 - 6;
        for (int n = 0; n < Everybody.Length; n++)
            for (int m = 0; m < Looks.Length; m++)
                CommanderFace.Draw(this, Nation.Find(Everybody[n]), new Rect2(n % across * wide + 4 + m % 2 * (side + 3), n / across * high + 4 + m / 2 * (high / 2 - 3), side, high / 2 - 7), young: Everybody[n] == "ten", light: Everybody[n] == "eleven", who: Everybody[n], look: Looks[m]);
    }

    // Everybody says something, first as in a match, then as on the result, and at the foot stand the smallest ones.
    private void Cards()
    {
        float y = 10;
        for (int n = 0; n < Everybody.Length; n++)
        {
            string who = Everybody[n];
            Line line = Commander.Lines.FirstOrDefault(l => l.Country == who && l.On == (n % 2 == 0 ? Occasion.Defeat : Occasion.Victory)) ?? new(who, Occasion.Free, 0, [], "I have no feet. I would like to see the beach."); // no text
            var speech = new Battle.Speech(1, Nation.Find(who), Commander.Of(who) ?? Machines.Of(who), line, 0, 0, n >= 10 ? (FaceMood)(1 + (n - 10) % 3) : FaceArt.MoodOf(line.On));
            float high = CommanderCard.HighOf(CommanderCard.Words(line));
            CommanderCard.Show(this, new Rect2(10 + n % 3 * (CommanderCard.WideCard + 12), y, CommanderCard.WideCard, high), speech, Look.TeamColour[n % 2], voice: 1);
            if (n % 3 == 2) y += Enumerable.Range(n - 2, 3).Max(k => CommanderCard.HighOf(CommanderCard.Words(Commander.Lines.FirstOrDefault(l => l.Country == Everybody[k] && l.On == (k % 2 == 0 ? Occasion.Defeat : Occasion.Victory)) ?? line))) + 10;
        }
        if (Everybody.Length % 3 != 0) y += 130;
        for (int n = 0; n < Everybody.Length; n++) CommanderFace.Draw(this, Nation.Find(Everybody[n]), new Rect2(10 + n * 56, y, 48, 48), young: Everybody[n] == "ten", light: Everybody[n] == "eleven", who: Everybody[n]);
    }
}
