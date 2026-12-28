shader_type spatial;
// Stars over a photo at night. Each is as large as a point of the screen or a little more, however long the lens is, and goes along with the camera.
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
uniform float bright = 1.0;

void vertex() {
	vec3 way = normalize(MODEL_MATRIX[3].xyz);
	float size = COLOR.a * 2.0;
	vec4 clip = PROJECTION_MATRIX * (VIEW_MATRIX * vec4(CAMERA_POSITION_WORLD + way * 1420.0, 1.0));
	clip.xy += VERTEX.xy * size * clip.w * 2.0 / VIEWPORT_SIZE * max(1.0, VIEWPORT_SIZE.y / 1080.0);
	POSITION = clip;
}

void fragment() {
	float far = length(UV * 2.0 - 1.0);
	ALBEDO = COLOR.rgb;
	ALPHA = bright * smoothstep(1.0, 0.0, far);
}
