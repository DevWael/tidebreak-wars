using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What has happened, played on the map: first what the player has done, then the others. And the end of a war: the whole story
// once more in a few seconds.
public sealed partial class CoastScreen
{
    /// <summary>A step of the play: what it does when it begins, and how long it takes.</summary>
    private readonly record struct Beat(double Long, Action Do, bool Must = false);

    private Queue<Beat>? _news;
    private double _wait;
    private readonly List<(CoastView.Arrow Arrow, double Born, double Dies)> _arrows = [];
    private double _time;

    private void Add(double takes, Action what, bool must = false) => _news!.Enqueue(new Beat(takes, what, must));

    private void PlayNews()
    {
        _news = new Queue<Beat>();
        // The map as it was before: the last changes are taken back. Whoever was away sees what he missed first, a region at a time.
        int seen = _friends != null && !_war.Over ? Wars.Seen(_friends.Alliance) : _war.Told; // the end tells the whole war anyway
        Change[] missed = [.. _war.Story.Take(_war.Told).Skip(seen)];
        int[] before = [.. _war.Posts.Select(p => p.Owner)];
        foreach (Change change in _war.Story.Skip(seen).Reverse()) before[change.Region] = change.From;
        for (int n = 0; n < before.Length; n++) if (before[n] != _view.OwnerOf(n)) _view.Flip(n, before[n], 1, false);
        _view.Dark = _war.Over && missed.Length == 0 ? 0 : CoastView.DarkOf(War.HourOf(missed.Length > 0 ? missed[0].Round : _war.Round - 1)); // the last one is won, and morning comes
        _view.Look(null, 0, true);
        Add(0.7, () => { });
        if (missed.Length > 0)
        {
            ShowRound(missed[0].Round);
            foreach (Change change in missed) Again(change, Math.Clamp(8.0 / missed.Length, 0.16, 0.6), 1);
            Add(1.2, () => { ShowRound(_war.Round - 1); _view.Dark = CoastView.DarkOf(War.HourOf(_war.Round - 1)); });
        }
        bool grew = false;
        foreach (Move move in _war.News)
        {
            int region = move.Region, power = move.Power;
            switch (move.Kind)
            {
                case MoveKind.Took:
                    bool own = power == War.Player || move.Other == War.Player, loss = move.Other == War.Player; // what he loses he sees, whatever he presses
                    Add(own ? 0.75 : 0.55, () => { _view.Look(region, 0, near: own ? 0.72f : 0.86f); Shoot(move.From, region, power, own ? 2.2 : 1.6); }, loss);
                    Add(own ? 0.55 : 0.4, () => Hit(region, own ? 9 : 5), loss);
                    if (loss) Add(0.6, () => Hit(region, 7), true); // it burns before the flag changes
                    Add(power == War.Player ? 0.8 : own ? 1.7 : 0.95, () => { _view.Flip(region, power, _war.Posts[region].Army); Sound(power == War.Player ? "taken" : own ? "alert" : "capture0", power == War.Player ? 0 : -5); if (power == War.Player) { _view.Celebrate(region, Sides.Colour(power), 5); Sound("impact_firework-rockets1", -7); } }, loss); // no text
                    // His flag is going up there now, and a ship before the coast greets it.
                    if (power == War.Player) Add(1.0, () => Sound($"horn{region % 3}", -9)); // no text
                    break;
                case MoveKind.Follows:
                    Add(0.65, () => { _view.Flip(region, power, _war.Posts[region].Army); Sound("capture0", -2, 1.12f); if (power == War.Player) _view.Celebrate(region, Sides.Colour(power), 2); }); // no text
                    break;
                case MoveKind.Held:
                    Add(0.6, () => { _view.Look(region, 0, near: 0.86f); Shoot(move.From, region, move.Other, 1.3); });
                    Add(0.8, () => { Hit(region, 4); Sound("hit1", -4); }); // no text
                    break;
                case MoveKind.Grew when !grew:
                    grew = true;
                    Add(0.45, () => { _view.Look(null, 0); foreach (Region r in Coast.Regions) if (_view.OwnerOf(r.Number) == _war.Posts[r.Number].Owner) _view.SetArmy(r.Number, Math.Max(_view.ArmyOf(r.Number), _war.Posts[r.Number].Army)); });
                    break;
                case MoveKind.Fell:
                    Add(_war.Over ? 3.2 : 2.6, () => { _view.Look(region, 0, near: 0.8f); Herald(move.Other); });
                    break;
                case MoveKind.Stand: PlayStand(); break;
                case MoveKind.Threat:
                    Add(1.0, () => { _view.Look(region, 0, near: 0.86f); _threat = _view.Point(move.From, region, Sides.Colour(power)); _arrows.Add((_threat, _time, double.MaxValue)); Sound("alarm", -9); }); // no text
                    break;
            }
        }
        Add(0.9, () => { _view.Look(null, 0); _view.Dark = _war.Over ? 0 : CoastView.DarkOf(_war.Hour); _view.FollowStorms(); ShowRound(_war.Over ? _war.Round - 1 : _war.Round); });
        LightUp();
    }

