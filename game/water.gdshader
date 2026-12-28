shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_disabled;
#include "res://fog.gdshaderinc"
#include "res://clouds.gdshaderinc"
#include "res://trails.gdshaderinc"
#include "res://shock.gdshaderinc"

// The sea. Colour tells the depth: clear where a tank can wade, green where ships can sail, dark blue in the basins.
uniform sampler2D shape_map : filter_linear, repeat_disable;  // height and slope of the ground
uniform sampler2D foam_map : filter_linear_mipmap, repeat_enable;
uniform sampler2DArray waves : filter_linear_mipmap, repeat_enable; // 16 frames: normal, normal, whitecaps
uniform vec4 world;
uniform vec2 map_size;
uniform float level;
uniform float preview;
uniform vec3 to_sun;
uniform bool full = true; // the Water setting: false leaves out the small waves, the lace and the sparkle
uniform vec3 tint = vec3(1.0);
uniform bool freezes = false;   // this map has sea ice
uniform sampler2D ice_map : filter_linear, repeat_disable;   // where the sea freezes
uniform sampler2D floes : filter_linear_mipmap_anisotropic, repeat_enable; // distance to the edge of a floe, its number, snow on it
uniform float flow;             // the time of the waves: it stands still while somebody holds the sea
uniform float held;             // how much of that is seen, from 0 to 1
uniform vec3 held_from;         // where the light began, x and z, and how far it has come
uniform float loose;            // 0: the ice carries tanks, 1: only drifting floes are left
const float SHARP = -0.3; // the pictures are not filtered at an angle, which would cost twice as much: this keeps them as crisp
varying vec3 place;

