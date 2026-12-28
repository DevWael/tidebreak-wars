shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://weather.gdshaderinc"

// Bad weather over a region: a bank of cloud that turns slowly, with light in it when it flashes. Three sheets lie over each other.
uniform sampler2D cloud_map2 : filter_linear_mipmap, repeat_enable;
uniform float flash;
uniform float sheet;                      // 0 the lowest, 2 the highest
uniform vec3 shade = vec3(0.30, 0.34, 0.39);
varying vec3 place;
void vertex() { place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float far = length(p), turn = TIME * 0.02 + far * 0.9 + sheet;
	vec2 q = mat2(vec2(cos(turn), sin(turn)), vec2(-sin(turn), cos(turn))) * p;
	vec2 a = texture(cloud_map2, q * 0.30 + place.xz * 0.0011 + sheet * 0.31).rg, b = texture(cloud_map2, q.yx * 0.52 + 0.4 - TIME * 0.006).rg;
	float body = smoothstep(0.10 + 0.10 * sheet, 0.62 + 0.10 * sheet, a.x * 0.65 + b.x * 0.55 - far * far * 0.42) * smoothstep(1.0, 0.72, far);
	vec3 colour = shade * (0.55 + 0.35 * sheet + 0.60 * (a.y * 0.6 + b.y * 0.4));
	ALBEDO = dusked(colour) + vec3(0.75, 0.85, 1.0) * flash * smoothstep(0.7, 0.0, distance(p, vec2(0.15, -0.1))) * (1.0 - 0.25 * sheet);
	ALPHA = body * 0.62;
}
