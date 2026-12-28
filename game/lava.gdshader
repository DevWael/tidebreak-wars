shader_type spatial;
render_mode cull_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://cloud_shade.gdshaderinc"

// Lava on its way, and the rock that it becomes: see LavaModel.cs. Plates of dark crust swim on a glowing stream. They part
// where it is fast and close where it stands. In the end only cracks glow, and then they are black too.
// UV: where it flows. UV2: when it comes, in s after the beginning; how much it is the middle.
// COLOR: how high the ground was, how far the vent is, how far it has run.
uniform float now;
uniform float begins;
uniform float ends;
uniform float thickens;
uniform float level;
varying vec3 place;
varying flat float under_cloud;
varying float since;

float luck(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
vec2 luck2(vec2 p) { return fract(sin(vec2(dot(p, vec2(127.1, 311.7)), dot(p, vec2(269.5, 183.3)))) * 43758.5453); }

// Plates: how far it is to the edge between two of them, and a number for the plate.
vec2 plates(vec2 at) {
	vec2 cell = floor(at), part = fract(at), best = vec2(0.0), found = vec2(0.0);
	float least = 8.0;
	for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
		vec2 g = vec2(float(x), float(y)), o = g + 0.12 + 0.76 * luck2(cell + g) - part;
		float far = dot(o, o);
		if (far < least) { least = far; best = o; found = cell + g; }
	}
	float edge = 8.0;
	for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) {
		vec2 g = vec2(float(x), float(y)) + found - cell, o = g + 0.12 + 0.76 * luck2(cell + g) - part;
		if (dot(best - o, best - o) > 0.0001) edge = min(edge, dot(0.5 * (best + o), normalize(o - best)));
	}
	return vec2(edge, luck(found));
}

void vertex() {
	since = now - begins - UV2.x;
	float old = COLOR.r * 80.0 - 20.0, risen = since <= 0.0 ? 0.0 : smoothstep(-1.5, thickens, since);
	float cone = smoothstep(0.44, 0.34, COLOR.g);
	risen = mix(risen, min(risen, smoothstep(-6.0, 90.0, now - begins)), cone);
	VERTEX.y = since < 0.0 ? old - 1.2 : mix(old - 0.3, VERTEX.y, risen);
	// It breathes while it flows.
	VERTEX.y += 0.35 * UV2.y * smoothstep(ends, ends - 60.0, now) * sin(COLOR.b * 96.0 - now * 1.4) * step(0.0, since);
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	under_cloud = cloud_shadow(place.xz);
}

vec3 glowing(float heat) {
	vec3 colour = mix(vec3(0.10, 0.003, 0.0), vec3(0.62, 0.045, 0.004), smoothstep(0.06, 0.34, heat));
	colour = mix(colour, vec3(1.45, 0.25, 0.018), smoothstep(0.30, 0.66, heat));
	return mix(colour, vec3(2.1, 0.88, 0.17), smoothstep(0.66, 1.0, heat)) * smoothstep(0.02, 0.16, heat);
}

// One look at the stream when it has drifted by so many metres: x glow, y height of the crust, z number of the plate.
vec3 stream(vec2 way, float drift, float molten) {
	vec2 at = place.xz - way * drift;
	at += 4.5 * (vec2(textureLod(paper_map, at / 61.0, 0.0).r, textureLod(paper_map, at.yx / 53.0 + 0.4, 0.0).r) - 0.5) * 2.0;
	vec2 large = plates(at / 7.0), small = plates(at / 2.7 + 7.3);
	// The hotter it is, the wider the plates part, and the more of them are gone.
	float gap = mix(0.010, 0.30, molten * molten) * (0.45 + 1.1 * large.y), gone = smoothstep(0.52, 1.0, molten + 0.42 * (large.y - 0.5));
	float seams = smoothstep(gap + 0.06, gap * 0.30, large.x), fine = smoothstep(0.09 * molten + 0.04, 0.0, small.x) * smoothstep(0.20, 0.75, molten + 0.35 * (small.y - 0.5));
	float skin = 0.55 + 0.45 * smoothstep(0.30, 0.0, small.x + 0.22 * (small.y - 0.5));       // thin dark skin on the open stream
	float hot = max(max(seams, 0.60 * fine), gone * skin);
	return vec3(hot, smoothstep(0.0, 0.16, large.x) * 0.7 + 0.3 * smoothstep(0.0, 0.2, small.x), large.y);
}

