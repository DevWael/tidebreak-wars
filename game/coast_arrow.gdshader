shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;

// The way of an attack: a broad band that bends through the air, with light running along it. UV.x goes from its beginning to its tip.
uniform vec3 colour : source_color = vec3(1.0, 0.3, 0.2);
uniform float grown = 1.0;                // how far it has come
uniform float strength = 1.0;
uniform float wide = 1.0;                 // its length in m, divided by 10
void fragment() {
	float x = UV.x, y = abs(UV.y - 0.5) * 2.0, along = x * wide;
	float head = 1.0 - 1.15 / wide, body = step(x, head) * smoothstep(0.52, 0.44, y), tip = step(head, x) * smoothstep(0.03, -0.03, y - (1.0 - x) / (1.0 - head));
	float shape = max(body, tip), rim = max(step(x, head) * smoothstep(0.30, 0.42, y) * body, tip * smoothstep(0.24, 0.12, (1.0 - x) / (1.0 - head) - y));
	float run = smoothstep(0.45, 0.95, fract(along * 0.9 - TIME * 1.3 + 0.55 * y));
	ALBEDO = mix(colour * (0.70 + 0.55 * run), vec3(1.0, 0.97, 0.90), 0.75 * rim + 0.25 * run);
	ALPHA = shape * (0.62 + 0.38 * max(run, rim)) * smoothstep(0.0, 0.10, x) * step(x, grown) * strength;
}