void vertex() { place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

vec3 wave(vec2 uv, float speed) {
	float frame = flow * speed;
	return mix(texture(waves, vec3(uv, mod(floor(frame), 16.0)), SHARP), texture(waves, vec3(uv, mod(floor(frame) + 1.0, 16.0)), SHARP), fract(frame)).rgb;
}

void fragment() {
	vec2 shape = texture(shape_map, (place.xz - world.xy) / world.zw).rg;
	float uneven = texture(paper_map, place.xz / 190.0).r * 2.0 - 1.0; // large soft patches
	float depth = level - shape.r;
	if (depth < 0.0) discard;
	vec2 fog = fog_at(place.xz);
	vec4 sheet = fog.x < 0.97 || mist_colour.a > 0.0 ? clouds(on_sheet(place, CAMERA_POSITION_WORLD)) : vec4(0.0);
	float covered = fog.x < 0.97 ? cloud_cover(fog.x, sheet.a) : 0.0;
	if (covered >= 1.0) {
		ALBEDO = vec3(0.0);
		EMISSION = sheet.rgb;
	} else {
	vec2 uv = place.xz;
	float calm = smoothstep(0.0, 1.6, depth); // small waves in the shallows

	vec3 big = wave(uv / 46.0, 2.0), small = full ? wave(vec2(-uv.y, uv.x) / 17.0 + 0.37, 2.6) : vec3(0.5);
	vec2 lean = ((big.rg - 0.5) * 0.9 + (small.rg - 0.5) * 0.8) * mix(0.3, 1.0, calm) * (1.0 + 0.7 * weather.w);
	vec3 ridge = vec3(0.0); // of the shock of a blast
	if (shock_one_sea.z + shock_two_sea.z > 0.0) {
		ridge = (ridge_of(shock_one.xy, shock_one_sea, uv) + ridge_of(shock_two.xy, shock_two_sea, uv)) * fog.y * smoothstep(0.0, 1.2, depth);
		lean += ridge.xy * 0.55;
	}
	NORMAL_MAP = vec3(0.5 + lean, 1.0);

	vec3 wade = vec3(0.06, 0.34, 0.33), sail = vec3(0.008, 0.095, 0.115), deep = vec3(0.003, 0.026, 0.060);
	vec3 colour = mix(mix(wade, sail, smoothstep(0.7, 1.4, depth)), deep, smoothstep(2.4, 7.4, depth + 0.8 * uneven));
	colour *= tint;
	colour = mix(colour, vec3(dot(colour, vec3(0.3, 0.5, 0.2))) * vec3(0.95, 1.05, 1.10) + 0.006, 0.45 * weather_falls.z); // the sea has the colour of the sky
	colour *= 1.0 + 0.3 * uneven * smoothstep(1.0, 3.0, depth) + 1.2 * (lean.x + lean.y) * calm;
	float cover = mix(0.10, 0.62, smoothstep(0.0, 0.9, depth));
	cover = mix(cover, 0.96, smoothstep(0.9, 1.7, depth)) + 0.04 * smoothstep(1.7, 4.0, depth);

	// Foam: lace along the shore that comes and goes, waves rolling in, whitecaps far out, and what ships leave behind.
	float bubbles = texture(foam_map, uv / 14.0 + 0.02 * vec2(sin(flow * 0.5), cos(flow * 0.4)), SHARP).r;
	float lace = full ? texture(foam_map, uv.yx / 37.0 - flow * 0.004, SHARP).r : bubbles;
	float shore = depth / max(shape.g, 0.02); // distance to the beach in m
	float breath = 0.5 + 0.5 * sin(flow * 0.9 + 9.0 * uneven + 0.05 * (uv.x - uv.y));
	float near = smoothstep(0.8 + 1.1 * breath + 1.9 * lace, 0.0, shore) * smoothstep(-0.9, 0.5, uneven + 0.5 * breath); // some shores are quiet
	float foam = smoothstep(1.0 - near, 1.45 - near, 0.25 + 0.6 * bubbles + 0.25 * lace) * smoothstep(0.0, 0.2, near);
	float roll = fract(shore / 9.0 + flow * 0.09 + 1.6 * uneven);
	foam += 0.7 * smoothstep(0.72, 0.97, roll) * smoothstep(14.0, 4.0, shore) * smoothstep(0.25, 0.7, 0.6 * lace + 0.6 * bubbles) * smoothstep(0.02, 0.05, shape.g);
	foam += (0.35 + 0.35 * weather.w) * smoothstep(0.55 - 0.13 * weather.w, 1.0 - 0.10 * weather.w, big.b * (0.7 + 0.6 * lace)) * smoothstep(2.0, 5.0, depth); // the wind makes white horses
	vec2 on_map = clamp(place.xz, vec2(0.0), map_size - 0.01);
	float inside = step(0.0, min(min(place.x, place.z), min(map_size.x - place.x, map_size.y - place.z)));
	float wake = trail_at(on_map).g * inside;
	foam += smoothstep(0.12, 0.75, wake * (0.45 + 1.1 * max(bubbles, lace)));
	if (ridge.z > 0.0) foam += smoothstep(0.30, 0.95, ridge.z * (0.55 + 0.9 * max(bubbles, lace)));
	foam = clamp(foam, 0.0, 1.0);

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
			float gap = mix(0.004, 0.115, smoothstep(0.1, 0.6, loose)) + 0.035 * smoothstep(0.0, 0.12, loose) * smoothstep(0.35, 0.65, texture(paper_map, uv / 137.0).r + 0.8 * floe.g - 0.4), point = fwidth(away) + 0.002;
			float left = 1.0 - smoothstep(floe.g * 0.62 + chip.g * 0.38 - 0.03, floe.g * 0.62 + chip.g * 0.38 + 0.03, loose * 0.80);
			iced = smoothstep(gap - point, gap + point, away) * mix(1.0, left, step(0.3, loose)) * smoothstep(0.35, 0.60, field + 0.22 * (chip.g - 0.5));
			float dust = texture(paper_map, uv / 71.0).r, snow = smoothstep(0.30, 0.95, floe.b * 0.75 + dust * 0.55 - 0.12);
			ice = mix(vec3(0.17, 0.37, 0.47), vec3(0.62, 0.71, 0.77), snow) * (0.90 + 0.16 * chip.b);
			ice = mix(ice, vec3(0.86, 0.91, 0.94), smoothstep(gap + 0.05, gap + 0.01, away) * smoothstep(0.1, 0.3, loose)); // wet broken edges
			ice *= mix(vec3(0.30, 0.42, 0.50), vec3(1.0), smoothstep(0.0, 0.022 + point, away)); // the cracks between floes that still hold
			float marks = trail_at(on_map).r * inside;
			ice *= 1.0 - 0.40 * marks;
			foam *= 1.0 - smoothstep(0.1, 0.6, field) * mix(1.0, 0.5, loose);
			colour *= mix(1.0, 0.75, field * (1.0 - loose));
		}
	}

	// The sun sparkles on waves that lean the right way. Made here, because a real reflection turns calm water white.
	vec3 half_way = normalize(normalize(CAMERA_POSITION_WORLD - place) + to_sun);
	float spark = smoothstep(0.965, 0.995, dot(normalize(vec3(lean.x, 0.8, lean.y)), half_way)) * smoothstep(0.25, 0.75, bubbles) * (0.35 + 0.65 * lace);

	colour = mix(mix(colour, vec3(0.80, 0.84, 0.83), foam), ice, iced) * dim;
	foam = max(foam, iced);
	NORMAL_MAP = mix(NORMAL_MAP, vec3(0.5, 0.5, 1.0), iced * 0.85);
	if (weather_falls.x > 0.0) colour += vec3(0.10, 0.12, 0.13) * drop_rings(uv) * weather_falls.x * (1.0 - iced) * smoothstep(330.0, 60.0, -VERTEX.z);
	if (iced > 0.0) colour = mix(colour, SNOW * 1.15 * dim, iced * weather.y * 0.7);
	float mist = 0.0;
	if (mist_colour.a > 0.0) mist = mist_over(place.xz, level, sheet.a);
	colour = under_clouds(colour, fog.x);
	ALBEDO = remembered(colour, fog.y) * (1.0 - covered) * (1.0 - mist);
	ALPHA = mix(clamp(mix(cover, 0.95, foam) * smoothstep(0.0, 0.05, depth), 0.75 * stripe, 1.0), 1.0, max(max(covered, iced), mist * smoothstep(0.0, 0.05, depth)));
	EMISSION = vec3(1.0, 0.95, 0.84) * spark * calm * (1.0 - foam) * 0.55 * dim * fog.y * (1.0 - covered) * (1.0 - weather_falls.z) * (1.0 - night.x) + mist_light(sheet.rgb) * mist * mix(0.62, 1.0, fog.y) * (1.0 - covered) + sheet.rgb * covered;
	if (night.x > 0.0) {
		vec3 lit = lamps(place.xz + lean * 9.0);
		EMISSION += lit * (colour + vec3(0.045)) * mix(0.10, 1.0, fog.y) * (1.0 - covered);
		// The moon, or the evening sun, lies on the waves as a road of light.
		float road = max(0.0, dot(normalize(vec3(lean.x * 0.55, 1.0, lean.y * 0.55)), normalize(normalize(CAMERA_POSITION_WORLD - place) + night_moon.xyz)));
		float sheen = pow(road, 90.0), glints = pow(road, 700.0) * (0.4 + 1.2 * lace);
		EMISSION += mix(MOON, EVENING, night.y) * night.z * (0.07 * sheen + 0.50 * glints) * calm * (1.0 - foam) * (1.0 - mist) * mix(0.25, 1.0, fog.y) * dim * (1.0 - covered) * (1.0 - 0.8 * weather_falls.z);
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
