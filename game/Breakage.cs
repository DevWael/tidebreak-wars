using System.Text.RegularExpressions;
using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Draws everything that is breaking or lies in pieces. The way of all pieces is worked out once: see Collapse. It goes into
/// a stack of pictures, a layer for each broken thing, and the graphics card reads from it where every piece is. So a
/// building that falls costs one drawing and no work in each picture. There is room for a fixed number of them; when it is
/// used up, the oldest small one makes place.
/// </summary>
public sealed partial class Breakage : Node3D
{
    public const int Usual = 64, Kept = 40, Slots = Usual + Kept;  // what goes again, and sunken ships, which stay
    private static readonly int[] Room = [28, 48, Usual], Stay = [12, 24, Kept]; // for each step of the setting Effects

    /// <summary>A model that can break: its pieces, and the list that draws them.</summary>
    public sealed class Look
    {
        internal CutModel.Manner Manner;
        internal ShaderMaterial Paint = null!;
        internal Task<CutModel>? Cutting;
        internal bool Failed;
        internal MultiMesh? Group;
        internal int Shown;         // what the engine was told last
        internal bool There = true;
        internal Node3D? Draw;
        internal int Drawn = Warm.Pictures; // it is there for some pictures although nothing has broken yet: then its shader is ready
        internal int Next;
        /// <summary>The pieces, or nothing as long as somebody still cuts.</summary>
        public CutModel? Cut { get; internal set; }
    }

    /// <summary>One thing that breaks or has broken.</summary>
    public sealed class Broken
    {
        public Look Look { get; internal set; } = null!;
        public Transform3D Where { get; set; }
        public Color Colour { get; set; }
        /// <summary>For one that still stands: turret and door, how burnt it is, and 1 when its lights are out, 2 when only the lamps are.</summary>
        public Color Pose { get; set; }
        public bool Lives { get; internal init; }
        public double Born { get; internal set; }
        /// <summary>When it begins to sink into the ground, in s after its birth.</summary>
        public float Stays { get; set; }
        /// <summary>The more, the longer it keeps its place when there are too many.</summary>
        public int Weight { get; internal init; }
        /// <summary>Its way, or nothing as long as it is worked out.</summary>
        public Collapse? Way { get; internal set; }
        public bool Gone { get => _gone; internal set => _gone = value; }
        private volatile bool _gone; // its worker looks at it
        /// <summary>What it is, for whoever made it.</summary>
        public object? Tag { get; init; }
        internal bool Old; // it happened long ago: nobody sees how
        internal int Slot = -1, Landed;
        internal Task<(Collapse Way, byte[] Picture)>? Work;
        public float Sinks = 5;
        /// <summary>When the fire is out and it begins to turn to pale ash and to settle, in s after its birth. 0: never.</summary>
        public float Cools { get; init; }
        /// <summary>A sunken ship: it stays to the end of the match, and the sea begins to live on it.</summary>
        public bool Keeps { get; internal init; }
        /// <summary>The tick of the match in which it went down. The sea works on it in the time of the match, also through a jump in a replay.</summary>
        public int Sank { get; set; }
    }

    private readonly Dictionary<string, Look> _looks = [];
    // Kept from match to match, because a jump in a replay makes everything new.
    private static readonly Dictionary<string, Task<CutModel>> Cuts = [];
    private static readonly Dictionary<string, CutModel.Raw> Raws = []; // read, but not cut yet
    private static readonly Dictionary<Shader, Shader> Torn = [];
    private static readonly Dictionary<string, string> Shared = new() { ["burnt"] = "float", ["hurt"] = "vec2" }; // no text
    private static readonly Dictionary<Shader, StringName[]> Knobs = []; // what can be set in the paint of the whole model
    // Two at a time, so that hundreds of losses at once do not stand before the next step of the rules.
    private static readonly TaskFactory Workers = new(new ConcurrentExclusiveSchedulerPair(TaskScheduler.Default, 2).ConcurrentScheduler);
    private readonly List<Broken> _all = [];
    private readonly bool[] _taken = new bool[Slots];
    private readonly Texture2DArray _poses = new();
    private readonly Landscape _land;
    private double _clock;

    /// <summary>All that is broken now, for smoke, light and tests.</summary>
    public IReadOnlyList<Broken> All => _all;
    /// <summary>A piece has hit the ground or the sea since the last picture.</summary>
    public event Action<Broken, Collapse.Landing>? Lands;

    public Breakage(Landscape land)
    {
        _land = land;
        Image empty = Image.CreateEmpty(Collapse.Keys, Collapse.Rows, false, Image.Format.Rgbah);
        _poses.CreateFromImages([.. Enumerable.Repeat(empty, Slots)]);
    }

