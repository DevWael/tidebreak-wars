using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=night: the choice before the match, the sign beside the clock, its card, and the light of the hours.
public partial class SelfTest
{
    private async Task CheckNight()
    {
        Check("a new player plays by day", MatchChoice.Day == DayChoice.Day && MatchChoice.Setup(1).Hour == DayChoice.Day);
        await Press("Rules");
        await Frames(2);
        await Turn("RuleDayLess");
        await Frames(2);
        Shoot("night-rules");
        Check("the rules with the choice of the hour fit the screen", Fits());
        await Press("Done");
        await Frames(3);
        Shoot("night-setup");
        Check("the choice stands on the set-up screen, and it fits", Find<Label>(main).Any(l => l.IsVisibleInTree() && Plain(l).Contains("Day and night")) && Fits());
        MatchChoice.LoadAgain();
        Check("the choice is kept, and the match gets it", MatchChoice.Day == DayChoice.Changing && MatchChoice.Setup(5).Hour == DayChoice.Changing);
        MatchChoice.SetDay(DayChoice.Day);

        Battle day = main.StartMatch(MatchSetup.Bases(Seed).With("france", "russia") with { Map = "Storm Coast" });
        await Frames(3);
        bool low = day.Dawn > 0;
        day.SkipTo(8 * 60 * Tide.TicksPerSecond); // a match by day begins in the light of the morning: see SelfTest.Sea.cs
        await Frames(3);
        float noon = day.SunNow;
        Color sky = day.SkyNow;
        Check("by day there is no sign and no night, only a morning", low && day.Dawn == 0 && main.Hud!.Part<DaySign>().Shown == null && day.Night == null);

        const int second = Tide.TicksPerSecond;
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed).With("france", "russia") with { Map = "Storm Coast", Hour = DayChoice.Changing });
        DaySign sign = main.Hud!.Part<DaySign>();
        battle.SkipTo(20 * second);
        await Until(() => sign.Shown != null, 30);
        Check("it begins by day, with the light of every other match", sign.Shown is { Light: Daylight.Day, Time: "4:40" or "4:39" or "4:38" } && battle.Night is { Dark: 0, Lit: 0 } && Mathf.IsEqualApprox(battle.SunNow, noon) && (battle.SkyNow.IsEqualApprox(sky) || RenderingServer.GetCurrentRenderingMethod() != "gl_compatibility"), $"{sign.Shown} {battle.Night?.Dark} {battle.SunNow} {noon}");
        battle.SkipTo((DayClock.DuskAt + DayClock.NightAt) / 2);
        await Until(() => sign.Shown?.Light == Daylight.Dusk, 30);
        Check("then comes dusk", sign.Shown?.Light == Daylight.Dusk && battle.Night!.Dark is > 0.3f and < 0.8f, $"{sign.Shown} {battle.Night!.Dark}");
        Shoot("night-dusk");
        battle.SkipTo(DayClock.NightAt + 5 * second);
        await Until(() => sign.Shown?.Light == Daylight.Night, 30);
        await Frames(2);
        Check("then the night, with lamps in the base", sign.Shown?.Light == Daylight.Night && battle.Night is { Dark: 1, Lit: > 3 } && battle.SunNow < noon * 0.6f, $"{sign.Shown} {battle.Night!.Dark} {battle.Night.Lit} {battle.SunNow}");
        Check("the lamps lie under what the player sees", battle.Night!.Area.HasPoint(new Vector2(battle.StartView.X, battle.StartView.Z)), $"{battle.Night.Area}");
        Shoot("night-night");
        Rect2 frame = main.Hud!.MapFrame;
        foreach (int size in new[] { 4, 2 })
        {
            Video.Set(Setting.InterfaceSize, size, save: false);
            await Frames(3);
            Check($"the sign is beside the clock, size {size}", !sign.Box.Intersects(main.Hud!.Part<TideClock>().Box) && !sign.Box.Intersects(main.Hud!.MapFrame) && sign.Box.Position.X >= 0 && !main.Hud!.Part<ResourcePanel>().Touches(sign.Box), $"{sign.Box}");
            if (size == 4) Shoot("night-largest");
        }
        Vector2 at = GetViewport().GetScreenTransform() * sign.Box.GetCenter();
        Input.WarpMouse(at);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        await Until(() => main.Hud!.Part<Tooltip>().Said != "", 120);
        await Frames(2);
        Check("its card says its name", main.Hud!.Part<Tooltip>().Said.StartsWith("Night"), main.Hud!.Part<Tooltip>().Said);
        Shoot("night-card");

        battle = main.StartMatch(MatchSetup.Bases(Seed).With("france", "russia") with { Map = "Storm Coast", Hour = DayChoice.Night });
        await Frames(4);
        battle.SkipTo(40 * second);
        await Frames(2);
        battle.Paused = true;
        await Frames(3);
        int before = battle.Night!.Lit;
        await Frames(40);
        Check("in a pause no light is added", battle.Night.Lit == before, $"{before} {battle.Night.Lit}");
        battle.Paused = false;
        // The new battle of a jump enters before the old one is gone.
        NightView old = battle.Night;
        battle = main.StartMatch(battle.Match.Setup);
        await Until(() => !IsInstanceValid(old), 60);
        await Frames(2);
        Check("the next night keeps its lamps when the last one goes", battle.Night is { IsShown: true, Lit: > 0 });
        Check("a night that stays has a sign without a time", main.Hud!.Part<DaySign>().Shown is { Light: Daylight.Night, Time: "" } && battle.Night is { Dark: 1 });
    }
}
