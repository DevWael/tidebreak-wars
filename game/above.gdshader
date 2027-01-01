shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
#include "res://night.gdshaderinc"
#include "res://cloud_shade.gdshaderinc"

// By what one knows a soldier from the usual height: one broad sign for each kind, flat above him or as light on the ground. UnitModels.Above.cs says where; from near there is none.
// UV: x to his left, y ahead. COLOR: his side. INSTANCE_CUSTOM: which sign, how much of it is there, the clock in s, a number of his own from 0 to 1.
varying flat vec4 told;
varying flat float shade;

void vertex() {
	told = INSTANCE_CUSTOM;
	shade = mix(1.0, cloud_shadow(MODEL_MATRIX[3].xz), 0.5);
	vec3 at = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	if (told.x < 3.5) at *= 1.0 - 1.1 / max(length(at), 1.0); // what lies on the ground is hidden by no bump of it
	POSITION = PROJECTION_MATRIX * vec4(at, 1.0);
}

float inside(float far, float soft) { return smoothstep(soft, -soft, far); } // far: below 0 inside
float line(vec2 p, vec2 a, vec2 b) { vec2 l = b - a; return length(p - a - l * clamp(dot(p - a, l) / dot(l, l), 0.0, 1.0)); }

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p), a = atan(p.x, p.y), clock = told.z, soft = clamp(fwidth(p.x) * 0.8, 0.01, 0.2), covers = 0.0;
	vec3 side = COLOR.rgb, colour = side;
	const vec3 pale = vec3(0.86, 0.84, 0.78), dark = vec3(0.03, 0.03, 0.04);
	bool light = told.x < 3.5;
	if (told.x < 1.5) { // 1, the Illusionist: three lights of a stage wander over the ground
		vec3 sum = vec3(0.0);
		for (int n = 0; n < 3; n++) {
			float turn = clock * 0.55 + float(n) * 2.094 + told.w * 6.0;
			float spot = smoothstep(0.54, 0.0, length(p - 0.46 * vec2(sin(turn), cos(turn))));
			sum += spot * (n == 0 ? vec3(0.05, 0.75, 1.0) : n == 1 ? vec3(1.0, 0.10, 0.75) : vec3(1.0, 0.72, 0.08));
			covers = max(covers, spot);
		}
		colour = sum;
		covers *= 0.85;
	} else if (told.x < 2.5) { // 2, the Hacker: a beam looks around
		float behind = fract((a / 6.2832) + clock * 0.30 + told.w);
		covers = inside(r - 0.96, soft) * max(0.75 * pow(1.0 - behind, 3.0) * smoothstep(0.0, 0.5, r), 0.28 * inside(abs(r - 0.92) - 0.035, soft));
		colour = vec3(0.10, 0.95, 0.62);
	} else if (told.x < 3.5) { // 3, the Codebreaker: waves of a wireless run out
		for (int n = 0; n < 2; n++) {
			float runs = fract(clock * 0.45 + float(n) * 0.5 + told.w);
			covers = max(covers, inside(abs(r - runs * 0.94) - 0.055, soft) * (1.0 - runs * runs));
		}
		covers *= 0.9;
		colour = vec3(1.0, 0.62, 0.10);
	} else if (told.x < 4.5) { // 4, the Mesmer: a spiral
		covers = inside(r - 0.97, soft);
		colour = mix(vec3(0.62, 0.02, 0.05), pale, smoothstep(0.42, 0.58, abs(fract(a / 6.2832 + r * 1.5 - clock * 0.35) * 2.0 - 1.0)));
		colour = mix(colour, side, inside(0.84 - r, soft));
	} else if (told.x < 5.5) { // 5, a falcon
		float span = abs(p.x), beat = 0.90 + 0.10 * sin(clock * 5.0);
		float wing = abs(p.y - 0.10 - 0.30 * sin(min(span / beat, 1.0) * 2.9)) - 0.15 * (1.0 - pow(span / beat, 2.5));
		float whole = min(span > beat ? 1.0 : wing, line(p, vec2(0.0, 0.36), vec2(0.0, -0.44)) - 0.10);
		covers = inside(whole - 0.07, soft);
		colour = mix(dark, span > 0.52 ? side : vec3(0.92, 0.88, 0.80), inside(whole, soft));
	} else if (told.x < 6.5) { // 6, the Longshot: a cloak of leaves with a broad mark of his side on it
		float leaf = r - 0.70 - 0.24 * abs(sin(a * 3.5 + 0.6));
		covers = inside(leaf, soft);
		colour = mix(vec3(0.20, 0.34, 0.07), vec3(0.42, 0.58, 0.15), smoothstep(0.9, 0.3, r + 0.3 * sin(a * 7.0)));
		colour = mix(colour, pale, inside(r - 0.48, soft));
		colour = mix(colour, side, inside(r - 0.42, soft));
	} else if (told.x < 7.5) { // 7, the Summit Guard: a long roll across his pack
		float roll_ = line(p, vec2(-0.72, 0.0), vec2(0.72, 0.0)) - 0.25;
		covers = inside(roll_, soft);
		colour = mix(side, pale, inside(0.66 - abs(p.x), soft));
		colour = mix(colour, vec3(0.95, 0.42, 0.04), inside(abs(p.x) - 0.11, soft));
		colour *= 0.72 + 0.38 * smoothstep(-0.25, 0.2, p.y);
	} else if (told.x < 8.5) { // 8, the Blade Dancer: a cape that is spread behind him
		float spread = max(r - 0.95 + 0.05 * sin(a * 12.0), p.y - 0.25 + 0.30 * abs(p.x));
		covers = inside(spread, soft);
		colour = mix(pale, side * (0.85 + 0.25 * sin(a * 12.0)), inside(spread + 0.15, soft));
	} else if (told.x < 9.5) { // 9, Conscripts: a star on a round helmet
		covers = inside(r - 0.95, soft);
		float fifth = abs(mod(a + 0.6283, 1.2566) - 0.6283);
		colour = mix(side, vec3(1.0, 0.80, 0.25), inside(r * (cos(fifth) + 1.38 * sin(fifth)) - 0.66, soft));
	} else { // 10, the Fledgling: wings of gold
		float span = abs(p.x), wing = abs(p.y - 0.12 + 0.62 * span * span) - 0.22 * (1.05 - span);
		float tail = line(p, vec2(0.0, 0.34), vec2(0.0, -0.55)) - 0.08 - 0.14 * smoothstep(-0.15, -0.6, p.y);
		float whole = min(span > 1.0 ? 1.0 : wing, tail);
		covers = inside(whole - 0.06, soft);
		colour = mix(dark, mix(vec3(1.0, 0.66, 0.10), side, inside(tail, soft)), inside(whole, soft));
	}
	// Light on the ground is stronger at night, cloth and paint are darker then.
	ALBEDO = light ? colour * mix(1.0, 0.55, night.x) : colour * shade * mix(0.95, 0.42, night.x);
	ALPHA = covers * told.y;
}