    /// <summary>Asks the graphics card for what will be cut, if that is not known yet.</summary>
    public static void Read(string name, Mesh[] levels, int most) { if (!Cuts.ContainsKey(name) && !Raws.ContainsKey(name)) Raws[name] = CutModel.Read(levels, most); }

    /// <summary>What is ready, or as far as it is wanted. Units ask it for each picture, so nothing is made for it.</summary>
    public Look? Known(string name, bool read) => _looks.TryGetValue(name, out Look? look) && (read || look.Cutting != null || look.Failed) ? look : null;

    /// <summary>Makes a model ready to break. The cutting goes on beside the game.</summary>
    /// <param name="read">Only what has to be asked of the graphics card: the cutting begins when it is asked for again.</param>
    public Look Prepare(string name, Func<(Mesh[] Levels, ShaderMaterial Paint)> skin, CutModel.Manner manner, int most, bool read = false)
    {
        if (!_looks.TryGetValue(name, out Look? look))
        {
            (Mesh[] levels, ShaderMaterial paint) = skin();
            Read(name, levels, most);
            _looks[name] = look = new Look { Manner = manner, Paint = Broke(paint, manner) };
        }
        if (read || look.Cutting != null || look.Failed) return look;
        if (!Cuts.TryGetValue(name, out Task<CutModel>? cutting))
        {
            Raws.Remove(name, out CutModel.Raw? raw);
            raw ??= CutModel.Read(skin().Levels, most);
            Cuts[name] = cutting = Workers.StartNew(() => { var cut = new CutModel(raw, manner); _ = cut.Shape; return cut; }); // the shape is packed here too, and not in the picture in which the first one falls
        }
        look.Cutting = cutting;
        return look;
    }

    // ---- The paint ----

