using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only, until the match itself hides the map: tools/look.sh with --fog shows what the blue side would
/// know at each moment. Enemies are not hidden yet.
/// </summary>
public static class FogTrial
{
    private static TeamView _view = null!;
    private static Fog? _fog;

    public static void SkipTo(Battle battle, int tick)
    {
        World world = battle.Match.World;
        if (_fog == null)
        {
            _view = new TeamView(world, Battle.Player, new Sightlines(world.Map), OS.GetCmdlineUserArgs().Contains("--known") ? MapRule.MapKnown : MapRule.Hidden);
            battle.AddChild(_fog = new Fog());
            var layer = new CanvasLayer { Layer = 1 };
            battle.AddChild(layer);
            layer.AddChild(new TextureRect { Texture = _fog.MapLayer, Position = new Vector2(20, 20), Size = new Vector2(336, 300) });
        }
        while (world.Tick < tick && battle.Match.Winner < 0) { world.Events.Clear(); battle.Match.Step(); _view.Look(); }
        _fog.Read(_view.Vision);
        _fog.Settle();
        // Some ground is half drawn, to see the ink run.
        if (OS.GetCmdlineUserArgs().Contains("--fresh")) for (int t = 0; t < 60; t++) { world.Events.Clear(); battle.Match.Step(); _view.Look(); _fog.Read(_view.Vision); _fog.Fade(0.05f); }
        _fog.PaintMap();
    }
}
