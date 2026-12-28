shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;

// Rain, snow or sand under a bank of cloud. Each streak falls in its own place and begins again above.
uniform vec4 colour : source_color = vec4(0.75, 0.85, 0.95, 0.35);
uniform float speed = 60.0;
uniform float top = 34.0;
varying float gone;
void vertex() {
	float luck = INSTANCE_CUSTOM.x, fall = fract(TIME * speed / top + luck);
	vec3 root = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz + vec3(-4.0 * (1.0 - fall), top * (1.0 - fall), 0.0);
	vec3 right = INV_VIEW_MATRIX[0].xyz;
	VERTEX = (inverse(MODEL_MATRIX) * vec4(root + right * VERTEX.x + vec3(0.12, 1.0, 0.0) * VERTEX.y, 1.0)).xyz;
	gone = smoothstep(0.0, 0.15, fall) * smoothstep(1.0, 0.9, fall);
}
void fragment() { ALBEDO = colour.rgb; ALPHA = colour.a * gone * smoothstep(0.5, 0.1, abs(UV.x - 0.5)); }
