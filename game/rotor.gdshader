shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, unshaded, shadows_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"

// What one sees of blades that turn too fast to see: a grey breath, darker where the blades just were, and a thin ring at their tips. See Dressing.cs.
// COLOR: the paint of the tips. COLOR.a: how fast it turns, 0 to 1. INSTANCE_CUSTOM: where it is in its turn, how many blades, 1 for a propeller in front, a number of its own.
varying vec2 at;
varying flat vec4 told;
varying flat vec4 tips;
varying flat float mist;

void vertex() {
	at = VERTEX.xz;
	told = INSTANCE_CUSTOM;
	tips = COLOR;
	mist = mist_worn(MODEL_MATRIX[3].xyz);
}

void fragment() {
	float far = length(at);
	if (far > 1.0) discard;
	float round_ = atan(at.y, at.x), soft = 0.02 + fwidth(far);
	// The picture keeps each blade for a moment: it drags a tail.
	float tail = fract((round_ * told.y - told.x) / TAU);
	float blade = pow(tail, 2.6) * smoothstep(0.08, 0.30, far), edge = smoothstep(1.0, 1.0 - soft, far);
	float ring = smoothstep(0.93 - soft, 0.95, far) * edge;
	// The light of the sky runs over the disc on one side.
	float shine = pow(max(0.0, cos(round_ - 0.9)), 6.0) + 0.6 * pow(max(0.0, cos(round_ - 0.9 + PI)), 8.0);
	float body = (0.13 + 0.42 * blade + 0.10 * shine) * edge * smoothstep(0.04, 0.16, far);
	float day = 1.0 - 0.75 * night.x;
	vec3 colour = mix(vec3(0.030, 0.033, 0.038), vec3(0.62, 0.68, 0.74), clamp(shine * 0.75, 0.0, 1.0)) * day;
	float ends = ring * (0.07 + 0.42 * tail * tail);
	float all = clamp(body + ends, 0.0, 0.8);
	ALBEDO = mix(mix(colour, tips.rgb * mix(1.0, 0.45, night.x), ends / max(all, 0.001)), mist_colour.rgb, mist);
	ALPHA = all * tips.a;
}