    private void Shoot(int from, int to, int power, double stays) { if (from >= 0) _arrows.Add((_view.Point(from, to, Sides.Colour(power)), _time, _time + stays)); Sound("launch0", -9); } // no text

    private void Hit(int region, int hard)
    {
        _view.Strike(region, hard);
        _view.Shake(0.035f * hard);
        Sound($"explode{region % 5}", hard > 6 ? 1 : -5); // no text
        if (hard > 6) Sound($"blast{region % 4}", -2); // no text
    }

    /// <summary>Everything that is left happens at once.</summary>
    internal void Hurry()
    {
        if (_news == null) return;
        _herald?.QueueFree();
        _herald = null;
        if (_ending) { while (_news.TryDequeue(out Beat beat)) beat.Do(); EndNews(); return; }
        Beat[] must = [.. _news.Where(b => b.Must)];
        int[] lost = must.Length == 0 ? [] : [.. _war.News.Where(m => m.Kind == MoveKind.Took && m.Other == War.Player).Select(m => m.Region)];
        _news.Clear();
        foreach (Beat beat in must) _news.Enqueue(beat);
        foreach (Region region in Coast.Regions) if (!lost.Contains(region.Number) && _view.OwnerOf(region.Number) != _war.Posts[region.Number].Owner) _view.Flip(region.Number, _war.Posts[region.Number].Owner, _war.Posts[region.Number].Army, false);
        _view.Dark = CoastView.DarkOf(_war.Hour);
        _view.FollowStorms();
        ShowRound(_war.Over ? _war.Round - 1 : _war.Round);
        if (must.Length == 0) EndNews();
    }

    private void EndNews()
    {
        _news = null;
        foreach ((CoastView.Arrow arrow, _, _) in _arrows) if (arrow != _threat) arrow.QueueFree();
        _arrows.Clear();
        if (_ending) { ShowStory(); return; }
        if (_friends != null) Wars.Tell(_friends.Alliance); // the news stay for whoever comes later
        else { _war.News.Clear(); Conquests.Keep(); }
        Rest();
    }

    public override void _Process(double delta)
    {
        _time += delta;
        for (int n = _arrows.Count - 1; n >= 0; n--)
        {
            (CoastView.Arrow arrow, double born, double dies) = _arrows[n];
            arrow.Grown = (float)Math.Min(1.01, (_time - born) / 0.45);
            arrow.Strength = (float)Math.Clamp((dies - _time) / 0.4, 0, 1);
            if (_time < dies) continue;
            arrow.QueueFree();
            _arrows.RemoveAt(n);
        }
        if (_news == null || (_wait -= delta) > 0) return;
        if (!_news.TryDequeue(out Beat next)) { EndNews(); return; }
        next.Do();
        _wait = next.Long;
    }

    // ---- Somebody has fallen ----

    private Control? _herald;

    internal void Herald(int power)
    {
        Nation nation = Nation.Find(_war.Powers[power].Country)!;
        HBoxContainer row = Menu.Row(AddHerald(_war.Over ? 2.6 : 2.0), 20);
        row.AddChild(new CommanderFace(nation) { Look = new(FaceMood.Beaten, 1), CustomMinimumSize = new Vector2(92, 104) });
        VBoxContainer words = Menu.Column(row, 0);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Menu.Heading(words, T(Commander.Of(nation.Id)!.Name), 40, Sides.Ink(Sides.Colour(power)));
        Menu.Heading(words, T("Out of the war"), 26, Menu.Gold);
        if (_war.Over) Menu.Words(words, T(Words.Of(nation.Id, Memory.Fallen)), 24, Menu.Ink, wrap: 560);
        Sound("drums0", -3); // no text
    }

    /// <summary>A plate at the top of the map that comes and goes.</summary>
    private VBoxContainer AddHerald(double stays)
    {
        _herald?.QueueFree();
        var centre = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        centre.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        centre.OffsetTop = 112;
        _panels.AddChild(_herald = centre);
        VBoxContainer body = Menu.Panel(centre, sides: 30, above: 16);
        Control shown = centre;
        shown.Modulate = Colors.Transparent;
        Tween tween = shown.CreateTween();
        tween.TweenProperty(shown, "modulate", Colors.White, 0.25); // no text
        tween.TweenInterval(stays);
        tween.TweenProperty(shown, "modulate", Colors.Transparent, 0.3); // no text
        tween.TweenCallback(Callable.From(() => { if (_herald == shown) _herald = null; shown.QueueFree(); }));
        return body;
    }

    // ---- The end ----

    private bool _ending;
    private Task<Texture2D?>? _photo; // of the victory: it is unpacked beside the drawing while the war is told

