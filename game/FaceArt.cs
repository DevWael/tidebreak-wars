using Godot;

namespace TidebreakWars.Game;

/// <summary>What a face says besides the words.</summary>
public enum FaceMood { Calm, Content, Beaten }

/// <summary>How a face looks at this moment.</summary>
/// <param name="Much">0 is calm, 1 is the whole mood: a face changes slowly.</param>
/// <param name="Talks">The voice is heard, so the mouth moves.</param>
public readonly record struct FaceLook(FaceMood Mood = FaceMood.Calm, float Much = 0, bool Talks = false);

/// <summary>Where the eyes and the parts of a portrait are, in parts of its width and height. tools/faces/make.py writes them into <see cref="FaceMap"/>.</summary>
/// <param name="Screen">Of a machine: half of the width of its round screen, which the game draws. Its middle are the eyes.</param>
public sealed record FaceSpots(Vector2 Eyes, float Top, float Chin, Rect2[] Parts, float Screen = 0);

/// <summary>
/// A portrait that lives a little: it breathes, blinks, speaks, and is glad or beaten. The whole picture is the calm one, and the others only hold
/// the part that changes, with soft edges. Nothing is kept from one picture to the next, so whoever draws again and again sees it move.
/// </summary>
public sealed class FaceArt
{
    private static readonly Dictionary<string, FaceArt?> _all = [];
    private readonly string?[] _parts = new string?[Names.Length]; // their files
    private readonly FaceSpots _spots;
    private readonly string _who;
    /// <summary>In the order of FaceMap: the moods, then what each of the three faces looks like when it speaks and when its eyes are closed.</summary>
    private static readonly string[] Names = ["content", "beaten", "talk", "blink", "content-talk", "content-blink", "beaten-talk", "beaten-blink"];
    private static readonly Color Dark = new("10212b"); // where a portrait will be
    private const float Breath = 0.0036f; // of the height

    private FaceArt(string who)
    {
        _who = who;
        _spots = FaceMap.Of(who) ?? new(new Vector2(0.5f, 0.34f), 0.12f, 0.56f, []);
        for (int n = 0; n < Names.Length; n++)
            if (PartOf(n).HasArea() && FileOf($"{who}-{Names[n]}") is var file && ResourceLoader.Exists(file)) _parts[n] = file;
    }

    public Texture2D Whole => Soft.Now(FileOf(_who));
    /// <summary>It will be seen soon: it comes from the disk beside the drawing. The moods come when somebody draws it.</summary>
    public void Ask() => Soft.Ask(FileOf(_who));
    private const float Usual = 1.25f; // width to height of a portrait
    private float Ratio { get { if (_ratio == 0 && Soft.Has(FileOf(_who))) _ratio = Whole.GetWidth() / (float)Whole.GetHeight(); return _ratio == 0 ? 1 / Usual : _ratio; } }
    private float _ratio;
    /// <summary>All moods, the open mouth and the closed eyes of each are there. For the self-test.</summary>
    public bool Complete => _parts.All(p => p != null);

    private static string FileOf(string name) => $"res://assets/commanders/{name}.webp";
    private Rect2 PartOf(int n) => n < _spots.Parts.Length ? _spots.Parts[n] : default;

    /// <summary>The face of a commander or of a machine, or nothing when there is none.</summary>
    public static FaceArt? Of(string who)
    {
        if (_all.TryGetValue(who, out FaceArt? ready)) return ready;
        return _all[who] = ResourceLoader.Exists(FileOf(who)) ? new(who) : null;
    }

    /// <summary>The part of the picture that a box shows. A small one comes closer to the face.</summary>
    public Rect2 View(Vector2 box)
    {
        float ratio = Ratio;
        float wide = Mathf.Lerp(0.56f, 1, Mathf.SmoothStep(50, 230, Math.Min(box.X, box.Y)));
        float high = wide * ratio * box.Y / box.X;
        if (high > 1) (wide, high) = (wide / high, 1);
        float middle = Mathf.Lerp(_spots.Top, _spots.Chin, 0.52f);
        var at = new Vector2(_spots.Eyes.X - wide / 2, middle - high * 0.46f);
        return new Rect2(new Vector2(Mathf.Clamp(at.X, 0, 1 - wide), Mathf.Clamp(at.Y, 0, 1 - high)), wide, high);
    }


