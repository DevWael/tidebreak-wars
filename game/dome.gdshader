shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

// The dome over a base. INSTANCE_CUSTOM: what is left in its store, the light of the last hit, how far it has risen.
varying flat vec3 state;
varying flat vec3 tint;
varying vec3 on; // place on the round shape, 1 wide

void vertex() {
	state = INSTANCE_CUSTOM.xyz;
	tint = COLOR.rgb;
	on = VERTEX;
}

void fragment() {
	// Bright at the edge, where one looks along the skin, and at the ground.
	float edge = pow(1.0 - abs(dot(normalize(NORMAL), VIEW)), 2.6), foot = smoothstep(0.10, 0.0, on.y);
	// Six-sided plates.
	vec2 at = vec2(atan(on.x, on.z) * 5.0929, asin(clamp(on.y, 0.0, 1.0)) * 6.0) * 1.5;
	vec2 grid = vec2(1.0, 1.7320508), a = mod(at, grid) - grid * 0.5, b = mod(at - grid * 0.5, grid) - grid * 0.5;
	vec2 cell = dot(a, a) < dot(b, b) ? a : b;
	float rim = 0.5 - max(abs(cell.x), dot(abs(cell), normalize(grid)));
	float line = smoothstep(0.045, 0.0, rim) * smoothstep(0.98, 0.7, on.y);
	float wave = 0.5 + 0.5 * sin(on.y * 9.0 - TIME * 1.7);
	float grown = step(on.y, state.z * 1.02);
	vec3 colour = mix(vec3(1.0, 0.32, 0.12), tint, smoothstep(0.10, 0.45, state.x));
	float light = edge * 0.34 + foot * 0.30 + line * (0.045 + 0.05 * wave + 0.45 * state.y) + 0.012 + 0.10 * state.y;
	ALBEDO = colour * light * grown;
}