    /// <summary>The whole war once more: from the first day to the last, a region at a time.</summary>
    private void ShowEnd()
    {
        _ending = true;
        ulong seed = _war.Seed;
        _photo = Beside.Run(() => WarPicture.Of(seed));
        Clear();
        _threat?.QueueFree();
        _threat = null;
        int[] first = [.. _war.Posts.Select(p => p.Owner)];
        foreach (Change change in Enumerable.Reverse(_war.Story)) first[change.Region] = change.From;
        _news = new Queue<Beat>();
        _view.Look(null, 0);
        Add(0.9, () => { for (int n = 0; n < first.Length; n++) { _view.Flip(n, first[n], 0, false); } ShowRound(1); _view.Dark = 0; });
        double each = Math.Clamp(9.0 / Math.Max(1, _war.Story.Count), 0.16, 0.5);
        _recalled = 0;
        foreach (Change change in _war.Story) Again(change, each, 0);
        Add(0.8, () => { _view.Dark = 1; });
        Add(0.6, () => { Triumph?.Invoke(); foreach (Region region in Coast.Regions) _view.Celebrate(region.Number, Sides.Colour(War.Player), 7); for (int n = 0; n < 4; n++) Sound($"impact_firework-rockets{n}", -5); }); // no text
        LightUp();
    }

    private void Again(Change change, double takes, int army) =>
        Add(takes, () => { ShowRound(change.Round); _view.Dark = CoastView.DarkOf(War.HourOf(change.Round)) * 0.6f; _view.Flip(change.Region, change.To, army); Recall(change.Round); Sound("capture0", -8, 0.9f + 0.03f * change.Round); }); // no text

    private void ShowStory()
    {
        _view.Dark = 0; // the fireworks are over, and morning comes
        VBoxContainer body = Side(_friends == null ? 600 : 520);
        Texture2D? picture = _photo?.GetAwaiter().GetResult();
        if (picture != null) body.AddChild(new WarPhoto(picture) { CustomMinimumSize = new Vector2(0, Menu.Tight ? 150 : 236) });
        Menu.Heading(body, _friends != null ? T("The coast is ours") : T("The coast is yours"), 50, Menu.Gold);
        if (_friends == null)
        {
            HBoxContainer whose = Menu.Row(body, 12);
            whose.AddChild(new PauseScreen.FlagFrame(Nation.Find(_war.Powers[War.Player].Country)!) { CustomMinimumSize = new Vector2(62, 40) });
            Menu.Sign(whose, "best", 34, Menu.Gold); // no text. The star that stays on his flag
            Menu.Words(whose, Menu.Facts(Nation.Find(_war.Powers[War.Player].Country)!.Name, MatchChoice.NameOf((BotLevel)Math.Clamp(_war.FirstSkill / 100, 0, 3))), 24, font: Look.Strong).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        }
        Menu.Words(body, Menu.Facts(P(_war.Wins + _war.Losses, $"{_war.Wins + _war.Losses} battle", $"{_war.Wins + _war.Losses} battles"), T($"{_war.Wins} won, {_war.Losses} lost")), 22, font: Look.Strong);
        Menu.Line(body);
        // The faces of all whom he has beaten, each with a word for the time after it. Who stood at his side at the end is shown there only.
        var faces = new VBoxContainer { Name = "Beaten", MouseFilter = MouseFilterEnum.Ignore }; // no text
        faces.AddThemeConstantOverride("separation", Menu.Tight ? 4 : 8);
        body.AddChild(faces);
        foreach (int power in Enumerable.Range(1, _war.Powers.Length - 1).Where(p => _friends != null || _war.Powers[p].Country != _war.StoodBy).OrderBy(p => _war.Powers[p].Fell)) Face(faces, _war.Powers[power].Country, Sides.Ink(Sides.Colour(power)), new(FaceMood.Beaten, 1));
        if (_friends == null && _war.StoodBy != "")
        {
            Menu.Line(body);
            Menu.Tag(body, T("At your side"), Menu.Gold, 20);
            Face(body, _war.StoodBy, Menu.Gold, new(FaceMood.Content, 1));
        }

        void Face(Container into, string country, Color ink, FaceLook look)
        {
            Nation nation = Nation.Find(country)!;
            HBoxContainer line = Menu.Row(into, 14);
            line.AddChild(new CommanderFace(nation) { Look = look, CustomMinimumSize = Menu.Tight || _friends != null || picture != null && _war.Powers.Length > 4 ? new Vector2(56, 63) : new Vector2(76, 86) });
            VBoxContainer about = Menu.Column(line, 0, true);
            about.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            Menu.Heading(about, T(Commander.Of(nation.Id)!.Name), 25, ink);
            Menu.Words(about, T(Words.Of(country, Memory.After)), 21, Menu.Ink, wrap: _friends == null ? 470 : 400);
        }
        if (_friends != null) { EndTogether(body); return; }
        Golden("New", T("New war"), () => { Conquests.Set(null); Changed?.Invoke(); }); // no text
        _view.Look(null, Language.Rtl ? -0.27f : 0.27f);
        Callable.From(() => Squeeze(body)).CallDeferred();
        // A sentence that breaks into two lines has its height only when the page has been laid out.
        for (int n = 1; n < 4; n++) GetTree().CreateTimer(0.03 * n).Timeout += () => { if (IsInstanceValid(this)) Squeeze(body); };
    }
}
