shader_type spatial;
#include "res://fog.gdshaderinc"

// Sea legs, decks and floats: plain grey steel with a band of team colour, darker and green where the sea stands every day.
varying flat vec3 team;
varying flat float sight;
varying vec3 place;

void vertex() {
	team = COLOR.rgb;
	sight = fog_of(MODEL_MATRIX[3].xyz).y;
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	float plate = 0.5 + 0.5 * step(0.06, fract(place.x * 0.31 + place.z * 0.29)) * step(0.05, fract(place.y * 0.9));
	vec3 steel = vec3(0.20, 0.22, 0.24) * (0.75 + 0.25 * plate);
	float wet = smoothstep(3.3, 2.6, place.y);
	steel = mix(steel, vec3(0.055, 0.075, 0.050), wet * 0.8);
	ALBEDO = remembered(steel, max(sight, 0.25));
	ROUGHNESS = mix(0.6, 0.35, wet);
	METALLIC = 0.4;
}
