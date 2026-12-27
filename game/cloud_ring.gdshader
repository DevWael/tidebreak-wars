shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
#include "res://night.gdshaderinc"
global uniform sampler2D paper_map : filter_linear_mipmap, repeat_enable;

// High above a great blast the clouds are pushed apart: a flat white ring that opens outwards. The sheet is 2 wide.
uniform float open;      // how far, as a part of the sheet
uniform float strength;
uniform float seed;
uniform vec3 fire : source_color = vec3(1.0, 0.62, 0.32); // from below, while the ball still burns
uniform float lit;
varying vec2 at;

void vertex() { at = VERTEX.xz; }

void fragment() {
	float far = length(at);
	vec2 way = at / max(far, 0.01);
	// The threads run outwards, because the noise is pulled along with the ring.
	float lumps = texture(paper_map, way * 0.55 + vec2(seed, far * 0.10 - open * 0.12)).r;
	float fine = texture(paper_map, at * 1.6 / (0.35 + open) + seed).r;
	float edge = open * (0.93 + 0.14 * (lumps - 0.5)), wide = 0.05 + 0.20 * open;
	float off = (edge - far) / wide; // 0 at the outer edge, more towards the middle
	float body = smoothstep(0.0, 0.22, off) * exp(-max(off - 0.2, 0.0) * 1.5);
	float veil = body * smoothstep(0.18, 0.68, 0.55 * lumps + 0.55 * fine + 0.12) * strength;
	veil = clamp(veil, 0.0, 0.80);
	vec3 white = dusked(mix(vec3(0.60, 0.65, 0.71), vec3(0.95, 0.96, 0.97), fine * 0.6 + 0.4 * smoothstep(0.8, 0.1, off)));
	ALBEDO = (white + fire * lit * smoothstep(0.2, 2.2, off)) * veil;
	ALPHA = veil;
}
