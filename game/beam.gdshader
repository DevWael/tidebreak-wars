shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_back, shadows_disabled, fog_disabled;
#include "res://bright.gdshaderinc"

// A column of light over a vent. It covers a little of what is behind it, because light alone cannot be seen
// over pale sand. It fades towards its edges and its top, and rings of light climb up in it.
uniform vec3 colour : source_color;
uniform float strength; // 0 to 1

void fragment() {
	// How much the wall of the column faces the camera, without the steep look down.
	vec2 wall = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xz), eye = normalize((INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xz);
	float middle = pow(clamp(dot(wall, eye), 0.0, 1.0), 1.8);
	float height = 1.0 - 2.0 * UV.y; // the wall of the engine's cylinder has the upper half of the picture
	float climb = 0.8 + 0.2 * sin(height * 34.0 - TIME * 4.0);
	float light = strength * middle * climb * pow(clamp(1.0 - height, 0.0, 1.0), 1.7) * smoothstep(0.0, 0.05, height);
	// From near one wants to see what stands in it: there it is only a breath of light.
	light *= mix(0.30, 1.0, smoothstep(45.0, 140.0, distance(CAMERA_POSITION_WORLD, (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz)));
	ALBEDO = mix(colour, vec3(1.0), 0.18 * pow(middle, 6.0)) * light * 1.6 * (1.0 + 1.8 * over_white * middle);
	ALPHA = light * 0.9;
}
