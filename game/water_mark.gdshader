shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
#include "res://weather.gdshaderinc"
#include "res://fog.gdshaderinc"

// What lies on the sea, all in one drawing: see WaterMarks.cs. It is flat like the sea itself, and leans with the same small waves.
// COLOR: 0 oil, 1 boiling foam, 2 rings of waves, 3 the light of flames, 4 a whirl or 5 pieces that swim; seed; size in m; how much of it is there.
// INSTANCE_CUSTOM: age in s, and for oil how much of it has burnt, for rings how far the first has run, in m, for whirls which way they turn; how long it is drawn along the wind.
uniform sampler2D shape_map : filter_linear, repeat_disable;
uniform sampler2DArray waves : filter_linear_mipmap, repeat_enable;
uniform sampler2D lumps_map : filter_linear_mipmap, repeat_enable; // round lumps, fine noise
uniform sampler2D foam_map : filter_linear_mipmap, repeat_enable; // white lace
uniform vec4 world;
uniform float level; // of the sea, in m
uniform float flow;  // the time of the waves, as in water.gdshader
uniform float now;   // the clock of the match
uniform vec3 to_sun;
uniform vec3 sky : source_color;
varying vec3 place;
varying vec3 lamp_light;
varying float seen;
varying flat vec4 mark;
varying flat vec4 state;
varying flat vec2 middle;

const vec2 WIND = vec2(0.938, 0.346);

void vertex() {
	mark = COLOR;
	state = INSTANCE_CUSTOM;
	middle = MODEL_MATRIX[3].xz;
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec2 fog = fog_of(place);
	seen = smoothstep(0.1, 0.8, fog.y) * (1.0 - (mist_colour.a > 0.0 ? mist_over(place.xz, level, 0.5) : 0.0));
	lamp_light = night.x > 0.0 ? lamps(place.xz) : vec3(0.0);
	vec3 eye = (VIEW_MATRIX * vec4(place, 1.0)).xyz;
	POSITION = PROJECTION_MATRIX * vec4(eye * (1.0 - 0.10 / length(eye)), 1.0);
}

vec2 lumps(vec2 at) { return texture(lumps_map, at).rg; }

