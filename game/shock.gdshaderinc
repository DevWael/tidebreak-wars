// The two strongest shock waves of the moment: see Shock.cs. Nothing of it is worked out while there is none.
global uniform vec4 shock_one;     // x and z of the blast, how far the front in the air has run in m, its strength
global uniform vec4 shock_two;
global uniform vec4 shock_one_sea; // how far the ridge in the sea has run, how wide it is, its height; and the speed in the air in m/s
global uniform vec4 shock_two_sea;

// How far one shock pushes the top of a tree at a place, and which way: 1 is very much. It snaps over and swings back.
vec2 pushed_by(vec4 shock, float speed, vec2 at) {
	vec2 way = at - shock.xy;
	float far = length(way), since = (shock.z - far) / max(speed, 1.0), weak = shock.w * shock.w * 330.0; // m that it reaches
	if (since < 0.0 || shock.w <= 0.0) return vec2(0.0);
	float swing = since < 0.09 ? since / 0.09 : exp(-(since - 0.09) * 1.35) * cos((since - 0.09) * (4.6 + 0.9 * sin(at.x * 1.7 + at.y)));
	return way / max(far, 0.5) * swing * shock.w * clamp(1.15 - far / weak, 0.0, 1.0) * smoothstep(3.2, 2.4, since);
}
vec2 pushed(vec2 at) { return pushed_by(shock_one, shock_one_sea.w, at) + pushed_by(shock_two, shock_two_sea.w, at); }

// The ridge that runs over the sea: how the water leans, and how much foam lies on it.
vec3 ridge_of(vec2 from, vec4 sea, vec2 at) {
	if (sea.z <= 0.0) return vec3(0.0);
	vec2 way = at - from;
	float far = length(way);
	if (far - sea.x > 4.0 * sea.y) return vec3(0.0);
	// It is no circle from a pair of compasses: here it is ahead, there behind, and a small one has gaps in its foam.
	vec2 out_ = way / max(far, 0.5);
	float small = smoothstep(11.0, 6.5, sea.y), uneven = sin(out_.x * 5.0 + from.x) * 0.5 + sin(out_.y * 7.0 - out_.x * 3.0 + from.y) * 0.4 + 0.5 * sin(at.x * 0.31 + at.y * 0.17) * sin(at.y * 0.27 - at.x * 0.11);
	float off = (far - sea.x) / sea.y + uneven * mix(0.18, 0.75, small); // before the crest it is above 0
	if (off > 3.0 || off < -9.0) return vec3(0.0);
	// One steep ridge, and smaller ones that follow it.
	float lean = off * exp(-off * off * 1.6) * 2.4 + 0.35 * sin(off * 2.4) * smoothstep(-8.5, -1.5, off) * smoothstep(0.0, -1.5, off);
	float foam = exp(-(off + 0.25) * (off + 0.25) * 3.0) * 1.15 + 0.50 * smoothstep(-6.0, -0.5, off) * smoothstep(0.1, -0.5, off);
	float gaps = 0.5 + 0.5 * sin(out_.x * 3.0 - out_.y * 4.0 + from.x * 1.7) + 0.35 * sin(at.x * 0.9 + 2.0 * sin(at.y * 0.55)) * sin(at.y * 0.8);
	return vec3(out_ * lean, foam * mix(1.0, 0.30 + 0.62 * smoothstep(0.25, 0.95, gaps), small)) * sea.z;
}