    /// <summary>The head and the shoulders in a small box, with nothing of the head cut off.</summary>
    public Rect2 Near(Vector2 box) => Near(_spots, Ratio, box);
    internal static Rect2 Near(FaceSpots spots, float ratio, Vector2 box)
    {
        float high = 0.64f, wide = high * box.X / box.Y / ratio;
        if (wide < 0.54f) (wide, high) = (0.54f, 0.54f * ratio * box.Y / box.X);
        if (wide > 1) (wide, high) = (1, ratio * box.Y / box.X);
        if (high > 1) (wide, high) = (wide / high, 1);
        return new Rect2(Mathf.Clamp(spots.Eyes.X - wide / 2, 0, 1 - wide), Mathf.Clamp(Mathf.Lerp(spots.Top, spots.Chin, 0.52f) - high * 0.52f, 0, 1 - high), wide, high);
    }

    /// <summary>The person in a large box with words at its foot: the whole head stands above them. In a flat box the picture is less wide than its box.</summary>
    /// <param name="above">How high the room above the words is.</param>
    public (float Wide, Rect2 View) Over(Vector2 box, float above) => Over(_spots, Ratio, box, above);
    internal static (float Wide, Rect2 View) Over(FaceSpots spots, float ratio, Vector2 box, float above)
    {
        float head = Math.Max(0, spots.Top - 0.125f); // with its hat
        float most = above / (spots.Chin + 0.02f - head), whole = Math.Min(Math.Max(box.X / ratio, box.Y) * 1.05f, most);
        float high = Math.Min(1, box.Y / whole), seen = Math.Min(box.X, ratio * whole), wide = seen / (ratio * whole);
        float top = (Math.Max(0, spots.Chin + 0.02f - above / whole) + head) / 2;
        return (seen, new Rect2(Mathf.Clamp(spots.Eyes.X - wide / 2, 0, 1 - wide), Mathf.Clamp(top, 0, 1 - high), wide, high));
    }

    /// <summary>The middle of the screen of a machine in a box, and how far it reaches.</summary>
    public (Vector2 Middle, float Reach) ScreenIn(Rect2 box)
    {
        Rect2 view = View(box.Size);
        return (box.Position + (_spots.Eyes - view.Position) * box.Size / view.Size, _spots.Screen * box.Size.X / view.Size.X);
    }

