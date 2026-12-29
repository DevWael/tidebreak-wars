shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://fog.gdshaderinc"
#include "res://clouds.gdshaderinc"
#include "res://sea.gdshaderinc"

// Water that a crest throws up where it hits a cliff, a wall or a rock. The pieces stand still all over the steep shore (SeaLife.cs puts them there
// once); each one asks the swell when its crest comes, and bursts at that moment. So the spray fits the waves, and nobody has to reckon it in every picture.
// COLOR: how squarely the swell hits this shore, a number of its own, the way from the land to the sea (x and z, 0.5 is none).
uniform sampler2D foam_map : filter_linear_mipmap, repeat_enable;
global uniform float close_look; // 1 in a film that is looked at in full size
uniform vec4 world;
uniform float level;
uniform vec3 light = vec3(1.0);
varying flat float strong;
varying flat float luck;
varying flat float age;

void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz;
	vec2 away = COLOR.ba * 2.0 - 1.0;
	luck = COLOR.g;
	float uneven = textureLod(paper_map, root.xz / 190.0, 0.0).r * 2.0 - 1.0;
	vec2 swell = swell_at((root.xz + away * 5.0 - world.xy) / world.zw, uneven);
	age = fract(swell.x) * SURGE - 0.5 * luck;
	float other = fract(luck * 13.7 + floor(swell.x) * 0.37);
	strong = COLOR.r * smoothstep(0.03, 0.42, swell.y * (1.0 + 0.8 * weather.w)) * smoothstep(1.0, 0.4, abs(level - root.y)) * step(0.22 - 0.2 * weather.w, other);
	vec2 fog = fog_of(root);
	strong *= smoothstep(0.4, 0.9, fog.y);
	if (strong < 0.05 || age < 0.0 || age > 1.7) POSITION = vec4(2.0, 2.0, 2.0, 1.0);
	else {
		float up = (3.2 + 5.5 * strong) * (0.55 + 0.7 * other), size = (0.7 + 1.9 * age) * (0.6 + 0.8 * strong);
		vec3 at = vec3(root.x, level + 0.1, root.z) + vec3(away.x, 0.0, away.y) * (0.6 + 1.5 * age * (1.0 - 0.5 * other)) + vec3(0.0, max(0.0, up * age - 4.6 * age * age), 0.0);
		at.xz += mist_front.xy * weather.w * age * 2.5;
		float turn = luck * 40.0;
		vec2 p = mat2(vec2(cos(turn), sin(turn)), vec2(-sin(turn), cos(turn))) * VERTEX.xy;
		POSITION = PROJECTION_MATRIX * (VIEW_MATRIX * vec4(at, 1.0) + vec4(p * size, 0.0, 0.0));
	}
}

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float drops = texture(foam_map, UV * 0.70 + luck * vec2(7.0, 3.0)).r, gone = age / 1.7;
	ALBEDO = vec3(0.86, 0.91, 0.92) * light;
	ALPHA = strong * smoothstep(1.0, 0.15, length(p) + 0.35 * (0.5 - drops)) * smoothstep(0.0, 0.10, age) * (1.0 - gone * gone) * smoothstep(gone * 0.7, gone * 0.7 + 0.5, drops + 0.5) * 0.9;
	if (close_look > 0.0) {
		// From near it is fine drops and not one piece of lace.
		float fine = texture(foam_map, UV * 2.3 + luck * vec2(3.0, 5.0)).r, finest = texture(foam_map, UV.yx * 5.1 + luck * vec2(9.0, 2.0)).r;
		float mist = 0.30 * (1.0 - drops) + 0.35 * (1.0 - fine) + 0.35 * finest, far = length(p);
		ALPHA = strong * smoothstep(0.95, 0.0, far + 0.5 * (0.5 - mist)) * smoothstep(0.0, 0.12, age) * (1.0 - gone) * smoothstep(0.30 + 0.35 * gone, 0.75 + 0.2 * gone, mist) * 0.6;
	}
}
