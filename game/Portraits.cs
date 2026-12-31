using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: takes the pictures of the units for the unit card and the menus from their 3D models.
/// --portraits=FOLDER saves one PNG for each model; tools/portraits.sh turns them into game/assets/portraits.
/// --views shows each model from four sides instead, for those who build them: tools/model_views.sh.
/// </summary>
public partial class Portraits(string folder) : Node3D
{
    // The pictures are twice as wide as high, because the tiles of the build menu are. The piece stands in the middle part.
    private static readonly Vector2I Size = new(504, 420), Whole = new(840, 420);

    private static ShaderMaterial Painted(string code) => new() { Shader = new Shader { Code = code } };

    private const string Evening = """
        uniform float cool = 0.0;
        vec3 evening(vec2 uv) {
            const float line = 0.33;
            float wave = sin(uv.x * 7.0 + 1.0) * 0.5 + sin(uv.x * 17.0) * 0.25;
            vec3 sky = mix(vec3(0.030, 0.075, 0.125), vec3(0.43, 0.23, 0.115), pow(clamp(uv.y / line, 0.0, 1.0), 2.2));
            // Long thin clouds, lit from below, and the glow of the sun at the right.
            float band = smoothstep(0.35, 0.9, sin(uv.y * 52.0 + wave * 1.6) * 0.5 + 0.5) * smoothstep(0.0, 0.2, uv.y) * (1.0 - smoothstep(0.22, line, uv.y));
            sky = mix(sky, vec3(0.30, 0.17, 0.12), band * 0.35);
            sky += vec3(0.42, 0.22, 0.08) * exp(-dot((uv - vec2(0.78, line)) * vec2(1.6, 4.5), (uv - vec2(0.78, line)) * vec2(1.6, 4.5)) * 5.0);
            float down = (uv.y - line) / (1.0 - line);
            vec3 water = mix(vec3(0.25, 0.17, 0.115), vec3(0.030, 0.085, 0.105), smoothstep(0.0, 0.16, down));
            // Pale stone needs a blue hour behind it: only the glow at the horizon stays warm.
            vec3 dusk = mix(vec3(0.012, 0.040, 0.085), vec3(0.070, 0.210, 0.300), pow(clamp(uv.y / line, 0.0, 1.0), 1.6)) + vec3(0.05, 0.10, 0.12) * band * 0.35;
            dusk += vec3(0.40, 0.20, 0.07) * exp(-dot((uv - vec2(0.80, line)) * vec2(2.2, 8.0), (uv - vec2(0.80, line)) * vec2(2.2, 8.0)) * 5.0);
            sky = mix(sky, dusk, cool);
            water = mix(water, mix(vec3(0.055, 0.150, 0.200), vec3(0.012, 0.045, 0.065), smoothstep(0.0, 0.20, down)), cool);
            return mix(sky, water, smoothstep(line - 0.006, line + 0.006, uv.y));
        }
        """;

    private const string Backdrop = "shader_type spatial; render_mode unshaded, fog_disabled, shadows_disabled, cull_disabled;" + Evening + """
        void vertex() { POSITION = vec4(VERTEX.xy, 0.000001, 1.0); }
        void fragment() { ALBEDO = evening(SCREEN_UV); }
        """;