    private const string Above = """

        uniform sampler2DArray broken_poses : filter_nearest, repeat_disable;
        uniform float broken_ribs = 0.0; // a ship: frames and stringers inside, and holes where it is torn
        uniform float broken_bends = 0.0; // a vehicle: the fire bends its plates and opens its roof
        uniform vec3 broken_inside = vec3(0.17, 0.155, 0.14);
        uniform vec3 broken_stone = vec3(0.30, 0.285, 0.26); // what its walls are made of, where they are broken: see CutFrame
        uniform float broken_house = 0.0; // 1: a building
        // There is room for 32 of these in all, so some share one.
        varying vec3 broken_face;
        varying flat vec3 broken_burns;
        #define broken_torn broken_face.x
        #define broken_shade broken_face.yz
        #define broken_heat broken_burns.x
        #define broken_black broken_burns.y
        #define broken_whole broken_burns.z
        varying vec3 broken_body;
        vec3 broken_turned(vec4 q, vec3 v) { return v + 2.0 * cross(q.xyz, cross(q.xyz, v) + q.w * v); }

        """;
    private const string First = """

        	int broken_layer = int(INSTANCE_CUSTOM.w + 0.5);
        	vec4 broken_was = texelFetch(broken_poses, ivec3(0, ROWS, broken_layer), 0);
        	bool broken_lives = texelFetch(broken_poses, ivec3(1, ROWS, broken_layer), 0).y > 0.5;
        	float broken_burnt = INSTANCE_CUSTOM.x;
        	float broken_ash = 0.0;
        	if (!broken_lives) { broken_ash = floor(broken_burnt * 0.5) / 31.0; broken_burnt = mod(broken_burnt, 2.0); }
        	if (broken_lives) {
        		float code = floor(COLOR.a / 32.0 + 0.001);
        		broken_burnt = fract(code / 32.0);
        		broken_was = vec4(INSTANCE_CUSTOM.xy, broken_was.z, broken_burnt);
        		float broken_state = floor(broken_was.y / 10.0 + 0.5); // asleep, dark, or how a great weapon glows
        		broken_was += vec4(0.0, -10.0 * broken_state, 0.0, broken_state);
        	}
        	broken_body = VERTEX;
        	if (broken_bends > 0.0 && !broken_lives) {
        		// Dents, a sagging roof and plates that stand out, each time others.
        		vec3 at = VERTEX * 1.35 + fract(float(broken_layer) * 0.37) * 19.0;
        		vec3 dent = vec3(sin(at.y * 2.3 + at.z * 1.7) + sin(at.z * 3.9 + at.x), sin(at.x * 2.1 + at.z * 1.3) + 0.8 * sin(at.z * 3.1 - at.x * 2.7), sin(at.x * 2.9 + at.y * 1.9));
        		VERTEX += dent * vec3(0.10, 0.13, 0.08) * smoothstep(0.25, 0.75, broken_burnt) * smoothstep(0.2, 1.1, VERTEX.y);
        	}

        """;
    private const string Last = """

        	float broken_key = clamp(INSTANCE_CUSTOM.z, 0.0, 1.0) * KEYS;
        	int broken_piece = int(CUSTOM0.x + 0.5), broken_one = int(broken_key), broken_two = min(broken_one + 1, int(KEYS));
        	vec4 broken_a = texelFetch(broken_poses, ivec3(broken_one, broken_piece * 2, broken_layer), 0), broken_b = texelFetch(broken_poses, ivec3(broken_two, broken_piece * 2, broken_layer), 0);
        	vec4 broken_q = normalize(mix(texelFetch(broken_poses, ivec3(broken_one, broken_piece * 2 + 1, broken_layer), 0), texelFetch(broken_poses, ivec3(broken_two, broken_piece * 2 + 1, broken_layer), 0), fract(broken_key)));
        	VERTEX = broken_turned(broken_q, VERTEX - texelFetch(broken_poses, ivec3(broken_piece + 2, ROWS, broken_layer), 0).xyz) * broken_a.w + mix(broken_a.xyz, broken_b.xyz, fract(broken_key));
        	NORMAL = broken_turned(broken_q, NORMAL);
        	TANGENT = broken_turned(broken_q, TANGENT);
        	BINORMAL = broken_turned(broken_q, BINORMAL);
        	// What stands keeps its paint, and what comes down gets the soot: so the walls of a ruin stand out of its heap.
        	float broken_moved = smoothstep(0.5, 1.6, distance(broken_b.xyz, texelFetch(broken_poses, ivec3(broken_piece + 2, ROWS, broken_layer), 0).xyz));
        	broken_torn = CUSTOM0.y;
        	broken_shade = UV;
        	broken_whole = broken_lives ? 1.0 : -broken_ash;
        	broken_black = broken_lives ? smoothstep(0.0, 0.5, broken_burnt) : smoothstep(0.07, 0.16, broken_burnt) * (broken_house > 0.5 ? mix(0.45, 1.0, broken_moved) : 1.0);
        	broken_heat = broken_lives ? 0.35 * smoothstep(0.1, 0.4, broken_burnt) : INSTANCE_CUSTOM.y; // below 0: how much grows on a wreck

        """;
    // A building that was black when it fell does not become new in that moment: its soot stays on it, and only its fires go out.
    private const string Keeps = "\tif (!broken_lives && fract(broken_was.a) > 0.05) hurt = fract(broken_was.a) * mix(0.30, 1.0, smoothstep(0.02, 0.35, INSTANCE_CUSTOM.y));\n"; // no text
    // Where it is torn one sees brick, concrete and steel, and what still glows.
    private const string Seen = """

        	float broken_grain = textureLod(paper_map, broken_body.xz * 0.21 + broken_body.y * vec2(0.17, 0.13), 0.0).r;
        	float broken_open = max(broken_torn, FRONT_FACING ? 0.0 : 1.0);
        	if (broken_ribs > 0.0 && broken_torn > 0.5) {
        		// Torn plates: the edge of the tear is ragged, and one looks through it at the frames.
        		float broken_hole = broken_grain * 0.55 + 0.55 * textureLod(paper_map, broken_body.xy * 0.43 + broken_body.z * vec2(0.29, 0.37), 0.0).r;
        		if (broken_hole > 0.545) discard;
        	}
        	if (broken_bends > 0.0 && BURNT > 0.3 && FACING_Y > 0.25) {
        		float broken_hole = textureLod(paper_map, broken_body.xz * 0.085 + 0.21, 0.0).r * 0.6 + 0.4 * textureLod(paper_map, broken_body.xz * 0.33, 0.0).r;
        		if (broken_hole > mix(0.62, 0.535, smoothstep(0.3, 0.8, BURNT))) discard;
        	}
        	if (broken_torn > 1.5) {
        		// Columns, floors and the heap have no pictures: they are steel, concrete and broken stone.
        		vec3 broken_place = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
        		float broken_top = smoothstep(0.2, 0.8, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y), broken_soot = textureLod(paper_map, broken_place.xz * 0.043 + broken_place.y * vec2(0.03, 0.05), 0.0).r;
        		vec3 inner = broken_torn < 2.5 ? mix(vec3(0.115, 0.058, 0.032), vec3(0.060, 0.056, 0.055), broken_shade.y) * (0.6 + 0.9 * broken_grain)
        			: broken_torn < 3.5 ? mix(vec3(0.30, 0.285, 0.255), broken_stone, 0.35) * (0.55 + 0.8 * broken_grain)
        			: mix(mix(broken_stone, vec3(0.33, 0.30, 0.26), 0.35), mix(vec3(0.38, 0.355, 0.315), broken_stone * 0.7, step(0.7, broken_shade.y)), 0.8 * step(0.3, broken_shade.y)) * (0.35 + 1.0 * broken_grain) * mix(0.75, 1.25, broken_top);
        		if (!SOOTLESS) inner = mix(inner, vec3(0.19, 0.165, 0.145) * (0.5 + 0.6 * broken_grain), broken_torn > 3.5 ? 0.6 : 0.0) * 0.85; // calm, so that what stands is seen before it
        		else if (broken_torn < 2.5) inner *= vec3(0.55, 0.75, 0.9); // beams of old wood
        		inner *= broken_shade.x * mix(1.0, mix(0.45, 1.3, smoothstep(0.34, 0.54, broken_soot)), broken_black);
        		ALBEDO = remembered(inner, max(sight, 0.25)) * (1.0 - mist);
        		NORMAL_MAP = vec3(0.5, 0.5, 1.0);
        		METALLIC = 0.0;
        		ROUGHNESS = 0.95;
        		SPECULAR = 0.15;
        		EMISSION = inner * 0.22 + mist_colour.rgb * mist;
        		// It is lit by what burns below, and deep between the stones it glows.
        		float broken_glow = smoothstep(0.58, 0.40, broken_soot) * max(broken_heat, 0.0) * max(sight, 0.2);
        		EMISSION += (inner * vec3(3.4, 1.15, 0.28) + vec3(0.9, 0.16, 0.012) * smoothstep(0.62, 0.40, broken_shade.x)) * broken_glow;
        		if (night.x > 0.0) EMISSION += inner * lamps(broken_place.xz);
        	} else if (broken_open > 0.5) {
        		vec3 inner = mix(broken_inside, vec3(0.018, 0.015, 0.013), BURNT) * (0.35 + 1.3 * broken_grain);
        		if (broken_house > 0.5 && broken_whole > 0.5) inner = mix(inner, broken_stone * (0.9 + 0.8 * broken_grain), broken_torn); // the edge of a hole is pale
        		if (broken_ribs > 0.0) {
        			float broken_frame = smoothstep(0.30, 0.42, abs(fract(broken_body.z / 0.95) - 0.5)), broken_long = smoothstep(0.36, 0.45, abs(fract(broken_body.y / 0.8) - 0.5));
        			inner *= mix(0.45, 1.9, max(broken_frame, 0.7 * broken_long));
        		}
        		ALBEDO = remembered(inner, max(sight, 0.25)) * (1.0 - mist);
        		NORMAL_MAP = vec3(0.5, 0.5, 1.0);
        		METALLIC = 0.0;
        		ROUGHNESS = 1.0;
        		SPECULAR = 0.1;
        		EMISSION = mist_colour.rgb * mist;
        		if (broken_house > 0.5 && broken_whole < 0.5 && broken_heat > 0.0) EMISSION += (inner + 0.03) * vec3(4.6, 1.3, 0.24) * broken_heat * (1.0 - 0.9 * broken_torn) * (SOOTLESS ? 0.35 : 1.0) * (0.4 + 0.9 * broken_grain) * max(sight, 0.2);
        		if (night.x > 0.0) EMISSION += inner * lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz);
        	}
        	if (broken_house > 0.5 && broken_torn < 0.5 && (broken_whole < 0.5 || SOOTLESS)) {
        		// The walls and roofs of a ruin are black in places, and where they are not they keep their paint under dust.
        		vec3 broken_place = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
        		float broken_soot = 1.0 - broken_black + broken_black * smoothstep(0.42, 0.60, textureLod(paper_map, broken_body.xz * 0.039 + broken_body.y * vec2(0.05, 0.03), 0.0).r + 0.18 * (broken_grain - 0.5)), broken_up = smoothstep(0.35, 0.85, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y);
        		// Pale with dust, so that nobody takes a ruin for units of that side.
        		ALBEDO = mix(ALBEDO, mix(vec3(0.30, 0.275, 0.24), broken_stone, 0.25) * (0.45 + broken_grain), (0.16 + 0.36 * broken_up) * broken_black * broken_soot);
        		ALBEDO *= mix(SOOTLESS ? 0.5 : 0.48, 1.35, broken_soot);
        		EMISSION *= mix(0.2, 1.0, broken_soot);
        		METALLIC *= broken_soot;
        		if (SOOTLESS && broken_whole < 0.5) {
        			// A house of the land has roofs of dark slate: under the dust of its own stones one still finds its ruin on dark ground.
        			ALBEDO = mix(ALBEDO, mix(vec3(0.36, 0.33, 0.29), broken_stone, 0.3) * (0.4 + 1.1 * broken_grain), mix(0.10, 0.42, smoothstep(0.15, 0.40, broken_black))) * (1.0 - mist);
        			EMISSION += ALBEDO * 0.20 * max(sight, 0.25);
        		}
        	}
        	if (broken_whole < 0.0) {
        		// The fire is out: what is left is pale and dull like the dust that settles on it, and no longer the darkest thing on the field.
        		vec3 broken_dust = vec3(0.175, 0.165, 0.150) * (0.55 + 0.75 * broken_grain) * mix(0.62, 1.0, smoothstep(0.0, 0.8, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y));
        		ALBEDO = mix(ALBEDO, remembered(broken_dust, max(sight, 0.25)) * (1.0 - mist), -0.92 * broken_whole);
        		METALLIC *= 1.0 + broken_whole;
        		SPECULAR *= 1.0 + 0.8 * broken_whole;
        	}
        	float broken_weed = max(-broken_heat, 0.0);
        	if (broken_weed > 0.0) {
        		// It lies on the floor of the sea: rust, silt on what looks up, and weed.
        		vec3 broken_at = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
        		float broken_up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y, broken_patch = textureLod(paper_map, broken_at.xz * 0.11 + broken_at.y * vec2(0.09, -0.14), 0.0).r, broken_fine = textureLod(paper_map, broken_at.zx * 0.47 + broken_at.y * vec2(-0.33, 0.21), 0.0).r;
        		// First the rust eats the paint (to 0.3), then silt settles and weed spreads from patch to patch, from one tide to the next.
        		float broken_rust = smoothstep(0.0, 0.3, broken_weed), broken_old = clamp((broken_weed - 0.3) / 0.7, 0.0, 1.0);
        		vec3 grown = mix(mix(vec3(dot(ALBEDO, vec3(0.3, 0.55, 0.15))), ALBEDO, 0.35) * 0.6 + vec3(0.02, 0.012, 0.006), mix(vec3(0.21, 0.080, 0.026), vec3(0.105, 0.045, 0.018), broken_old) * (0.45 + 1.1 * broken_fine), 0.85 * smoothstep(0.36, 0.56, broken_patch));
        		grown = mix(grown, vec3(0.16, 0.15, 0.115) * (0.6 + 0.8 * broken_fine), mix(0.25, 0.8, broken_old) * smoothstep(0.25, 0.85, broken_up + 0.5 * (broken_patch - 0.5)));
        		float broken_edge = mix(0.70, 0.50, broken_old);
        		grown = mix(grown, vec3(0.045, 0.060, 0.016) * (0.4 + 1.4 * broken_fine), 0.85 * smoothstep(broken_edge, broken_edge + 0.14, broken_fine * 0.6 + broken_patch * 0.5));
        		ALBEDO = mix(ALBEDO, grown * mix(0.45, 1.0, max(sight, 0.25)), broken_rust);
        		METALLIC *= 1.0 - broken_rust;
        		ROUGHNESS = mix(ROUGHNESS, 0.85, broken_rust);
        		EMISSION *= 1.0 - broken_rust;
        	}
        	EMISSION += vec3(1.5, 0.27, 0.025) * clamp(broken_heat, 0.0, 1.0) * (broken_torn > 1.5 ? 0.0 : broken_torn + 0.12 * (broken_open - broken_torn)) * smoothstep(0.57, 0.74, broken_grain) * mix(1.0, SOOTLESS ? 0.12 : 0.3, broken_house) * max(sight, 0.2);

        """;

