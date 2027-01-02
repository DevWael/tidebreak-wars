using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Who meets whom, while the world is built: one large picture for each player, the own side first, then the others. Two stand at both ends, more of them in one line.</summary>
public sealed partial class LoadingFaces : Control
{
    private const float Among = 8, Between = 72, Alone = 14, Head = 40; // the gaps in a team, before the enemies, between those who play for themselves, and the name of a team above it
    private readonly List<(List<LoadingFace> Cards, Control? Name)> _sides = [];
    private Label? _versus;
    private bool Two => _sides.Count == 2 && _sides.All(s => s.Cards.Count == 1);

    public override void _Ready()
    {
        (MouseFilter, SizeFlagsVertical, CustomMinimumSize) = (MouseFilterEnum.Ignore, SizeFlags.ExpandFill, new Vector2(0, 220));
        foreach ((List<LoadingFace> cards, Control? name) in _sides)
        {
            if (name != null) AddChild(name);
            foreach (LoadingFace card in cards) AddChild(card);
        }
        AddChild(_versus = new Label { Text = T("vs").Caps(), MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        _versus.AddThemeFontOverride("font", Look.Title); // no text
        _versus.AddThemeColorOverride("font_outline_color", Kit.Ground); // no text
        _versus.AddThemeConstantOverride("outline_size", 16); // no text
        Resized += Arrange;
        Arrange();
    }

    /// <param name="name">Stands above them, when they are more than one.</param>
    public void Add(List<LoadingFace> cards, Control? name = null) => _sides.Add((cards, name));

    private float GapAfter(int side) => side == 0 ? Between : _sides[side].Cards.Count == 1 && _sides[side + 1].Cards.Count == 1 ? Alone : Alone * 2;

    private void Arrange()
    {
        if (_versus == null || Size.X <= 0 || _sides.Count == 0) return;
        float gaps = 0;
        for (int s = 0; s < _sides.Count; s++) gaps += (_sides[s].Cards.Count - 1) * Among + (s < _sides.Count - 1 ? GapAfter(s) : 0);
        int count = _sides.Sum(s => s.Cards.Count);
        float over = _sides.Any(s => s.Name != null) ? Head : 0, high = Math.Min(Size.Y - over, Two ? 600 : 520), wide = Math.Min(high * 0.8f, (Size.X - gaps) / count);
        high = Math.Min(high, wide * 1.56f); // narrow ones are a little taller, but a face stays a face
        float all = wide * count + gaps, x = Two ? 0 : (Size.X - all) / 2, top = Size.Y - high;
        for (int s = 0; s < _sides.Count; s++)
        {
            if (Two && s == 1) x = Size.X - wide;
            (List<LoadingFace> cards, Control? name) = _sides[s];
            float side = cards.Count * wide + (cards.Count - 1) * Among;
            if (name != null) { name.Size = new Vector2(side, Head - 6); name.Position = new Vector2(At(x, side), top - Head); }
            foreach (LoadingFace card in cards) { (card.Size, card.Position) = (new Vector2(wide, high), new Vector2(At(x, wide), top)); x += wide + Among; }
            x -= Among;
            if (s == 0)
            {
                float free = Two ? Size.X - 2 * wide : Between;
                _versus.AddThemeFontSizeOverride("font_size", Two ? 96 : Kit.Page); // no text
                (_versus.Size, _versus.Position) = (new Vector2(free, high), new Vector2(At(x, free), top));
            }
            if (s < _sides.Count - 1) x += GapAfter(s);
        }

        float At(float from, float room) => Language.Rtl ? Size.X - from - room : from;
    }
}

/// <summary>One player on the loading screen: the face of his commander, and on a dark foot his flag, his country and who he is. A line in his colour goes over the foot.</summary>
/// <param name="over">The screen, for what he says.</param>
public sealed partial class LoadingFace(Nation nation, Color colour, Control over) : Control
{
    private float _voice;
    private RevengeStamp? _stamp;
    private SpeechBubble? _bubble;
    private Label _country = null!, _who = null!, _name = null!;

    /// <summary>"You", a person, or how well the computer plays.</summary>
    public string Who { get; init; } = "";
    public bool Mine { get; init; }
    /// <summary>The name of his commander, or nothing where only the country counts.</summary>
    public string Commander { get; init; } = "";
    /// <summary>Who plays for himself among many has the sign of his side on the picture.</summary>
    public int? Side { get; init; }
    /// <summary>When he falls it is over.</summary>
    public bool Leads { get; init; }
    /// <summary>The matches between him and the player, or null when there is nothing to say about them.</summary>
    public Rivalry? Rivalry { get; init; }
    public string Says { get; init; } = "";
    /// <summary>The name of the commander as it stands there, for the self-test.</summary>
    public string Shown => _name.Text;

    public override void _Ready()
    {
        (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);
        _country = Line(T(nation.Name).Caps(), Kit.Rest, Look.Title);
        _who = Line(Who, Mine ? Kit.Chosen : Kit.Rest, Look.Strong);
        _name = Line(Commander, Kit.Quiet, Look.Letters);
        _name.HorizontalAlignment = HorizontalAlignment.Right;
        Resized += Arrange;
        if (Rivalry?.WantsRevenge == true) AddChild(_stamp = new RevengeStamp());
        if (Says == "") return;
        _bubble = new SpeechBubble();
        _bubble.Say(Says);
        _voice = 0.7f + Says.Length * 0.035f;
        Callable.From(() => { if (IsInsideTree()) over.AddChild(_bubble); }).CallDeferred(); // above everything: it may reach over the next picture

        Label Line(string text, Color ink, Font font)
        {
            var label = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center };
            label.AddThemeFontOverride("font", font); // no text
            label.AddThemeColorOverride("font_color", ink); // no text
            label.SetMeta("fitted", true); // no text
            AddChild(label);
            return label;
        }
    }

    private bool Large => Size.X > 390;
    private float Foot => Large ? 112 : Size.X > 280 ? 92 : 78;
    private float Edge => Large ? 18 : 10;
    private Vector2 Cloth => Large ? new(72, 47) : new(39, 26);

    private void Arrange()
    {
        float room = Size.X - Edge * 2, first = Foot * 0.54f, name = room - Cloth.X - 10;
        Put(_country, Size.Y - Foot + 5, Edge + Cloth.X + 10, name, first, Large ? Kit.Great : Kit.Title, Look.Title);
        int size = Large ? 26 : Size.X > 280 ? Kit.Text : Kit.Small;
        float who = Commander == "" ? room : Math.Min(room * 0.6f, Look.Wide(_who.Text, size, Look.Strong) + 4), low = Size.Y - Foot + 3 + first;
        Put(_who, low, Edge, who, Foot - first - 8, size, Look.Strong);
        Put(_name, low, Edge + who + 12, room - who - 12, Foot - first - 8, size, Look.Letters);

        void Put(Label label, float y, float from, float wide, float high, int size, Font font)
        {
            label.AddThemeFontSizeOverride("font_size", Menu.Letters(label.Text, size, wide, font, true)); // no text
            (label.Size, label.Position) = (new Vector2(wide, high), new Vector2(Language.Rtl ? Size.X - from - wide : from, y));
        }
    }

    public override void _Process(double delta)
    {
        _voice = Math.Max(0, _voice - (float)delta);
        _stamp?.Place(Size, Part);
        if (_bubble?.IsInsideTree() == true) _bubble.Above(GlobalPosition, Size, (FaceMap.Of(nation.Id)?.Eyes.X ?? 0.5f) * Size.X, GlobalPosition.X + Size.X / 2 < over.Size.X / 2);
        QueueRedraw();
    }

    private float Part => Math.Min(Size.X / 331, Size.Y / 414);

    public override void _Draw()
    {
        var box = new Rect2(Vector2.Zero, Size);
        if (Settings.CommanderTalk != CommanderTalk.Off) CommanderFace.Draw(this, nation, box, look: new(Rivalry?.Last is { Won: false } ? FaceMood.Content : FaceMood.Calm, 1, _voice > 0));
        else
        {
            // Without the commanders the flag is the picture.
            DrawRect(box, Kit.Steel);
            Vector2 cloth = nation.Flag.GetSize();
            cloth *= Size.X * 0.84f / cloth.X;
            DrawTextureRect(nation.Flag, new Rect2(new Vector2(Size.X - cloth.X, Size.Y - Foot - cloth.Y) / 2, cloth), false);
        }
        Look.Turn(this);
        if (Rivalry != null) RivalScore.Draw(this, new Vector2(Size.X, 0), Part, Rivalry);
        DrawRect(new Rect2(0, Size.Y - Foot, Size.X, Foot), new Color(Kit.Ground, 0.9f));
        DrawRect(new Rect2(0, Size.Y - Foot, Size.X, 5), colour);
        var flag = new Rect2(Edge, Size.Y - Foot + 5 + (Foot * 0.54f - Cloth.Y) / 2, Cloth.X, Cloth.Y);
        Look.Unmirrored(this, nation.Flag, flag, Colors.White);
        DrawRect(flag, new Color(0, 0, 0, 0.6f), false, 1);
        if (Side is { } side)
        {
            DrawCircle(new Vector2(24, 24), 18, new Color(Kit.Ground, 0.86f), true, -1, true);
            Sides.Draw(this, new Vector2(24, 24), 10, side, 1);
        }
        if (Leads) Look.Icon(this, "best", new Vector2(Size.X - 28, 28), 36, Kit.Changed); // no text
        DrawRect(box, Mine ? Kit.Chosen : Kit.Corner, false, Mine ? 3 : 2);
        Look.Straight(this);
    }
}
