shader_type spatial;
render_mode cull_disabled, shadows_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"

// A flag in the wind. It always blows to the right of the player at the screen, so everybody sees its front: no script or
// emblem is ever mirrored. Flags.cs turns it.
uniform sampler2D flag_map : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform float phase;
instance uniform float pace = 0.0; // of a ship: -1 hangs down, 0 as on a building, 1 stands stiff in the wind of its speed
varying float fold;
varying flat float sight;

void vertex() {
	sight = fog_of(MODEL_MATRIX[3].xyz).y;
	float along = UV.x, wave = TIME * 5.0 + phase - along * 7.5;
	// It is tied to the pole, so it moves more towards its end.
	VERTEX.z += sin(wave) * 0.42 * along + sin(wave * 0.61 + UV.y * 1.7) * 0.20 * along;
	VERTEX.y += sin(wave * 0.8) * 0.10 * along - 0.35 * along * along;
	// A storm pulls it straight, and its end beats.
	VERTEX.y += weather.w * 0.30 * along * along;
	VERTEX.z += weather.w * 0.22 * along * sin(TIME * 17.0 - along * 11.0 + UV.y * 2.0);
	VERTEX.y += pace * mix(0.45, 0.28, step(0.0, pace)) * along * along;
	VERTEX.z = VERTEX.z * (1.0 - 0.45 * abs(pace)) + max(pace, 0.0) * 0.15 * along * sin(TIME * 15.0 - along * 10.0 + UV.y * 2.0);
	fold = cos(wave) * along;
}

void fragment() {
	vec3 colour = texture(flag_map, UV).rgb;
	colour *= 0.86 + 0.20 * fold;
	ALBEDO = remembered(colour, max(sight, 0.25)) * 0.85;
	EMISSION = ALBEDO * (0.12 + 0.38 * night.x);
	ROUGHNESS = 0.9;
	SPECULAR = 0.1;
	if (!FRONT_FACING) NORMAL = -NORMAL;
}
