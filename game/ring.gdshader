shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;

// A thin ring around a unit or on a spot. INSTANCE_CUSTOM.x: radius along the unit in m, y: width of the line in m, z: radius across it.
varying flat vec4 paint;
varying flat vec3 shape;

void vertex() {
	paint = COLOR;
	shape = INSTANCE_CUSTOM.xyz;
}

void fragment() {
	// At least two points of the screen wide, with smooth edges, so it stays clear from far away and never flickers.
	// How far a point is from the line of an ellipse, close enough near the line.
	vec2 reach = shape.zx, at = (UV * 2.0 - 1.0) * (reach + 1.0), part = at / reach;
	float whole = length(part), away_from = whole * (whole - 1.0) / max(length(part / reach), 0.0001), point = max(fwidth(away_from), 0.001);
	float half_width = max(shape.y * 0.5, point), away = abs(away_from);
	float line = 1.0 - smoothstep(half_width - 0.5 * point, half_width + 0.5 * point, away);
	// A dark seam on both sides keeps it readable on pale sand and on foam.
	float seam = 1.0 - smoothstep(half_width + 0.5 * point, half_width + 2.0 * point, away);
	ALBEDO = mix(vec3(0.0, 0.04, 0.02), paint.rgb, line);
	ALPHA = paint.a * max(line, 0.45 * seam);
}