    private const string Ground = "shader_type spatial; render_mode fog_disabled;" + Evening + """
        uniform float far = 20.0;
        uniform float sea = 0.0;
        varying vec3 place;
        float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
        float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
        float cloud(vec2 p) { return noise(p) * 0.55 + noise(p * 2.1 + 7.0) * 0.3 + noise(p * 4.3 + 3.0) * 0.15; }
        float swell(vec2 p) { return cloud(p * vec2(3.0, 9.0) + cloud(p * 2.0)); }
        void vertex() { place = VERTEX; }
        void fragment() {
            vec2 at = place.xz / far * 6.0;
            // Pools that the sea has left lie across the sand.
            float pool = smoothstep(0.44, 0.68, cloud(at * vec2(0.8, 1.9) + 4.0));
            float grain = cloud(at * 5.0);
            vec3 sand = mix(vec3(0.040, 0.024, 0.014), vec3(0.078, 0.047, 0.027), grain);
            sand = mix(sand, sand * vec3(0.30, 0.55, 0.85), cool);
            vec3 flats = mix(sand, vec3(0.022, 0.030, 0.034), pool * 0.8);
            float rise = swell(at);
            vec3 water = mix(vec3(0.004, 0.022, 0.034), vec3(0.018, 0.075, 0.092), rise);
            vec2 tilt = sea > 0.5 ? vec2(swell(at + vec2(0.03, 0.0)) - rise, swell(at + vec2(0.0, 0.03)) - rise) * 5.0 : vec2(cloud(at * 5.0 + vec2(0.1, 0.0)) - grain, cloud(at * 5.0 + vec2(0.0, 0.1)) - grain) * (1.0 - pool) * 1.2;
            NORMAL = normalize((VIEW_MATRIX * vec4(normalize(vec3(-tilt.x, 1.0, -tilt.y)), 0.0)).xyz);
            float haze = 1.0 - smoothstep(0.37, 0.52, SCREEN_UV.y);
            ALBEDO = mix(flats, water, sea) * (1.0 - haze);
            ROUGHNESS = mix(mix(0.95, 0.35, pool), 0.25, sea);
            SPECULAR = mix(0.2, 0.4, sea) * (1.0 - haze);
            EMISSION = evening(SCREEN_UV) * haze;
        }
        """;

    // How a unit is turned, where it differs from the others.
    private static readonly Dictionary<string, float> Turns = new() { ["lamplighter"] = 0.74f, ["pike"] = 0.74f, ["nightjar"] = 0.95f, ["ghost"] = 0.95f, ["zeppelin"] = 0.8f, ["clay-guard"] = 0.85f, ["blade-dancer"] = 0.55f };

    // From how high the camera looks, as a share of how far away it stands. Flat ones from higher up, or one sees only their edge.
    private static readonly Dictionary<string, float> Steep = new() { ["casting-pit"] = 0.62f, ["deep-cradle"] = 0.42f, ["missile-silo"] = 0.52f, ["concord-airfield"] = 0.52f, ["field-hospital"] = 0.52f, ["snare"] = 0.62f, ["ninelink"] = 0.42f, ["ghost"] = 0.62f, ["nightjar"] = 0.58f, ["arrow"] = 0.58f, ["swallow"] = 0.58f, ["solar-ibis"] = 0.58f, ["dragon-kite"] = 0.58f };

    // High ones need more room above. In m.
    private static readonly Dictionary<string, float> Towers = new() { ["deep-cradle"] = 23, ["casting-pit"] = 21, ["lens-tower"] = 14, ["shield-dome"] = 9, ["harpoon-pier"] = 8, ["pulse-array"] = 8, ["vanishing-gun"] = 7, ["field-turret"] = 5, ["iron-watch"] = 8, ["crystal-spire"] = 9, ["windmill-coil"] = 17, ["storm-coil"] = 13, ["siege-mortar"] = 10, ["fire-gate"] = 6, ["winter-tower"] = 13, ["firework-battery"] = 7, ["pharos"] = 22, ["tunnel-gun"] = 11, ["falcon-loft"] = 14, ["concord-extractor"] = 15, ["concord-radar"] = 19, ["concord-navalyard"] = 17, ["concord-sentinel"] = 8, ["concord-power"] = 12, ["concord-skyguard"] = 9, ["high-dam"] = 26, ["orbital-uplink"] = 16, ["thunder-gun"] = 13, ["bomber-base"] = 14, ["submarine-pen"] = 22, ["concord-halo"] = 28, ["monsoon-tower"] = 27, ["dragon-battery"] = 15, ["ash-mast"] = 22, ["drone-hive"] = 19, ["ironward-bastion"] = 29, ["ironward-furnace"] = 21, ["ironward-extractor"] = 14, ["ironward-foundry"] = 20, ["ironward-hall"] = 13, ["ironward-techworks"] = 18, ["ironward-mast"] = 38, ["ironward-flak"] = 17, ["ironward-drydock"] = 19, ["oil-rig"] = 26, ["lighthouse"] = 28, ["field-hospital"] = 8, ["radio-mast"] = 25, ["fort-gun"] = 5, ["concord-goldworks"] = 17, ["ironward-goldworks"] = 19, ["concord-oilworks"] = 15, ["ironward-oilworks"] = 15 };
    internal static float TallOf(UnitType type) => Towers.GetValueOrDefault(type.Model, Math.Max(type.Wide, type.Deep) * 0.7f);

