using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=wild: the switch before the match, the sign beside the clock, the small map, and the new ground.
public partial class SelfTest
{
    private async Task CheckWild()
    {
        const int second = Tide.TicksPerSecond;
        MatchChoice.SetBases(true);
        MatchChoice.SetMap("Ember Island");
        Check("the land of a new player is wild, on a map that has something", MatchChoice.Wild && MatchChoice.Setup(1).Wild);
        MatchChoice.SetMap("Wadden Sea");
        Check("on other maps the match is as it was", !MatchChoice.HasWild && !MatchChoice.Setup(1).Wild);
        MatchChoice.SetMap("Ember Island");
        MatchChoice.SetSurvival(true);
        Check("against waves the land lies still", !MatchChoice.Setup(1).Wild);
        MatchChoice.SetSurvival(false);
        MatchChoice.SetBases(true);
        main.ShowStart();
        await Frames(4);
        await Press("Rules");
        await Frames(3);
        Check("the rules with the wild land fit the screen", Fits() && Find<Label>(main).Any(l => l.IsVisibleInTree() && l.Text.Equals("Wild land", StringComparison.OrdinalIgnoreCase)));
        Shoot("wild-rules");
        MatchChoice.SetWild(false);
        MatchChoice.LoadAgain();
        Check("the switch is kept", !MatchChoice.Wild && !MatchChoice.Setup(1).Wild);
        await Press("Done");
        await Frames(3);
        Check("what is not as usual stands on the set-up screen", Find<Label>(main).Any(l => l.IsVisibleInTree() && Plain(l).Contains("Wild land: Off")) && Fits());
        Shoot("wild-off");
        MatchChoice.SetWild(true);

        Battle battle = main.StartMatch(MatchSetup.Bases(Seed).With("france", "russia") with { Map = "Ember Island", Weather = WeatherChoice.None });
        WildSign sign = main.Hud!.Part<WildSign>();
        await Frames(2);
        battle.WakeLand(0, 100 * second);
        Upheaval one = battle.Match.Wild.All[0];
        battle.SkipTo(one.Told - 2 * second);
        await Frames(3);
        bool early = sign.Shown != null;
        battle.SkipTo(one.Told + 2 * second);
        await Until(() => sign.Shown != null, 30);
        Check("the sign comes 75 seconds before, and not earlier", !early && sign.Shown is { Lasts: false, Time: "1:13" or "1:12" or "1:11" }, $"{early} {sign.Shown}");
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size, save: false);
            await Frames(3);
            Check($"it stands between the clock and the map, size {size}", !sign.Box.Intersects(main.Hud!.Part<TideClock>().Box) && !sign.Box.Intersects(main.Hud!.MapFrame), $"{sign.Box} {main.Hud!.MapFrame}");
            Shoot($"wild-sign-{size}");
        }
        await Click(sign.GetGlobalTransformWithCanvas() * sign.Box.GetCenter(), MouseButton.Left);
        await Frames(4);
        Vector3 seen = battle.Camera.GlobalPosition;
        Check("a click on it looks there", new Vector2(seen.X, seen.Z).DistanceTo(new Vector2(890, 450)) < 260, $"{seen}");
        battle.SkipTo(one.From + 70 * second);
        await Until(() => sign.Shown is { Lasts: true }, 60);
        Check("then it lasts, and the small map shows the lava", sign.Shown is { Lasts: true } && main.Hud!.Part<Minimap>().LavaShown > 0, $"{sign.Shown} {main.Hud!.Part<Minimap>().LavaShown}");
        await Frames(4);
        Shoot("wild-lava");
        GoldField gift = battle.Match.Gold[^1];
        float before = battle.Match.World.Map.Ground[gift.Cell];
        battle.SkipTo(one.Until + 2 * second);
        await Until(() => sign.Shown == null, 60);
        await Frames(4);
        float drawn = Landscape.Of(battle.Match.World.Map).HeightAt(gift.X / 1000f, gift.Y / 1000f);
        Check("it is over: gold lies on ground that is drawn as high as it is", sign.Shown == null && gift.Left > 0 && Math.Abs(drawn * 1000 - battle.Match.World.Map.Ground[gift.Cell]) < 700, $"{drawn} {battle.Match.World.Map.Ground[gift.Cell]} {before}");
        Shoot("wild-after");
        main.ShowStart();
        await Frames(4);
        Battle next = main.StartMatch(MatchSetup.Bases(Seed).With("france", "russia") with { Map = "Ember Island" });
        await Frames(4);
        Check("the next match has the old land again", Landscape.Of(next.Match.World.Map).HeightAt(gift.X / 1000f, gift.Y / 1000f) < 3 && main.Hud!.Part<WildSign>().Shown == null);

        // What a building stands on is remembered, and looked for again when the ground changes.
        World world = next.Match.World;
        Landscape land = Landscape.Of(world.Map);
        (int beds, int wrong) = next.Now.CountBeds(world.Map);
        int house = Enumerable.Range(0, next.Now.Count).First(i => next.Now.Alive[i] && next.Now.Kind[i] == Mover.Fixed && !next.Now.Legs[i] && !next.Now.Floats[i]);
        float stood = next.Now.Place[house].Y;
        for (int x = -12; x <= 12; x++) for (int z = -12; z <= 12; z++) land.Raise(land.PointAt(world.X[house] / 1000 + x, world.Y[house] / 1000 + z), stood + 5);
        next.SkipTo(next.Now.Tick + 3);
        await Frames(4);
        (int after, int wrongAfter) = next.Now.CountBeds(world.Map);
        Check("buildings stand on the ground as it is, also when it has changed", beds > 0 && wrong == 0 && after > 0 && wrongAfter == 0 && next.Now.Place[house].Y > stood + 3, $"{beds} {wrong} {after} {wrongAfter} {stood} {next.Now.Place[house].Y}");

        // Tracks and foam are painted beside the drawing: the same comes out as when each one is painted at once.
        Trails late = new(land), atOnce = new(land);
        foreach (Trails trails in (Trails[])[late, atOnce]) { trails.Stain(new Vector3(160, 0, 160), 40, true, 100); trails.Settle(); }
        await Frames(60); // how deep it is there comes a moment later
        foreach (Trails trails in (Trails[])[late, atOnce])
            for (int tick = 0; tick < 40; tick++)
            {
                for (int unit = 0; unit < 6; unit++) { trails.Follow(unit, unit % 2 == 0 ? Mover.Tank : Mover.Ship, 1200, new Vector3(130 + tick * 1.5f, 0, 140 + unit * 8), 1.5f, 0.2f); if (trails == atOnce) trails.Settle(); }
                if (tick % 5 == 0) trails.Stain(new Vector3(150 + tick, 0, 155), 9, tick % 2 == 0, 230);
                if (trails == atOnce) trails.Settle();
                trails.Fade(1);
                if (trails == atOnce) trails.Settle();
            }
        Check("tracks painted beside the drawing are the same", late.Settle() == atOnce.Settle() && late.Settle() != new Trails(land).Settle());

        // A way that tanks took again and again is seen for the whole match, but not where the sea comes.
        Vector2 dry = default, beach = default;
        for (int x = 100; x < land.MapWide - 100 && (dry == default || beach == default); x += 7)
            for (int z = 100; z < land.MapHigh - 100; z += 7)
            {
                float high = land.HeightAt(x, z), other = land.HeightAt(x + 24, z);
                if (Math.Min(high, other) > Landscape.FloodLine + 1) dry = new(x, z);
                else if (Math.Max(high, other) < Landscape.FloodLine - 0.6f && Math.Min(high, other) > 0.6f) beach = new(x, z);
            }
        var roads = new Trails(land);
        foreach (Vector2 way in (Vector2[])[dry, beach]) foreach (int along in (int[])[0, 12, 24]) roads.Stain(new Vector3(way.X + along, 0, way.Y), 2, true, 1); // the way may lie in two squares, and both must know their depth
        roads.Settle();
        for (int wait = 0; wait < 600 && !roads.KnowsDepth; wait++) await Frames(2); // it comes a moment later, and later still on a busy computer
        for (int pass = 0; pass < 12; pass++)
            for (int step = 0; step < 40; step++)
                foreach ((int unit, Vector2 way) in (ReadOnlySpan<(int, Vector2)>)[(0, dry), (1, beach)]) roads.Follow(unit, Mover.Tank, 1200, new Vector3(way.X + step * 0.6f, land.HeightAt(way.X, way.Y), way.Y), Mathf.Pi / 2, -5);
        roads.Settle();
        int fresh = roads.TrackAt(dry.X + 12, dry.Y + 2.1f);
        for (int tick = 0; tick < 1100; tick++) { roads.Fade(0); if (tick % 200 == 0) roads.Settle(); }
        roads.Settle();
        (int stays, int washed) = (roads.TrackAt(dry.X + 12, dry.Y + 2.1f), roads.TrackAt(beach.X + 12, beach.Y + 2.1f));
        Check("tracks stay faintly on dry ground, and not on the beach", fresh > 150 && stays is > 40 and < 100 && washed == 0, $"{fresh} {stays} {washed} {dry} {beach}");
        foreach (string program in (string[])["ground_paint", "fog_smooth"]) Check($"the program {program} is without a mistake", GD.Load<RDShaderFile>($"res://{program}.glsl").GetSpirV() is { CompileErrorCompute: "" });

        // The other lands: each has a sign and a name of its own, it is there and it goes, and gold is left.
        foreach ((string map, WildKind kind, int middle) in new[] { ("Northern Fjords", WildKind.Slide, 8), ("Coral Isles", WildKind.Whirl, 40), ("Salt Coast", WildKind.Sand, 42), ("Storm Coast", WildKind.Ship, 87), ("Amber Estuary", WildKind.Fire, 40) })
        {
            Battle other = main.StartMatch(MatchSetup.Bases(Seed).With("france", "russia") with { Map = map, MapKnown = true });
            await Frames(2);
            other.WakeLand(0, 100 * second);
            Upheaval event_ = other.Match.Wild.All[0];
            other.SkipTo(event_.Told + 2 * second);
            await Until(() => main.Hud!.Part<WildSign>().Shown != null, 30);
            bool told = main.Hud!.Part<WildSign>().Shown is { Lasts: false } shown && shown.Kind == kind;
            other.LookAt(new Vector2(event_.X, event_.Y) / 1000);
            other.SkipTo(event_.From + middle * second);
            await Until(() => main.Hud!.Part<WildSign>().Shown is { Lasts: true }, 60);
            await Frames(3);
            Shoot($"wild-{kind}");
            bool lasts = main.Hud!.Part<WildSign>().Shown is { Lasts: true };
            other.SkipTo(event_.Until + second);
            await Until(() => main.Hud!.Part<WildSign>().Shown == null, 60);
            Check($"{kind}: told, there and over, and gold is left", told && lasts && main.Hud!.Part<WildSign>().Shown == null && other.Match.Gold[^1].Left > 0, $"{told} {lasts} {main.Hud!.Part<WildSign>().Shown} {other.Match.Gold[^1].Left}");
            if (kind == WildKind.Fire) Check("the wood lies down", other.TreesDown > 60, $"{other.TreesDown}");
            Check($"{kind}: it has a name", WildSign.NameOf(kind).Length > 3 && WildSign.NameOf(kind) != WildSign.NameOf(WildKind.Volcano));
        }
    }
}
