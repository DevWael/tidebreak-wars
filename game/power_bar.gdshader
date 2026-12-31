shader_type canvas_item;
#include "res://flat_light.gdshaderinc"
// The upright bar of the power at the edge of the build menu: a glass tube in a housing of steel, docs/power-bar.md. All shares count from the foot of the glass, 1 is its upper end.
uniform vec2 size = vec2(29.0, 440.0);
uniform float made = 0.5;      // what the plants give
uniform float used = 0.3;      // what the buildings take
uniform float made_work = 0.5; // the same with what is in work
uniform float used_work = 0.3;
uniform float made_then = 0.5; // and with what is at the mouse
uniform float used_then = 0.3;
uniform float gone = 0.0;      // what stands there and gives nothing now: robbed, hacked or stunned
uniform float near = 0.0;      // 1: nearly at the end
uniform float low = 0.0;       // 1: too little
uniform float dark = 0.0;      // 1: all of it is out
uniform float back = 0.0;      // while it is out: how much of that time is over
uniform float spark = 0.0;     // while it is out: now and then one jumps over the break
uniform float beat = 0.0;      // the pulse
uniform float step_ = 0.1;     // between two marks
uniform float turned = 0.0;    // 1: written from right to left
uniform float fine = 1.0;      // points of the screen for one of the panel

const float MIDDLE = 17.5, HALF = 7.5, FOOT = 9.0, HEAD = 30.0;

float box(vec2 at, vec2 middle, vec2 half_, float round_) {
	vec2 far = abs(at - middle) - half_ + round_;
	return length(max(far, 0.0)) + min(max(far.x, far.y), 0.0) - round_;
}
float in_(float far) { return clamp(0.5 - far * fine, 0.0, 1.0); }
float under(float y, float top) { return clamp((top - y) * fine + 0.5, 0.0, 1.0); }
void over(inout vec4 on, vec3 paint, float share) {
	float all = share + on.a * (1.0 - share);
	on.rgb = all > 0.0 ? (paint * share + on.rgb * on.a * (1.0 - share)) / all : paint;
	on.a = all;
}
// The sign of the power, as in Icons.
float bolt(vec2 at) {
	const vec2 corner[6] = vec2[](vec2(1.6, 10.5), vec2(-7.5, -1.6), vec2(-1.5, -1.6), vec2(-3.0, -10.5), vec2(7.0, 2.5), vec2(0.6, 2.5));
	float far = 1000.0, side = 1.0;
	for (int n = 0; n < 6; n++) {
		int last = (n + 5) % 6;
		vec2 along = corner[last] - corner[n], off = at - corner[n], miss = off - along * clamp(dot(off, along) / dot(along, along), 0.0, 1.0);
		far = min(far, dot(miss, miss));
		bvec3 cross_ = bvec3(at.y >= corner[n].y, at.y < corner[last].y, along.x * off.y > along.y * off.x);
		if (all(cross_) || all(not(cross_))) side = -side;
	}
	return side * sqrt(far);
}