void fragment() {
	vec2 fog = fog_at(place.xz);
	if (since < 0.0 || fog.x < 0.5) discard;
	float run = COLOR.b * 600.0, core = UV2.y, cone = smoothstep(0.43, 0.33, COLOR.g), broad = textureLod(paper_map, place.xz / 47.0, 0.0).r;
	float supply = smoothstep(ends - 25.0, ends - 75.0, now + 26.0 * (1.0 - core));
	// One channel stays open in the middle, narrower and cooler the further it has run.
	float river = supply * smoothstep(0.12, 0.72, core * mix(1.15, 0.80, smoothstep(250.0, 480.0, run)) + 0.45 * (broad - 0.5)) * mix(1.0, 0.70, smoothstep(180.0, 480.0, run));
	float inside = 1.0 - smoothstep(0.065, 0.095, COLOR.g);                 // the pit of the vent
	river = max(river * (1.0 - cone), max(inside * supply, river * smoothstep(0.50, 0.62, core + 0.55 * (texture(paper_map, place.xz / 19.0).r - 0.5))));
	float young = exp(-max(since - 4.0, 0.0) / 20.0);
	// New lava is dark at its sides from the beginning, and its front is broken.
	young *= mix(0.42, 1.0, smoothstep(0.10, 0.62, core + 0.7 * (broad - 0.5)));
	float molten = clamp(max(young * mix(0.80, 0.0, cone), river * 0.95), 0.0, 1.0);
	float embers = exp(-max(now - ends + 30.0, 0.0) / 70.0) * (1.0 - 0.8 * cone);

	// The picture drifts with the stream. Two of them take turns, so that it is never drawn out.
	float speed = mix(0.7, 4.2, core) * mix(1.0, 0.45, smoothstep(280.0, 420.0, run)) * max(river, 0.4 * young), turn = now / 5.0;
	vec2 way = normalize(UV + vec2(0.0001));
	float a = fract(turn), b = fract(turn + 0.5), share = smoothstep(0.25, 0.75, abs(2.0 * a - 1.0));
	vec3 one = stream(way, speed * 5.0 * (a - 0.5), molten);
	if (speed > 0.12) one = mix(one, stream(way, speed * 5.0 * (b - 0.5), molten), share);

	float grain = textureLod(paper_map, place.xz / 9.0, 0.0).g, lump = texture(paper_map, place.xz / 23.0).r;
	float ropes = 0.5 + 0.5 * sin(dot(place.xz, way) * 2.3 + 9.0 * lump + 1.7 * sin(dot(place.xz, vec2(-way.y, way.x)) * 0.35));
	vec3 rock = mix(vec3(0.016, 0.015, 0.016), vec3(0.070, 0.064, 0.066), 0.45 * lump + 0.35 * one.z + 0.2 * grain);
	rock = mix(rock, vec3(0.090, 0.036, 0.022), 0.60 * cone * (0.4 + lump));           // red cinders on the cone
	rock *= mix(0.45, 1.10, one.y) * mix(0.90, 1.08, ropes * (1.0 - cone));
	float ash = 0.34 * smoothstep(ends - 30.0, ends + 60.0, now) * smoothstep(0.45, 0.75, lump) * (1.0 - cone);
	rock = mix(rock, vec3(0.15, 0.145, 0.14), ash);
	float wet = smoothstep(0.8, 0.0, place.y - level) * 0.6;
	rock *= 1.0 - wet;

	float heat = one.x * mix(0.52, 1.0, molten) * smoothstep(0.03, 0.35, molten) + 0.10 * molten;
	heat = max(heat, one.x * embers * 0.58 * (0.8 + 0.2 * sin(now * 0.9 + one.z * 40.0)));
	// Clots that fell on the cone glow for a moment, always others.
	vec2 thrown = place.xz / 2.7 + 2.2 * vec2(lump, texture(paper_map, place.zx / 31.0).r);
	thrown.x += 7.0 * luck(vec2(floor(thrown.y), 4.0));
	vec2 clot = floor(thrown);
	float beat = fract(now * 0.21 + luck(clot) * 9.0), dot_ = smoothstep(0.62, 0.15, length(fract(thrown) - 0.5 + 0.5 * (luck2(clot) - 0.5)) * (1.0 + 1.6 * luck(clot + 5.0)) + 0.4 * (grain - 0.5));
	heat = max(heat, cone * supply * dot_ * step(0.45, luck(clot + floor(now * 0.21 + luck(clot) * 9.0))) * exp(-3.2 * beat) * smoothstep(0.40, 0.10, COLOR.g));
	heat = max(heat, smoothstep(2.2, 0.0, since) * 0.85 * (1.0 - cone));                                 // its front
	vec3 light = glowing(heat) * (0.92 + 0.08 * sin(now * 3.1 + run * 0.3));

	vec3 cover = mix(rock, vec3(0.02, 0.004, 0.0), smoothstep(0.2, 0.7, heat));
	ALBEDO = under_cloud * remembered(cover, fog.y);
	EMISSION = light * mix(0.35, 1.0, fog.y) + (night.x > 0.0 ? cover * lamps(place.xz) : vec3(0.0));
	// Every plate leans its own way, and has lumps and ropes on it.
	const float e = 0.006;
	vec2 tilt = (vec2(luck(vec2(one.z, 3.1)), luck(vec2(one.z, 7.7))) - 0.5) * 0.55 * (1.0 - 0.6 * cone);
	tilt += (vec2(texture(paper_map, place.xz / 23.0 + vec2(e, 0.0)).r, texture(paper_map, place.xz / 23.0 + vec2(0.0, e)).r) - lump) * 7.0;
	tilt += (vec2(texture(paper_map, place.xz / 7.0 + vec2(e * 2.0, 0.0)).r, texture(paper_map, place.xz / 7.0 + vec2(0.0, e * 2.0)).r) - texture(paper_map, place.xz / 7.0).r) * 2.6;
	NORMAL = normalize(NORMAL - (VIEW_MATRIX * vec4(tilt.x, 0.0, tilt.y, 0.0)).xyz * (1.0 - 0.7 * smoothstep(0.3, 0.8, heat)));
	ROUGHNESS = mix(0.60, 0.35, wet);
	SPECULAR = 0.45;
}
