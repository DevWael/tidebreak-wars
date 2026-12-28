shader_type spatial;
render_mode cull_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"

// Rocks, wrecks, trees and buildings. The same two textures as the units.
uniform sampler2D colour_map : source_color, filter_linear_mipmap_anisotropic; // A: glow
uniform sampler2D detail_map : filter_linear_mipmap_anisotropic;               // normal, normal, roughness, metal
uniform float sway;        // how far a tree top moves in the wind, in m
uniform vec3 tint = vec3(1.0);
global uniform float snow_cover;
global uniform mat4 treads; // the last four steps of a giant: x, z, how strong, how wide
uniform float glow = 2.2;
uniform float windows;     // 1: people live here, and at night there is light behind the glass
varying float shade;
varying flat float sight;
varying float mist;

void vertex() {
	shade = COLOR.r;
	// It rises out of the clouds when somebody first sees its place, a little too far and back again.
	vec2 fog = fog_of(MODEL_MATRIX[3].xyz);
	float grown = smoothstep(0.30, 0.65, fog.x);
	VERTEX *= grown + 0.22 * sin(PI * grown) * grown;
	sight = fog.y;
	mist = mist_colour.a > 0.0 ? mist_over(MODEL_MATRIX[3].xz, MODEL_MATRIX[3].y, 0.42) * mix(0.85, 0.30, smoothstep(0.0, 9.0, VERTEX.y * length(MODEL_MATRIX[1].xyz))) : 0.0;
	if (sway > 0.0) {
		vec3 root = MODEL_MATRIX[3].xyz;
		float bend = sway * smoothstep(0.5, 7.0, VERTEX.y);
		VERTEX.x += bend * (sin(TIME * 1.3 + root.x * 0.13 + root.z * 0.07) + 0.4 * sin(TIME * 3.1 + root.z * 0.5 + VERTEX.y));
		VERTEX.z += bend * 0.6 * cos(TIME * 1.1 + root.z * 0.11);
		for (int n = 0; n < 4; n++) {
			// The ground jumps where a giant sets down its foot: trees lean away and swing back.
			vec2 away = root.xz - treads[n].xy;
			float near = treads[n].z * smoothstep(treads[n].w, 3.0, length(away));
			if (near > 0.001) VERTEX += transpose(mat3(MODEL_MATRIX)) * vec3(normalize(away + 0.01), 0.0).xzy / length(MODEL_MATRIX[1].xyz) * near * smoothstep(0.3, 7.0, VERTEX.y) * 3.0 * cos((1.0 - treads[n].z) * 13.0);
		}
		if (weather.w > 0.0) {
			// The wind presses the tree over, and gusts run through the wood.
			float gust = 0.6 + 0.4 * sin(TIME * 2.3 - dot(root.xz, mist_front.xy) * 0.09), shiver = sin(TIME * 11.0 + root.x + VERTEX.y * 2.0);
			vec3 push = transpose(mat3(MODEL_MATRIX)) * vec3(mist_front.x, 0.0, mist_front.y) / length(MODEL_MATRIX[1].xyz);
			VERTEX += push * bend * weather.w * (2.6 * gust + 0.25 * shiver);
		}
	}
}

void fragment() {
	vec4 colour = texture(colour_map, UV), detail = texture(detail_map, UV);
	vec3 skin = colour.rgb * tint * shade;
	// Snow lies on whatever looks up.
	if (snow_cover > 0.0) skin = mix(skin, vec3(0.74, 0.79, 0.84), snow_cover * smoothstep(0.15, 0.75, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y));
	if (weather.x + weather.z > 0.0) skin = mix(skin * (1.0 - 0.28 * weather.x), DUST, 0.45 * weather.z * smoothstep(0.15, 0.75, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y));
	ALBEDO = remembered(skin, sight) * (1.0 - mist);
	NORMAL_MAP = vec3(detail.rg, 1.0);
	ROUGHNESS = clamp(detail.b, 0.3, 1.0);
	METALLIC = detail.a * 0.7;
	EMISSION = colour.rgb * colour.a * glow * mix(0.3, 1.0, sight) * (1.0 - 0.5 * mist) + mist_colour.rgb * mist * mix(0.62, 1.0, sight);
	if (night.x > 0.0) {
		vec3 at = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
		EMISSION += skin * lamps(at.xz) * mix(0.12, 0.85, sight);
		EMISSION += colour.rgb * colour.a * glow * night.x;
		if (windows > 0.0) {
			// Glass is what is grey and not warm like plaster, brick and wood on a wall.
			float side = 1.0 - smoothstep(0.25, 0.5, abs((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y)), bright = dot(colour.rgb, vec3(0.3, 0.6, 0.1)), glass = smoothstep(0.78, 0.88, colour.b / max(colour.r, 0.004)) * smoothstep(0.26, 0.17, bright) * smoothstep(0.012, 0.022, bright);
			EMISSION += vec3(1.0, 0.50, 0.16) * 1.5 * glass * side * night.x * step(0.38, night_luck(floor(at.xz / 2.6) + floor(at.y / 2.8))) * mix(0.45, 1.0, sight);
		}
	}
}
