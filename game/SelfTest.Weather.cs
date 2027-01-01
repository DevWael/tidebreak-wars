using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=weather: the choice before the match, the sign beside the clock, its card, and what the picture does.
public partial class SelfTest
{
    private async Task CheckWeather()
    {
        Check("a new player has weather sometimes", MatchChoice.Weather == WeatherChoice.Sometimes && MatchChoice.Setup(1).Weather == WeatherChoice.Sometimes);
        await Press("Rules");
        await Frames(3);
        Shoot("weather-rules");
        await Turn("RuleWeatherMore");
        await Frames(2);
        Check("the rules with the choice of the weather fit the screen", Fits());
        await Press("Done");
        await Frames(3);
        Shoot("weather-setup");
        Check("the choice stands on the set-up screen, and it fits", Find<Label>(main).Any(l => l.IsVisibleInTree() && Plain(l).Contains("Weather often")) && Fits());
        MatchChoice.LoadAgain();
        Check("the choice is kept, and the match gets it", MatchChoice.Weather == WeatherChoice.Often && MatchChoice.Setup(5) is { Weather: WeatherChoice.Often } && MatchChoice.Setup(5).Survival == false);
        MatchChoice.SetWeather(WeatherChoice.Sometimes);

        foreach ((string map, WeatherKind kind) in new[] { ("Storm Coast", WeatherKind.Rain), ("Storm Coast", WeatherKind.Fog), ("Northern Fjords", WeatherKind.Snow), ("Salt Coast", WeatherKind.Sand) }) await CheckKind(map, kind, map != "Storm Coast" || kind == WeatherKind.Rain);

        Battle clear = main.StartMatch(MatchSetup.Bases(Seed).With("france", "russia") with { Map = "Storm Coast" });
        clear.SkipTo(400 * Tide.TicksPerSecond);
        await Frames(4);
        Check("without weather there is no sign and nothing in the air", main.Hud!.Part<WeatherSign>().Shown.Kind == WeatherKind.Clear && clear.Weather is { InTheAir: 0, Now.Strength: 0 });
    }

    private async Task CheckKind(string map, WeatherKind kind, bool shoots)
    {
        string name = kind.ToString(), id = MapFile.Plan(map).Id;
        ulong seed = Enumerable.Range(1, 200).Select(n => (ulong)n).First(s => new WeatherClock(WeatherChoice.Often, s, id).Spells[0].Kind == kind);
        Battle battle = main.StartMatch(MatchSetup.Bases(seed).With("france", "russia") with { Map = map, Weather = WeatherChoice.Often });
        WeatherSign sign = main.Hud!.Part<WeatherSign>();
        World world = battle.Match.World;
        Spell spell = world.Sky.Spells[0];
        const int second = Tide.TicksPerSecond;
        battle.SkipTo(spell.From - WeatherClock.Told - 2 * second);
        await Frames(3);
        bool early = sign.Shown.Kind != WeatherKind.Clear;
        battle.SkipTo(spell.From - WeatherClock.Told + 2 * second);
        await Until(() => sign.Shown.Kind == kind, 30);
        Check($"{name}: the sign comes a minute before, and not earlier", !early && sign.Shown is { Lasts: false, Time: "0:58" or "0:57" or "0:56" } && sign.Shown.Kind == kind, $"{early} {sign.Shown}");
        Rect2 frame = main.Hud!.MapFrame;
        Check($"{name}: it stands between the clock and the map", !sign.Box.Intersects(main.Hud!.Part<TideClock>().Box) && !sign.Box.Intersects(frame) && sign.Box.End.X < GetViewport().GetVisibleRect().Size.X, $"{sign.Box} {frame}");
        if (shoots) Shoot($"weather-{name}-soon");
        Video.Set(Setting.InterfaceSize, 4, save: false);
        await Frames(3);
        Check($"{name}: also with the largest text", !sign.Box.Intersects(main.Hud!.Part<TideClock>().Box) && !sign.Box.Intersects(main.Hud!.MapFrame), $"{sign.Box} {main.Hud!.MapFrame}");
        Video.Set(Setting.InterfaceSize, 2, save: false);
        await Frames(3);
        int unit = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Kind[i] == Mover.Land && world.Player[i] == Battle.Player || i == world.Count - 1);
        int speed = world.SpeedOf(unit);
        battle.SkipTo(spell.From + 40 * second);
        await Until(() => sign.Shown.Lasts && battle.Weather.Now.Strength > 0.9f, 60);
        Check($"{name}: then it is there, on the clock and in the picture", sign.Shown.Lasts && battle.Weather.Now is { Strength: > 0.9f } now && now.Kind == kind && battle.Weather.InTheAir > 0 == (kind != WeatherKind.Fog), $"{sign.Shown} {battle.Weather.Now} {battle.Weather.InTheAir}");
        Check($"{name}: it takes speed", world.SpeedOf(unit) == speed * (world.Kind[unit] == Mover.Land ? Toll.Of(kind).Speed : 100) / 100, $"{speed} {world.SpeedOf(unit)}");
        Vector2 at = GetViewport().GetScreenTransform() * sign.Box.GetCenter();
        Input.WarpMouse(at);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        await Until(() => main.Hud!.Part<Tooltip>().Said != "", 120);
        await Frames(2);
        Check($"{name}: its card says its name", main.Hud!.Part<Tooltip>().Said.StartsWith(WeatherSign.NameOf(kind)), main.Hud!.Part<Tooltip>().Said);
        Shoot($"weather-{name}");
        int many = battle.Weather.InTheAir;
        if (kind != WeatherKind.Fog)
        {
            Video.Set(Setting.Weather, 0, save: false);
            await Frames(3);
            Check($"{name}: the setting calms it down", battle.Weather.InTheAir < many * 0.7f && battle.Weather.InTheAir > 0, $"{many} {battle.Weather.InTheAir}");
            if (Video.Preset is >= 0 and var level) { Video.SetPreset(level, save: false); Check($"{name}: a preset leaves it calm", Video.Get(Setting.Weather) == 0); }
            Video.Set(Setting.Weather, 1, save: false);
        }
        battle.SkipTo(spell.Until + 2 * second);
        await Until(() => sign.Shown.Kind == WeatherKind.Clear, 30);
        Check($"{name}: when it is over the sign goes", sign.Shown.Kind == WeatherKind.Clear && world.SpeedOf(unit) == speed, $"{sign.Shown}");
    }
}
