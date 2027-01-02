#include "res://fog.gdshaderinc"

// An area that lies on the land and on the sea: where a strike will hit, how far its shock has run, and fallout. It is
// round, or everything within some distance of a line.
// Everybody may see it. Over ground that the player has not explored it lies flat, so that it does not betray the hills.
uniform sampler2D shape_map : filter_linear, repeat_disable; // height of the ground, see Terrain
uniform vec4 world;
uniform float level;    // of the sea, in m
uniform int mode;       // 0 the target area, 1 fallout, 2 the shock, 3 a power of a commander at work
uniform vec3 colour : source_color;
uniform vec3 middle;    // or where the line begins
uniform vec3 ending;    // where the line ends
uniform int shape;      // 0 round, 1 a line, 2 a way that something takes
uniform vec2 top = vec2(1000.0); // at the beginning and at the end: ground that stands higher is safe
uniform float inner;
uniform float outer;
uniform float strength;
uniform float turn;     // how far the marks have turned
uniform float washed;   // fallout: the sea has been up to here
uniform sampler2D sign_map : filter_linear_mipmap, repeat_disable; // a target area: the sign of its weapon, white on nothing
uniform vec4 sign_lies = vec4(0.0);  // where it lies in m, half its size, and how far the view is turned. Half its size is 0 without one
uniform float time_left = -1.0;      // from 1 to 0: what is left until the first hit. Below 0 nothing is shown
varying vec3 place;
varying float ground;

// A target area lies over the ground like a cloth that is pulled tight, so that its lines do not break on a ledge.
float ground_near(vec2 at) {
	float sum = 0.0;
	for (int n = 0; n < 12; n++) { float a = float(n) * TAU / 6.0 + float(n / 6) * 0.5, r = n < 6 ? 5.0 : 11.0; sum += textureLod(shape_map, (at + vec2(cos(a), sin(a)) * r - world.xy) / world.zw, 0.0).r; }
	return sum / 12.0;
}

float ground_at(vec2 at) { return textureLod(shape_map, (at - world.xy) / world.zw, 0.0).r; }

// How high the area lies at a place.
float lies_at(vec2 at, float ground_there) {
	float known = fog_on < 0.5 ? 1.0 : textureLod(fog_map, at / fog_size, 0.0).r;
	if (mode == 0) ground_there = ground_near(at);
	return mix(1.0, max(ground_there, level), smoothstep(0.35, 0.65, known)) + 0.45;
}

float ring(float far, float at, float wide) {
	float point = max(fwidth(far), 0.01);
	return 1.0 - smoothstep(wide * 0.5, wide * 0.5 + 1.5 * point, abs(far - at));
}

