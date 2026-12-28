shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;

// The dark under whoever stands in the armoury: full below the hull, soft at its edge.
void fragment() {
	vec2 off = abs(UV - 0.5) * 2.0;
	float edge = (1.0 - smoothstep(0.62, 1.0, off.x)) * (1.0 - smoothstep(0.76, 1.0, off.y));
	ALBEDO = vec3(0.015, 0.017, 0.022);
	ALPHA = edge * 0.82;
}
