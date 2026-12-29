shader_type canvas_item;
render_mode unshaded;
#include "res://flat_light.gdshaderinc"

// The paper of "Your own coast". Where the game has made real land of the strokes this shows it, with light, shadows and a sea that comes and goes. Where the hand has painted since, it
// makes a coast out of the strokes at once: rough, but with shores, hills and the same sea. docs/own-coast.md.
uniform sampler2D now_kind : filter_linear, repeat_disable;     // land, land or flats, cliff, wood: what is on the paper
uniform sampler2D made_kind : filter_linear, repeat_disable;    // the same when the real picture was begun
uniform sampler2D colour_map : filter_linear, repeat_disable;   // the land from above, and where it freezes
uniform sampler2D height_map : filter_linear, repeat_disable;   // in m, with everything that stands on it
uniform sampler2D old_colour : filter_linear, repeat_disable;
uniform sampler2D old_height : filter_linear, repeat_disable;
uniform sampler2D cloud_map : filter_linear, repeat_enable;     // soft noise
uniform vec2 size = vec2(1600.0);   // of the map, in m
uniform float level = 0.0;          // of the sea, in m above low water
uniform float fresh = 0.0;          // 0 to 1: the newest picture comes
uniform float has = 0.0;            // there is a real picture
uniform float had = 0.0;            // and there was one before it
uniform vec3 sand = vec3(0.76, 0.68, 0.52);
uniform vec3 grass = vec3(0.42, 0.50, 0.24);
uniform vec3 stone = vec3(0.44, 0.41, 0.38);
uniform vec3 wood = vec3(0.17, 0.25, 0.12);

float noise(vec2 m, float wide) { return texture(cloud_map, m / wide).r - 0.5; }

// The same twice, turned against each other and of sizes that do not fit: then it never seems to come back.
float wild(vec2 m, float wide) {
	return 0.72 * (noise(mat2(vec2(0.80, 0.60), vec2(-0.60, 0.80)) * m, wide * 3.1) + noise(mat2(vec2(0.28, -0.96), vec2(0.96, 0.28)) * m, wide * 1.9));
}

// What is painted here. The rough edge of the brush gets bays, as the maker of the land gives them, and a slope from asking a little beside it too.
vec4 rough_at(vec2 m) {
	vec2 at = m + vec2(noise(m, 620.0), noise(m + vec2(311.0, 97.0), 620.0)) * 58.0 + vec2(noise(m, 210.0), noise(m + vec2(71.0, 143.0), 210.0)) * 26.0;
	vec4 k = texture(now_kind, at / size) * 2.0;
	k += texture(now_kind, (at + vec2(9.0, 0.0)) / size) + texture(now_kind, (at - vec2(9.0, 0.0)) / size) + texture(now_kind, (at + vec2(0.0, 9.0)) / size) + texture(now_kind, (at - vec2(0.0, 9.0)) / size);
	return k / 6.0;
}

// The land of the strokes. Rough: noise of three sizes, the largest first.
float rough_height(vec4 k, vec3 rough) {
	float hill = smoothstep(0.35, 1.0, k.b);
	return mix(-7.0, 1.05, smoothstep(0.1, 0.9, k.g)) + 3.0 * smoothstep(0.35, 0.8, k.r) + hill * (14.0 + 16.0 * abs(rough.x) + 9.0 * rough.y) + 0.5 * rough.x + smoothstep(0.4, 0.8, k.a) * (3.0 + 7.0 * rough.z);
}

vec3 rough_colour(vec4 k, vec3 rough) {
	vec3 c = mix(sand, grass * (1.0 + 0.7 * rough.x + 0.4 * rough.y), smoothstep(0.5, 0.75, k.r));
	c = mix(c, wood * (1.0 + 1.1 * rough.z), smoothstep(0.4, 0.65, k.a));
	return mix(c, stone * (1.0 + 0.9 * rough.y), smoothstep(0.35, 0.65, k.b));
}

vec3 lit(vec3 c, vec2 lean) {
	// The sun stands in the north-west, as on every map of the game.
	float light = dot(normalize(vec3(-lean, 1.0)), normalize(vec3(-0.55, -0.55, 0.75)));
	return c * (0.42 + 0.86 * max(light, 0.0));
}

