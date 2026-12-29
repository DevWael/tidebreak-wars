shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

// What floats in the water: tiny flakes in a cube around the camera that repeats without end. See DiveView.cs.
uniform float level;
uniform float flow;
uniform vec3 light;
const float SIDE = 22.0; // m
varying float bright;

void vertex() {
	vec3 eye = CAMERA_POSITION_WORLD, home = MODEL_MATRIX[3].xyz;
	float luck = INSTANCE_CUSTOM.x;
	home += vec3(0.10 * flow + 0.5 * sin(flow * 0.31 + luck * 40.0), -0.035 * flow * (0.5 + luck) + 0.25 * sin(flow * 0.4 + luck * 70.0), 0.06 * flow + 0.5 * cos(flow * 0.27 + luck * 55.0));
	vec3 at = eye + mod(home - eye + SIDE / 2.0, SIDE) - SIDE / 2.0;
	float far = distance(at, eye), size = mix(0.006, 0.020, luck * luck) * (1.0 + 0.05 * far);
	bright = smoothstep(SIDE / 2.0, 4.0, far) * smoothstep(0.35, 1.0, far) * step(at.y, level - 0.05) * mix(0.35, 1.0, luck);
	VERTEX = (inverse(MODEL_MATRIX) * vec4(at + (INV_VIEW_MATRIX[0].xyz * VERTEX.x + INV_VIEW_MATRIX[1].xyz * VERTEX.y) * size, 1.0)).xyz;
}

void fragment() {
	float round_ = smoothstep(1.0, 0.2, length(UV * 2.0 - 1.0));
	ALBEDO = light * bright * round_;
	ALPHA = 1.0;
}
