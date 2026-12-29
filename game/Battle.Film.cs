using Godot;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// A battle that is filmed: the camera is moved by somebody else, and nothing is drawn that only helps a player. See Film.cs and docs/film.md.
public partial class Battle
{
    public bool Filmed => Replay is { Filmed: true };

    /// <summary>What a film of this match is made from, when it is over. Not for a match of two computers that somebody only watched.</summary>
    internal (ReplayHead Head, Tape Tape)? FilmTape() => Lent ?? (_demo || Replay != null || Match.Winner < 0 ? null : Taped());
    /// <summary>Development only: the tape that this battle is played from.</summary>
    internal (ReplayHead Head, Tape Tape)? Lent { get; init; }

    /// <summary>What stands around for players goes: rings, beams, areas of danger. Then the light.</summary>
    private void DressForFilm()
    {
        HudHidden = true;
        _ringDraw.Visible = false;
        foreach (VentModel vent in _vents) vent.Undress();
        foreach (MeshInstance3D ring in GetChildren().OfType<PlaceMark>().SelectMany(m => m.GetChildren().OfType<MeshInstance3D>())) ring.Layers = 0;
        foreach (HarbourMark mark in _harbours) mark.Undress();
        Strikes.Plain = _vehicles.Fine = true;
        if (IsInstanceValid(_boonView)) _boonView.Plain = true; // only when there are powers
        _terrain.LightForFilm(_night == null ? null : NightView.DarkAt(Match.World.Day, Match.World.Tick), clear: Match.Isle != null);
        // Without fog of war nothing changes. With it, who was not seen stays unseen, only the clouds are away.
        if (Fog != null) RenderingServer.GlobalShaderParameterSet("fog_on", 0f);
        Camera.Attributes = new CameraAttributesPractical { DofBlurAmount = 0.036f };
        FollowDirector();
    }

    private void FollowDirector()
    {
        if (Replay!.Eye is not { } eye) return;
        float away = eye.Place.DistanceTo(eye.Target);
        // The rest of the game asks for the place it looks at and how far away it is: how fine the models are, what is heard, how far shadows reach.
        _focus = eye.Target with { Y = 0 };
        _zoom = _wantedZoom = Mathf.Clamp(away * 1.25f, 95, 330);
        Vector3 ahead = (eye.Target - eye.Place) with { Y = 0 };
        _yaw = Mathf.Atan2(-ahead.X, -ahead.Z);
        // The width of the picture is the same on every screen, and the bars leave the same part of it.
        Camera.KeepAspect = Camera3D.KeepAspectEnum.Width;
        Camera.Fov = Mathf.RadToDeg(2 * Mathf.Atan(Mathf.Tan(Mathf.DegToRad(eye.Fov / 2)) * 16 / 9));
        Camera.LookAtFromPosition(eye.Place, eye.Target);
        if (!WaitsForTicks) Camera.Position += Shaking * Math.Min(1, away / 160); // the camera of the first screen's film stands still: what does not move costs no data
        if (WaitsForTicks) _terrain.Scenery?.Reach(4); // and nothing in it changes its shape before one's eyes
        if (Camera.Attributes is not CameraAttributesPractical lens) return;
        // Far things are soft behind something near, and a long lens blurs more. A view over the land is sharp everywhere.
        bool soft = Graphics.Level is not (Quality.Low or Quality.Medium) && RenderingServer.GetCurrentRenderingMethod() == "forward_plus" && eye.Sharp < 75;
        (lens.DofBlurFarEnabled, lens.DofBlurFarDistance, lens.DofBlurFarTransition) = (soft, eye.Sharp * 1.7f + 10, eye.Sharp * 3 + 30);
    }

    /// <summary>
    /// Plays a little without a picture, so that there is smoke in the air and foam behind the ships when the black goes. Call it before the
    /// battle is seen for the first time.
    /// </summary>
    internal void RunIn(int steps, double delta)
    {
        for (int n = 0; n < steps; n++) { _clock += delta; AdvanceMatch(delta); Draw((float)delta); }
    }

    /// <summary>The time of the match that is on the screen, in ticks.</summary>
    public double TickNow => Now.Tick - 1 + Math.Clamp(_sinceTick / TickLength, 0, 1);
}
