shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;

// Rain under a storm cloud: thin streaks that fall again and again, always turned to the camera.
uniform float strength;
uniform float high;
uniform float floor_y;

void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz;
	root.y = floor_y + mod(root.y - TIME * (78.0 + 16.0 * fract(root.x * 7.3)), high);
	vec3 side = normalize(cross(vec3(0.0, 1.0, 0.0), INV_VIEW_MATRIX[2].xyz));
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(root + side * VERTEX.x + vec3(0.10, 1.0, 0.05) * VERTEX.y, 1.0);
}

void fragment() { ALBEDO = vec3(0.42, 0.50, 0.58) * strength * (1.0 - abs(UV.y * 2.0 - 1.0)) * 0.55; }