vec3 sea(vec3 ground, float h, vec2 m, float ice) {
	float depth = level - h;
	if (ice > 0.5 && level < 0.5) return mix(ground, vec3(0.76, 0.83, 0.88) * (0.95 + 0.25 * noise(m, 50.0)), 0.85);
	// Wet sand where the sea has just been.
	float wet = smoothstep(0.55, 0.0, -depth);
	ground *= 1.0 - 0.28 * wet;
	if (depth <= 0.0) return ground;
	// Turned against each other, and of sizes that do not fit into each other, so that no pattern comes back.
	vec2 a = mat2(vec2(0.80, 0.60), vec2(-0.60, 0.80)) * m, b = mat2(vec2(0.28, -0.96), vec2(0.96, 0.28)) * m;
	float swell = 0.8 * noise(a + vec2(TIME * 6.0, TIME * 3.0), 487.0) + 0.7 * noise(b - vec2(TIME * 5.0, 0.0), 311.0) + 0.45 * noise(a - vec2(0.0, TIME * 4.0), 173.0);
	vec3 shallow = mix(ground, vec3(0.36, 0.67, 0.66), clamp(0.28 + depth * 0.32, 0.0, 0.72)), deep = mix(vec3(0.10, 0.40, 0.52), vec3(0.035, 0.155, 0.255), smoothstep(1.5, 6.5, depth));
	vec3 c = mix(shallow, deep, smoothstep(0.7, 2.4, depth));
	c *= 1.0 + 0.16 * swell;
	c += vec3(0.035, 0.055, 0.06) * smoothstep(0.25, 0.75, swell);
	// The line of foam at the shore breathes.
	float reach = 0.24 + 0.14 * sin(TIME * 1.3 + 9.0 * noise(m, 240.0));
	c = mix(c, vec3(0.90, 0.95, 0.93), 0.75 * smoothstep(reach, 0.03, depth) * smoothstep(-0.25, 0.12, noise(m + vec2(TIME * 2.0, 0.0), 27.0) + 0.12));
	return c;
}

float shade(sampler2D heights, vec2 m, float h) {
	// Hills, trees and walls throw shadows.
	float dark = 0.0;
	for (int n = 0; n < 6; n++) {
		float far = float(n + 1) * 3.4;
		dark = max(dark, smoothstep(0.0, 1.6, texture(heights, (m - vec2(0.7071) * far) / size).r - h - far * 0.62));
	}
	return 1.0 - 0.46 * dark;
}

// Land from above without its sea, and its height.
vec4 real(sampler2D colours, sampler2D heights, vec2 at) {
	vec2 e = vec2(1.4) / size;
	vec2 lean = vec2(texture(heights, at + vec2(e.x, 0.0)).r - texture(heights, at - vec2(e.x, 0.0)).r, texture(heights, at + vec2(0.0, e.y)).r - texture(heights, at - vec2(0.0, e.y)).r) / 2.8;
	return vec4(lit(texture(colours, at).rgb, lean * 0.75) * 1.12, texture(heights, at).r);
}

void fragment() {
	vec2 m = UV * size;
	float mine = 1.0;
	if (has > 0.5) {
		// Only where something is new since the picture was begun.
		vec4 off = abs(texture(now_kind, UV) - texture(made_kind, UV));
		for (int n = 0; n < 4; n++) { vec2 by = vec2(n == 0 ? 13.0 : n == 1 ? -13.0 : 0.0, n == 2 ? 13.0 : n == 3 ? -13.0 : 0.0) / size; off = max(off, abs(texture(now_kind, UV + by) - texture(made_kind, UV + by))); }
		mine = smoothstep(0.12, 0.5, max(max(off.r, off.g), max(off.b, off.a)));
	}
	// The slope of the strokes comes from the points beside this one on the screen, so it is worked out for all of them.
	vec4 k = rough_at(m);
	vec3 rough = vec3(wild(m, 150.0), wild(m, 44.0), wild(m, 21.0));
	float h = rough_height(k, rough);
	vec2 lean = vec2(dFdx(h), dFdy(h)) / max(vec2(dFdx(m.x), abs(dFdy(m.y))), vec2(0.01)) * vec2(1.0, sign(dFdy(m.y)));
	vec4 land = vec4(lit(rough_colour(k, rough), clamp(lean, vec2(-1.4), vec2(1.4))) * 1.08, h);
	float ice = 0.0;
	if (has > 0.5) {
		vec4 made = real(colour_map, height_map, UV);
		if (made.a > level) made.rgb *= shade(height_map, m, made.a);
		if (fresh < 1.0) made = mix(had > 0.5 ? real(old_colour, old_height, UV) : land, made, fresh);
		land = mix(made, land, mine);
		ice = texture(colour_map, UV).a * (1.0 - mine);
	}
	vec3 c = sea(land.rgb, land.a, m, ice);
	// The edge of the paper gets a little darker, like a chart.
	vec2 rim = min(m, size - m);
	c *= 0.80 + 0.20 * smoothstep(0.0, 34.0, min(rim.x, rim.y));
	COLOR = as_shown(vec4(c, 1.0));
}
