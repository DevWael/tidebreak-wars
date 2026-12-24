shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_schlick_ggx;

uniform sampler2D ground : filter_linear, repeat_disable;
uniform float level;
uniform float preview;
varying vec3 place;

void vertex() { place = VERTEX; }

// Shallow water shows the sand, deep water is dark: a player reads the depth from the colour.
void fragment() {
	float height = texture(ground, UV).r;
	float depth = level - height;
	if (depth < 0.0) discard;
	vec3 wade = vec3(0.45, 0.72, 0.70), sail = vec3(0.06, 0.36, 0.46), deep = vec3(0.01, 0.10, 0.20);
	vec3 colour = mix(mix(wade, sail, smoothstep(0.6, 1.4, depth)), deep, smoothstep(2.6, 4.5, depth));
	colour = mix(vec3(0.95), colour, smoothstep(0.0, 0.12 + 0.05 * sin(TIME * 1.7 + place.x * 0.2), depth));
	// Water that turns back into land at Ebb.
	float stripe = step(0.6, fract((place.x + place.z) / 7.0));
	colour = mix(colour, vec3(0.93, 0.78, 0.45), stripe * preview * step(-1.2, height) * 0.7);
	ALBEDO = colour;
	ALPHA = mix(0.45, 0.94, smoothstep(0.0, 3.0, depth));
	ROUGHNESS = 0.15;
}
