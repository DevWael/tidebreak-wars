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
uniform sampler2D foam_map : filter_linear_mipmap, repeat_enable;
uniform sampler2DArray waves : filter_linear_mipmap, repeat_enable; // 16 frames: normal, normal, whitecaps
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
uniform float last_wave = -9.0; // over which depth its last great wave stands now, in m
varying vec3 place;

void vertex() { place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

vec3 wave(vec2 uv, float speed) {
	float frame = flow * speed;
	return mix(texture(waves, vec3(uv, mod(floor(frame), 16.0)), SHARP), texture(waves, vec3(uv, mod(floor(frame) + 1.0, 16.0)), SHARP), fract(frame)).rgb;
}

void fragment() {
	vec2 shape = texture(shape_map, (place.xz - world.xy) / world.zw).rg;
	float uneven = texture(paper_map, place.xz / 190.0).r * 2.0 - 1.0; // large soft patches
	vec2 at = (place.xz - world.xy) / world.zw, swell = swell_at(at, uneven);
	vec4 tongue = swash(place.xz, shape.g, swell);
	float low = level - shape.r, depth = low + tongue.x; // low: as the rules see it
	if (low < 0.35 && full) depth += 0.09 * textureLod(low_map, at, 0.0).r * smoothstep(0.35, 0.05, low); // the sea fills its channels first
	if (depth < 0.0) discard;
	if (lens_level > -900.0 && lens_deep(CAMERA_POSITION_WORLD, normalize(place - CAMERA_POSITION_WORLD), -INV_VIEW_MATRIX[2].xyz, flow) > 0.0) discard; // that part of the lens is under water
	vec2 fog = fog_at(place.xz);
	vec4 sheet = fog.x < 0.97 || mist_colour.a > 0.0 ? clouds(on_sheet(place, CAMERA_POSITION_WORLD)) : vec4(0.0);
	float covered = fog.x < 0.97 ? cloud_cover(fog.x, sheet.a) : 0.0;
	if (covered >= 1.0) {
		ALBEDO = vec3(0.0);
		EMISSION = sheet.rgb;
	} else {
	vec2 uv = place.xz;
	float calm = smoothstep(0.0, 1.6, depth); // small waves in the shallows

	// The swell: which way it runs comes from how its time changes over the ground. A crest is steep in front, and steeper in shallow water.
	vec3 along_x = dFdx(place), along_y = dFdy(place);
	float across = along_x.x * along_y.z - along_x.z * along_y.x, turn_x = dFdx(swell.x), turn_y = dFdy(swell.x);
	vec2 runs = abs(turn_x) + abs(turn_y) < 0.4 ? vec2(turn_x * along_y.z - turn_y * along_x.z, turn_y * along_x.x - turn_x * along_y.x) / across : vec2(0.0);
	if (min(dot(along_x, along_x), dot(along_y, along_y)) < 0.0016) {
		// From near two points of the screen lie closer together than the picture of the swell can tell apart: most would be flat and some a wall.
		vec2 side = vec2(swell_at(at + vec2(1.5, 0.0) / world.zw, uneven).x, swell_at(at + vec2(0.0, 1.5) / world.zw, uneven).x) - swell.x;
		runs = abs(side.x) + abs(side.y) < 0.4 ? side : vec2(0.0);
	}
	runs = -runs / max(length(runs), 0.001);
	float strong = swell.y * (1.0 + 0.6 * weather.w), high = (0.30 + 1.15 * strong) * (0.75 + 0.5 * uneven), steep = smoothstep(4.5, 0.8, depth);
	float slope = mix(-sin(tongue.y * 6.2832), 1.05 * exp(-11.0 * (1.0 - tongue.y)) - 0.40 * exp(-3.0 * tongue.y) * smoothstep(0.0, 0.06, tongue.y), steep);

	vec3 big = wave(uv / 46.0, 2.0), small = full && VERTEX.z > -520.0 ? wave(vec2(-uv.y, uv.x) / 17.0 + 0.37, 2.6) : vec3(0.5);
	vec2 lean = ((big.rg - 0.5) * 0.9 + (small.rg - 0.5) * 0.8) * mix(0.3, 1.0, calm) * (0.55 + 0.6 * smoothstep(0.0, 0.6, swell.y) + 0.7 * weather.w);
	lean += runs * slope * strong * mix(0.10, 0.34, steep) * smoothstep(0.05, 0.6, depth);
	// While the sea rises, rollers run in over the flats. Each follows a line of equal depth, so it bends around every bank and into every
	// channel, and comes to the edge of the water by itself. x: how white it is there, y: what it leaves behind, z: how it leans.
	vec3 roller = vec3(0.0);
	vec2 inland = vec2(0.0);
	if (rush > 0.01 && low < 3.6) {
		// The height of the ground is taken from wide around: only the large shape of it guides a wave.
		vec2 aside = vec2(7.0) / world.zw;
		float east = textureLod(shape_map, at + vec2(aside.x, 0.0), 0.0).r, west = textureLod(shape_map, at - vec2(aside.x, 0.0), 0.0).r;
		float south = textureLod(shape_map, at + vec2(0.0, aside.y), 0.0).r, north = textureLod(shape_map, at - vec2(0.0, aside.y), 0.0).r;
		inland = vec2(east - west, south - north) / 14.0;
		float even = max(length(inland), 0.03), bent = level - 0.2 * (east + west + south + north + shape.r) + 0.20 * uneven;
		inland = inland / even;
		float line = bent * 1.1 + flow * 0.085, number = floor(line), after = (line - number) / 1.1 / even; // m behind the crest
		float row = smoothstep(0.34, 0.50, textureLod(paper_map, uv / 120.0 + vec2(number * 0.37, number * 0.61), 0.0).r);
		float here = rush * row * smoothstep(2.7, 1.5, low) * smoothstep(-0.02, 0.10, low);
		roller = here * vec3(smoothstep(0.0, 0.7, after) * smoothstep(3.4, 1.2, after), smoothstep(1.0, 3.0, after) * exp(-after / 6.0), exp(-after / 2.5) - 0.5 * exp(-after / 7.0));
		if (last_wave > -5.0) {
			float past = (bent - last_wave) / even; // the great one is higher, whole, and drags a field of foam
			roller = max(roller, smoothstep(0.05, 0.4, rush) * vec3(smoothstep(-1.0, 0.6, past) * smoothstep(6.5, 2.5, past), smoothstep(2.0, 6.0, past) * exp(-max(past, 0.0) / 15.0), step(-1.5, past) * exp(-max(past, 0.0) / 6.0)));
		}
		lean += inland * roller.z * 0.60;
	}
	vec3 ridge = vec3(0.0); // of the shock of a blast
	if (shock_one_sea.z + shock_two_sea.z > 0.0) {
		ridge = (ridge_of(shock_one.xy, shock_one_sea, uv) + ridge_of(shock_two.xy, shock_two_sea, uv)) * fog.y * smoothstep(0.0, 1.2, depth);
		lean += ridge.xy * 0.55;
	}
	lean /= 1.0 + 1.3 * length(lean); // a wave that leans further would take its light from below the horizon
	NORMAL_MAP = vec3(0.5 + lean * 0.85, 1.0);

	vec3 wade = vec3(0.050, 0.330, 0.330), sail = vec3(0.006, 0.105, 0.130), deep = vec3(0.003, 0.028, 0.066);
	vec3 colour = mix(mix(wade, sail, smoothstep(0.7, 1.4, depth)), deep, smoothstep(2.4, 7.4, depth + 0.8 * uneven));
	colour *= tint;
	if (night.x > 0.0) colour = mix(colour, vec3(dot(colour, vec3(0.2, 0.5, 0.3))) * vec3(0.50, 0.78, 1.02), 0.72 * night.x);
	colour = mix(colour, vec3(dot(colour, vec3(0.3, 0.5, 0.2))) * vec3(0.70, 1.12, 1.12) + 0.004, 0.30 * weather_falls.z); // the sea has the colour of the sky
	// Light shines through a crest, and the valley behind it is dark: so one sees the swell from far above, also under a grey sky.
	float crest = 0.5 + 0.5 * cos(6.2832 * tongue.y);
	colour = mix(colour * (1.0 - 0.30 * strong), colour * 1.35 + vec3(0.004, 0.030, 0.030) * tint, crest * crest * strong * smoothstep(0.3, 1.2, depth));
	colour *= max(0.35, 1.0 + 0.3 * uneven * smoothstep(1.0, 3.0, depth) + 1.2 * (lean.x + lean.y) * calm);
	float cover = mix(0.10, 0.62, smoothstep(0.0, 0.9, depth));
	cover = mix(cover, 0.96, smoothstep(0.9, 1.7, depth)) + 0.04 * smoothstep(1.7, 3.1, depth) /* deeper than 3.3 m the ground is not worked out: see ground.gdshader */;

	// Foam: lace along the shore that comes and goes, waves rolling in, whitecaps far out, and what ships leave behind.
	float bubbles = texture(foam_map, uv / 9.5 + 0.02 * vec2(sin(flow * 0.5), cos(flow * 0.4)), SHARP).r;
	float lace = full ? texture(foam_map, uv.yx / 37.0 - flow * 0.004, SHARP).r : bubbles;
	float shore = depth / max(shape.g, 0.012), beach = low / max(shape.g, 0.012); // distance to the edge of the water in m, now and on average
	float threads = 0.62 * bubbles + 0.38 * lace;
	// The edge itself: a bright line while a tongue runs up. When it slides back its foam stays, gets holes and is gone.
	float fresh = smoothstep(0.40, 0.10, tongue.y), old = smoothstep(0.02, 0.2, tongue.y) * (1.0 - tongue.y);
	float foam = smoothstep(0.75 + 0.35 * tongue.z * lace, 0.0, shore) * (0.30 + 0.70 * fresh) * smoothstep(0.08, 0.66, threads + 0.4 * fresh);
	foam += smoothstep(0.78 - 0.62 * old, 1.42 - 0.62 * old, threads + 0.12) * smoothstep(3.0 + 2.2 * tongue.z, 0.5, beach) * (0.35 + 0.65 * smoothstep(0.0, 0.3, swell.y));
	// Breakers: a crest falls over where the water is not much deeper than the wave is high. In front it is white, behind it leaves lace.
	float breaks = smoothstep(high * 1.7, high * 0.75, depth) * smoothstep(0.03, 0.22, low) * smoothstep(0.10, 0.38, strong);
	if (breaks > 0.0) {
		float parts = smoothstep(0.30, 0.62, tongue.w + 0.25 * strong); // no crest breaks everywhere at once
		float front = smoothstep(0.0, 0.03, tongue.y) * smoothstep(0.17, 0.05, tongue.y + 0.10 * (0.5 - threads)), trail = smoothstep(0.02, 0.10, tongue.y) * exp(-2.6 * tongue.y);
		foam += breaks * parts * max(front * (0.65 + 0.5 * threads), smoothstep(0.96 - 0.85 * trail, 1.60 - 0.85 * trail, threads + 0.35));
	}
	if (rush > 0.01) {
		foam += roller.x * (0.55 + 0.75 * threads) + smoothstep(0.0, 0.2, roller.y) * smoothstep(1.05 - 0.75 * roller.y, 1.50 - 0.75 * roller.y, threads + 0.36);
		foam += rush * smoothstep(5.5, 0.0, beach) * smoothstep(0.30, 0.75, threads + 0.12); // the edge of the water is white as long as it moves
	}
	// Against a cliff or a wall the sea stands up and falls back.
	float wall = smoothstep(0.35, 0.8, shape.g) * smoothstep(0.03, 0.35, strong);
	if (wall > 0.0) foam += wall * smoothstep(1.5 + 5.0 * strong * (1.0 - tongue.y), 0.0, beach) * smoothstep(0.85 * tongue.y, 0.5 + 0.85 * tongue.y, threads + 0.35);
	foam += (0.15 + 0.55 * weather.w) * smoothstep(0.62 - 0.20 * weather.w, 1.0 - 0.10 * weather.w, big.b * (0.7 + 0.6 * lace)) * smoothstep(2.0, 5.0, depth) * (0.25 + 0.75 * smoothstep(0.05, 0.5, swell.y)); // the wind makes white horses, none in a lagoon
	if (weather.w > 0.3 && depth > 0.8) {
		// In a storm the crests break far out too: rows of white with gaps, steep in front, lace behind them, and shreds that the wind tears off.
		vec2 wind = mist_front.xy, drawn = vec2(dot(uv, wind), dot(uv, vec2(-wind.y, wind.x)));
		float shreds = texture(foam_map, drawn / vec2(44.0, 9.0) - vec2(flow * 0.16, 0.0), SHARP).r, wild = smoothstep(0.3, 0.55, weather.w) * smoothstep(0.08, 0.45, swell.y);
		float row = smoothstep(0.36, 0.56, tongue.w + 0.22 * uneven), behind = tongue.y + 0.09 * (0.5 - threads);
		float lip = smoothstep(0.0, 0.025, tongue.y) * smoothstep(0.15, 0.05, behind), back = smoothstep(0.03, 0.10, tongue.y) * exp(-4.5 * tongue.y);
		foam += wild * row * (lip * (0.75 + 0.5 * threads) + 0.9 * smoothstep(0.98 - 0.75 * back, 1.22 - 0.75 * back, threads + 0.22));
		foam += wild * 0.55 * smoothstep(0.62, 0.92, shreds) * smoothstep(0.55, 0.0, tongue.y) * smoothstep(0.30, 0.55, tongue.w);
	}
	vec2 on_map = clamp(place.xz, vec2(0.0), map_size - 0.01);
	float inside = step(0.0, min(min(place.x, place.z), min(map_size.x - place.x, map_size.y - place.z)));
	float wake = trail_at(on_map).g * inside;
	foam += smoothstep(0.12, 0.75, wake * (0.45 + 1.1 * max(bubbles, lace)));
	if (ridge.z > 0.0) foam += smoothstep(0.30, 0.95, ridge.z * (0.55 + 0.9 * max(bubbles, lace)));
	foam = smoothstep(0.04, 1.05, foam); // thin at its edge, or it looks cut out of paper; but not much wider, or it looks like milk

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
			vec4 floe = texture(floes, (uv + drift) / 118.0), chip = texture(floes, (uv.yx - drift * 1.3) / 43.0 + 0.21);
			// Large floes break into smaller ones, and more and more of them are gone.
			float shattered = smoothstep(0.2, 0.7, loose), away = mix(floe.r, min(floe.r, chip.r * 0.45), shattered);
			float gap = mix(0.004, 0.115, smoothstep(0.1, 0.6, loose)) + 0.035 * smoothstep(0.0, 0.12, loose) * smoothstep(0.35, 0.65, 0.5 + 0.5 * uneven + 0.8 * floe.g - 0.4), point = fwidth(away) + 0.002;
			float left = 1.0 - smoothstep(floe.g * 0.62 + chip.g * 0.38 - 0.03, floe.g * 0.62 + chip.g * 0.38 + 0.03, loose * 0.80);
			iced = smoothstep(gap - point, gap + point, away) * mix(1.0, left, step(0.3, loose)) * smoothstep(0.35, 0.60, field + 0.22 * (chip.g - 0.5));
			float dust = texture(paper_map, uv / 71.0).r, snow = smoothstep(0.26, 0.74, dust * 0.62 + floe.b * 0.16 + 0.10 + 0.10 * (floe.g - 0.5) + 0.34 * uneven); // in large drifts, with a little of the wind and of the floe
			ice = mix(vec3(0.34, 0.48, 0.55), vec3(0.52, 0.65, 0.72), snow) * (0.90 + 0.16 * chip.b);
			ice = mix(ice, vec3(0.86, 0.91, 0.94), smoothstep(gap + 0.05, gap + 0.01, away) * smoothstep(0.1, 0.3, loose)); // wet broken edges
			ice *= mix(mix(vec3(0.42, 0.54, 0.61), vec3(0.88, 0.92, 0.94), smoothstep(0.35, 0.62, dust) * (1.0 - smoothstep(0.0, 0.1, loose))), vec3(1.0), smoothstep(0.0, 0.022 + point, away)); // the cracks between floes that still hold
			float marks = trail_at(on_map).r * inside;
			ice *= 1.0 - 0.40 * marks;
			foam *= 1.0 - smoothstep(0.1, 0.6, field) * mix(1.0, 0.5, loose);
			colour *= mix(1.0, 0.75, field * (1.0 - loose));
		}
	}

	// The sky lies on the water as in a mirror, most of it far away and where a wave leans back. Made here, because a real reflection turns
	// calm water white. Clouds are in it too, and the sun, broken into sparks.
	vec3 way = normalize(place - CAMERA_POSITION_WORLD), up = normalize(vec3(lean.x * 0.62, 1.0, lean.y * 0.62));
	float flat_look = 1.0 - clamp(dot(up, -way), 0.0, 1.0), mirror = (0.022 + 0.42 * flat_look * flat_look * flat_look) * (1.0 - 0.6 * weather_falls.x);
	vec3 sky = sky_in(way, up);
	float sun = cloud_shadow(uv);
	float above = 0.4;
	if (full && cloud_shade.w > 0.0) {
		vec3 back = reflect(way, normalize(vec3((big.r - 0.5) * 0.05, 1.0, (big.g - 0.5) * 0.05)));
		above = textureLod(cloud_map, (uv + cloud_shade.xy + back.xz / max(back.y, 0.25) * 260.0) * cloud_shade.w, 4.0).g;
		sky = mix(sky, vec3(dot(sky_far, vec3(0.4))) * vec3(0.96, 1.0, 1.06), 0.6 * smoothstep(0.30, 0.85, above) * step(0.001, cloud_shade.z));
	}
	vec3 half_way = normalize(glitter.xyz - way);
	float path = max(dot(normalize(vec3(lean.x * 0.75, 1.0, lean.y * 0.75)), half_way), 0.0);
	float point_of = pow(path, 1400.0); // with HDR the heart of a spark is as bright as the screen can be, and no spark gets larger
	float spark = (0.050 * pow(path, 50.0) + 0.45 * point_of * smoothstep(0.35, 0.9, bubbles) * (1.0 + 12.0 * over_white * step(400.0, VIEWPORT_SIZE.x) * point_of * point_of)) * glitter.w * sun;

	colour = mix(mix(colour, vec3(0.80, 0.84, 0.83), foam), ice, iced) * dim * sun;
	foam = max(foam, iced);
	NORMAL_MAP = mix(NORMAL_MAP, vec3(0.5, 0.5, 1.0), iced * 0.85);
	if (weather_falls.x > 0.0) colour += vec3(0.10, 0.12, 0.13) * drop_rings(uv) * weather_falls.x * (1.0 - iced) * smoothstep(330.0, 60.0, -VERTEX.z);
	if (iced > 0.0) colour = mix(colour, SNOW * 1.15 * dim, iced * weather.y * 0.7);
	float mist = 0.0;
	if (mist_colour.a > 0.0) mist = mist_over(place.xz, level, sheet.a) * mix(1.0, 0.45, weather_falls.x); // rain leaves the sea its depth
	if (dawn > 0.0) colour = mix(colour, vec3(dot(sky_far, vec3(0.33))) * vec3(0.92, 0.95, 1.0), dawn * dawn_mist(above, uneven) * smoothstep(0.2, 2.0, low));
	colour = under_clouds(colour, fog.x);
	ALBEDO = remembered(colour, fog.y) * (1.0 - covered) * (1.0 - mist);
	ALPHA = mix(clamp(mix(cover, 0.95, foam) * smoothstep(0.0, 0.05, depth), 0.75 * stripe, 1.0), 1.0, max(max(covered, iced), mist * smoothstep(0.0, 0.05, depth)));
	EMISSION = (sky * mirror * mix(0.45, 1.0, fog.y) * (1.0 - night.x * 0.6) + vec3(1.0, 0.93, 0.78) * spark * smoothstep(0.0, 0.5, depth) * fog.y * (1.0 - weather_falls.z) * (1.0 - night.x)) * (1.0 - foam) * (1.0 - iced) * (1.0 - mist) * dim * (1.0 - covered) + mist_light(sheet.rgb) * mist * mix(0.62, 1.0, fog.y) * (1.0 - covered) + sheet.rgb * covered;
	if (night.x > 0.0) {
		vec2 away = way.xz / max(length(way.xz), 0.1);
		vec3 lit = lamps(place.xz + lean * 9.0) + 2.4 * lamps(place.xz + away * (5.0 + 9.0 * lean.y) + lean * vec2(5.0, 16.0)); // and what stands there, drawn out on the water
		EMISSION += lit * (colour + vec3(0.045)) * mix(0.10, 1.0, fog.y) * (1.0 - covered);
		// The moon, or the evening sun, lies on the waves as a road of light.
		// Narrow across the view and long along it, and broken where a wave leans away.
		vec3 half_moon = normalize(night_moon.xyz - way), right = vec3(-away.y, 0.0, away.x);
		float side = dot(half_moon.xz, right.xz) - 0.50 * dot(lean, right.xz), far_off = dot(half_moon.xz, away) - 0.40 * dot(lean, away);
		// In the middle it is nearly whole, to the sides only the waves that lean the right way still catch it.
		float catches = abs(dot(lean, away) + 0.35 * (small.r - 0.5)) * (0.55 + 0.6 * bubbles), long_ = exp(-far_off * far_off * 14.0), core = exp(-side * side * 260.0), wing = exp(-side * side * 42.0);
		float sheen = 0.7 * core * long_, glints = long_ * (0.75 * core * smoothstep(0.03, 0.14, catches) + wing * smoothstep(0.10 + 0.13 * (1.0 - wing), 0.17 + 0.13 * (1.0 - wing), catches));
		EMISSION += mix(MOON, EVENING, night.y) * night.z * (0.12 * sheen + 0.85 * glints * (1.0 + over_white)) * calm * (1.0 - foam) * (1.0 - mist) * mix(0.25, 1.0, fog.y) * dim * (1.0 - covered) * (1.0 - 0.8 * weather_falls.z);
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
	SPECULAR = mix(0.4, 0.2, foam);
	}
}
