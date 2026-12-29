shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
#include "res://fog.gdshaderinc"
#include "res://night.gdshaderinc"

// The plan that friends draw: chalk on sand and on the sea. See ChalkLines.cs. Each stroke is a ribbon that is as wide on the screen from far as from near.
// VERTEX: the middle of the line. NORMAL: to its side. UV: m along the line, and from -1 to 1 across. UV2: the whole length in m, a number of its own.
// CUSTOM0: for the two strokes of an arrowhead their way from the tip and how far along; w is 0 for a line, 1 for a stroke of the head, 2 for the shading inside a ring.
uniform sampler2D shape_map : filter_linear, repeat_disable; // height of the ground, see Terrain
uniform vec4 world;
uniform float level;     // of the sea, in m
uniform float wide;      // half of a stroke, in m
uniform vec3 colour : source_color;
uniform float there;     // how much of it is seen
uniform float fill;      // how much of a waiting arrow is full; 1 for everything else
uniform float grown;     // how far it has been drawn, from 0 to 1: a drawing of a friend that is there at once draws itself
uniform float beat;      // it is time: from 0 to 1 a light runs along the arrow, and the water draws back to both sides of it
uniform float waits;     // 1: hollow where it is not full
varying vec2 at;
varying vec2 on;
varying flat float whole;
varying flat float seed;
varying flat float kind;

void vertex() {
	kind = CUSTOM0.w;
	at = UV;
	whole = max(UV2.x, 0.1);
	seed = UV2.y;
	vec3 place = VERTEX;
	if (kind > 1.5) {
		at.y = UV.y * 0.5 + 0.5;
		place.xz += NORMAL.xz * at.y * wide * 5.5;
	} else {
		if (kind > 0.5) {
			place.xz += CUSTOM0.xy * CUSTOM0.z * wide * 6.0;
			at.x = CUSTOM0.z * wide * 6.0;
			whole = wide * 6.0;
		}
		float room = beat > 0.0 ? 5.0 : 1.35;
		place.xz += NORMAL.xz * UV.y * wide * room;
		at.y *= room;
	}
	place.y = max(textureLod(shape_map, (place.xz - world.xy) / world.zw, 0.0).r, level) + 0.22;
	on = place.xz;
	VERTEX = place;
	// A little nearer to the eye, so that small bumps of the ground do not cut it.
	vec4 eye = VIEW_MATRIX * vec4(place, 1.0);
	POSITION = PROJECTION_MATRIX * vec4(eye.xyz * (1.0 - 0.45 / length(eye.xyz)), 1.0);
}

// How rough the ground is under the stick: 0.5 on average at every distance, so that a stroke is as full from far as from near.
float rough(vec2 place) {
	return clamp(0.5 + 2.6 * (texture(paper_map, place).g - textureLod(paper_map, place, 9.0).g), 0.0, 1.0);
}

void fragment() {
	float size = max(wide, 0.8);
	vec2 slow = texture(paper_map, vec2(at.x / (size * 95.0) + seed, seed * 7.0)).rg - 0.5;
	float soft = texture(paper_map, on / (size * 17.0) + seed).r - 0.5;
	float grit = rough(on.yx / (size * 6.5)), fine = rough(on / (size * 2.4) + seed);
	// The stick leaves streaks along its way.
	float streak = rough(vec2(at.x / (size * 60.0) + seed, at.y * 0.16 + seed * 3.0));
	float grain = 0.36 * grit + 0.26 * fine + 0.38 * streak;
	float full = kind > 0.5 && kind < 1.5 ? step(0.985, fill) : smoothstep(fill + 0.004, fill - 0.004, at.x / whole);
	float cover, dust = 0.0;
	if (kind > 1.5) {
		// Shading: short strokes that lean, and get weaker towards the inside.
		float lean = fract((at.x + at.y * size * 5.5) / (size * 4.4));
		float line = smoothstep(0.0, 0.10, lean) * smoothstep(0.42, 0.28, lean + 0.3 * soft);
		cover = line * smoothstep(1.0, 0.1, at.y + 0.8 * soft) * smoothstep(0.40, 0.60, grain) * 0.75;
	} else {
		// A hand does not press evenly and never draws quite straight. The ends are round.
		float side = at.y + 0.9 * slow.x, end = min(at.x, whole - at.x) / size;
		float off = length(vec2(side, max(0.0, 0.9 - end))) / (0.92 + 0.7 * slow.y) + 0.34 * soft;
		float press = 1.0 - smoothstep(0.50, 1.0, off + 0.42 * (fine - 0.5));
		float body = smoothstep(0.62, 0.84, press * 0.58 + grain * 0.64);
		float rail = smoothstep(0.52, 0.68, grain + 0.45 * (smoothstep(0.38, 0.62, off) - smoothstep(0.78, 1.0, off)) - 0.12);
		rail *= smoothstep(0.30, 0.55, off) * smoothstep(1.05, 0.85, off);
		cover = mix(max(rail * 0.9, body * 0.16), body, mix(1.0, full, waits));
		cover *= step(abs(at.y), 1.35);
		// Powder beside the stroke, and a dark rim: so light chalk stands out on light sand.
		dust = smoothstep(1.30, 0.70, off) * mix(0.30, 0.42, full) * step(abs(at.y), 1.35);
	}
	float drawn = smoothstep(grown + 0.002, grown - 0.004, kind > 0.5 && kind < 1.5 ? 0.995 : at.x / whole);
	vec3 chalk = mix(colour, vec3(1.0), 0.04 + 0.26 * fine * fine) * (0.78 + 0.40 * grit);
	float light = 0.0, water = 0.0;
	if (beat > 0.0 && kind < 1.5) {
		float behind = beat * 1.7 - (kind > 0.5 ? 1.0 : at.x / whole), away = abs(at.y);
		light = smoothstep(0.0, 0.04, behind) * exp(-behind * 3.2) * smoothstep(1.0, 0.85, beat);
		float foam = smoothstep(0.7, 0.0, abs(away - 1.0 - behind * 7.0 - 0.8 * soft)) * smoothstep(0.35, 0.65, grain + 0.1);
		water = light * (foam * 0.8 + exp(-away * 1.1) * 0.55);
		if (kind > 0.5) water *= smoothstep(1.0, 0.7, at.x / whole);
	}
	chalk = mix(chalk, vec3(1.0), light * 0.7);
	chalk *= mix(1.0, 0.62, night.x);
	float under = dust * (1.0 - cover);
	ALBEDO = mix(vec3(0.012, 0.020, 0.026), chalk, cover / max(cover + under, 0.001));
	float alpha = clamp(cover * 0.95 + under, 0.0, 1.0), full_alpha = water + alpha * (1.0 - water);
	ALBEDO = mix(ALBEDO, vec3(0.90, 0.97, 1.0) * mix(1.0, 0.75, night.x), water / max(full_alpha, 0.001));
	ALPHA = clamp(full_alpha * there * drawn, 0.0, 1.0);
}