void fragment() {
	float depth = level - textureLod(shape_map, (place.xz - world.xy) / world.zw, 0.0).r;
	if (depth < 0.02 || seen <= 0.0) discard;
	float shore = smoothstep(0.02, 0.30, depth), frame = flow * 2.0;
	vec2 uv = place.xz / 46.0, off = place.xz - middle;
	vec2 lean = mix(texture(waves, vec3(uv, mod(floor(frame), 16.0))), texture(waves, vec3(uv, mod(floor(frame) + 1.0, 16.0))), fract(frame)).rg - 0.5;
	vec3 look = normalize(CAMERA_POSITION_WORLD - place);
	float day = mix(1.0, 0.10, night.x), far = length(off), share = mark.w * shore, age = state.x;
	// Every kind looks at the same picture three times, only at other places of it.
	vec2 one, two, three;
	float along = dot(off, WIND), across = dot(off, vec2(-WIND.y, WIND.x)), size = mark.z;
	if (mark.x < 0.5) {
		// Drawn out along the wind, and slowly turning in itself.
		vec2 bent = vec2(along / state.z, across * state.z) + lean * 5.0;
		one = bent / 34.0 + mark.y * 7.0 + now * vec2(-0.0022, 0.0009);
		two = bent / 13.0 + mark.y * 3.0 - now * vec2(0.0030, 0.0014);
		three = bent / 66.0 + mark.y * 11.0 + now * 0.0015;
	} else if (mark.x < 1.5) {
		// Water that wells up in the middle and runs outwards: two layers take turns.
		float turn = fract(now * 0.55 + mark.y);
		one = off * (1.0 - 0.45 * turn) / 9.0 + mark.y * 7.0;
		two = off * (1.0 - 0.45 * fract(turn + 0.5)) / 9.0 + mark.y * 3.0 + 0.4;
		three = off / 23.0 + mark.y * 5.0 + now * 0.012;
	} else if (mark.x > 3.5 && mark.x < 4.5) {
		// It turns as a whole, and its middle is wound up tight.
		float wound = state.y * (now * 0.9 + 3.4 * exp(-1.8 * far / size) + mark.y * TAU);
		vec2 round = vec2(off.x * cos(wound) - off.y * sin(wound), off.x * sin(wound) + off.y * cos(wound));
		one = round / 7.0 + mark.y * 7.0;
		two = round / 3.1 + mark.y * 3.0;
		three = round / 19.0 + mark.y * 5.0;
	} else {
		one = place.xz / 7.0 + now * 0.03;
		two = place.xz / 15.0 - now * 0.02;
		three = place.zx / 29.0;
	}
	vec2 a = lumps(one), b = lumps(two), c = texture(paper_map, three).rg;
	vec3 light = vec3(0.0);
	float cover = 0.0;
	if (mark.x < 0.5) {
		float r = 0.80 * length(vec2(along / state.z, across * mix(1.0, state.z, 0.6))) / size;
		// Ragged tongues: thick lakes in the middle, a thin film outside, and holes that grow while it burns.
		float body = 1.0 - r + 1.9 * (c.r - 0.5) + 0.42 * (a.r - 0.55) + 0.16 * (b.r - 0.55) - 0.85 * state.y * state.y;
		float film = smoothstep(-0.04, 0.30, body), thick = smoothstep(0.05, 0.42, body);
		// Thin film: the colours follow its thickness, the waves and the look, in broad bands. Thick oil is nearly black.
		float order = 0.35 + 2.3 * body + 0.35 * a.r + 0.9 * (lean.x + lean.y) + 0.5 * look.y;
		vec3 bow = 0.5 + 0.5 * cos(TAU * (order + vec3(0.0, 0.33, 0.62)));
		bow = mix(vec3(0.33), bow * bow, 0.48) * vec3(1.05, 1.0, 0.72);
		float band = film * (1.0 - thick);
		vec3 mirror = normalize(vec3(lean.x * 0.9, 1.0, lean.y * 0.9));
		float sheen = pow(max(0.0, dot(mirror, normalize(look + to_sun))), 30.0), back = pow(1.0 - max(0.0, dot(mirror, look)), 2.0);
		light = vec3(0.020, 0.013, 0.008) + bow * (0.006 + 0.17 * band) * (0.7 + back) + sky * (0.012 + 0.22 * back) * (0.5 + 5.0 * abs(lean.x)) + vec3(1.0, 0.93, 0.80) * sheen * 0.14;
		light *= film * day;
		light += lamp_light * (0.035 + 0.13 * bow * band + 0.05 * thick) * film;
		cover = film * mix(0.62, 0.95, thick);
	} else if (mark.x < 1.5) {
		float turn = fract(now * 0.55 + mark.y), other = abs(turn * 2.0 - 1.0), mixed = mix(a.r, b.r, other);
		float web = mix(texture(foam_map, one * 0.95).r, texture(foam_map, two * 0.95).r, other);
		// Heads of white water well up in the middle; outside only lace is left, with green water full of air under it.
		float body = 1.0 - far / size + 0.85 * (c.r - 0.55) - 0.55 * (1.0 - mark.w);
		float heads = 0.85 * smoothstep(0.52, 1.0, mixed * 0.9 + 0.62 * body - 0.12), lace = smoothstep(0.30, 0.75, web + 0.55 * body - 0.10) * smoothstep(-0.12, 0.22, body);
		float white = max(heads * smoothstep(0.05, 0.35, body), lace * 0.85), under = smoothstep(-0.05, 0.55, body) * 0.62;
		vec3 colour = mix(vec3(0.045, 0.20, 0.21) * under, vec3(0.74, 0.80, 0.80) * (0.55 + 0.62 * mixed), white);
		light = colour * day + lamp_light * 0.55 * white;
		cover = max(white * 0.94, under);
	} else if (mark.x < 2.5) {
		// Several crests, one behind the other. The first is the longest, and foam rides on it while it is young.
		float gone = state.y, wide = 0.50 + 0.34 * size + 0.022 * gone, behind = (gone - far + 0.5 * (c.r - 0.5) * size) / wide;
		float train = smoothstep(-0.55, 0.0, behind) * exp(-max(behind, 0.0) * 0.42) * step(-0.6, behind) * (1.0 - smoothstep(1.7, 2.2, behind) * step(size, 2.5)); // a small one has two waves
		float swing = cos(behind * TAU * 0.62), slope = sin(behind * TAU * 0.62);
		vec2 way = off / max(far, 0.01);
		float sunny = dot(way * slope, normalize(to_sun.xz)) * 0.6 + slope * dot(way, normalize(look.xz)) * 0.55 + 0.35 * swing;
		float whole = 0.25 + 0.75 * smoothstep(0.38, 0.66, 0.5 * a.r + 0.5 * b.r + 0.7 * (c.r - 0.5)); // nowhere closed
		float strength = train * share * whole * 0.55;
		light = (vec3(0.42, 0.56, 0.58) * day + lamp_light * 0.5) * max(0.0, sunny) * strength * 0.62;
		cover = strength * (0.34 * max(0.0, -sunny) + 0.10);
		float crest = smoothstep(0.86, 1.0, swing) * exp(-max(behind, 0.0) * 1.6) * smoothstep(0.30, 0.75, texture(foam_map, place.xz / 9.0).r + 0.5 * (a.r - 0.5) + 0.9 * (share - 0.55)) * smoothstep(0.30, 0.9, share) * train * whole * 0.6;
		light = mix(light, vec3(0.74, 0.80, 0.80) * day + lamp_light * 0.5, crest * 0.85);
		cover = mix(cover, 0.92, crest * 0.85);
		share = 1.0;
		light *= shore;
		cover *= shore;
	} else if (mark.x > 4.5) {
		// Planks, boxes and drums, each in a square of its own, turning slowly.
		const float WIDE = 2.6;
		vec2 grid = (off + lean * 2.5) / WIDE + mark.y * 31.0, cell = floor(grid), luck = fract(sin(vec2(dot(cell, vec2(127.1, 311.7)), dot(cell, vec2(269.5, 183.3)))) * 43758.5);
		float turn = luck.x * TAU + 0.12 * now * (luck.y - 0.5) + 0.1 * sin(now + luck.y * 30.0), kind = fract(luck.x * 7.3);
		vec2 in_cell = (fract(grid) - 0.5 - (luck - 0.5) * 0.25) * WIDE, it = vec2(in_cell.x * cos(turn) - in_cell.y * sin(turn), in_cell.x * sin(turn) + in_cell.y * cos(turn));
		vec2 half_of = kind < 0.6 ? vec2(0.50 + 0.35 * luck.y, 0.10 + 0.07 * luck.x) : kind < 0.85 ? vec2(0.27, 0.24) : vec2(0.34, 0.20);
		vec2 over = abs(it) - half_of;
		float beyond = max(over.x, over.y), soft = fwidth(off.x) + 0.02, there = step(fract(luck.y * 9.7), 0.17 * smoothstep(1.35, 0.3, length(cell + 0.5 - mark.y * 31.0) * WIDE / size));
		vec3 colour = kind < 0.6 ? vec3(0.115, 0.070, 0.036) : kind < 0.85 ? vec3(0.165, 0.110, 0.052) : vec3(0.130, 0.022, 0.014);
		colour *= (0.75 + 0.5 * a.g) * (1.0 + 0.8 * clamp(it.y / half_of.y, -1.0, 1.0) * 0.3);
		float body = there * smoothstep(soft, -soft, beyond), rim = there * smoothstep(0.40, 0.05, beyond) * (1.0 - body);
		light = colour * day * body + lamp_light * 0.3 * body + vec3(0.40, 0.47, 0.47) * day * rim * 0.12;
		cover = max(body, rim * 0.25);
	} else if (mark.x > 3.5) {
		// Threads of foam wound round a hollow that is darker than the sea.
		float r = far / size, body = smoothstep(1.0, 0.45, r + 0.5 * (c.r - 0.5));
		float web = texture(foam_map, one).r, arms = cos(2.0 * (atan(off.y, off.x) + state.y * (now * 0.9 + 8.5 * sqrt(r + 0.02)) + 0.9 * (a.r - 0.5)));
		float white = smoothstep(0.40, 1.0, arms) * smoothstep(0.22, 0.62, web + 0.35 * (b.r - 0.5) + 0.25 * (1.0 - r)) * smoothstep(0.06, 0.18, r) * body, hollow = exp(-r * r * 9.0) * 0.45;
		light = mix(vec3(0.045, 0.20, 0.21) * 0.35 * body, vec3(0.70, 0.77, 0.77), white * 0.6) * day + lamp_light * 0.4 * white;
		cover = max(max(white * 0.62, hollow), 0.26 * body);
	} else {
		// Fire on the water: a pool of light that the waves break, drawn out towards the eye.
		vec2 eye = normalize(look.xz);
		float to_eye = dot(off, eye), side = dot(off, vec2(-eye.y, eye.x));
		float pool = exp(-far * far / (size * size * 0.30));
		float path = exp(-side * side / (size * size * 0.035)) * smoothstep(-0.2 * size, 0.15 * size, to_eye) * smoothstep(size, 0.1 * size, to_eye);
		float broken = smoothstep(0.38, 0.62, 0.5 + 1.8 * (lean.x * eye.x + lean.y * eye.y) + 0.45 * (a.r - 0.5));
		float beat = 0.88 + 0.12 * sin(now * 3.1 + mark.y * 40.0);
		light = (vec3(1.0, 0.27, 0.035) * pool * (0.10 + 0.32 * broken) + vec3(1.5, 0.55, 0.12) * path * broken * 0.75) * beat * mix(0.36, 1.0, night.x);
		cover = 0.0;
	}
	ALBEDO = light * share * seen;
	ALPHA = clamp(cover * share * seen, 0.0, 1.0);
}
