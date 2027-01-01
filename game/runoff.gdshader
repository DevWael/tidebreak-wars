shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_disabled, shadows_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"

// Water that runs out of the side of a ship, or off a hull that has just come out of the sea: one bent strip, and where it meets the water a small boil. It looks into no picture.
// The strip leaves along +z and falls. UV2.x: 0 the strip, 1 the boil. INSTANCE_CUSTOM: how far it falls, in m; how much water, 0 to 1; a number of its own; how far it leaps. COLOR.r: 1 a jet, 0 a curtain of drops.
varying vec2 at;
varying flat vec4 told; // how much, its number, whether it is a jet, how far it falls
varying flat float boil;
varying flat vec2 seen;

float luck_of(vec2 p) { return fract(sin(dot(p, vec2(12.99, 78.23))) * 43758.55); }
float grain(vec2 p) {
	vec2 cell = floor(p), f = smoothstep(0.0, 1.0, fract(p));
	return mix(mix(luck_of(cell), luck_of(cell + vec2(1.0, 0.0)), f.x), mix(luck_of(cell + vec2(0.0, 1.0)), luck_of(cell + 1.0), f.x), f.y);
}

void vertex() {
	float falls = INSTANCE_CUSTOM.x, leaps = INSTANCE_CUSTOM.w, t = UV.y, wide = mix(0.60, 0.10, COLOR.r);
	told = vec4(INSTANCE_CUSTOM.y, INSTANCE_CUSTOM.z * 40.0, COLOR.r, falls);
	boil = UV2.x;
	at = UV;
	if (UV2.x < 0.5) VERTEX = vec3((UV.x - 0.5) * 2.0 * wide * (1.0 + 1.3 * t * COLOR.r), -falls * t * t, leaps * t) + (UV2.y > 0.5 ? vec3((0.5 - UV.x) * 2.0 * wide, 0.0, (UV.x - 0.5) * 1.6 * wide) : vec3(0.0));
	else VERTEX = vec3((UV.x - 0.5) * (1.0 + 0.8 * COLOR.r), -falls + 0.06, leaps + (UV.y - 0.5) * (1.0 + 0.8 * COLOR.r));
	seen = vec2(fog_of(MODEL_MATRIX[3].xyz).y, mist_worn(MODEL_MATRIX[3].xyz));
}

void fragment() {
	float now = TIME, much = told.x, all, white;
	if (boil < 0.5) {
		// Threads that slide down, faster the lower they are, and tear into drops.
		float runs = at.y * told.w * 1.1 - now * 2.6 + told.y, edge = smoothstep(0.0, 0.25, at.x) * smoothstep(1.0, 0.75, at.x);
		float thread = grain(vec2(at.x * mix(9.0, 4.0, told.z) + told.y, runs * 1.3)), drop = grain(vec2(at.x * mix(16.0, 7.0, told.z), runs * 4.0));
		float torn = mix(0.52, 0.10, told.z) + mix(0.25, 0.38, told.z) * at.y;
		all = smoothstep(torn, torn + 0.30, 0.6 * thread + 0.4 * drop) * edge * smoothstep(1.0, 0.92, at.y) * much * mix(0.75, 0.92, told.z);
		white = 0.35 + 0.65 * drop;
	} else {
		vec2 p = at * 2.0 - 1.0;
		float far = length(p), turn = atan(p.y, p.x);
		float ring = smoothstep(0.10, 0.0, abs(far - fract(now * 0.9 + told.y))) * (1.0 - fract(now * 0.9 + told.y));
		float bubbles = grain(p * 5.0 + vec2(told.y, now * 2.0)) * grain(p * 9.0 - vec2(now * 1.7, told.y));
		all = (smoothstep(0.75, 0.1, far + 0.12 * sin(turn * 5.0 + now * 3.0)) * smoothstep(0.10, 0.45, bubbles) * 0.9 + 0.35 * ring * smoothstep(1.0, 0.7, far)) * much;
		white = 0.9;
	}
	if (all < 0.01) discard;
	ALBEDO = mix(vec3(0.20, 0.33, 0.36), vec3(0.74, 0.81, 0.83), white) * (1.0 - seen.y);
	ALPHA = clamp(all, 0.0, 1.0) * smoothstep(0.35, 0.8, seen.x) * (1.0 - 0.6 * seen.y);
	ROUGHNESS = 0.6;
	EMISSION = mist_colour.rgb * seen.y;
	if (night.x > 0.0) EMISSION += ALBEDO * lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz) * 0.6 + vec3(0.015, 0.035, 0.045) * night.x;
}
