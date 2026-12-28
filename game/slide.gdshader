shader_type spatial;
render_mode cull_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://cloud_shade.gdshaderinc"

// The side of a mountain that has fallen: blocks of rock with snow and earth between them. They come down as a river of stones,
// push into each other and lie. Points and colours as in lava.gdshader; the ground below is LavaModel.cs too.
uniform float now;
uniform float begins;
uniform float ends;
uniform float thickens;
uniform float level;
varying vec3 place;
varying flat float under_cloud;
varying float since;

float luck(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
vec2 luck2(vec2 p) { return fract(sin(vec2(dot(p, vec2(127.1, 311.7)), dot(p, vec2(269.5, 183.3)))) * 43758.5453); }

void vertex() {
	since = now - begins - UV2.x;
	float old = COLOR.r * 80.0 - 20.0, risen = since <= 0.0 ? 0.0 : smoothstep(-0.6, thickens, since);
	VERTEX.y = since < 0.0 ? old - 1.2 : mix(old - 0.3, VERTEX.y, risen);
	// The front rolls in higher than what it leaves.
	VERTEX.y += since < 0.0 ? 0.0 : 3.2 * UV2.y * exp(-since / 0.9) * smoothstep(0.0, 0.25, since);
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	under_cloud = cloud_shadow(place.xz);
}

// Blocks: x how far to the gap beside it, y and z how it leans, w a number for it.
vec4 blocks(vec2 at) {
	vec2 cell = floor(at), part = fract(at), found = vec2(0.0);
	float least = 8.0, second = 8.0;
	for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
		vec2 g = vec2(float(x), float(y)), o = g + 0.1 + 0.8 * luck2(cell + g) - part;
		float far = max(abs(o.x * 0.9 + o.y * 0.35), abs(o.y * 0.95 - o.x * 0.3)) + 0.25 * length(o);
		if (far < least) { second = least; least = far; found = cell + g; } else if (far < second) second = far;
	}
	return vec4(second - least, luck2(found + 3.7) - 0.5, luck(found));
}

void fragment() {
	vec2 fog = fog_at(place.xz);
	if (since < 0.0 || fog.x < 0.5) discard;
	vec2 at = place.xz - UV * 30.0 * (1.0 - exp(-since / 1.3)); // it comes in and stops
	float lump = texture(paper_map, at / 19.0).r, broad = texture(paper_map, at / 53.0).r, grain = texture(paper_map, at / 2.3).r;
	vec4 large = blocks(at / 5.2 + lump), middle = blocks(at / 2.3 + 7.0), small = blocks(at / 1.05 + 19.0);
	float has_large = step(0.62, large.w), has_middle = step(0.40, middle.w);
	vec4 one = mix(mix(small, middle, has_middle), large, has_large);
	float gap = smoothstep(0.02, 0.22, one.x), tone = luck(vec2(one.w, 2.3));
	vec3 stone = mix(vec3(0.085, 0.078, 0.074), vec3(0.235, 0.218, 0.205), tone);
	stone = mix(stone, vec3(0.20, 0.135, 0.095), 0.55 * smoothstep(0.62, 0.86, luck(vec2(one.w, 5.1))));       // rust on some
	stone *= 0.72 + 0.56 * grain;
	vec3 earth = mix(vec3(0.050, 0.041, 0.034), vec3(0.095, 0.080, 0.066), grain);
	vec3 colour = mix(earth, stone, gap);
	// Snow that came down with it, more of it at the sides and high up.
	float snow = smoothstep(0.50, 0.66, broad * 0.6 + lump * 0.4 + 0.10 * (one.w - 0.5) + 0.05 - 0.10 * UV2.y + 0.05 * smoothstep(8.0, 16.0, place.y)) * smoothstep(0.25, 0.7, gap * (0.6 + 0.6 * grain) + 0.2);
	colour = mix(colour, vec3(0.62, 0.66, 0.70), 0.86 * snow);
	float wet = smoothstep(level + 1.6, level + 0.1, place.y);
	colour *= mix(1.0, 0.45, wet);
	vec2 tilt = one.yz * mix(1.5, 2.2, has_large) * gap * (1.0 - 0.5 * snow) + (vec2(grain, texture(paper_map, at.yx / 2.9).r) - 0.5) * 0.7;
	NORMAL = normalize(NORMAL - (VIEW_MATRIX * vec4(tilt.x, 0.0, tilt.y, 0.0)).xyz);
	ALBEDO = remembered(colour * under_cloud, fog.y);
	ROUGHNESS = mix(0.93, 0.45, wet);
	SPECULAR = 0.25;
	AO = mix(0.35, 1.0, gap);
	AO_LIGHT_AFFECT = 0.6;
}
