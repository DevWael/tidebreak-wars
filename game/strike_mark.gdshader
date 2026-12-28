shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://fog.gdshaderinc"
#include "res://night.gdshaderinc"

// Marks of great heat: see StrikeMarks.cs. INSTANCE_CUSTOM: kind (0 glass, 1 the star of lightning, 2 a deep hole), age in seconds, age from 0 to 1, a number of its own.
uniform sampler2D shape_map : filter_linear, repeat_disable; // height of the ground, see Terrain
uniform vec4 world;
varying vec2 at;
varying flat vec4 mark;
varying flat float size;
varying vec3 place;
varying flat float seen;

void vertex() {
	mark = INSTANCE_CUSTOM;
	at = VERTEX.xz;
	size = length(MODEL_MATRIX[0].xyz);
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	VERTEX.y = textureLod(shape_map, (place.xz - world.xy) / world.zw, 0.0).r + 0.12;
	vec2 fog = fog_of(MODEL_MATRIX[3].xyz);
	seen = smoothstep(0.4, 0.8, fog.x) * mix(0.35, 1.0, fog.y);
}

// From white hot to dark red and out.
vec3 hot(float heat) {
	vec3 light = mix(vec3(0.0), vec3(0.65, 0.05, 0.01), smoothstep(0.02, 0.25, heat));
	light = mix(light, vec3(2.0, 0.50, 0.06), smoothstep(0.22, 0.55, heat));
	return mix(light, vec3(3.0, 2.2, 1.2), smoothstep(0.60, 1.0, heat));
}

void fragment() {
	float far = length(at), age = mark.y, leaves = smoothstep(1.0, 0.75, mark.z);
	vec2 lumps = texture(paper_map, place.xz / 23.0 + mark.w).rg, fine = texture(paper_map, place.zx / 6.5).rg;
	float cracks = pow(clamp(1.0 - 3.2 * abs(lumps.x + 0.35 * fine.x - 0.68), 0.0, 1.0), 3.0);
	vec3 colour = vec3(0.0);
	float cover = 0.0;
	if (mark.x < 0.5) {
		// Molten sand. A crust grows over it, and in its cracks it stays hot for longest.
		float edge = smoothstep(1.0, 0.70, far + 0.35 * (lumps.x - 0.5) + 0.2 * (fine.x - 0.5));
		float heat = exp(-age / 5.5) * (0.62 + 0.38 * edge) + 0.75 * cracks * exp(-age / 13.0);
		vec3 half_way = normalize(normalize(CAMERA_POSITION_WORLD - place) + vec3(0.45, 0.74, 0.50));
		float shine = pow(max(0.0, dot(normalize(vec3(fine.x - 0.5, 1.0, lumps.x - 0.5)), half_way)), 60.0);
		vec3 glass = mix(vec3(0.020, 0.026, 0.026), vec3(0.075, 0.105, 0.095), fine.x) + vec3(0.55, 0.62, 0.62) * shine * (1.0 - night.x);
		colour = glass + hot(clamp(heat, 0.0, 1.0) * edge);
		cover = edge * 0.90;
	} else if (mark.x < 1.5) {
		// Branches that run out from the middle and get thinner.
		float angle = atan(at.y, at.x), wave = 0.9 * sin(far * 7.0 + mark.w * 30.0) + 0.5 * sin(far * 17.0 + mark.w * 70.0);
		float arms = abs(fract((angle + wave * 0.20) / TAU * 7.0) - 0.5) * 2.0, twigs = abs(fract((angle - wave * 0.28) / TAU * 17.0 + 0.3) - 0.5) * 2.0;
		float reach = 0.72 + 0.28 * sin(floor((angle + wave * 0.20) / TAU * 7.0) * 2.7 + mark.w * 9.0);
		float line = smoothstep(0.30 * (1.1 - far), 0.0, (1.0 - arms) * far * 1.4) * smoothstep(reach, reach - 0.25, far);
		line = max(line, 0.8 * smoothstep(0.20 * (1.0 - far), 0.0, (1.0 - twigs) * far * 1.1) * smoothstep(0.75, 0.35, far));
		float heart = smoothstep(0.26, 0.10, far + 0.12 * (fine.x - 0.5)), burnt = smoothstep(0.80, 0.10, far + 0.4 * (lumps.x - 0.5));
		float body = clamp(line + heart, 0.0, 1.0);
		float heat = exp(-age / 3.2) * body;
		colour = vec3(0.022, 0.020, 0.022) + hot(heat) + vec3(0.35, 0.75, 1.9) * body * exp(-age / 0.7);
		cover = clamp(max(body * 0.95, burnt * 0.60), 0.0, 1.0);
	} else {
		// A black hole with a glowing throat, and earth thrown out in rays around it.
		float hole = smoothstep(0.42, 0.30, far + 0.10 * (fine.x - 0.5)), angle = atan(at.y, at.x);
		float rays = smoothstep(0.25, 0.8, 0.5 + 0.5 * sin(angle * 11.0 + mark.w * 40.0 + 3.0 * lumps.x) + 0.5 * (fine.x - 0.5)) * smoothstep(1.0, 0.45, far);
		float rim = smoothstep(0.10, 0.0, abs(far - 0.44 - 0.06 * (lumps.x - 0.5))), throat = smoothstep(0.34, 0.05, far);
		colour = mix(vec3(0.050, 0.037, 0.026), vec3(0.17, 0.125, 0.080), rim * 0.8) * (1.0 - 0.8 * hole) + hot(clamp((throat * 0.9 + 0.55 * cracks * hole) * exp(-age / 6.0), 0.0, 1.0));
		cover = clamp(max(max(hole, rim * 0.9), rays * 0.75), 0.0, 1.0) * 0.96;
	}
	cover *= leaves * seen;
	ALBEDO = colour * mix(1.0, 0.75, night.x) * cover;
	ALPHA = cover;
}