    /// <summary>What burns in a building shines on its inner sides as long as it falls.</summary>
    private static float Blazes(Broken broken, float age)
    {
        if (broken.Way is not { Falls: { To: > 0 } falls } || age > falls.To + 3) return 0;
        return 1.5f * Mathf.SmoothStep(falls.From * 0.5f, falls.From + 0.5f, age) * (1 - Mathf.SmoothStep(falls.To, falls.To + 3, age)) * (0.8f + 0.2f * Mathf.Sin(age * 23) * Mathf.Sin(age * 9));
    }

    /// <summary>
    /// The same paint for a model in pieces. It is the shader of the whole model with a few lines more at its beginning and
    /// at its end, so whatever somebody changes in the paint of units and buildings also holds for their ruins.
    /// </summary>
    internal static Shader TornOf(Shader whole)
    {
        if (!Torn.TryGetValue(whole, out Shader? torn))
        {
            string code = whole.Code;
            code = Regex.Replace(code, @"render_mode[^;]*;", "");
            code = code.Replace("shader_type spatial;", "shader_type spatial;\nrender_mode cull_disabled;");
            (int from, int to) = Body(code, "void vertex()"); // no text
            string vertex = code[from..to].Replace("INSTANCE_CUSTOM", "broken_was").Replace("floor(COLOR.a / 1024.0", "floor(COLOR.r_ / 1024.0").Replace("COLOR.a", "mod(COLOR.a, 32.0)").Replace("COLOR.r_", "COLOR.a"); // no text
            string end = Last + (Knows("float", "burnt") ? "\tif (!broken_lives) burnt = broken_burnt;\n" : "") + (Knows("float", "hurt") ? "\tif (!broken_lives) hurt = 1.0;\n" : "") + (Knows("float", "hurt") && Knows("float", "unlit") ? Keeps : "") + (Knows("vec2", "hurt") ? "\tif (!broken_lives) hurt = vec2(0.6, 1.0);\n" : "") + (Knows("float", "unlit") ? "\tif (!broken_lives) { asleep = 1.0; unlit = 1.0; }\n" : ""); // no text
            code = code[..from] + First + vertex + end + code[to..];
            (_, to) = Body(code, "void fragment()"); // no text
            code = code[..to] + Seen.Replace("BURNT", Knows("float", "burnt") ? "burnt" : "0.3").Replace("SOOTLESS", Knows("float", "hurt") ? "false" : "true").Replace("FACING_Y", Knows("vec3", "facing") ? "facing.y" : "0.0") + code[to..]; // no text
            code = code.Insert(code.IndexOf("void vertex()", StringComparison.Ordinal), Above).Replace("ROWS", $"{Collapse.Rows - 1}").Replace("KEYS", $"{Collapse.Keys - 1}.0"); // no text
            Torn[whole] = torn = new Shader { Code = code };
        }
        return torn;

        // Several of them may share one place on their way to the points: then a line says what is meant by the name.
        bool Knows(string kind, string name) => whole.Code.Contains($"varying flat {kind} {name};") || whole.Code.Contains($"varying {kind} {name};") || kind == Shared.GetValueOrDefault(name) && whole.Code.Contains($"#define {name} "); // no text

        // From the first letter inside of a function to its last bracket.
        static (int From, int To) Body(string code, string head)
        {
            int from = code.IndexOf('{', code.IndexOf(head, StringComparison.Ordinal)) + 1, to = from;
            for (int deep = 1; deep > 0; to++) deep += code[to] == '{' ? 1 : code[to] == '}' ? -1 : 0;
            return (from, to - 1);
        }
    }

