shader_type spatial;
render_mode blend_add, unshaded, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
#include "res://bright.gdshaderinc"

// The soft light around a lamp of a building at night: BuildingLamps.cs. It always faces the camera and stands a little in front of its wall.
varying flat vec4 light;

void vertex() {
	light = COLOR;
	float size = length(MODEL_MATRIX[0].xyz);
	vec4 middle = VIEW_MATRIX * vec4(MODEL_MATRIX[3].xyz, 1.0);
	middle.xyz *= 1.0 - 0.6 / max(length(middle.xyz), 1.0);
	POSITION = PROJECTION_MATRIX * (middle + vec4(VERTEX.xy * size, 0.0, 0.0));
}

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float far = max(0.0, 1.0 - dot(p, p));
	ALBEDO = light.rgb * light.a * far * far * (0.16 / (0.10 + dot(p, p)) - 0.10); // bright in the middle, and hardly anything at its rim
}
