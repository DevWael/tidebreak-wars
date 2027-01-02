shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_disabled;
#include "res://fog.gdshaderinc"
#include "res://clouds.gdshaderinc"
#include "res://trails.gdshaderinc"
#include "res://shock.gdshaderinc"
#include "res://sea.gdshaderinc"
#include "res://lens.gdshaderinc"

// The sea. Colour tells the depth: clear where a tank can wade, green where ships can sail, dark blue in the basins. The sheet lies a
// little above the level of the rules, so that tongues of water can run up the beach: what is no water there is left out.
uniform sampler2D shape_map : filter_linear, repeat_disable;  // height and slope of the ground
uniform sampler2DArray sea_waves : filter_linear_mipmap, repeat_enable;  // 64 moments of open sea: how it leans now, and at the next moment
uniform sampler2DArray sea_crests : filter_linear_mipmap, repeat_enable; // how high it stands now and next, how much foam is there now and next
uniform sampler2D sea_foam : filter_linear_mipmap, repeat_enable;        // how much foam it takes until a point is white: threads, streaks, patches. See tools/make_sea.py
uniform sampler2D way_map : hint_default_black, filter_linear, repeat_disable; // which way the swell runs, for two heights of the sea: see SeaField.cs
uniform sampler2D shelf_map : filter_linear, repeat_disable; // how high the ground looks, with shelves that wind, and the highest ground within a few metres: see SeaField.cs
uniform float shelf_there; // 0 until it is ready
uniform vec2 run_way = vec2(1.0, 0.0); // where the waves of the wind go to
uniform vec4 world;
uniform vec2 map_size;
uniform float level;
uniform float preview;
uniform bool full = true; // the Water setting: false leaves out the small waves, the lace and the sparkle
uniform vec3 tint = vec3(1.0);
uniform bool freezes = false;   // this map has sea ice
uniform sampler2D ice_map : filter_linear, repeat_disable;   // where the sea freezes
uniform sampler2D floes : filter_linear_mipmap_anisotropic, repeat_enable; // distance to the edge of a floe, its number, snow on it
uniform float held;             // how much of that is seen, from 0 to 1
uniform vec3 held_from;         // where the light began, x and z, and how far it has come
uniform float loose;            // 0: the ice carries tanks, 1: only drifting floes are left
const float SHARP = -0.3; // the pictures are not filtered at an angle, which would cost twice as much: this keeps them as crisp
uniform float rush;             // how hard the rising sea comes in, 0 to 1
uniform float turned_tide;      // how plain the line of foam is that lies on the sea after the tide has turned, 0 to 1
uniform float last_wave = -9.0; // over which depth its last great wave stands now, in m
varying vec3 place;

