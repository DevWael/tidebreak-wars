shader_type spatial;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://cloud_shade.gdshaderinc"

// Cut glass. The light that falls in is followed through the piece itself: its sides are planes, so where a look leaves it is known without a picture.
// Each colour bends a little differently, so edges have the colours of the rainbow. A sheet of light turns inside, brighter at night. See Dressing.cs.
// COLOR: the light inside. INSTANCE_CUSTOM: how strong it is, a number of its own, how much it is burnt.
uniform vec4 sides[14];  // where each side looks, and how far it is from the middle
uniform int count = 5;
uniform vec3 size = vec3(1.0); // of the whole, for the light inside
uniform vec3 drinks = vec3(0.42, 0.13, 0.08); // how much of each colour thick glass keeps for itself
uniform float edge = 1.0; // how wide and bright the line is where two sides meet
uniform float splits = 0.0; // how strongly the light inside comes apart into its colours
uniform vec4 heads[2]; // of a canopy: where the heads of its crew are, and how large
uniform int crew = 0; // 0: a solid piece of glass. Else a thin shell with so many people in it
uniform vec3 stands = vec3(0.0, 1.0, 0.0); // the line around which that light turns

varying vec3 body;
varying vec3 facing;
varying vec3 eye;
varying flat vec4 told;
varying flat vec3 inner;
varying flat mat3 turn;
varying flat float sight;
varying flat float mist;
varying flat float under_cloud;