    /// <param name="part">What of the picture is seen, when it is not what <see cref="View"/> says.</param>
    public void Draw(CanvasItem on, Rect2 box, float strength, FaceLook look, Rect2? part = null)
    {
        Texture2D? calm = Soft.Of(FileOf(_who), out float here);
        if (here < 1 || calm == null) on.DrawRect(box, new Color(Dark, strength));
        if (calm == null) return;
        strength *= here;
        // Never mirrored, and as a whole: each part has its own place in the face.
        bool turned = Look.Turned(on);
        if (turned) { box = Look.Seen(box); on.DrawSetTransformMatrix(Transform2D.Identity); }
        double clock = Time.GetTicksMsec() / 1000.0 + _who.Length * 1.7 + _who[0];
        Rect2 view = part ?? View(box.Size);
        float rise = _spots.Screen > 0 ? 0 : Breath * (float)Math.Sin(clock * 1.45); // a machine does not breathe
        var see = new Color(1, 1, 1, strength);
        Layer(calm, new Rect2(0, 0, 1, 1), see);
        foreach (string? file in _parts) if (file != null) Soft.Ask(file);
        float much = Mathf.Clamp(look.Much, 0, 1);
        if (look.Mood != FaceMood.Calm && much > 0) Part((int)look.Mood - 1, much);
        int does = much > 0.5f ? 2 + 2 * (int)look.Mood : 2; // while a face changes nothing else moves
        bool rests = look.Mood == FaceMood.Calm || much is 0 or 1;
        // Syllables: a rhythm that never quite repeats.
        if (rests && look.Talks && Math.Sin(clock * 17) + 0.8 * Math.Sin(clock * 11.3 + 1) + 0.5 * Math.Sin(clock * 5.1) > -0.1) Part(does, 1);
        double turn = clock % 9.7;
        if (rests && (turn < 0.13 || turn is > 4.1 and < 4.23 || turn is > 4.38 and < 4.5)) Part(does + 1, 1);
        if (turned) Look.Again(on);

        void Part(int n, float seen) { if (_parts[n] is { } file && Soft.Of(file, out _) is { } part) Layer(part, PartOf(n), see with { A = strength * seen }); }

        // Three bands: the head goes up and down as a whole, the chest follows less and less, and the edge of the picture stays.
        void Layer(Texture2D picture, Rect2 whole, Color tint)
        {
            Vector2 size = picture.GetSize();
            Span<float> levels = [0, _spots.Top * 0.8f, Math.Min(_spots.Chin + 0.03f, 0.9f), 1];
            for (int n = 0; n < 3; n++)
            {
                float from = levels[n], to = levels[n + 1];
                float first = From(from, n), last = From(to, n + 1);            // where these levels are seen
                Rect2 seen = new Rect2(whole.Position.X, Seen(whole.Position.Y, first, last), whole.Size.X, 0);
                seen.Size = new Vector2(whole.Size.X, Seen(whole.End.Y, first, last) - seen.Position.Y);
                Rect2 shown = seen.Intersection(new Rect2(view.Position.X, first, view.Size.X, last - first)).Intersection(view);
                if (!shown.HasArea()) continue;
                Vector2 scale = box.Size / view.Size;
                var place = new Rect2(box.Position + (shown.Position - view.Position) * scale, shown.Size * scale);
                float up = Source(shown.Position.Y, first, last), low = Source(shown.End.Y, first, last);
                on.DrawTextureRectRegion(picture, place, new Rect2((shown.Position.X - whole.Position.X) / whole.Size.X * size.X, (up - whole.Position.Y) / whole.Size.Y * size.Y, shown.Size.X / whole.Size.X * size.X, (low - up) / whole.Size.Y * size.Y), tint);

                float Seen(float y, float a, float b) => a + (y - from) / (to - from) * (b - a);
                float Source(float y, float a, float b) => from + (y - a) / (b - a) * (to - from);
            }
            float From(float level, int n) => level + (n is 1 or 2 ? rise : 0);
        }
    }

    // ---- Which mood fits the words ----

    /// <summary>What the face of an enemy does when he says a line outside of a mission.</summary>
    public static FaceMood MoodOf(Commanders.Occasion on) => on switch
    {
        Commanders.Occasion.Defeat or Commanders.Occasion.Losing or Commanders.Occasion.TideBad => FaceMood.Beaten,
        Commanders.Occasion.Victory or Commanders.Occasion.Winning or Commanders.Occasion.TideGood or Commanders.Occasion.Respect or Commanders.Occasion.Free => FaceMood.Content,
        _ => FaceMood.Calm,
    };

    private static readonly string[] Beaten = ["hurt", "tired", "little sad", "sorry", "worried", "ashamed", "shy", "small voice", "frightened", "afraid", "bad feeling", "less brave", "hardest", "sad for one", "not so funny", "nervous", "stage fright", "dripping", "embarrassed", "looks at his boots", "looks at his shoes", "nobody believes", "hates every word", "sweats", "begins, and stops", "alarmed", "freezing"], // no text
        Content = ["amused", "warm", "cheerful", "delighted", "friendly", "laugh", "proud", "happy", "happiest", "teasing", "generous", "smil", "excited", "touched", "satisfied", "fond", "best of moods", "relaxed", "claps", "waves", "pleasure", "finest", "kind", "good loser", "eager", "genius", "comforts", "is crying", "joy", "beaming", "giggles", "sings", "glows", "cannot wait", "admiration", "sun comes up", "one hears that he smiles"]; // no text

    /// <summary>In a mission: how he says it, in the words of the file for whoever records the voices.</summary>
    public static FaceMood MoodOf(string how)
    {
        if (how.Contains("still smiling") || how.Contains("still friendly")) return FaceMood.Content; // no text
        int sad = First(Beaten), glad = First(Content);
        return sad < glad ? FaceMood.Beaten : glad < sad ? FaceMood.Content : FaceMood.Calm; // what stands first weighs more
        int First(string[] words) => words.Min(w => how.IndexOf(w, StringComparison.Ordinal) is >= 0 and var at ? at : int.MaxValue);
    }
}