void vertex() { place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

// The open sea lies over itself in three sizes, each turned a little: so no pattern comes back that one could see from above.
const float BIG = 173.0, MIDDLE = 41.0, SMALL = 6.7; // m for one square
const vec2 LEFT_OF = vec2(0.906, 0.423), RIGHT_OF = vec2(0.940, -0.342);

vec2 turned(vec2 a, vec2 b) { return vec2(a.x * b.x - a.y * b.y, a.x * b.y + a.y * b.x); }

// How the water leans in a square of this size. frame: which moment of the 64. One look has this moment and the next one.
vec2 leans(vec2 at, vec2 way, float size, float frame, float soft) {
	vec4 both = (texture(sea_waves, vec3(vec2(dot(at, way), dot(at, vec2(-way.y, way.x))) / size, mod(floor(frame), 64.0)), soft) - 0.5) * 8.0;
	return turned(mix(both.rg, both.ba, fract(frame)), way);
}

// White where there is more foam than this point of the pattern asks for: a sheet, then holes in it, then threads, then nothing.
float froth(float much, float grain) { return smoothstep(0.94 - much, 1.34 - much, grain); }

void fragment() {
	vec2 shape = texture(shape_map, (place.xz - world.xy) / world.zw).rg;
	float uneven = textureLod(paper_map, place.xz / 190.0, 5.0).r * 2.0 - 1.0; // large soft patches
	vec2 at = (place.xz - world.xy) / world.zw, swell = swell_at(at, uneven);
	vec4 tongue = swash(place.xz, shape.g, swell);
	float low = level - shape.r, depth = low + tongue.x; // low: as the rules see it
	if (low < 0.35 && full) depth += 0.09 * textureLod(low_map, at, 0.0).r * smoothstep(0.35, 0.05, low); // the sea fills its channels first
	if (depth < 0.0) discard;
	if (lens_level > -900.0 && lens_deep(CAMERA_POSITION_WORLD, normalize(place - CAMERA_POSITION_WORLD), -INV_VIEW_MATRIX[2].xyz, flow) > 0.0) discard; // that part of the lens is under water
	vec2 fog = fog_at(place.xz);
	// Only for the colour: the edge of a shelf winds a little and is soft. Land that rose in the match is not in that picture.
	vec2 shelf = textureLod(shelf_map, at, 0.0).rg;
	float drawn = shelf_there > 0.5 && shape.r < shelf.g + 0.5 ? level - shelf.r : low, deep_look = drawn + tongue.x;
	bool blows = weather_falls.y > 1.5; // sand, snow and rain have no clouds that lie on the sea
	vec4 sheet = fog.x < 0.97 || mist_colour.a > 0.0 && !blows ? clouds(on_sheet(place, CAMERA_POSITION_WORLD)) : vec4(0.0);
	float covered = fog.x < 0.97 ? cloud_cover(fog.x, sheet.a) : 0.0;
	if (covered >= 1.0) {
		ALBEDO = vec3(0.0);
		EMISSION = unknown(sheet.rgb, place.xz);
	} else {
	vec2 uv = place.xz;
	float calm = smoothstep(0.0, 1.6, depth); // small waves in the shallows

	// The swell. A crest is steep in front, and steeper in shallow water.
	vec3 along_x = dFdx(place), along_y = dFdy(place);
	vec4 both_ways = textureLod(way_map, at, 0.0) * 2.0 - 1.004;
	vec2 runs = mix(both_ways.rg, both_ways.ba, swell_part) * swell_there;
	vec3 threads_far = full ? texture(sea_foam, uv.yx / 71.0 + vec2(0.31, flow * 0.0012), SHARP).rgb : vec3(0.5);
	float patches = threads_far.b;
	float strong = swell.y * (1.0 + 0.6 * weather.w), high = (0.30 + 1.15 * strong) * (0.75 + 0.5 * uneven), steep = smoothstep(4.5, 0.8, depth);
	float slope = mix(-sin(tongue.y * 6.2832), 1.05 * exp(-11.0 * (1.0 - tongue.y)) * smoothstep(1.0, 0.95, tongue.y) - 0.40 * exp(-3.0 * tongue.y) * smoothstep(0.0, 0.06, tongue.y), steep);

	float open = smoothstep(0.02, 0.45, swell.y), wind = 0.55 + 0.45 * open + 0.75 * weather.w;
	vec2 across_way = vec2(-run_way.y, run_way.x), in_big = vec2(dot(uv, run_way), dot(uv, across_way)) / BIG;
	float frame = flow * 5.2;
	vec4 tops = texture(sea_crests, vec3(in_big, mod(floor(frame), 64.0)), SHARP);
	float top = (mix(tops.r, tops.g, fract(frame)) - 0.5) * 7.0, folded = mix(tops.b, tops.a, fract(frame)); // how high the waves of the wind stand here, about -2 to 3, and where they fold over
	float large = smoothstep(0.6, 3.5, depth) * open;
	vec2 lean = leans(uv, run_way, BIG, frame, 0.0) * (0.055 + 0.055 * weather.w) * large * wind, slow_lean = lean; // foam follows only the large waves: the small ones would make it tremble
	if (full) {
		float near = smoothstep(-300.0, -70.0, VERTEX.z);
		lean += leans(uv + 17.0, turned(run_way, LEFT_OF), MIDDLE, flow * 8.5, mix(0.9, -0.2, near)) * mix(0.020, 0.075, calm) * wind;
		lean += leans(uv + 5.0, turned(run_way, RIGHT_OF), SMALL, flow * 15.0, mix(1.2, -0.2, near)) * mix(0.035, 0.095, calm) * (0.25 + 0.75 * near) * wind;
	}
	lean += runs * slope * strong * mix(0.16, 0.38, steep) * smoothstep(0.05, 0.6, depth);
	// While the sea rises, rollers run in over the flats. Each follows a line of equal depth, so it bends around every bank and into every
	// channel, and comes to the edge of the water by itself. x: how white it is there, y: what it leaves behind, z: how it leans.
	vec3 roller = vec3(0.0);
	vec2 inland = vec2(0.0);
	if (rush > 0.01 && low < 3.6) {
		float low_x = dFdx(shape.r), low_y = dFdy(shape.r), even = max(shape.g, 0.03), bent = low + 0.20 * uneven; // even: how steep the ground is
		inland = vec2(low_x * along_y.z - low_y * along_x.z, low_y * along_x.x - low_x * along_y.x);
		inland /= along_x.x * along_y.z - along_x.z * along_y.x;
		inland /= max(length(inland), 0.03);
		float line = bent * 1.1 + flow * 0.085, number = floor(line), after = (line - number) / 1.1 / even + 2.6 * (patches - 0.5) + 1.4 * (threads_far.r - 0.5); // m behind the crest, which is ragged
		float row = smoothstep(-0.35, 0.25, sin(9.0 * uneven + 2.4 * number)); // no crest is whole, and each has its gaps elsewhere
		float here = rush * row * mix(0.45, 1.0, smoothstep(0.012, 0.035, shape.g)) * smoothstep(2.7, 1.5, low) * smoothstep(-0.02, 0.10, low);
		roller = here * vec3(smoothstep(0.0, 0.7, after) * smoothstep(3.4, 1.2, after), smoothstep(1.0, 3.0, after) * exp(-after / 6.0), exp(-after / 2.5) - 0.5 * exp(-after / 7.0));
		if (last_wave > -5.0) {
			float past = (bent - last_wave) / even; // the great one is higher, whole, and drags a field of foam
			roller = max(roller, smoothstep(0.05, 0.4, rush) * vec3(smoothstep(-1.0, 0.6, past) * smoothstep(8.0, 3.0, past), smoothstep(2.0, 6.0, past) * exp(-max(past, 0.0) / 24.0), 1.5 * step(-1.5, past) * exp(-max(past, 0.0) / 9.0) - 1.1 * step(past, -1.5) * exp((past + 1.5) / 5.0)));
		}
		if (!full) roller.y *= 0.3; // the one picture of foam that Low looks at would show as a grid
		lean += inland * roller.z * 0.60 * smoothstep(0.36, 0.14, shape.g); // not at a cliff: it falls evenly within each metre of the map, and showed as blue blocks
	}
	vec3 ridge = vec3(0.0); // of the shock of a blast
	if (shock_one_sea.z + shock_two_sea.z > 0.0) {
		ridge = (ridge_of(shock_one.xy, shock_one_sea, uv) + ridge_of(shock_two.xy, shock_two_sea, uv)) * fog.y * smoothstep(0.0, 1.2, depth);
		lean += ridge.xy * 0.55;
	}
	lean /= 1.0 + 1.3 * length(lean); // a wave that leans further would take its light from below the horizon
	// The side of a wave that turns away from the eye is hidden behind the wave. This sheet is flat and would show it, as a grey plate with a pale edge: so no wave leans away further than one could see.
	vec3 way = normalize(place - CAMERA_POSITION_WORLD);
	float away_from_eye = dot(lean, way.xz), most_away = max(-0.42 * way.y, 0.004);
	if (away_from_eye > most_away) lean -= way.xz / max(dot(way.xz, way.xz), 0.01) * (away_from_eye - most_away) * (1.0 - most_away / away_from_eye);
	NORMAL_MAP = vec3(0.5 + lean * 0.85, 1.0);

	float bubbles_wide = threads_far.r;
	vec3 wade = vec3(0.045, 0.370, 0.360), sail = vec3(0.003, 0.108, 0.140), deep = vec3(0.003, 0.030, 0.076);
	vec3 colour = mix(mix(wade, sail, smoothstep(0.95, 1.40, drawn + 0.06 * (bubbles_wide - 0.5))), deep, 1.0 - exp(-0.27 * max(deep_look - 1.7 + 0.35 * uneven, 0.0))); // at 1.2 m of the rules a tank stops: there the glowing green ends, and one sees it from every height. // the floor of the sea is full of hills: a harder change would show them as spots
	colour *= tint;
	colour *= mix(vec3(1.0), vec3(0.20, 0.30, 0.34), weather_falls.z); // without the sun nothing glows in it
	if (night.x > 0.0) colour = mix(colour, vec3(dot(colour, vec3(0.2, 0.5, 0.3))) * hour_sea.rgb * (1.0 + 0.7 * smoothstep(1.40, 0.95, drawn)), 0.80 * night.x); // and where a tank can go it stays brighter
	colour = mix(colour, vec3(dot(colour, vec3(0.3, 0.5, 0.2))) * vec3(0.70, 1.12, 1.12) + 0.004, 0.30 * weather_falls.z); // the sea has the colour of the sky
	// In bad weather it takes the colour of that weather, and comes and goes with it. The deep is dull and the shallows stay a little brighter, so the edge where tanks stop and ships run aground is as clear as before.
	// The light of the rain is blue itself: what shall look grey and green in it is nearly brown here.
	float rains = weather_falls.x, flies = weather_falls.y > 1.5 && mist_colour.a > 0.0 ? smoothstep(0.0, 0.25, weather_falls.z) : 0.0, sands = weather_falls.y < 3.5 && rains <= 0.0 ? flies : 0.0, snows = weather_falls.y > 3.5 ? flies : 0.0;
	if (rains + sands + snows > 0.0) {
		float bright = dot(colour, vec3(0.3, 0.5, 0.2)), wades = smoothstep(1.40, 0.95, drawn); // wades: where a tank can go
		colour = mix(colour, bright * mix(vec3(0.62, 0.86, 0.60), vec3(0.90, 1.84, 1.44), wades), 0.72 * rains);
		colour = mix(colour, bright * vec3(1.45, 1.02, 0.58), 0.40 * sands * (1.0 - 0.4 * wades));
		colour = mix(colour, bright * mix(vec3(0.72, 0.86, 0.84), vec3(1.05, 1.90, 1.86), wades), 0.66 * snows); // dark as steel
	}
	// Light shines through a crest, most where it leans towards the eye, and the valley behind it is dark: so one sees the waves from far above, also under a grey sky.
	float crest = 0.5 + 0.5 * cos(6.2832 * tongue.y), row_here = strong * (0.35 + 0.65 * smoothstep(0.10, 0.75, patches + 0.35 * uneven)) * smoothstep(0.3, 1.2, depth);
	float lit_up = clamp(0.52 * pow(crest, 4.0) * row_here + 0.30 * large * smoothstep(0.2, 2.6, top), 0.0, 1.0);
	colour *= 1.0 - 0.34 * row_here * (1.0 - crest) - 0.22 * large * smoothstep(0.2, -1.8, top);
	colour += mix(vec3(0.004, 0.075, 0.072) * tint, vec3(0.062, 0.066, 0.052), 0.8 * rains) * lit_up * (0.55 + 1.6 * clamp(dot(lean, -way.xz) + 0.12, 0.0, 0.6)) * (1.0 - 0.6 * weather_falls.z);
	colour *= clamp(1.0 + 1.5 * (lean.x + lean.y) * calm, 0.45, 1.8);
	float cover = mix(0.10, 0.60, smoothstep(0.0, 0.92, min(depth, max(deep_look, 0.0))));
	cover = max(mix(cover, 0.96, smoothstep(0.95, 1.55, deep_look)), 0.96 * smoothstep(1.3, 2.4, depth)) + 0.04 * smoothstep(1.7, 3.1, depth) /* deeper than 3.3 m the ground is not worked out: see ground.gdshader */;

	if (OUTPUT_IS_SRGB) colour = 1.7 * colour + vec3(0.001, 0.010, 0.017); // the simple renderer mixes light otherwise, and deep water came out black

	// The tongue that runs up the beach is a thin film: one sees it by the sky in it. It runs back, and the wet sand below comes out.
	float film = smoothstep(0.03, -0.03, low) * smoothstep(0.0, 0.035, depth);
	cover = max(cover, 0.42 * film);
	colour = mix(colour, vec3(0.030, 0.042, 0.045), film);

	// Foam: lace along the shore that comes and goes, waves rolling in, whitecaps far out, and what ships leave behind.
	// What the pattern lies on is pushed to and fro by the waves.
	vec2 drifting = uv + slow_lean * 3.0 + runs * strong * 0.8 * sin(6.2832 * tongue.y);
	vec3 threads_near = texture(sea_foam, drifting / 17.0, SHARP).rgb;
	float bubbles = threads_near.r, lace = full ? threads_far.r : bubbles, grain = 0.60 * bubbles + 0.40 * lace, threads = grain;
	float shore = depth / max(shape.g, 0.012), beach = low / max(shape.g, 0.012); // distance to the edge of the water in m, now and on average
	float aged = fract(tongue.y - 0.06 + 0.15 * (0.5 - patches) + 0.09 * (0.5 - bubbles)); // the age of this wave for its foam: ahead here, behind there, so that nothing ends in a straight line
	// The edge itself: a white rim while a tongue runs up. When it slides back its foam stays behind, gets holes, is threads and is gone.
	float fresh = smoothstep(0.40, 0.10, tongue.y), old = smoothstep(0.02, 0.2, aged) * (1.0 - aged), lively = smoothstep(0.0, 0.3, swell.y);
	float much = smoothstep(0.5 + 1.3 * tongue.z * patches, 0.0, shore) * (0.10 + 0.85 * fresh * (0.4 + 0.6 * lively) + 0.35 * patches);
	much = max(much, smoothstep(3.6 + 2.6 * tongue.z, 0.4, beach) * (0.16 + 0.72 * old * (0.35 + 0.65 * lively)));
	// Breakers: a crest falls over where the water is not much deeper than the wave is high. In front it is white, behind it leaves a field that breaks up.
	float breaks = smoothstep(high * 2.6, high * 1.1, depth) * smoothstep(0.03, 0.22, low) * smoothstep(0.06, 0.28, strong) * mix(0.62, 1.0, smoothstep(0.012, 0.05, shape.g)); // over wide flats a wave has lost most of its force
	if (breaks > 0.0) {
		float whole = fract(sin(mod(floor(swell.x), 97.0) * 12.99) * 437.6); // waves come in sets: some crests are great, others hardly break, so the rows are not all alike
		float parts = smoothstep(0.24, 0.60, tongue.w + 0.30 * strong + 0.42 * (whole - 0.55)) * mix(0.55, 1.0, whole); // and none breaks everywhere at once
		float ragged = tongue.y - 0.06 + 0.15 * (0.5 - patches) + 0.09 * (0.5 - bubbles); // here it is ahead, there behind
		float front = smoothstep(-0.02, 0.012, ragged) * smoothstep(0.17, 0.06, ragged), trail = smoothstep(0.02, 0.09, ragged) * exp(-2.3 * tongue.y);
		much = max(much, breaks * parts * max(1.02 * front, 0.80 * trail));
	}
	// What the last waves left there comes in with the next one, in lines along the shore.
	float line = smoothstep(0.55, 0.0, aged) * smoothstep(0.0, 0.05, aged);
	much = max(much, (0.16 + 0.62 * line) * lively * smoothstep(5.0 + 22.0 * strong, 1.0, beach) * smoothstep(0.02, 0.15, low) * (0.45 + 0.75 * patches));
	// Against a cliff or a wall the sea stands up and falls back: white at the rock, and further out only threads of it.
	float wall = smoothstep(0.35, 0.8, shape.g) * smoothstep(0.03, 0.35, strong) * (shelf_there > 0.5 ? smoothstep(0.65, 0.15, level - max(shelf.g, shape.r)) : 1.0); // a wall that stands wholly under water stops no wave
	if (wall > 0.0) {
		float reach = 2.5 + 8.0 * strong * (0.5 + patches);
		much = max(much, wall * (0.40 + 0.62 * exp(-2.4 * aged) * smoothstep(0.0, 0.06, aged)) * pow(clamp(1.0 - max(beach, 0.0) / reach, 0.0, 1.0), 0.8));
	}
	// Where the tide turned, the water that goes and the water that comes meet: a long crooked line of foam off the shore, that gets gaps and goes.
	if (turned_tide > 0.0 && full) {
		float off_line = (low - 2.3 - 0.9 * uneven - 0.5 * (patches - 0.5)) / max(shape.g, 0.07); // m from it
		much = max(much, turned_tide * (0.60 * exp(-off_line * off_line * 0.45) + 0.34 * exp(-abs(off_line + 3.0) * 0.35)) * smoothstep(0.20, 0.62, patches + 0.25 * uneven));
	}
	much = min(much, 0.90); // there are always holes
	float foam = max(froth(much, grain), 0.42 * froth(1.40 * much, grain)) * smoothstep(0.0, 0.25, much); // and around it a thin film of bubbles
	if (rush > 0.01) {
		foam += (full ? max(froth(0.88 * roller.x, grain), 0.42 * froth(1.2 * roller.x, grain)) * smoothstep(0.0, 0.3, roller.x) : roller.x * (0.55 + 0.75 * threads)) + froth(0.85 * roller.y, grain) * smoothstep(0.0, 0.2, roller.y);
		foam += 0.75 * rush * smoothstep(5.5, 0.0, beach) * smoothstep(0.30, 0.75, threads + 0.12); // the edge of the water is white as long as it moves
	}
	// The wind makes white horses where its waves fold over. None in a lagoon.
	float horses = smoothstep(0.02, 0.5, folded * (0.7 + 0.6 * patches)) * open * smoothstep(1.6, 4.0, depth) * (0.42 + 0.55 * weather.w);
	if (weather.w > 0.3 && depth > 0.8) {
		// In a storm the crests break far out too: rows of white with gaps, steep in front, threads behind them, and streaks that the wind draws.
		vec2 gale = mist_front.xy, drawn = vec2(dot(uv, vec2(-gale.y, gale.x)), dot(uv, gale));
		float streak = texture(sea_foam, drawn.yx / 47.0 - vec2(flow * 0.05, 0.0), SHARP).g, wild = smoothstep(0.3, 0.55, weather.w) * smoothstep(0.08, 0.45, swell.y);
		float row = smoothstep(0.34, 0.60, tongue.w + 0.22 * uneven + 0.45 * (patches - 0.5)), behind = tongue.y - 0.05 + 0.13 * (0.5 - patches) + 0.08 * (0.5 - bubbles);
		float lip = smoothstep(-0.02, 0.012, behind) * smoothstep(0.15, 0.05, behind), back = smoothstep(0.03, 0.10, behind) * exp(-3.0 * tongue.y);
		horses = max(horses, wild * row * max(0.90 * lip, 0.75 * back)); // never so much that no hole is left: from near that is a white blot
		foam += wild * 0.40 * froth(0.12 + 0.26 * smoothstep(0.7, 0.1, tongue.y), streak);
	}
	foam += froth(horses, grain) * smoothstep(0.0, 0.2, horses);
	vec2 on_map = clamp(place.xz, vec2(0.0), map_size - 0.01);
	float inside = step(0.0, min(min(place.x, place.z), min(map_size.x - place.x, map_size.y - place.z)));
	vec2 trail_here = trail_at(on_map) * inside;
	foam += max(froth(1.05 * trail_here.g, grain), 0.35 * froth(1.4 * trail_here.g, grain)) * smoothstep(0.02, 0.22, trail_here.g);
	if (ridge.z > 0.0) foam += smoothstep(0.30, 0.95, ridge.z * (0.55 + 0.9 * max(bubbles, lace)));
	foam = clamp(foam, 0.0, 1.0);
	// Water full of bubbles is pale: under foam, around it, and for a while where a ship went.
	float churned = clamp(max(0.75 * much, trail_here.g * (0.15 + 1.1 * grain)), 0.0, 1.0) * smoothstep(0.25, 1.4, depth);
	colour = mix(colour, (vec3(0.045, 0.27, 0.27) + 0.3 * colour) * mix(vec3(1.0), tint, 0.7) * (1.0 - 0.75 * night.x), 0.40 * churned * (0.6 + 0.4 * grain) * (1.0 - 0.8 * weather_falls.z));
	// Thin at its edge and thick where there is much of it, with a side in the light and a grey one: so it lies on the water and is no paint.
	float most = max(max(much, horses), trail_here.g), heap = smoothstep(0.0, 0.50, grain - 1.0 + most), thick = smoothstep(0.25, 1.0, foam) * mix(0.35, 1.0, heap);
	float lump = clamp((threads_near.g - 0.5) * 0.5 + (bubbles - lace) * 0.35 + 1.2 * (slow_lean.x + slow_lean.y), -0.35, 0.30);

	// Water that turns back into land at Ebb.
	float stripe = smoothstep(0.55, 0.60, fract((place.x + place.z) / 7.0)) * preview * step(-1.2, shape.r) * inside;
	colour = mix(colour, vec3(0.80, 0.55, 0.18), stripe * 0.7);
	float outside = max(max(-place.x, place.x - map_size.x), max(-place.z, place.z - map_size.y));
	float dim = mix(1.0, 0.72, smoothstep(0.0, 6.0, outside));

	// Sea ice: one white field at Ebb, cracks when the water lifts it, then floes that drift apart.
	float iced = 0.0;
	vec3 ice = vec3(0.0);
	if (freezes) {
		float field = texture(ice_map, (place.xz - world.xy) / world.zw).r;
		if (field > 0.02) {
			vec2 drift = loose * 5.0 * vec2(sin(flow * 0.045 + uneven * 2.0), cos(flow * 0.037 + uneven * 3.0));
			// The pictures are pulled about over some hundred metres, each in its own way, so that from high up no tile comes back.
			vec2 pulled = uv + 34.0 * sin(uv.yx * vec2(0.0125, 0.0107) + 1.0) + 9.0 * sin(uv.yx * vec2(0.031, 0.027)), other = uv.yx + 27.0 * sin(uv * vec2(0.0113, 0.0139) + 4.0) + 7.0 * sin(uv * vec2(0.037, 0.029) + 2.0); // by waves and not by a picture: its steps would cut each crack to a comb
			vec4 floe = texture(floes, (pulled + drift) / 118.0), chip = texture(floes, (other - drift * 1.3) / 43.0 + 0.21);
			// Large floes break into smaller ones, and more and more of them are gone.
			// Its outer rim, some metres wide, is always broken into small pieces, or the field would end like a sheet of paper.
			float rim = smoothstep(0.92, 0.35, field), shattered = max(smoothstep(0.2, 0.7, loose), rim), away = mix(floe.r, min(floe.r, chip.r * 0.45), shattered);
			float gap = mix(0.004, 0.115, smoothstep(0.1, 0.6, loose)) + 0.035 * smoothstep(0.0, 0.12, loose) * smoothstep(0.35, 0.65, 0.5 + 0.5 * uneven + 0.8 * floe.g - 0.4) + 0.075 * rim, point = fwidth(away) + 0.002;
			float left = 1.0 - smoothstep(floe.g * 0.62 + chip.g * 0.38 - 0.03, floe.g * 0.62 + chip.g * 0.38 + 0.03, loose * 0.80);
			iced = smoothstep(gap - point, gap + point, away) * mix(1.0, left, step(0.3, loose)) * smoothstep(0.14, 0.42, field + 0.50 * (chip.g - 0.5));
			float dust = texture(paper_map, uv / 71.0).r, snow = smoothstep(0.26, 0.74, dust * 0.62 + floe.b * 0.16 + 0.10 + 0.10 * (floe.g - 0.5) + 0.34 * uneven); // in large drifts, with a little of the wind and of the floe
			ice = mix(vec3(0.28, 0.45, 0.56), vec3(0.46, 0.63, 0.75), snow) * (0.90 + 0.16 * chip.b);
			ice = mix(ice, vec3(0.86, 0.91, 0.94), smoothstep(gap + 0.05, gap + 0.01, away) * smoothstep(0.1, 0.3, loose)); // wet broken edges
			ice *= mix(mix(vec3(0.42, 0.54, 0.61), vec3(0.88, 0.92, 0.94), smoothstep(0.35, 0.62, dust) * (1.0 - smoothstep(0.0, 0.1, loose))), vec3(1.0), mix(1.0, smoothstep(0.0, 0.022 + point, away), mix(0.45, 1.0, smoothstep(-330.0, -120.0, VERTEX.z)))); // the cracks between floes that still hold
			float marks = trail_here.r;
			ice *= 1.0 - 0.40 * marks;
			foam *= 1.0 - smoothstep(0.1, 0.6, field) * mix(1.0, 0.5, loose);
			colour *= mix(1.0, 0.75, field * (1.0 - loose));
		}
	}

	// The sky lies on the water as in a mirror, most of it far away and where a wave leans back. Made here, because a real reflection turns
	// calm water white. Clouds are in it too, and the sun, broken into sparks.
	vec3 up = normalize(vec3(lean.x, 1.0, lean.y));
	float flat_look = 1.0 - clamp(dot(up, -way), 0.0, 1.0), mirror = (0.022 + 0.30 * film + 0.42 * flat_look * flat_look * flat_look) * (1.0 - 0.6 * weather_falls.x) + 0.50 * smoothstep(0.09, 0.0, -way.y) /* haze at the horizon */;
	vec3 sky = sky_in(way, up);
	float sun = cloud_shade.z > 0.0 ? 1.0 - 0.50 * cloud_shade.z * smoothstep(0.10, 0.95, textureLod(cloud_map, (uv + cloud_shade.xy) * cloud_shade.w, 4.5).g) : 1.0; // softer than on land: water is lit from inside, too
	float above = 0.4;
	if (full && cloud_shade.w > 0.0) {
		// They lie on the water as wide flat pieces, pushed about by the waves. From high above it is the true mirror of clouds in 260 m; from low down that would draw every cloud upright, as a block. Near the horizon all is haze.
		vec2 from_eye = place.xz - CAMERA_POSITION_WORLD.xz;
		above = textureLod(cloud_map, (uv + cloud_shade.xy + from_eye * min(260.0 / max(CAMERA_POSITION_WORLD.y - level, 1.0), 1.0) + slow_lean * 80.0) * cloud_shade.w, 4.0).g;
		above = mix(0.42, above, smoothstep(0.03, 0.22, -way.y));
		sky = mix(sky, vec3(dot(sky_far, vec3(0.4))) * vec3(0.96, 1.0, 1.06), 0.6 * smoothstep(0.15, 0.95, above) * step(0.001, cloud_shade.z));
	}
	sky = mix(sky, vec3(dot(sky, vec3(0.33))) * vec3(0.76, 0.80, 0.77), 0.8 * rains);
	vec3 half_way = normalize(glitter.xyz - way);
	float path = max(dot(normalize(vec3(lean.x * 0.75, 1.0, lean.y * 0.75)), half_way), 0.0);
	float point_of = pow(path, 700.0); // with HDR the heart of a spark is as bright as the screen can be, and no spark gets larger
	float spark = (0.034 * pow(path, 50.0) + 0.32 * point_of * smoothstep(0.35, 0.9, bubbles) * (1.0 + 12.0 * over_white * step(400.0, VIEWPORT_SIZE.x) * point_of * point_of)) * glitter.w * sun;

	colour = mix(mix(colour, mix(vec3(0.40, 0.58, 0.60), vec3(0.76, 0.82, 0.83), thick) * (0.84 + lump), foam * mix(0.65, 1.0, thick)), ice, iced) * dim * sun;
	foam = max(foam, iced);
	NORMAL_MAP = mix(NORMAL_MAP, vec3(0.5, 0.5, 1.0), iced * 0.85);
	if (weather_falls.x > 0.0) colour += vec3(0.10, 0.12, 0.13) * drop_rings(uv) * weather_falls.x * (1.0 - iced) * smoothstep(330.0, 60.0, -VERTEX.z);
	if (iced > 0.0) colour = mix(colour, SNOW * vec3(0.66, 0.86, 1.02) * dim, iced * weather.y * 0.7); // the wind sweeps the ice: it is darker and bluer than snow on land
	float mist = 0.0;
	vec4 air = sheet;
	if (mist_colour.a > 0.0) {
		if (blows) {
			air = driven(place.xz);
			air.a *= mix(0.45, 1.0, smoothstep(45.0, 150.0, -VERTEX.z));
		}
		mist = mist_over(place.xz, level, air.a) * (blows ? 0.34 : 0.80); // over the sea only a thin veil: one must see water, foam and shore
	}
	if (dawn > 0.0) colour = mix(colour, vec3(dot(sky_far, vec3(0.33))) * vec3(0.92, 0.95, 1.0), 0.62 * dawn * dawn_mist(above, uneven) * smoothstep(0.2, 2.0, low));
	colour = under_clouds(colour, fog.x);
	ALBEDO = remembered(colour, fog.y) * (1.0 - covered) * (1.0 - mist);
	ALPHA = mix(clamp(mix(cover, 0.95, foam) * smoothstep(0.0, 0.05, depth), 0.75 * stripe, 1.0), 1.0, max(max(covered, iced), mist * smoothstep(0.0, 0.05, depth)));
	EMISSION = (sky * mirror * mix(0.45, 1.0, fog.y) * (1.0 - night.x * 0.6) + vec3(1.0, 0.93, 0.78) * spark * smoothstep(0.0, 0.5, depth) * fog.y * (1.0 - weather_falls.z) * (1.0 - night.x)) * (1.0 - foam) * (1.0 - iced) * (1.0 - mist) * dim * (1.0 - covered) + mist_light(air.rgb) * mist * mix(0.62, 1.0, fog.y) * (1.0 - covered) + unknown(sheet.rgb, place.xz) * covered;
	if (night.x > 0.0) {
		vec2 away = way.xz / max(length(way.xz), 0.1);
		float facing = dot(lean, away) + 0.06 * (bubbles - 0.5), flakes = smoothstep(0.045, 0.16, facing) + 0.4 * smoothstep(-0.06, -0.18, facing); // the sides of the waves that mirror what stands behind them
		// A lamp over water lights little of it. What one sees is its mirror, drawn out towards the eye and broken by every wave: gold and dark side by side, and no pale disc.
		vec3 lit = 0.55 * lamps(place.xz + lean * 9.0) * colour + lamps(place.xz + away * (5.0 + 9.0 * lean.y) + lean * vec2(5.0, 16.0)) * (0.9 * colour * (1.0 - 0.8 * foam) + vec3(0.022 + 0.26 * flakes) * (1.0 - foam));
		EMISSION += lit * (1.0 - 0.6 * iced) /* white ice under a lamp burnt out */ * mix(0.10, 1.0, fog.y) * (1.0 - covered);
		// On some coasts the surf and the wake of a ship glow by themselves.
		EMISSION += hour_surf.rgb * (0.55 * foam * foam + 0.35 * churned * grain) * mix(0.25, 1.0, fog.y) * (1.0 - iced) * (1.0 - covered) * (1.0 - mist);
		// The last light lies on the crests, all over the sea.
		EMISSION += hour_road.rgb * night.y * 0.55 * smoothstep(0.50, 0.95, lit_up) * smoothstep(0.02, 0.12, facing) /* only the tips: more of it made the green sea olive */ * (1.0 - foam) * (1.0 - iced) * (1.0 - mist) * sun * mix(0.25, 1.0, fog.y) * (1.0 - covered) * (1.0 - 0.8 * weather_falls.z);
		// The moon, or the evening sun, lies on the waves as a road of light.
		// Narrow across the view and long along it, and broken where a wave leans away.
		vec3 half_moon = normalize(night_moon.xyz - way), right = vec3(-away.y, 0.0, away.x);
		float wide = night.y; // the evening sun is large, and its road is broad
		float side = dot(half_moon.xz, right.xz) - 0.50 * dot(lean, right.xz), far_off = dot(half_moon.xz, away) - 0.40 * dot(lean, away);
		// In the middle it is nearly whole, to the sides only the waves that lean the right way still catch it.
		float catches = abs(dot(lean, away) + 0.05 * (bubbles - 0.5)) * (0.55 + 0.6 * bubbles), long_ = exp(-far_off * far_off * mix(14.0, 6.0, wide)), core = exp(-side * side * mix(260.0, 90.0, wide)), wing = exp(-side * side * mix(42.0, 14.0, wide));
		float sheen = 0.7 * core * long_, sharp = 0.05 * wide /* few and bright: broad and weak gold on green water is brown */, glints = long_ * (0.75 * core * smoothstep(0.03 + sharp, 0.14 + sharp, catches) + wing * smoothstep(0.10 + sharp + 0.13 * (1.0 - wing), 0.17 + sharp + 0.13 * (1.0 - wing), catches));
		EMISSION += hour_road.rgb * night.z * (mix(0.05, 0.07, wide) * sheen + mix(0.46, 1.5, wide * wide) * (1.0 - 0.70 * weather.w) /* in a storm every wave would catch it, and the sea were full of white rags */ * glints * (1.0 + over_white)) * smoothstep(0.4, 2.2, depth) * (1.0 - foam) * (1.0 - mist) * mix(0.25, 1.0, fog.y) * dim * (1.0 - covered) * (1.0 - 0.8 * weather_falls.z);
		EMISSION += colour * night.x * 0.35 * stripe * (1.0 - covered);
	}
	if (held > 0.0) {
		// A held sea: glass with light in it, a bright line where it stands on the shore, and a front that has run over it.
		float far = distance(place.xz, held_from.xy), reached = held * smoothstep(0.0, 12.0, held_from.z - far);
		float veins = pow(clamp(1.0 - 2.6 * abs(lace - 0.45), 0.0, 1.0), 5.0) * calm * (0.45 + 0.55 * uneven);
		float line = smoothstep(3.2, 0.4, shore) * smoothstep(0.0, 0.03, depth);
		float front = held * exp(-abs(held_from.z - far) / 7.0);
		float light = (max(veins, 0.0) * 0.50 + line * 0.85 + 0.05 * calm) * reached + 0.9 * front;
		EMISSION += vec3(0.24, 0.80, 1.0) * light * fog.y * dim * (1.0 - covered);
		ALPHA = max(ALPHA, clamp(light, 0.0, 0.85) * fog.y);
	}
	ROUGHNESS = mix(0.12, 0.8, foam);
	SPECULAR = 0.0; // the sky in it is worked out above. Godot's own would come on top, and draw a pale line wherever a wave is seen edge on
	}
}

// Water is lit from inside too: the shadow of a rock or a ship on it is soft and never deep, and does not cut foam into blue pieces.
void light() {
	float lit = LIGHT_IS_DIRECTIONAL ? mix(0.50, 1.0, ATTENUATION) : ATTENUATION;
	DIFFUSE_LIGHT += clamp(dot(NORMAL, LIGHT), 0.0, 1.0) * lit * LIGHT_COLOR / PI;
}
