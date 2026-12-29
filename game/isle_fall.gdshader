shader_type spatial;
render_mode cull_disabled, depth_draw_never, shadows_disabled;
#include "res://night.gdshaderinc"

// Water that runs off the walking island and falls into the sea. UV.x across, UV.y down.
global uniform sampler2D paper_map : filter_linear_mipmap, repeat_enable;
uniform float high = 40.0;
uniform float much = 1.0;
varying float fall;

void vertex() {
	fall = UV.y * high;
	float t = sqrt(max(fall, 0.0) / 4.9);
	VERTEX = vec3(VERTEX.x * (1.0 + 0.55 * UV.y), -fall, 3.6 * t + 0.6 * sin(VERTEX.x * 3.0) * UV.y);
	NORMAL = vec3(0.0, 0.2, 1.0);
}

void fragment() {
	float down = sqrt(max(fall, 0.0)) * 0.55 - TIME * 1.15;
	float a = texture(paper_map, vec2(UV.x * 0.55, down * 0.23)).r, b = texture(paper_map, vec2(UV.x * 1.3 + 0.4, down * 0.51)).r;
	float side = smoothstep(0.0, 0.16, UV.x) * smoothstep(1.0, 0.84, UV.x), thin = mix(0.34, 0.50, UV.y) + 0.30 * (1.0 - much);
	ALBEDO = dusked(vec3(0.80, 0.88, 0.92)) * (0.65 + 0.5 * b);
	ALPHA = side * smoothstep(thin, thin + 0.20, 0.55 * a + 0.45 * b) * 0.85 * smoothstep(0.0, 0.05, much) * smoothstep(1.0, 0.92, UV.y);
	ROUGHNESS = 0.4;
}