    private ShaderMaterial Broke(ShaderMaterial whole, CutModel.Manner manner)
    {
        var paint = new ShaderMaterial { Shader = TornOf(whole.Shader) };
        if (!Knobs.TryGetValue(whole.Shader, out StringName[]? knobs)) Knobs[whole.Shader] = knobs = [.. whole.Shader.GetShaderUniformList().Select(one => one.AsGodotDictionary()["name"].AsStringName())];
        foreach (StringName name in knobs)
            if (whole.GetShaderParameter(name) is { VariantType: not Variant.Type.Nil } value) paint.SetShaderParameter(name, value);
        paint.Tell("broken_poses", _poses);
        if (manner.Whole) paint.Tell("broken_bends", 1.0f);
        if (manner.Along > 0) paint.Tell("broken_ribs", 1.0f);
        if (manner.Whole || manner.Along > 0 || manner.Flies) paint.Tell("broken_inside", new Vector3(0.10f, 0.085f, 0.075f));
        else
        {
            // Brick for the Soviet Union and for houses, concrete for NATO.
            bool brick = whole.GetShaderParameter("house") is { VariantType: Variant.Type.Int } house ? house.AsInt32() == 1 : true;
            paint.Tell("broken_house", 1.0f);
            paint.Tell("broken_stone", brick ? new Vector3(0.25f, 0.115f, 0.070f) : new Vector3(0.36f, 0.345f, 0.32f));
        }
        return paint;
    }

