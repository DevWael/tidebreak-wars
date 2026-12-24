#include "res://fog.gdshaderinc"

// A round area that lies on the land and on the sea: where a strike will hit, how far its shock has run, and fallout.
// Everybody may see it. Over ground that the player has not explored it lies flat, so that it does not betray the hills.
uniform sampler2D shape_map : filter_linear, repeat_disable; // height of the ground, see Terrain
uniform vec4 world;
uniform float level;    // of the sea, in m
uniform int mode;       // 0 the target area, 1 fallout, 2 the shock
uniform vec3 colour : source_color;
uniform vec3 middle;
uniform float inner;
uniform float outer;
uniform float strength;
uniform float turn;     // how far the marks have turned
uniform float washed;   // fallout: the sea has been up to here
varying vec3 place;
varying float ground;

float ground_at(vec2 at) { return textureLod(shape_map, (at - world.xy) / world.zw, 0.0).r; }

// How high the area lies at a place.
float lies_at(vec2 at, float ground_there) {
	float known = fog_on < 0.5 ? 1.0 : textureLod(fog_map, at / FOG_SIZE, 0.0).r;
	return mix(1.0, max(ground_there, level), smoothstep(0.35, 0.65, known)) + 0.45;
}

float ring(float far, float at, float wide) {
	float point = max(fwidth(far), 0.01);
	return 1.0 - smoothstep(wide * 0.5, wide * 0.5 + 1.5 * point, abs(far - at));
}

vec4 look() {
	vec2 way = place.xz - middle.xz;
	float far = length(way), angle = atan(way.y, way.x) / TAU + 0.5;
	if (far > outer + 2.0) discard;
	if (mode == 0) {
		float edge = ring(far, outer, 0.9);
		// Broad blocks run round the border, and thin lines point at the middle.
		float blocks = step(0.5, fract(angle * 36.0 + turn)) * step(outer - 3.4, far) * step(far, outer - 1.3);
		float heart = ring(far, inner, 0.7) + 0.55 * step(0.62, fract((place.x + place.z) / 6.0 + turn * 0.5)) * step(far, inner);
		float cross_lines = (1.0 - smoothstep(0.25, 0.45, min(abs(way.x), abs(way.y)))) * step(far, inner * 0.45);
		float fill = 0.10 + 0.16 * smoothstep(outer, inner, far);
		float all = clamp(edge + blocks * 0.8 + heart * 0.55 + cross_lines + fill, 0.0, 1.0) * strength;
		all *= step(far, outer + 0.6);
		return vec4(colour * all, all * 0.75);
	}
	if (mode == 1) {
		vec2 at = place.xz / 90.0;
		float lumps = textureLod(paper_map, at + vec2(TIME * 0.0021, 0.0), 0.0).r, small = textureLod(paper_map, at * 2.7 - vec2(0.0, TIME * 0.0034), 0.0).r;
		float body = smoothstep(0.30, 0.72, 0.55 * lumps + 0.45 * small + 0.22 * (1.0 - far / outer));
		body *= smoothstep(outer, outer * 0.72, far + 9.0 * (small - 0.5));
		float dry = smoothstep(washed - 0.02, washed + 0.12, ground); // where the sea has been, nothing is left
		float rim = (1.0 - smoothstep(0.0, 0.16, abs(ground - washed - 0.08))) * step(washed, ground) * body;
		float breath = 0.82 + 0.18 * sin(TIME * 1.7 + lumps * 9.0);
		float all = (body * 0.62 + ring(far, outer - 0.6, 0.5) * 0.35) * dry * breath * strength;
		return vec4(colour * (all * 0.9 + rim * 0.8), all * 0.72);
	}
	float behind = far - turn; // the shock is where "turn" says, in m
	float front = exp(-behind * behind / 9.0) + 0.45 * smoothstep(-26.0, 0.0, behind) * step(behind, 0.0);
	float all = front * strength;
	return vec4(colour * all, all * 0.45);
}