void fragment() {
	vec2 at = vec2(mix(UV.x, 1.0 - UV.x, turned) * size.x, (1.0 - UV.y) * size.y);
	vec4 paint = vec4(0.0);
	float long_ = size.y - HEAD - FOOT, y = at.y, h = (y - FOOT) / long_, x = (at.x - MIDDLE) / HALF;
	float y_made = FOOT + made * long_, y_used = FOOT + used * long_, y_gone = FOOT + (made + gone) * long_, y_mark = mix(y_made, y_gone, dark);
	float y_made_work = FOOT + made_work * long_, y_used_work = FOOT + used_work * long_, y_made_then = FOOT + made_then * long_, y_used_then = FOOT + used_then * long_;
	vec3 light = mix(mix(vec3(0.20, 0.88, 0.44), vec3(1.0, 0.68, 0.13), near), vec3(1.0, 0.20, 0.14), low);
	float alarm = low * (1.0 - dark), stripe = clamp((abs(fract((at.x + y) / 13.0) - 0.5) - 0.25) * 13.0 * 0.7 * fine + 0.5, 0.0, 1.0);
	float round_ = sqrt(max(0.0, 1.0 - x * x));

	// The housing: one piece of steel from the lamp to the foot, lit from the left.
	vec2 heart = vec2(MIDDLE, size.y * 0.5);
	float house = box(at, heart, vec2(HALF + 3.0, size.y * 0.5 - 1.0), 5.0);
	over(paint, vec3(0.005, 0.018, 0.026), in_(house));
	float edge = in_(house + 1.0);
	vec3 steel = mix(vec3(0.50, 0.64, 0.72), vec3(0.17, 0.25, 0.30), smoothstep(-1.35, 1.35, x)) * (0.88 + 0.12 * h);
	over(paint, mix(steel, vec3(1.0, 0.25, 0.18), alarm * (0.30 + 0.60 * beat)), edge);

	// The glass lies deep in it.
	vec2 tube = vec2(MIDDLE, FOOT + long_ * 0.5);
	float glass_ = box(at, tube, vec2(HALF, long_ * 0.5), 3.0);
	over(paint, vec3(0.004, 0.014, 0.020), in_(glass_ - 1.0));
	vec3 glass = mix(vec3(0.016, 0.038, 0.050), vec3(0.052, 0.105, 0.132), round_);
	float there = under(y, y_made) * (1.0 - dark);
	glass = mix(glass, mix(vec3(0.075, 0.155, 0.195), vec3(0.17, 0.335, 0.41), round_), there);
	float lost = under(y, y_gone) * (1.0 - under(y, y_made)) * (1.0 - dark);
	glass = mix(glass, mix(vec3(0.0), vec3(0.34, 0.10, 0.08), stripe), lost * 0.9);

	// What is used of it.
	float lit = under(y, y_used);
	vec3 glow = light * (0.22 + 0.78 * round_) + (0.06 + 0.26 * light) * pow(round_, 6.0);
	glow *= 0.70 + 0.30 * smoothstep(0.0, 1.0, (y - FOOT) / max(y_used - FOOT, 1.0));
	glow = mix(glow, mix(vec3(0.13, 0.015, 0.012), vec3(1.0, 0.42, 0.32) * (0.35 + 0.65 * round_), stripe), lit * (1.0 - under(y, y_made)) * alarm);
	glow *= 1.0 - alarm * 0.42 * (1.0 - beat);
	glow = mix(glow, vec3(0.115, 0.045, 0.042) * (0.4 + 0.6 * round_), dark);
	glass = mix(glass, glow, lit);

	// What is in work: only its outline. What is at the mouse: a bright piece that breathes.
	float side = in_(HALF - 2.0 - abs(at.x - MIDDLE));
	float work = under(y, y_used_work) * (1.0 - lit), work_end = in_(abs(y - y_used_work + 1.0) - 0.8) * step(0.5, y_used_work - y_used);
	glass = mix(glass, vec3(0.80, 0.92, 0.97), max(work * (0.10 + 0.60 * side), work_end * 0.8) * (1.0 - dark));
	float more = under(y, y_used_then) * (1.0 - under(y, max(y_used_work, y_used))), short_ = more * (1.0 - under(y, max(y_made_then, y_made)));
	vec3 pale = mix(vec3(0.84, 0.95, 1.0), mix(vec3(0.30, 0.03, 0.02), vec3(1.0, 0.55, 0.46), stripe), clamp(short_ / max(more, 0.001), 0.0, 1.0));
	glass = mix(glass, pale * (0.40 + 0.60 * round_), more * (0.72 + 0.24 * beat) * (1.0 - dark));
	float grows = under(y, y_made_work) * (1.0 - under(y, y_made)) * (1.0 - lit) * (1.0 - work) * (1.0 - more);
	glass = mix(glass, vec3(0.45, 0.95, 0.68), grows * (0.10 + 0.60 * side));
	float gives = under(y, y_made_then) * (1.0 - under(y, max(y_made, y_made_work))) * (1.0 - lit) * (1.0 - more);
	glass = mix(glass, vec3(0.45, 0.95, 0.68) * (0.40 + 0.60 * round_), gives * (0.60 + 0.24 * beat));

	// While all of it is out cold light climbs in the tube: at the mark the power is back.
	float cold = dark * under(y, FOOT + (y_gone - FOOT) * back);
	glass = mix(glass, vec3(0.20, 0.50, 0.66) * (0.30 + 0.70 * round_), cold * 0.85);
	glass = mix(glass, vec3(0.75, 0.93, 1.0), dark * in_(abs(y - FOOT - (y_gone - FOOT) * back) - 0.8));

	// The glass is broken: two jagged lines, and the spark between them.
	if (dark > 0.0) {
		float wave = abs(fract(at.x / 6.0 + 0.2) - 0.5) * 9.0 + (at.x - MIDDLE) * 0.45, middle = min(y_mark + 44.0, FOOT + long_ - 24.0);
		float one = y - middle - wave, two = y - middle + 13.0 - wave * 0.6 + (at.x - MIDDLE) * 0.8;
		float broken = in_(abs(one) * 0.6 - 0.7) + in_(abs(two) * 0.6 - 0.5), hole = step(one, 0.0) * step(0.0, two);
		glass = mix(glass, vec3(0.0, 0.004, 0.008), dark * hole * 0.9);
		glass = mix(glass, vec3(0.62, 0.72, 0.77), dark * clamp(broken, 0.0, 1.0) * 0.8);
		float jump = abs(at.x - MIDDLE - (abs(fract(y / 7.0) - 0.5) * 8.0 - 2.0));
		glass += dark * spark * (vec3(0.85, 0.95, 1.0) * in_(jump * 0.7 - 0.8) * hole + vec3(0.16, 0.36, 0.50) * exp(-abs(y - middle + 5.0) / 14.0));
	}

	// The surface of the light, the shadow of the housing, and one sharp light on the glass.
	glass = mix(glass, mix(light, vec3(1.0), 0.78), in_(abs(y - y_used + 1.0) - 1.0) * step(0.004, used) * (1.0 - dark));
	glass *= 0.62 + 0.38 * smoothstep(0.0, 9.0, FOOT + long_ - y);
	glass += vec3(0.40, 0.46, 0.50) * in_(abs(at.x - MIDDLE + HALF * 0.50) - 0.9) * (0.35 + 0.65 * h) * smoothstep(0.0, 6.0, y - FOOT) * smoothstep(0.0, 6.0, FOOT + long_ - y);

	// Marks, etched into the glass from the side of the cards.
	float count = round(h / step_), far = abs(h - count * step_) * long_;
	bool great = mod(count, 2.0) < 0.5;
	float etched = in_(far - (great ? 0.8 : 0.5)) * step(MIDDLE + (great ? 0.0 : HALF * 0.5), at.x) * step(0.5, count);
	glass = mix(glass, mix(vec3(0.62, 0.78, 0.86), vec3(0.0, 0.03, 0.04), lit * (1.0 - dark)), etched * 0.62);
	over(paint, glass, in_(glass_));

	// The lamp at its head.
	if (y > size.y - HEAD) {
		vec2 lamp = at - vec2(MIDDLE, size.y - HEAD * 0.5 + 1.0);
		float disc = length(lamp) - 9.0;
		over(paint, vec3(0.004, 0.014, 0.020), in_(disc - 1.0));
		vec3 pane = mix(mix(vec3(0.07, 0.15, 0.19), vec3(0.17, 0.10, 0.02), near), vec3(0.62, 0.05, 0.03) * (0.45 + 0.75 * beat), alarm);
		pane = mix(pane, vec3(0.03, 0.05, 0.06), dark) * (0.75 + 0.35 * smoothstep(9.0, -9.0, lamp.x - lamp.y));
		over(paint, pane, in_(disc));
		vec2 leaf = lamp;
		leaf.x *= mix(1.0, -1.0, turned); // the sign is never mirrored
		float crack = dark * in_(abs(leaf.y - leaf.x * 0.5) - 1.1);
		over(paint, mix(mix(mix(vec3(0.82, 0.93, 0.97), vec3(1.0, 0.80, 0.35), near), vec3(1.0, 0.95, 0.92), alarm), vec3(0.62, 0.30, 0.27), dark), in_(bolt(leaf / 0.76) * 0.76) * (1.0 - crack));
	}

	// How far the power goes: a collar of steel around it, with a point from outside.
	vec3 white = mix(vec3(0.95, 0.99, 1.0), vec3(0.42, 0.49, 0.53), dark);
	float collar = box(at, vec2(MIDDLE, y_mark), vec2(HALF + 3.0, 3.6), 1.2);
	over(paint, vec3(0.0, 0.02, 0.03), in_(collar - 1.0));
	over(paint, white * (0.56 + 0.44 * smoothstep(-2.5, 1.5, y - y_mark)), in_(collar));
	over(paint, vec3(0.05, 0.10, 0.13), in_(abs(y - y_mark) - 0.5) * in_(collar + 1.0) * 0.85);
	float point = max(abs(y - y_mark) + (at.x - MIDDLE + HALF + 4.0) * 0.85, 0.5 - at.x);
	over(paint, vec3(0.0, 0.02, 0.03), in_(point - 1.0) * 0.8);
	over(paint, white, in_(point));
	// Where it will be.
	over(paint, white, in_(abs(y - y_made_then) - 1.2) * in_(abs(x) * HALF - HALF - 3.0) * step(1.0, abs(y_made_then - y_made)) * (0.75 + 0.25 * beat));
	COLOR = as_shown(paint);
}
