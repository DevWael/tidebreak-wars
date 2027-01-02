shader_type spatial;
render_mode cull_back, shadows_disabled;
#include "res://fog.gdshaderinc"
#include "res://night.gdshaderinc"

// Slag in the air: a soft lump, white hot inside, with a dark skin that grows on it and tears again. See SlagView.cs. It flies along +z and is pulled long there.
// INSTANCE_CUSTOM: how hot, 1 to 0; a number of its own; how old, in seconds; how much skin it has, 0 to 1.
varying flat vec4 told;
varying vec3 on;
varying float seen;

float lump(vec3 p, float own, float age) {
	return 0.34 * sin(p.x * 2.6 + own * 9.0 + age * 5.0) * sin(p.y * 2.9 - age * 4.0 + own * 4.0) + 0.22 * sin(p.z * 4.3 + age * 7.0 + own * 17.0) * sin(p.x * 3.7 - own * 5.0) + 0.10 * sin(p.y * 8.1 + age * 9.0) * sin(p.z * 7.3 + own * 3.0);
}

void vertex() {
	told = INSTANCE_CUSTOM;
	on = VERTEX;
	VERTEX *= 1.0 + lump(VERTEX, told.y, told.z);
	seen = fog_of(MODEL_MATRIX[3].xyz).y;
}

vec3 hot(float heat) {
	vec3 light = mix(vec3(0.05, 0.004, 0.0), vec3(0.75, 0.07, 0.01), smoothstep(0.05, 0.30, heat));
	light = mix(light, vec3(2.1, 0.58, 0.07), smoothstep(0.25, 0.60, heat));
	return mix(light, vec3(3.0, 2.1, 0.95), smoothstep(0.62, 1.0, heat));
}

void fragment() {
	vec2 flat_at = vec2(atan(on.x, on.y) * 0.32, on.z * 0.55) + told.y * 3.0;
	float skin = 0.62 * textureLod(paper_map, flat_at * 0.55 + vec2(0.0, told.z * 0.07), 0.0).r + 0.38 * textureLod(paper_map, flat_at * 1.7 - vec2(0.0, told.z * 0.11), 0.0).g;
	float closed = smoothstep(0.60 - 0.34 * told.w, 0.68 - 0.34 * told.w, skin), rim = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	float heat = told.x * mix(1.0, 0.20, closed) * (1.0 - 0.30 * rim);
	ALBEDO = vec3(0.022, 0.016, 0.014) * closed;
	ROUGHNESS = 0.8;
	EMISSION = shining(hot(clamp(heat, 0.0, 1.0))) * max(seen, 0.1);
}