    // What must be free around the piece.
    private const float AtSides = 0.06f, AboveAndBelow = 0.08f;

    /// <summary>
    /// Moves the camera until the piece fills the picture and nothing of it is cut off, whatever its shape: it is taken before nothing,
    /// and what is not empty is the piece. Thin things such as aerials may stand out of the tile, but not out of the picture.
    /// </summary>
    /// <param name="draw">Draws the piece for one moment.</param>
    /// <param name="share">How much of the height counts, from above: a single man is shown from the knees up, so that one sees his face.</param>
    /// <param name="tile">How much of it, from above, a flat tile has to show.</param>
    private async Task Frame(SubViewport picture, Camera3D camera, Node3D[] around, string name, Vector3 looks, float down, float far, Action<float> draw, float share = 1, bool sea = false, float tile = 1)
    {
        Vector3 back = new Vector3(0, down, 1).Normalized();
        far *= 1.5f;
        foreach (Node3D thing in around) thing.Visible = false;
        picture.TransparentBg = true;
        // What is under water is not seen: there a sheet of one colour lies, which counts as nothing.
        var water = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(900, 900), Material = Painted("shader_type spatial; render_mode unshaded, fog_disabled, shadows_disabled; void fragment() { ALBEDO = vec3(1.0, 0.0, 1.0); }") }, Visible = sea };
        picture.AddChild(water);
        for (int round = 0; round < 12; round++)
        {
            camera.LookAtFromPosition(looks + back * far, looks);
            for (int n = 0; n < 3; n++)
            {
                draw(round == 0 ? 0.05f : 0); // later it holds still, or wings would beat while they are measured
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            Image seen = picture.GetTexture().GetImage();
            (Rect2 all, Rect2 body) = Outline(seen, sea);
            if (all.Size.X <= 0) { GD.PrintErr($"nothing to be seen: {name}"); break; }
            if (all.Position.X <= 0 || all.Position.Y <= 0 || all.End.X >= 1 || all.End.Y >= 1) { far *= round == 0 ? 1.4f : 1.06f; continue; } // more of it may lie outside
            if (OS.GetCmdlineUserArgs().Contains("--told")) GD.Print($"{name} {round}: {far:0.0} m, all {all}, body {body}");
            float fits = Math.Max(Math.Max(body.Size.X / (1 - 2 * AtSides), body.Size.Y / (1 - 2 * AboveAndBelow)), Math.Max(all.Size.X, all.Size.Y) / 0.95f);
            // The middle of the body, unless something thin would then be cut off.
            float reach = 0.475f * fits;
            Vector2 middle = body.GetCenter();
            middle = new Vector2(Math.Max(all.End.X - reach, Math.Min(middle.X, all.Position.X + reach)), Math.Max(all.End.Y - reach, Math.Min(middle.Y, all.Position.Y + reach))); // no Clamp: when it just fits, rounding can turn the two round
            float high = 2 * far * Mathf.Tan(Mathf.DegToRad(camera.Fov / 2)), wide = high * Size.X / Size.Y;
            looks += camera.Basis.X * (middle.X - 0.5f) * wide - camera.Basis.Y * (middle.Y - 0.5f) * high;
            far *= fits;
            if (Math.Abs(fits - 1) < 0.01f && middle.DistanceTo(Vector2.One / 2) < 0.005f) break;
        }
        if (share < 1)
        {
            // From the top of the frame to the lower edge of the picture there is room for this share of him. The piece fills the frame by now.
            float closer = (1 - 2 * AboveAndBelow) * share / (1 - AboveAndBelow), high = 2 * far * Mathf.Tan(Mathf.DegToRad(camera.Fov / 2));
            looks += camera.Basis.Y * high * (0.5f - AboveAndBelow) * (1 - closer);
            far *= closer;
        }
        camera.LookAtFromPosition(looks + back * far, looks);
        // Where it stands goes into game/PortraitFrames.cs, so that every tile can take the part that shows it whole. Of soldiers the upper part is enough: one knows them by head and weapon.
        picture.Size = Whole;
        for (int n = 0; n < 3; n++)
        {
            draw(0);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        Rect2 stands = Outline(picture.GetTexture().GetImage(), sea).Body;
        stands.Size = stands.Size with { Y = stands.Size.Y * tile };
        using (var frames = new StreamWriter($"{folder}/frames.txt", true)) frames.WriteLine(FormattableString.Invariant($"{name} {stands.Position.X:0.000} {stands.Position.Y:0.000} {stands.Size.X:0.000} {stands.Size.Y:0.000}"));
        picture.TransparentBg = false;
        water.QueueFree();
        foreach (Node3D thing in around) thing.Visible = true;
    }

    /// <summary>Where something is in a picture with nothing around it, as shares of the picture: everything, and what is thicker than an aerial.</summary>
    private static (Rect2 All, Rect2 Body) Outline(Image seen, bool sea)
    {
        const int thin = 5;
        seen.Convert(Image.Format.Rgba8);
        byte[] points = seen.GetData();
        int wide = seen.GetWidth(), high = seen.GetHeight();
        int[] across = new int[wide], along = new int[high];
        for (int y = 0; y < high; y++)
            for (int x = 0; x < wide; x++)
            {
                int at = (y * wide + x) * 4;
                if (points[at + 3] <= 40 || sea && Math.Min(points[at], points[at + 2]) > points[at + 1] + 60) continue;
                across[x]++;
                along[y]++;
            }
        Rect2 Of(int least)
        {
            int left = Array.FindIndex(across, n => n >= least), right = Array.FindLastIndex(across, n => n >= least), top = Array.FindIndex(along, n => n >= least), low = Array.FindLastIndex(along, n => n >= least);
            return left < 0 || top < 0 ? default : new Rect2(left / (float)wide, top / (float)high, (right + 1 - left) / (float)wide, (low + 1 - top) / (float)high);
        }
        Rect2 all = Of(1), body = Of(thin);
        return (all, body.Size.X > 0 ? body : all);
    }

    // --models=NAME,NAME takes only these. "parade" is the picture of all units.
    private static readonly string[]? Wanted = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--models="))?[9..].Split(',');
    private static bool Wants(string model) => Wanted == null || Wanted.Contains(model);

    public override async void _Ready()
    {
        try { await Take(); } catch (Exception wrong) { GD.PrintErr(wrong); Beside.Quit(GetTree(), 1); } // or it would never end
    }

    private async Task Take()
    {
        var picture = new SubViewport { Size = Size, OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Msaa3D = Viewport.Msaa.Msaa4X };
        AddChild(picture);
        // One light for everybody, so that the pictures belong together: warm evening light from the front, a cool sky, and a pale light from behind that draws an edge around dark models.
        DirectionalLight3D[] lights =
        [
            new() { RotationDegrees = new Vector3(-38, -34, 0), LightColor = new Color("ffe2b8"), LightEnergy = 1.9f, ShadowEnabled = true },
            new() { RotationDegrees = new Vector3(-24, 152, 0), LightColor = new Color("ffeeda"), LightEnergy = 2.0f },
            new() { RotationDegrees = new Vector3(-20, -140, 0), LightColor = new Color("a8d4ff"), LightEnergy = 1.4f },
        ];
        foreach (DirectionalLight3D light in lights) picture.AddChild(light);
        Fog.LayGrain(); // the paint of a country gets its patches from it
        var air = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("0d2230"), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color("a9c0d2"), AmbientLightEnergy = 0.55f,
                TonemapMode = Godot.Environment.ToneMapper.Aces, TonemapExposure = 1.1f, TonemapWhite = 6, SsaoEnabled = true,
            };
        picture.AddChild(new WorldEnvironment { Environment = air });
        // The evening behind it is painted: sky, a line of light over the sea, and haze into which the ground fades.
        ShaderMaterial sky = Painted(Backdrop);
        var behind = new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(2, 2), Material = sky }, ExtraCullMargin = 10000, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        picture.AddChild(behind);
        ShaderMaterial ground = Painted(Ground);
        var floor = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(900, 900), Material = ground } };
        picture.AddChild(floor);
        sky.SetShaderParameter("cool", 1f);
        ground.SetShaderParameter("cool", 1f);
        var camera = new Camera3D { Fov = 26, Current = true };
        picture.AddChild(camera);
        // The haze begins behind the model, however far away it stands. Ships and docks stand in the sea, all others on the flats.
        void Clear(float far, Mover mover, bool sea = false) { floor.Position = Vector3.Down * (mover == Mover.Air ? far * 0.10f : 0); ground.SetShaderParameter("far", far); ground.SetShaderParameter("sea", sea || mover == Mover.Ship ? 1f : 0f); }
        bool post = OS.GetCmdlineUserArgs().Contains("--post");
        var units = new UnitModels(post: post);
        picture.AddChild(units);
        if (OS.GetCmdlineUserArgs().Contains("--views"))
        {
            await Views(picture, camera, units, ground, floor);
            Beside.Quit(GetTree());
            return;
        }
        if (OS.GetCmdlineUserArgs().Contains("--near"))
        {
            try { await Near(picture, camera, units, floor, air, lights); } catch (Exception wrong) { GD.PrintErr(wrong); } // or it would never end
            Beside.Quit(GetTree());
            return;
        }
        foreach (UnitType type in Catalogue.Standard.All.Where(t => !t.IsBuilding && UnitModels.Has(t.Model) && Wants(t.Model)).DistinctBy(t => t.Model))
        {
            float size = UnitModels.LengthOf(type), high = UnitModels.HeightOf(type);
            float turn = Turns.GetValueOrDefault(type.Model, type.Mover == Mover.Foot && type.Figures != 2 ? 0.75f : 0.62f), far = Math.Max(size, high) * 2.4f;
            // As on the field: what belongs to one country wears its paint.
            Paint.Wear(CoatOf(type));
            void Stand(float passes)
            {
                units.Begin(camera, passes);
                units.Draw(0, type, 0, 0, type.Mover == Mover.Ship ? Vector3.Down * 1.2f : Vector3.Zero, new Basis(Vector3.Up, turn), turn, turn - 0.25f, 0, 0, type.Figures);
                units.End();
            }
            float down = Steep.GetValueOrDefault(type.Model, type.Mover switch { Mover.Foot => 0.10f, Mover.Air => 0.44f, _ => 0.22f });
            await Frame(picture, camera, [floor, behind], type.Model, Vector3.Up * high * 0.45f, down, far, Stand, type.Mover == Mover.Foot && type.Figures <= 1 ? 0.8f : 1, type.Mover == Mover.Ship || type.Model == "sea-tigers", type.Mover != Mover.Foot || type.Model == "wind-rider" ? 1 : type.Figures <= 1 ? 0.75f : 0.66f);
            far = camera.Position.Z;
            Clear(far, type.Mover, type.Model == "sea-tigers");
            for (int n = 0; n < 4; n++)
            {
                Stand(0);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            picture.GetTexture().GetImage().SavePng($"{folder}/{(post ? "post-truck" : type.Model)}.png");
            picture.Size = Size;
        }
        var giants = new GiantModels();
        picture.AddChild(giants);
        foreach (UnitType type in Catalogue.Standard.All.Where(t => t.IsGiant && Wants(t.Model)))
        {
            // From lower down than the others, so that one feels how high it is.
            Paint.Wear(CoatOf(type));
            void Stand(float passes)
            {
                giants.Begin(camera, passes);
                giants.DrawStanding(type, 0.62f);
                giants.End();
            }
            float high = GiantModels.HeightOf(type.Model);
            await Frame(picture, camera, [floor, behind], type.Model, Vector3.Up * high * 0.47f, 0.13f, high * 2.4f, Stand);
            Clear(camera.Position.Z, type.Mover);
            for (int n = 0; n < 4; n++)
            {
                Stand(0);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            picture.GetTexture().GetImage().SavePng($"{folder}/{type.Model}.png");
            picture.Size = Size;
        }
        giants.Visible = false;
        picture.Size = Whole;
        await Upgrades(picture, camera, units, Clear);
        picture.Size = Size;
        units.Visible = false;
        // The two lights from behind draw the edges of machines. On the flat floors of buildings they would lie as a pale shine, also over lava.
        foreach (DirectionalLight3D light in lights[1..]) (light.LightSpecular, light.LightEnergy) = (0.1f, light.LightEnergy * 0.6f);
        var buildings = new BuildingModels();
        picture.AddChild(buildings);
        foreach (UnitType type in Catalogue.Standard.All.Where(t => t.IsBuilding && buildings.Has(t) && Wants(t.Model)).DistinctBy(t => t.Model))
        {
            // Flat ones are seen from higher up. Its front looks a little to the left.
            float size = Math.Max(type.Wide, type.Deep) * 2;
            Paint.Wear(CoatOf(type));
            void Stand(float passes)
            {
                buildings.Begin(camera, passes);
                buildings.Draw(0, type, 0, 0, Vector3.Zero, 0.5f, 0, false, false, works: true);
                buildings.End();
            }
            await Frame(picture, camera, [floor, behind], type.Model, Vector3.Up * TallOf(type) * 0.45f, Steep.GetValueOrDefault(type.Model, 0.30f), Math.Max(size, TallOf(type)) * 2.4f, Stand, sea: type.OnWater);
            Clear(camera.Position.Z, type.Mover, type.OnWater);
            for (int n = 0; n < 4; n++)
            {
                Stand(0);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            picture.GetTexture().GetImage().SavePng($"{folder}/{type.Model}.png");
            picture.Size = Size;
        }
        if (Wants("parade")) await Parade(picture, camera, air, units, buildings);
        Beside.Quit(GetTree());
    }

    /// <summary>What a country has alone wears its paint. What a union shares looks as it does for its first country.</summary>
    private static string CoatOf(UnitType type) => type.Army == "nato" ? "usa" : type.Army == "soviet" ? "russia" : type.Army;

    /// <summary>
    /// For those who build models: each one from the front, from behind, from above, and as small as on the field (3 times
    /// larger). --wear=COUNTRY paints it, --side=1 shows the enemy's, --burnt a wreck, --large twice the size.
    /// </summary>
    private async Task Views(SubViewport picture, Camera3D camera, UnitModels units, ShaderMaterial ground, MeshInstance3D floor)
    {
        string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        int side = Option("--side")?.ToInt() ?? 0;
        float burnt = OS.GetCmdlineUserArgs().Contains("--burnt") ? 0.95f : 0;
        Vector2I room = OS.GetCmdlineUserArgs().Contains("--large") ? Size * 2 : Size;
        picture.Size = room;
        var buildings = new BuildingModels();
        picture.AddChild(buildings);
        (float Turn, float Steep, bool Field)[] sides = [(0.62f, 14, false), (0.62f + Mathf.Pi, 20, false), (0.62f, 62, false), (0.62f, 54, true)];
        foreach (UnitType type in Catalogue.Standard.All.Where(t => (t.IsBuilding ? buildings.Has(t) : UnitModels.Has(t.Model)) && Wants(t.Model)).DistinctBy(t => t.Model))
        {
            Paint.Wear(Option("--wear") ?? (type.Army == "nato" ? "usa" : type.Army == "soviet" ? "russia" : type.Army));
            float size = type.IsBuilding ? Math.Max(type.Wide, type.Deep) * 2 : UnitModels.LengthOf(type);
            float tall = type.IsBuilding ? Towers.GetValueOrDefault(type.Model, size * 0.35f) : UnitModels.HeightOf(type);
            bool sea = type.Mover == Mover.Ship || type.OnWater || type.Model == "sea-tigers";
            floor.Position = Vector3.Down * (type.Mover == Mover.Air ? size * 0.2f : 0);
            ground.SetShaderParameter("sea", sea ? 1f : 0f);
            var all = Image.CreateEmpty(room.X * 2, room.Y * 2, false, Image.Format.Rgba8);
            for (int n = 0; n < sides.Length; n++)
            {
                (float turn, float steep, bool field) = sides[n];
                float far = field ? NormalView : Math.Max(size * 1.9f, tall * 2.6f), down = Mathf.DegToRad(steep);
                camera.Fov = field ? 40f * Size.Y / 1080 / 3 : 26;
                camera.LookAtFromPosition(new Vector3(0, Mathf.Sin(down), Mathf.Cos(down)) * far + Vector3.Up * tall * 0.4f, Vector3.Up * tall * 0.4f);
                ground.SetShaderParameter("far", field ? size * 2 : far);
                for (int frame = 0; frame < 2; frame++)
                {
                    units.Begin(camera, 0.05f, field ? 0.45f : 1); // as coarse as in a match
                    buildings.Begin(camera, 0.05f, field ? 0.45f : 1);
                    if (type.IsBuilding) buildings.Draw(0, type, side, side, Vector3.Zero, turn, 0, false, false, works: true, burnt: burnt);
                    else units.Draw(0, type, side, side, type.Mover == Mover.Ship ? Vector3.Down * 1.2f : Vector3.Zero, new Basis(Vector3.Up, turn), turn, turn - 0.25f, 0, burnt, type.Figures);
                    units.End();
                    buildings.End();
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                }
                Image shot = picture.GetTexture().GetImage();
                shot.Convert(Image.Format.Rgba8);
                all.BlitRect(shot, new Rect2I(Vector2I.Zero, room), new Vector2I(n % 2 * room.X, n / 2 * room.Y));
            }
            all.SavePng($"{folder}/{type.Model}.png");
        }
    }

    private const float NormalView = 205;

    /// <summary>Everything in rows, in the colours of both sides: one look shows whether a unit can be told from the others.</summary>
    private async Task Parade(SubViewport picture, Camera3D camera, Godot.Environment air, UnitModels units, BuildingModels buildings)
    {
        units.Visible = true;
        buildings.Visible = false;
        picture.Size = new Vector2I(1920, 1080);
        UnitType[] types = [.. Catalogue.Standard.All.Where(t => !t.IsBuilding && UnitModels.Has(t.Model))];
        for (int page = 0; page < 2; page++)
        {
            camera.LookAtFromPosition(new Vector3(2, 150, 98), new Vector3(2, 0, -2));
            for (int turns = 0; turns < 4; turns++)
            {
                units.Begin(camera, 0.05f);
                float x = -46, z = -30, deep = 0;
                for (int n = 0; n < types.Length; n++)
                {
                    float room = Math.Max(5, UnitModels.LengthOf(types[n]) * 0.62f + 3);
                    if (x + room > 50) { x = -46; z += deep + 5; deep = 0; }
                    x += room / 2;
                    deep = Math.Max(deep, UnitModels.LengthOf(types[n]) * 0.8f);
                    var place = new Vector3(x, types[n].Mover == Mover.Air ? 3 : 0, z + UnitModels.LengthOf(types[n]) * 0.4f);
                    units.Draw(n, types[n], page, page, place, new Basis(Vector3.Up, 0.5f), 0.5f, null, n % 2, 0, types[n].Figures);
                    x += room / 2;
                }
                units.End();
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            picture.GetTexture().GetImage().SavePng($"{folder}/parade{page}.png");
        }
    }
}
