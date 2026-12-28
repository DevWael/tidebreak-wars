shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_back, shadows_disabled, fog_disabled;
#include "res://night.gdshaderinc"

// Wet air that turns to mist for a moment behind the front of a great blast: a thin round shell, seen best at its rim.
uniform float strength;
uniform float thick = 3.0;   // how fast it gets clear towards its middle
varying float up;

void vertex() { up = VERTEX.y; }

void fragment() {
	float rim = 1.0 - abs(dot(normalize(NORMAL), normalize(VIEW)));
	float veil = (pow(rim, thick) * smoothstep(1.0, 0.93, rim) * 1.5 + 0.05) * strength;
	// It stands on the ground and is thinnest at the top.
	veil *= smoothstep(-0.02, 0.10, up) * (1.0 - 0.45 * smoothstep(0.5, 1.0, up));
	veil = clamp(veil, 0.0, 0.85);
	ALBEDO = mix(dusked(vec3(0.86, 0.90, 0.94)), vec3(1.25, 1.05, 0.80), 0.35) * veil;
	ALPHA = veil * 0.8;
}