    // ---- Breaking ----

    /// <summary>Lets something break. Nothing comes back when its model is not cut yet, or when there is no room for one so light.</summary>
    /// <param name="lives">It still stands and is drawn instead of the whole one: see Broken.Pose.</param>
    /// <param name="old">It broke long ago: it lies there at once.</param>
    public Broken? Break(Look look, Collapse.Scene scene, Color colour, float stays, int weight, bool lives = false, object? tag = null, bool old = false, bool keeps = false, float cools = 0)
    {
        if (CutOf(look) is not { } cut) return null;
        int slot = keeps ? Array.IndexOf(_taken, false, Usual, Stay[Video.Get(Setting.Effects)]) : Array.IndexOf(_taken, false, 0, Room[Video.Get(Setting.Effects)]);
        if (slot < 0 && keeps)
        {
            // The oldest wreck makes place.
            if (_all.Where(b => b.Keeps).MinBy(b => b.Sank) is not { } first) return null;
            slot = first.Slot;
            Free(first);
        }
        if (slot < 0)
        {
            // The oldest of the lightest ones goes at once.
            Broken? least = _all.Where(b => !b.Lives && !b.Keeps && b.Weight <= weight && b.Slot < Room[Video.Get(Setting.Effects)]).MinBy(b => b.Weight * 1000 + b.Born);
            if (least == null) return null;
            slot = least.Slot;
            Free(least);
        }
        _taken[slot] = true;
        var broken = new Broken { Look = look, Where = scene.Stands, Colour = colour, Born = _clock, Stays = stays, Weight = weight, Lives = lives, Slot = slot, Tag = tag, Old = old, Keeps = keeps, Cools = cools };
        broken.Work = Workers.StartNew(() => { if (broken.Gone) return default; // somebody else has its place already
            var way = new Collapse(cut, scene); byte[] picture = way.ToPicture(); return (way.KeepOnlyTheHeart(), picture); });
        _all.Add(broken);
        return broken;
    }

