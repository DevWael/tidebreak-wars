shader_type spatial;
render_mode unshaded, cull_back, depth_draw_always, shadows_disabled;

// A line of wall that is about to be built, sold or repaired. Each piece has a colour of its own: see ghost.gdshader.
varying vec3 tint;
varying vec3 facing;

void vertex() {
	tint = COLOR.rgb;
	facing = NORMAL;
}

void fragment() {
	float edge = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.0);
	ALBEDO = tint * tint * (0.30 + 0.75 * max(facing.y, 0.0) + 0.15 * max(facing.z, 0.0)) + tint * edge * 0.35;
	ALPHA = 0.66 + 0.3 * edge;
}
