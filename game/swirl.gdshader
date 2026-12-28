shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://fog.gdshaderinc"

// The sea around the foot of a whirlwind: foam in long arms that are drawn in and round. A flat plate; UV 0.5 is the middle.
uniform sampler2D foam_map : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D lumps_map : filter_linear_mipmap, repeat_enable;
uniform float now;
uniform float strong;
uniform float dry;      // 1: over land it is dust
varying vec3 place;

void vertex() { place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float far = length(p), a = atan(p.y, p.x) / 6.2831853;
	if (far > 1.0) discard;
	float wound = a + 0.55 * log(far + 0.06) - now * 0.30;
	// Three arms with torn edges. The foam itself is the one of the sea, turned with them.
	float bands = 0.5 + 0.5 * sin(wound * 6.2831853 * 3.0), torn = texture(lumps_map, vec2(wound * 3.0, log(far + 0.06) * 0.55)).r, torn_fine = texture(lumps_map, vec2(wound * 8.0 + 0.3, log(far + 0.06) * 1.6)).r;
	float s = sin(now * 0.55), c = cos(now * 0.55);
	float lace = texture(foam_map, vec2(c * p.x - s * p.y, s * p.x + c * p.y) * 3.1).r;
	float foam = smoothstep(0.62, 1.02, 0.62 * bands + 0.42 * torn + 0.30 * torn_fine + 0.22 * lace - 0.42 * smoothstep(0.35, 1.0, far) + 0.55 * smoothstep(0.30, 0.10, far));
	float dark = smoothstep(0.75, 0.15, far) * 0.55;
	vec3 white = mix(vec3(0.80, 0.86, 0.87), vec3(0.62, 0.53, 0.38), dry);
	ALBEDO = mix(vec3(0.010, 0.055, 0.065), white, foam);
	ROUGHNESS = 0.7;
	ALPHA = max(foam * smoothstep(1.0, 0.62, far), dark * (1.0 - dry)) * strong;
}