    public void Free(Broken broken)
    {
        if (broken.Gone) return;
        broken.Gone = true;
        _taken[broken.Slot] = false;
        _all.Remove(broken);
    }

    /// <summary>Whether a model is cut. The first time it also makes the list that draws it.</summary>
    private CutModel? CutOf(Look look)
    {
        if (look.Cut != null) return look.Cut;
        if (look.Cutting is not { IsCompleted: true } cutting) return null;
        if (cutting.IsFaulted) { GD.PushError($"a model cannot be cut: {cutting.Exception}"); (look.Cutting, look.Failed) = (null, true); return null; }
        look.Group = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = cutting.Result.Shape, InstanceCount = Slots, VisibleInstanceCount = 0 };
        AddChild(look.Draw = new MultiMeshInstance3D { Multimesh = look.Group, MaterialOverride = look.Paint, CustomAabb = Landscape.Field(_land, new Vector3(-50, -20, -50), new Vector3(600, 120, 600)) });
        return look.Cut = cutting.Result;
    }

    /// <summary>All sunken ships are taken away.</summary>
    public void FreeSunken() { foreach (Broken one in _all.Where(b => b.Keeps).ToArray()) Free(one); }

    /// <summary>How many can lie there with the setting of now.</summary>
    internal static int MostStaying => Stay[Video.Get(Setting.Effects)];
    /// <summary>How many sunken ships lie there.</summary>
    public int Staying => _taken.AsSpan(Usual).Count(true);
    /// <summary>Whether something is drawn from its pieces already. Until then the whole one still has to be.</summary>
    public bool Shows(Broken broken) => !broken.Gone && broken.Way != null;

    /// <summary>Call it in every picture.</summary>
    private readonly Edges _edges = new();
    public void Draw(double clock, Camera3D camera, float delta)
    {
        _clock = clock;
        // One model in each picture, so that no picture has to wait for many.
        if (_looks.Values.FirstOrDefault(l => l.Cut == null && l.Cutting is { IsCompleted: true }) is { } next) CutOf(next);
        foreach (Look look in _looks.Values) look.Next = 0;
        _edges.Look(camera);
        for (int n = _all.Count - 1; n >= 0; n--)
        {
            Broken broken = _all[n];
            if (broken.Way == null)
            {
                if (broken.Work is not { IsCompleted: true } work) continue;
                if (work.IsFaulted) { GD.PushError($"cannot break: {work.Exception}"); Free(broken); continue; }
                (broken.Way, byte[] picture) = work.Result;
                if (broken.Lives) System.Runtime.InteropServices.MemoryMarshal.Cast<byte, Half>(picture.AsSpan())[((Collapse.Rows - 1) * Collapse.Keys + 1) * 4 + 1] = (Half)1;
                using Image image = Image.CreateFromData(Collapse.Keys, Collapse.Rows, false, Image.Format.Rgbah, picture);
                Collapse.GiveBack(picture);
                _poses.UpdateLayer(image, broken.Slot);
                broken.Work = null;
                broken.Born = clock; // it begins now
                if (broken.Old) (broken.Born, broken.Landed) = (clock - 99, broken.Way.Landings.Count);
            }
            float age = (float)(clock - broken.Born), gone = broken.Lives || broken.Keeps ? 0 : Mathf.Clamp((age - broken.Stays) / broken.Sinks, 0, 1);
            if (gone >= 1) { Free(broken); continue; }
            for (; broken.Landed < broken.Way.Landings.Count && broken.Way.Landings[broken.Landed].When <= age; broken.Landed++) Lands?.Invoke(broken, broken.Way.Landings[broken.Landed]);
            Vector3 middle = broken.Where.Origin;
            float reach = broken.Look.Cut!.Box.Size.Length() + (broken.Way.Bang > 0 && age < broken.Way.Bang + 4 ? 80 : 14);
            bool out_ = !_edges.See(middle, reach);
            // A wreck in the deep is under water that nobody sees through.
            if (broken.Keeps && !Dived && age > broken.Way.Lasts && Level - broken.Way.Top > 3.4f) continue;
            if (out_) continue;
            Transform3D where = broken.Where;
            if (broken.Keeps) where.Origin += Vector3.Down * Settles(broken);
            if (gone > 0) where.Origin += Vector3.Down * gone * gone * (1 + broken.Look.Cut.Box.Size.Y * where.Basis.Scale.Y * (broken.Way.Lies ? 0.45f : 1));
            // It has burnt out: it gives way and lies lower, and the living stand over it.
            float ash = broken.Cools > 0 ? Mathf.SmoothStep(broken.Cools, broken.Cools + 6, age) : 0;
            if (ash > 0) where.Basis = where.Basis with { Y = where.Basis.Y * (1 - 0.38f * ash) };
            float part = Mathf.Clamp(age / broken.Way.Lasts, 0, 1);
            Color colour = broken.Colour, pose;
            if (broken.Lives)
            {
                colour.A += 32 * Mathf.Floor(Mathf.Clamp(broken.Pose.B, 0, 0.96f) * 32);
                pose = new Color(broken.Pose.R, broken.Pose.G + 10 * broken.Pose.A, part, broken.Slot);
            }
            else pose = new Color(Math.Min(broken.Look.Manner switch { { Whole: true } => 0.93f, { Along: > 0 } or { Flies: true } => 0.45f, _ => 0.16f }, (broken.Look.Manner is { Whole: false, Along: 0, Flies: false } ? 0.03f : 0.18f) + age * (broken.Look.Manner is { Whole: true } ? 0.5f : broken.Look.Manner is { Along: > 0 } or { Flies: true } ? 0.13f : 0.06f)) + 2 * Mathf.Floor(31 * ash), broken.Keeps && LiesFor(broken) > 12 ? -Overgrown(LiesFor(broken)) : Mathf.Exp(-age / (broken.Look.Manner is { Whole: false, Along: 0, Flies: false } ? 3.5f : 5.5f)) * (0.8f + 0.2f * Mathf.Sin(age * 1.7f)) + Blazes(broken, age), part, broken.Slot);
            broken.Look.Group!.SetInstanceTransform(broken.Look.Next, where);
            broken.Look.Group.SetInstanceColor(broken.Look.Next, colour);
            broken.Look.Group.SetInstanceCustomData(broken.Look.Next++, pose);
        }
        foreach (Look look in _looks.Values)
        {
            if (look.Group == null) continue;
            if (look.Shown != look.Next) look.Group.VisibleInstanceCount = look.Shown = look.Next;
            if (look.Drawn > 0) look.Drawn--;
            if (look.There != (look.Next > 0 || look.Drawn > 0)) look.Draw!.Visible = look.There = !look.There;
        }
    }

    /// <summary>The height of the sea, and whether a camera is under it.</summary>
    public float Level { get; set; }
    public bool Dived { get; set; }
    /// <summary>The tick of the match that is shown.</summary>
    public int Tick { get; set; }
    private float LiesFor(Broken broken) => Math.Max(0, (Tick - broken.Sank) / (float)Rules.Tide.TicksPerSecond);

    /// <summary>
    /// How old a wreck looks. To 0.3 it rusts, within a minute, so that nobody takes it for a ship that swims. Then it grows over for two tides, to 1:
    /// one sees at which Ebb it went down.
    /// </summary>
    private static float Overgrown(float lay) => 0.3f * Mathf.Clamp((lay - 12) / 58, 0, 1) + 0.7f * Mathf.Clamp((lay - 70) / (2f * Rules.Tide.Cycle / Rules.Tide.TicksPerSecond), 0, 1);

    /// <summary>Where the sea falls dry the sand takes the lower half of the hull. The rest is seen from far, and nobody takes it for a ship that swims.</summary>
    private float Settles(Broken broken)
    {
        float ground = _land.HeightAt(broken.Where.Origin.X, broken.Where.Origin.Z), over = broken.Way!.Top - ground;
        return ground < -1.35f || over < 1.5f ? 0 : Math.Min(over - 1.5f, 2.1f) * Mathf.SmoothStep(20, 80, LiesFor(broken));
    }

    /// <summary>For pictures after a jump in time: what has sunk lies still.</summary>
    internal void LetSink() { foreach (Broken one in _all) if (one is { Keeps: true, Way: { } way }) (one.Born, one.Landed) = (_clock - 99, way.Landings.Count); }

    /// <summary>For tests and pictures: waits for everything that is worked out beside the game.</summary>
    public void Settle()
    {
        foreach (Look look in _looks.Values) look.Cutting?.Wait();
        foreach (Broken broken in _all) broken.Work?.Wait();
    }

    public override void _ExitTree()
    {
        try { Settle(); } catch (AggregateException) { } // told already
        if (Cuts.Count > 80) Cuts.Clear(); // about 1 MB each
        if (Raws.Count > 160) Raws.Clear();
    }
}
