shader_type spatial;
render_mode unshaded, cull_back, depth_draw_always, shadows_disabled;

// A building that is about to be placed: see-through, in the colour of the ground's answer.
uniform vec4 tint : source_color;

void fragment() {
	float edge = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.0);
	ALBEDO = tint.rgb * (0.55 + 0.45 * max(dot(NORMAL, vec3(0.3, 0.8, 0.5)), 0.0)) + tint.rgb * edge;
	ALPHA = tint.a * (0.45 + 0.55 * edge);
}
