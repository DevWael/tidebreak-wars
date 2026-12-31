shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
#include "res://night.gdshaderinc"
#include "res://fog.gdshaderinc"

// The low flames on burning oil, all in one drawing: see WaterMarks.cs. Each stands on the water with its foot and faces the camera.
// COLOR: how strong it burns, seed, how high for its width, unused.
#include "res://blaze.gdshaderinc"
uniform float now; // the clock of the match
varying flat vec4 fire;
varying flat float seen;

void vertex() {
	fire = COLOR;
	seen = smoothstep(0.1, 0.8, fog_of(MODEL_MATRIX[3].xyz).y);
	float size = length(MODEL_MATRIX[0].xyz);
	vec3 foot = (VIEW_MATRIX * MODEL_MATRIX[3]).xyz;
	float lean = 0.12 + 0.10 * sin(now * 1.7 + fire.y * 40.0), high = (VERTEX.y + 0.84) * (0.75 + 0.6 * fire.z);
	foot.xy += vec2(VERTEX.x + lean * high, high) * size * mix(0.4, 1.0, fire.x);
	foot *= 1.0 - min(size * 0.8, 0.5 * length(foot)) / length(foot);
	POSITION = PROJECTION_MATRIX * vec4(foot, 1.0);
}

void fragment() {
	// The same film as every other flame: see blaze.gdshaderinc.
	vec2 p = vec2(UV.x, 1.0 - UV.y) * 2.0 - 1.0;
	vec4 gas = film_at(FLAMES, vec2(p.x * (fract(fire.y * 7.0) < 0.5 ? 1.0 : -1.0), p.y), mod(now * 20.0 + fire.y * 640.0, 64.0));
	float cover = smoothstep(0.02, 0.75, gas.g) * smoothstep(0.0, 0.2, fire.x) * seen;
	ALBEDO = shining((burning(gas.r * mix(1.25, 0.90, smoothstep(-0.7, 0.8, p.y))) + vec3(0.02)) * cover);
	ALPHA = cover * 0.80;
}
