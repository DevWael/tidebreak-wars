shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_schlick_ggx;

uniform sampler2D ground : filter_linear, repeat_disable;
uniform float level;

// Shallow water shows the sand, deep water is dark: a player reads the depth from the colour.
void fragment() {
	float depth = level - texture(ground, UV).r;
	if (depth < 0.0) discard;
	vec3 wade = vec3(0.45, 0.72, 0.70), sail = vec3(0.06, 0.36, 0.46), deep = vec3(0.01, 0.10, 0.20);
	ALBEDO = mix(mix(wade, sail, smoothstep(0.6, 1.4, depth)), deep, smoothstep(2.6, 4.5, depth));
	ALBEDO = mix(vec3(0.95), ALBEDO, smoothstep(0.0, 0.12, depth));
	ALPHA = mix(0.45, 0.94, smoothstep(0.0, 3.0, depth));
	ROUGHNESS = 0.15;
}
