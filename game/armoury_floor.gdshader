shader_type spatial;
#include "res://night.gdshaderinc"

// The floor of the hall: slabs of concrete, worn by wheels, with water standing in the low places.
varying vec3 at;

float luck(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float cloudy(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(luck(i), luck(i + vec2(1, 0)), f.x), mix(luck(i + vec2(0, 1)), luck(i + vec2(1, 1)), f.x), f.y);
}
float rough_(vec2 p) { return (cloudy(p) + 0.5 * cloudy(p * 2.1 + 7.0) + 0.25 * cloudy(p * 4.3 + 3.0)) / 1.75; }

void vertex() { at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

void fragment() {
	vec2 p = at.xz;
	float away = length(CAMERA_POSITION_WORLD - at), near = smoothstep(260.0, 60.0, away);
	vec2 slab = p / vec2(9.5, 7.0), in_slab = abs(fract(slab) - 0.5) * vec2(9.5, 7.0);
	vec2 edge = vec2(4.75, 3.5) - in_slab;
	float joint = smoothstep(0.10, 0.03, min(edge.x, edge.y)) * near;
	float tone = luck(floor(slab)), dirt = rough_(p * 0.055), fine = rough_(p * 0.9);
	vec3 colour = mix(vec3(0.165, 0.168, 0.170), vec3(0.235, 0.232, 0.222), tone * 0.55 + dirt * 0.45);
	colour *= 0.86 + 0.28 * mix(0.5, fine, near);
	// Wheels have polished two broad ways along the hall.
	float way = smoothstep(4.0, 1.5, abs(p.y - 216.5 + 0.8 * sin(p.x * 0.02)));
	colour *= 1.0 - 0.16 * way * rough_(p * vec2(0.05, 1.4));
	float wet = smoothstep(0.56, 0.68, rough_(p * 0.075 + 11.0) + 0.05 * fine);
	colour = mix(colour, colour * 0.36, wet * 0.85);
	colour *= 1.0 - 0.55 * joint;
	ALBEDO = colour;
	ROUGHNESS = mix(mix(0.62, 0.48, way), 0.06, wet);
	SPECULAR = mix(0.4, 0.6, wet);
	NORMAL = normalize((VIEW_MATRIX * vec4(0.012 * wet * sin(p.x * 1.7 + TIME * 0.8) * near, 1.0, 0.012 * wet * cos(p.y * 1.9 + TIME * 0.7) * near, 0.0)).xyz);
	EMISSION = colour * lamps(p) * 1.15;
}
