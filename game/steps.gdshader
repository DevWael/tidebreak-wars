shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

// The print of a boot: see Steps.cs. INSTANCE_CUSTOM: when it was made, how long it stays, its own number, how deep it is.
#include "res://night.gdshaderinc"
uniform float clock;
varying flat vec2 life;

void vertex() {
	float age = (clock - INSTANCE_CUSTOM.x) / INSTANCE_CUSTOM.y;
	life = vec2(age, INSTANCE_CUSTOM.w);
	vec3 at = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	at *= 1.0 - 0.22 / max(length(at), 1.0); // no bump of the ground hides it
	POSITION = age < 0.0 || age > 1.0 ? vec4(0.0, 0.0, -2.0, 1.0) : PROJECTION_MATRIX * vec4(at, 1.0);
}

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	// A sole and a heel, with a gap between them, and a light rim where the ground was pushed up.
	float sole = length((p - vec2(0.0, -0.28)) / vec2(0.62, 0.62)), heel = length((p - vec2(0.0, 0.66)) / vec2(0.50, 0.28)), form = min(sole, heel);
	float tread = 0.78 + 0.22 * step(0.45, fract(p.y * 4.5));
	float inside_ = smoothstep(1.0, 0.78, form) * tread, rim = smoothstep(1.35, 1.05, form) * smoothstep(0.85, 1.05, form) * max(0.0, p.x);
	float left = (1.0 - life.x) * life.y;
	ALBEDO = shining(mix(COLOR.rgb * 0.36, COLOR.rgb * 1.35, clamp(rim * 1.4 - inside_, 0.0, 1.0)) * (1.0 - 0.8 * night.x));
	ALPHA = max(inside_ * 0.62, rim * 0.40) * left;
}
