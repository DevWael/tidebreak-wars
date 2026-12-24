shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;

// A thin ring around a unit or on a spot. INSTANCE_CUSTOM.x: radius in m, y: width of the line in m.
varying flat vec4 paint;
varying flat vec2 shape;

void vertex() {
	paint = COLOR;
	shape = INSTANCE_CUSTOM.xy;
}

void fragment() {
	// At least two points of the screen wide, with smooth edges, so it stays clear from far away and never flickers.
	float place = length(UV * 2.0 - 1.0) * (shape.x + 1.0), point = max(fwidth(place), 0.001);
	float half_width = max(shape.y * 0.5, point), away = abs(place - shape.x);
	float line = 1.0 - smoothstep(half_width - 0.5 * point, half_width + 0.5 * point, away);
	// A dark seam on both sides keeps it readable on pale sand and on foam.
	float seam = 1.0 - smoothstep(half_width + 0.5 * point, half_width + 2.0 * point, away);
	ALBEDO = mix(vec3(0.0, 0.04, 0.02), paint.rgb, line);
	ALPHA = paint.a * max(line, 0.45 * seam);
}
