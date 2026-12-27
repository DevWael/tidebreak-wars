shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://night.gdshaderinc"
#include "res://fog.gdshaderinc"

// The low flames on burning oil, all in one drawing: see WaterMarks.cs. Each stands on the water with its foot and faces the camera.
// COLOR: how strong it burns, seed, how high for its width, unused.
uniform sampler2D lumps_map : filter_linear_mipmap, repeat_enable; // round lumps, fine noise
uniform float now; // the clock of the match
varying flat vec4 fire;
varying flat float seen;

void vertex() {
	fire = COLOR;
	seen = smoothstep(0.1, 0.8, fog_of(MODEL_MATRIX[3].xyz).y);
	float size = length(MODEL_MATRIX[0].xyz);
	vec3 foot = (VIEW_MATRIX * MODEL_MATRIX[3]).xyz;
	foot.xy += vec2(VERTEX.x, (VERTEX.y + 0.80) * fire.z) * size;
	foot.z += size * 0.6;
	POSITION = PROJECTION_MATRIX * vec4(foot, 1.0);
}

void fragment() {
	vec2 p = vec2(UV.x * 2.0 - 1.0, 1.0 - UV.y);
	float up = p.y, t = now + fire.y * 37.0;
	// The higher, the more it leans and tears.
	vec2 at = vec2(p.x * 0.17 + fire.y * 3.0, up * 0.17 * fire.z - t * 0.21);
	vec2 big = texture(lumps_map, at).rg, small = texture(lumps_map, at * 2.3 + vec2(0.3, -t * 0.23)).rg;
	float x = p.x + (big.g - 0.5) * 0.9 * up - 0.18 * up * up;
	// Several tongues side by side on one broad foot.
	float reach = 0.42 + 0.30 * sin(x * 7.0 + fire.y * 50.0 + 0.8 * sin(t * 1.3)) + 0.22 * sin(x * 15.0 - t * 0.9 + fire.y * 20.0);
	reach = mix(reach, 0.72, 0.30) * (1.0 - x * x) * (0.45 + 0.55 * fire.x);
	float body = (reach - up) * 1.5 + 0.75 * (big.r - 0.5) + 0.45 * (small.r - 0.55);
	body *= smoothstep(0.0, 0.10, up) * smoothstep(1.0, 0.72, abs(p.x)) * smoothstep(1.0, 0.8, up);
	float heat = clamp(body * 1.25, 0.0, 1.0), cover = smoothstep(0.05, 0.30, body) * smoothstep(0.0, 0.2, fire.x);
	vec3 colour = mix(vec3(0.42, 0.028, 0.002), vec3(1.55, 0.36, 0.035), smoothstep(0.08, 0.38, heat));
	colour = mix(colour, vec3(2.5, 1.35, 0.42), smoothstep(0.42, 0.95, heat));
	ALBEDO = colour * cover * seen;
	ALPHA = cover * seen * mix(0.45, 0.88, heat);
}