vec4 look() {
	vec2 way = place.xz - middle.xz, line = ending.xz - middle.xz;
	float size = shape == 0 ? 0.0 : length(line);
	vec2 ahead = size > 0.0 ? line / size : vec2(1.0, 0.0);
	float along = dot(way, ahead), across = dot(way, vec2(-ahead.y, ahead.x)), gone = clamp(along, 0.0, size);
	vec2 off = way - ahead * gone;
	float far = length(off), angle = atan(off.y, off.x) / TAU + 0.5;
	if (far > outer + 2.0) discard;
	if (mode == 0) {
		float edge = ring(far, outer, 0.7) * 0.8;
		// Broad blocks run round the border, and thin lines point at the middle.
		float blocks = (shape == 0 ? 0.0 : 1.0) * step(0.5, fract(floor(outer * 0.65) * angle + sign(across) * gone / 9.0 + turn)) * step(outer - 3.4, far) * step(far, outer - 1.3);
		float heart = 1.8 * ring(far, inner, 0.7) + 0.07 * step(0.70, fract((place.x + place.z) / 6.0 + turn * 0.5)) * step(far, inner);
		float cross_lines = (1.0 - smoothstep(0.25, 0.45, min(abs(way.x), abs(way.y)))) * step(far, inner * 0.22);
		if (shape == 1) { heart = 0.6 * ring(far, inner, 0.6); cross_lines = (1.0 - smoothstep(0.3, 0.55, abs(across))) * step(0.35, fract(gone / 8.0)); }
		if (shape == 2) {
			// Broad arrows run the way that it takes.
			heart = 0.0;
			cross_lines = step(0.0, along) * step(along, size) * step(abs(across), outer * 0.62) * step(fract((along + abs(across) * 0.55) / 26.0 - turn * 0.8), 0.24) * 0.62;
		}
		float fill = 0.03 + 0.05 * smoothstep(outer, inner, far);
		float all = clamp(edge + blocks * 0.8 + heart * 0.55 + cross_lines + fill, 0.0, 1.0) * strength;
		all *= step(far, outer + 0.6);
		float known = fog_on < 0.5 ? 1.0 : textureLod(fog_map, place.xz / fog_size, 0.0).r;
		all *= 1.0 - 0.78 * smoothstep(-0.1, 0.1, ground - mix(top.x, top.y, size > 0.0 ? gone / size : 0.0)) * known;
		// The heart, where nothing is spared, burns redder than the rest, and a dark seam holds the edge on pale sand.
		vec3 paint = shape == 0 ? mix(colour, vec3(1.0, 0.10, 0.04), 0.85 * (1.0 - smoothstep(inner - 0.7, inner - 0.5, far))) : colour;
		if (shape == 0) paint = mix(mix(paint, vec3(1.0, 0.13, 0.05), ring(far, inner, 0.9)), vec3(1.0, 0.95, 0.90), cross_lines);
		float seam = max(ring(far, outer, 2.0), shape == 0 ? 1.4 * ring(far, inner, 3.0) : 0.0) * strength * 0.45;
		vec4 area = vec4(paint * all, max(all * 0.75, seam));
		if (time_left >= 0.0) {
			// A white ring closes until the blow. On a line the light runs from one end to the other.
			float closes = shape == 0 ? ring(far, mix(0.5, outer, time_left), 1.5) : (1.0 - smoothstep(0.5, 1.4, abs(along - size * (1.0 - time_left)))) * step(abs(across), outer) * step(0.0, along) * step(along, size);
			float under = shape == 0 ? ring(far, mix(0.5, outer, time_left), 3.6) : 0.0;
			area = mix(area, vec4(0.0, 0.0, 0.0, 0.55), 0.5 * under);
			area = mix(area, vec4(1.5, 1.25, 1.1, 1.0), 0.92 * closes);
		}
		if (sign_lies.z > 0.0) {
			// The sign of the weapon stands upright for whoever looks at it, with a dark edge, so that it is read on sand and on snow.
			vec2 to = place.xz - sign_lies.xy;
			float c = cos(sign_lies.w), s = sin(sign_lies.w);
			vec2 at = vec2(c * to.x - s * to.y, s * to.x + c * to.y) / sign_lies.z * 0.5 + 0.5;
			if (at.x > -0.1 && at.y > -0.1 && at.x < 1.1 && at.y < 1.1) {
				float white = texture(sign_map, at).a, dark = textureLod(sign_map, at, 3.0).a;
				area = mix(area, vec4(0.10, 0.0, 0.0, 0.85), smoothstep(0.05, 0.45, dark) * 0.85);
				area = mix(area, vec4(1.6, 1.35, 1.2, 1.0), white);
			}
		}
		return area;
	}
	if (mode == 1) {
		vec2 at = place.xz / 90.0;
		float lumps = textureLod(paper_map, at + vec2(TIME * 0.0021, 0.0), 0.0).r, small = textureLod(paper_map, at * 2.7 - vec2(0.0, TIME * 0.0034), 0.0).r;
		float body = smoothstep(0.30, 0.72, 0.55 * lumps + 0.45 * small + 0.22 * (1.0 - far / outer));
		body *= smoothstep(outer, outer * 0.72, far + 9.0 * (small - 0.5));
		float dry = smoothstep(washed - 0.02, washed + 0.12, ground); // where the sea has been, nothing is left
		float rim = (1.0 - smoothstep(0.0, 0.16, abs(ground - washed - 0.08))) * step(washed, ground) * body;
		float breath = 0.82 + 0.18 * sin(TIME * 1.7 + lumps * 9.0);
		// Under it lies burnt earth, and that must stay black: so only its thickest swathes shine, and its edge.
		float swathe = body * smoothstep(0.48, 0.80, 0.5 * lumps + 0.5 * small), all = (swathe * 0.09 + body * 0.018 + ring(far, outer - 0.6, 0.5) * 0.26) * dry * breath * strength;
		return vec4(colour * (all + rim * 0.5 * strength), all * 0.5);
	}
	if (mode == 3) {
		// Only a thin border that turns slowly. What is selected has the strongest ring, and a filled circle would swallow the rings of the units that are selected.
		float edge = ring(far, outer - 0.6, 0.35) * (0.25 + 0.35 * step(0.35, fract(angle * floor(outer * 0.4) + turn * 0.6)));
		float all = clamp(edge * 0.8, 0.0, 1.0) * strength;
		return vec4(colour * all, all * 0.55);
	}
	float behind = far - turn; // the shock is where "turn" says, in m
	float front = exp(-behind * behind / 9.0) + 0.45 * smoothstep(-26.0, 0.0, behind) * step(behind, 0.0);
	float all = front * strength;
	return vec4(colour * all, all * 0.45);
}
