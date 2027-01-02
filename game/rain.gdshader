shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;

// Rain under a storm cloud: thin streaks that fall again and again, always turned to the camera.
uniform float strength;
uniform float high;
uniform float floor_y;
varying float thin;

void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz;
	root.y = floor_y + mod(root.y - TIME * (78.0 + 16.0 * fract(root.x * 7.3)), high);
	vec3 side = normalize(cross(vec3(0.0, 1.0, 0.0), INV_VIEW_MATRIX[2].xyz));
	// Never thinner than a point of the screen, or it cannot be seen from far above.
	float point = -(VIEW_MATRIX * vec4(root, 1.0)).z * 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y); // below 0 where the picture stands on its head
	thin = clamp(0.05 / (0.6 * point), 0.42, 1.0); // made wider it is fainter for that: else from far above the rain hides the base under it
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(root + side * sign(VERTEX.x) * max(0.05, 0.6 * point) + vec3(0.10, 1.0, 0.05) * VERTEX.y, 1.0);
}

void fragment() {
	ALBEDO = vec3(0.70, 0.78, 0.86);
	ALPHA = strength * (1.0 - abs(UV.y * 2.0 - 1.0)) * 0.62 * thin;
}