void vertex() {
	body = VERTEX;
	facing = NORMAL;
	told = INSTANCE_CUSTOM;
	inner = COLOR.rgb;
	turn = mat3(normalize(MODEL_MATRIX[0].xyz), normalize(MODEL_MATRIX[1].xyz), normalize(MODEL_MATRIX[2].xyz));
	eye = (inverse(MODEL_MATRIX) * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz;
	sight = fog_of(MODEL_MATRIX[3].xyz).y;
	mist = mist_worn(MODEL_MATRIX[3].xyz);
	under_cloud = mix(1.0, cloud_shadow(MODEL_MATRIX[3].xz), 0.6);
}

// What one sees in a direction: sky, the light around the sun, land.
vec3 around_(vec3 way) {
	vec3 w = turn * way;
	float up = w.y;
	vec3 sky = mix(vec3(0.62, 0.74, 0.84), vec3(0.16, 0.36, 0.66), smoothstep(0.0, 0.8, up)), land = mix(vec3(0.20, 0.21, 0.13), vec3(0.075, 0.085, 0.055), smoothstep(0.0, -0.7, up));
	vec3 seen = mix(land, sky, smoothstep(-0.06, 0.08, up)) + vec3(2.4, 2.1, 1.6) * pow(max(0.0, dot(w, normalize(vec3(0.45, 0.62, 0.64)))), 28.0);
	return seen * mix(1.0, 0.035, night.x);
}

// The colours of the rainbow, red at 0 and violet at 1.
vec3 rainbow(float at) {
	return vec3(exp(-pow((at - 0.12) * 4.4, 2.0)) + 0.45 * exp(-pow((at - 1.0) * 5.5, 2.0)), exp(-pow((at - 0.42) * 4.6, 2.0)), exp(-pow((at - 0.76) * 4.0, 2.0)));
}

// Where a look that is inside leaves, and through which side.
float leaves(vec3 from, vec3 way, out vec3 side) {
	float best = 1e6;
	side = vec3(0.0, 1.0, 0.0);
	for (int n = 0; n < 14; n++) {
		if (n >= count) break;
		float goes = dot(sides[n].xyz, way);
		if (goes < 1e-4) continue;
		float far = (sides[n].w - dot(sides[n].xyz, from)) / goes;
		if (far > 1e-3 && far < best) { best = far; side = sides[n].xyz; }
	}
	return min(best, 20.0);
}

// How far a look goes until it meets a ball, or -1.
float ball(vec3 from, vec3 way, vec3 at, float large) {
	vec3 to = at - from;
	float near = dot(to, way), off = dot(to, to) - near * near;
	return near < 0.0 || off > large * large ? -1.0 : near - sqrt(large * large - off);
}

// Who sits behind a thin shell: a helmet with a dark visor, shoulders in olive with the paint of the side, the seat, and light from the instruments.
vec3 inside(vec3 from, vec3 way, out bool met) {
	vec3 lamp = normalize(vec3(0.45, 0.62, 0.64) * turn), side;
	float best = leaves(from, way, side), day = mix(1.0, 0.10, night.x);
	vec3 there = from + way * best, seen = vec3(0.0);
	met = there.y < -size.y * 0.72 || side.y < -0.5;
	if (met) seen = vec3(0.030, 0.034, 0.038) * day + inner * 0.10 * smoothstep(-0.2, 1.0, there.z / size.z) * mix(0.5, 1.3, night.x);
	for (int n = 0; n < 2; n++) {
		if (n >= crew) break;
		vec3 head = heads[n].xyz;
		float r = heads[n].w, t = ball(from, way, head - vec3(0.0, r * 2.35, r * 0.4), r * 1.75);
		if (t > 0.0 && t < best) {
			vec3 p = from + way * t, w = normalize(p - head + vec3(0.0, r * 2.35, r * 0.4));
			best = t; met = true;
			seen = mix(vec3(0.10, 0.115, 0.075), inner * 0.35, step(0.55, abs(w.x))) * (0.35 + 0.85 * max(0.0, dot(w, lamp))) * day;
		}
		t = ball(from, way, head, r);
		if (t > 0.0 && t < best) {
			vec3 w = normalize(from + way * t - head);
			best = t; met = true;
			float visor = smoothstep(0.42, 0.50, w.z) * smoothstep(0.62, 0.50, w.y) * smoothstep(-0.55, -0.45, w.y);
			vec3 paint = mix(vec3(0.62, 0.63, 0.60), inner * 0.6, step(abs(w.x), 0.16) * step(0.2, w.y));
			seen = mix(paint, vec3(0.02, 0.025, 0.035), visor) * (0.32 + 0.85 * max(0.0, dot(w, lamp))) * day + visor * vec3(0.7, 0.62, 0.45) * pow(max(0.0, dot(reflect(way, w), lamp)), 30.0) * day;
		}
	}
	return seen;
}

void fragment() {
	vec3 way = normalize(body - eye), side = normalize(facing);
	if (dot(way, side) > 0.0) side = -side;
	float straight = clamp(-dot(way, side), 0.0, 1.0), mirror = 0.05 + 0.95 * pow(1.0 - straight, 5.0);
	vec3 skin = around_(reflect(way, side)), through = vec3(0.0), in_ = vec3(0.0);
	vec3 from = body - side * 0.004, a, b, goes = refract(way, side, 1.0 / 1.50);
	float first = leaves(from, goes, a);
	vec3 there = from + goes * first;
	// Glass throws a flat look back once more before it lets it out.
	vec3 back = reflect(goes, a), out_ = refract(goes, -a, 1.50);
	bool kept = dot(out_, out_) < 0.01;
	vec3 last = kept ? back : goes, end = a;
	float second = leaves(there - a * 0.004, back, b);
	if (kept) { end = b; vec3 more = refract(back, -b, 1.50); if (dot(more, more) < 0.01) last = reflect(back, b); }
	vec3 plain = refract(last, -end, 1.46), red = refract(last, -end, 1.38), blue = refract(last, -end, 1.56);
	if (dot(plain, plain) < 0.01) plain = last;
	if (dot(red, red) < 0.01) red = plain;
	if (dot(blue, blue) < 0.01) blue = mix(plain, -end, 0.3);
	through = vec3(around_(red).r, around_(plain).g, around_(blue).b);
	through *= exp(-(first + (kept ? second : 0.0)) * drinks); // thick glass has a colour
	if (crew > 0) {
		bool met;
		vec3 seen = inside(from, way, met);
		through = (met ? seen : around_(way)) * exp(-0.45 * drinks);
		mirror = 0.04 + 0.70 * pow(1.0 - straight, 4.0);
	}
	// The light inside: a core, and a sheet that turns around it.
	vec3 axis = normalize(stands), wide = normalize(cross(axis, axis.y > 0.9 ? vec3(1.0, 0.0, 0.0) : vec3(0.0, 1.0, 0.0))), deep = cross(axis, wide);
	float round_ = TIME * 0.55 + told.y;
	vec3 sheet = wide * cos(round_) + deep * sin(round_);
	float reach = max(size.x, max(size.y, size.z));
	for (int n = 0; n < 6; n++) {
		vec3 p = from + goes * first * (float(n) + 0.5) / 6.0;
		vec3 off = p - axis * dot(p, axis);
		float core = exp(-dot(off, off) * 34.0 / (reach * reach)), leaf = exp(-abs(dot(p, sheet)) * 20.0 / reach) * exp(-length(off) * 2.2 / reach);
		// A white ray falls in on one side and leaves on the other as a fan of colours.
		float along = dot(p, wide) / reach, high = dot(p, deep) / reach, open = 0.06 + 0.42 * clamp(along + 0.35, 0.0, 1.2), at = 0.5 + high / (2.0 * open);
		vec3 fan = splits * rainbow(at) * step(0.0, at) * step(at, 1.0) * smoothstep(-0.35, 0.1, along) * 0.9;
		in_ += ((core * 0.55 + leaf * 0.30 + 0.07 + 0.14 * night.x) * inner + fan * 1.15) * first / 6.0;
	}
	float pulse = 0.86 + 0.14 * sin(TIME * 2.3 + told.y * 3.0);
	in_ *= (crew > 0 ? 0.03 : 1.0) * told.x * pulse * mix(1.15, 1.5, night.x) / reach * 2.2;
	// A thin bright line where two sides meet.
	float rim = 1e3;
	for (int n = 0; n < 14; n++) {
		if (n >= count) break;
		float d = sides[n].w - dot(sides[n].xyz, body);
		if (dot(sides[n].xyz, normalize(facing)) < 0.999) rim = min(rim, d);
	}
	float line = smoothstep(0.045 * edge + fwidth(rim), 0.012 * edge, rim) * min(1.0, edge * 1.6);
	vec3 whole_ = mix(through, skin, mirror) + in_ + line * (crew > 0 ? 0.0 : 1.0) * (vec3(0.42, 0.52, 0.58) * mix(1.0, 0.1, night.x) + inner * 0.35 * told.x);
	if (crew > 0) whole_ = mix(whole_, vec3(0.045, 0.048, 0.052) * mix(1.0, 0.12, night.x), smoothstep(0.034, 0.020, rim)); // its frame
	whole_ = mix(whole_ * under_cloud, vec3(0.012), told.z * 0.85);
	ALBEDO = vec3(0.0);
	SPECULAR = 0.55;
	ROUGHNESS = 0.06;
	EMISSION = mix(whole_ * mix(0.35, 1.0, sight), mist_colour.rgb, mist);
}
