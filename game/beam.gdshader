shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;

// A column of light over a vent. It fades towards its edges and its top.
uniform vec3 colour : source_color;
uniform float strength;

void fragment() {
	float middle = pow(abs(dot(normalize(NORMAL), VIEW)), 2.5);
	float rise = 0.75 + 0.25 * sin(UV.y * 40.0 + TIME * 5.0);
	ALBEDO = colour * strength * middle * rise * UV.y * smoothstep(1.0, 0.9, UV.y);
}
