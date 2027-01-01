shader_type spatial;
render_mode blend_add, depth_draw_never, cull_disabled, unshaded, shadows_disabled, fog_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"

// Small lamps on aircraft, ships and masts: they look at the camera. See Dressing.cs.
// By day a lamp is a glint on its place. As large as at night it would be a ball that floats in the air.
// COLOR: the light. INSTANCE_CUSTOM: 0 burns, 1 blinks slowly, 2 flashes twice; a number of its own.
varying vec2 at;
varying flat float strong;

void vertex() {
	float size = length(MODEL_MATRIX[0].xyz), beat = fract(TIME * (INSTANCE_CUSTOM.x > 1.5 ? 0.80 : 0.55) + INSTANCE_CUSTOM.y);
	strong = INSTANCE_CUSTOM.x < 0.5 ? 1.0 : INSTANCE_CUSTOM.x < 1.5 ? smoothstep(0.0, 0.10, beat) * smoothstep(0.55, 0.30, beat) : step(beat, 0.05) + step(0.14, beat) * step(beat, 0.19);
	strong *= mix(0.40, 1.5, night.x) * (1.0 - mist_worn(MODEL_MATRIX[3].xyz)) * fog_of(MODEL_MATRIX[3].xyz).y;
	at = VERTEX.xy;
	float far = distance(CAMERA_POSITION_WORLD, MODEL_MATRIX[3].xyz);
	vec3 middle = (VIEW_MATRIX * vec4(MODEL_MATRIX[3].xyz, 1.0)).xyz;
	middle *= 1.0 - 0.35 / max(1.0, length(middle)); // out of the skin that carries it
	POSITION = strong > 0.01 ? PROJECTION_MATRIX * vec4(middle + vec3(VERTEX.xy, 0.0) * size * mix(0.45, 1.5, night.x) * (1.0 + far / 220.0), 1.0) : vec4(2.0, 2.0, 2.0, 1.0);
}

void fragment() {
	float far = length(at);
	float core = smoothstep(0.30, 0.10, far), glow = pow(max(0.0, 1.0 - far), 3.0);
	ALBEDO = (COLOR.rgb * glow * 0.8 + mix(COLOR.rgb, vec3(1.0), 0.6) * core) * strong;
}
