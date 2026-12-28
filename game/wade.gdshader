shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_disabled, shadows_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"

// The water around somebody who wades, one flat piece for each: rings that run outwards while he stands, a bow wave and two arms when he drives. See SeaLife.cs.
// INSTANCE_CUSTOM: speed 0 to 1, half his width, half his length, and a number of his own. COLOR.r: how deep he stands, 0 to 1.
uniform sampler2D foam_map : filter_linear_mipmap, repeat_enable;
varying vec2 at;
varying vec2 on_map;
varying flat vec4 who;
varying flat float deep;
varying flat float sight;

void vertex() {
	who = INSTANCE_CUSTOM;
	deep = COLOR.r;
	at = VERTEX.xz * vec2(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[2].xyz));
	at.y -= 0.35 * who.x * (length(MODEL_MATRIX[2].xyz) * 0.5 - who.z);
	on_map = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
	sight = fog_of(MODEL_MATRIX[3].xyz).y;
}

float hump(float x, float wide) { x /= wide; return exp(-x * x); }

void fragment() {
	float bubbles = texture(foam_map, on_map / 6.5).r, go = who.x, wide = who.y, half_long = who.z, own = who.w * 40.0;
	// How far this point is from the outline of the body.
	vec2 off = max(abs(at) - vec2(wide, half_long) * 0.8, 0.0);
	float far = length(off), reach = 2.2 + wide * 1.4;
	float beat = far * 2.4 - TIME * 2.6 + own, ring = pow(0.5 + 0.5 * sin(beat), 5.0) * smoothstep(reach, 0.1, far) * mix(0.55, 0.30, go);
	float collar = smoothstep(0.55, 0.0, far) * (0.35 + 0.5 * go);
	float behind = half_long - at.y, arm = hump(abs(at.x) - wide * 0.8 - 0.42 * max(behind, 0.0), 0.28 + 0.05 * behind) * smoothstep(-0.6, 0.4, behind) * smoothstep(half_long * 2.0 + 7.0 * go, half_long, behind);
	float bow = hump(at.y - half_long - 0.35, 0.55) * smoothstep(wide * 1.25, wide * 0.7, abs(at.x));
	float near = clamp(collar + ring + go * (1.1 * arm + 1.2 * bow), 0.0, 1.0) * (0.45 + 0.55 * deep);
	float foam = smoothstep(1.0 - near, 1.45 - near, 0.25 + 0.75 * bubbles) * smoothstep(0.0, 0.2, near);
	foam = max(foam, 0.42 * ring * (0.4 + 0.6 * deep));
	ALBEDO = vec3(0.80, 0.86, 0.86);
	ALPHA = foam * 0.85 * smoothstep(0.35, 0.8, sight);
	ROUGHNESS = 0.8;
	if (night.x > 0.0) EMISSION = ALBEDO * lamps(on_map) * 0.5 + vec3(0.02, 0.05, 0.06) * night.x;
}
