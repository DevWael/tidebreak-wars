shader_type spatial;
render_mode cull_disabled;
#include "res://fog.gdshaderinc"

// Rocks, wrecks, trees and buildings. The same two textures as the units.
uniform sampler2D colour_map : source_color, filter_linear_mipmap_anisotropic; // A: glow
uniform sampler2D detail_map : filter_linear_mipmap_anisotropic;               // normal, normal, roughness, metal
uniform float sway;        // how far a tree top moves in the wind, in m
uniform vec3 tint = vec3(1.0);
global uniform float snow_cover;
uniform float glow = 2.2;
varying float shade;
varying flat float sight;

void vertex() {
	shade = COLOR.r;
	// It rises out of the clouds when somebody first sees its place, a little too far and back again.
	vec2 fog = fog_of(MODEL_MATRIX[3].xyz);
	float grown = smoothstep(0.30, 0.65, fog.x);
	VERTEX *= grown + 0.22 * sin(PI * grown) * grown;
	sight = fog.y;
	if (sway > 0.0) {
		vec3 root = MODEL_MATRIX[3].xyz;
		float bend = sway * smoothstep(0.5, 7.0, VERTEX.y);
		VERTEX.x += bend * (sin(TIME * 1.3 + root.x * 0.13 + root.z * 0.07) + 0.4 * sin(TIME * 3.1 + root.z * 0.5 + VERTEX.y));
		VERTEX.z += bend * 0.6 * cos(TIME * 1.1 + root.z * 0.11);
	}
}

void fragment() {
	vec4 colour = texture(colour_map, UV), detail = texture(detail_map, UV);
	vec3 skin = colour.rgb * tint * shade;
	// Snow lies on whatever looks up.
	if (snow_cover > 0.0) skin = mix(skin, vec3(0.74, 0.79, 0.84), snow_cover * smoothstep(0.15, 0.75, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y));
	ALBEDO = remembered(skin, sight);
	NORMAL_MAP = vec3(detail.rg, 1.0);
	ROUGHNESS = clamp(detail.b, 0.3, 1.0);
	METALLIC = detail.a * 0.7;
	EMISSION = colour.rgb * colour.a * glow * mix(0.3, 1.0, sight);
}
