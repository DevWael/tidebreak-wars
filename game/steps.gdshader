shader_type spatial;
render_mode unshaded, blend_mul, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

// The print of a boot: see Steps.cs. INSTANCE_CUSTOM: when it was made, how long it stays, its own number, how deep it is.
uniform float clock;
varying flat vec2 life;
varying flat float life_s;

void vertex() {
	float age = (clock - INSTANCE_CUSTOM.x) / INSTANCE_CUSTOM.y;
	life = vec2(age, INSTANCE_CUSTOM.w);
	life_s = INSTANCE_CUSTOM.y;
	vec3 at = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	at *= 1.0 - 0.22 / max(length(at), 1.0); // no bump of the ground hides it
	POSITION = age < 0.0 || age > 1.0 ? vec4(0.0, 0.0, -2.0, 1.0) : PROJECTION_MATRIX * vec4(at, 1.0);
}

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	// A sole and a heel, with a gap between them, and a light rim where the ground was pushed up.
	float sole = length((p - vec2(0.0, -0.28)) / vec2(0.62, 0.62)), heel = length((p - vec2(0.0, 0.66)) / vec2(0.50, 0.28)), form = min(sole, heel);
	float tread = 0.88 + 0.12 * step(0.45, fract(p.y * 4.5));
	float inside_ = smoothstep(1.0, 0.78, form) * tread, rim = smoothstep(1.35, 1.05, form) * smoothstep(0.85, 1.05, form) * max(0.0, p.x);
	float left = (1.0 - life.x * life.x) * life.y * smoothstep(0.16, 0.30, life.x * life_s); // it is there when the boot has left it
	// It darkens what lies there, so it is right in the sun, in the shade and at night. Snow turns blue in it.
	float white = smoothstep(0.45, 0.75, dot(COLOR.rgb, vec3(0.3, 0.6, 0.1)));
	ALBEDO = mix(vec3(1.0), mix(vec3(0.30, 0.28, 0.27), vec3(0.34, 0.46, 0.70), white), inside_ * left) * (1.0 - 0.28 * inside_ * smoothstep(0.05, -0.55, p.x) * left) * (1.0 + 0.80 * rim * (1.0 - inside_) * left);
}
