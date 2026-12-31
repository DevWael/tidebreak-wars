shader_type canvas_item;
#include "res://flat_light.gdshaderinc"
// The upright bar of the power, at the edge of the build menu: docs/power-bar.md. All shares count from the foot, 1 is the upper end.
uniform vec2 size = vec2(24.0, 440.0);
uniform int form = 1;
uniform float made = 0.5;    // what the plants give
uniform float used = 0.3;    // what the buildings take
uniform float made_then = 0.5; // the same with what is at the mouse or in work
uniform float used_then = 0.3;
uniform float gone = 0.0;    // what stands there and gives nothing now: robbed, hacked or stunned
uniform float pale = 0.6;    // how clear the coming piece is
uniform float near = 0.0;    // 1: nearly at the end
uniform float low = 0.0;     // 1: too little
uniform float dark = 0.0;    // 1: all of it is out
uniform float beat = 0.0;    // the pulse
uniform float back = 0.0;    // while it is out: how much of that time is over
uniform float step_ = 0.1;   // between two marks
uniform float turned = 0.0;  // 1: written from right to left
uniform float fine = 1.0;    // points of the screen for one of the panel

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

void fragment() {
	vec2 at = vec2(mix(UV.x, 1.0 - UV.x, turned) * size.x, (1.0 - UV.y) * size.y);
	vec4 paint = vec4(0.0);
	float end = form == 2 ? 6.0 : 20.0, foot = 6.0, long_ = size.y - end - foot;
	float wide = form == 1 ? 5.5 : form == 2 ? 5.5 : 3.5, middle = 15.5;
	float h = (at.y - foot) / long_, x = (at.x - middle) / wide;
	float y = at.y, y_made = foot + made * long_, y_used = foot + used * long_;
	float y_made_then = foot + made_then * long_, y_used_then = foot + used_then * long_, y_gone = foot + (made + gone) * long_, y_mark = mix(y_made, y_gone, dark);
	vec3 good = vec3(0.24, 0.90, 0.46), half_ = vec3(1.0, 0.69, 0.16), bad = vec3(1.0, 0.24, 0.17);
	vec3 light = mix(mix(good, half_, near), bad, low);
	float stripe = smoothstep(0.35, 0.65, abs(fract((at.x + at.y) / 9.0) - 0.5) * 2.0);

	// Its light falls on the steel around it.
	float off = max(abs(at.x - middle) - wide, 0.0), lit_here = smoothstep(y_used + 9.0, y_used - 9.0, y) * smoothstep(foot - 9.0, foot + 6.0, y);
	over(paint, light, exp(-off * off / 14.0) * lit_here * (1.0 - dark) * (0.30 + 0.30 * low * beat) * step(middle - 9.5, at.x));
	// The bed: a groove milled into the steel.
	float bed = box(at, vec2(middle, foot + long_ * 0.5), vec2(wide + 2.0, long_ * 0.5 + 2.0), form == 1 ? 6.0 : 2.5);
	over(paint, vec3(0.42, 0.56, 0.64) * (0.55 + 0.45 * step(0.0, x)), in_(bed) * 0.9);
	over(paint, vec3(0.012, 0.030, 0.042), in_(bed + 1.4));

	float tube = box(at, vec2(middle, foot + long_ * 0.5), vec2(wide, long_ * 0.5), form == 1 ? wide : 1.5);
	float inside = in_(tube);
	float cell = 1.0;
	if (form == 2) {
		float high = 9.0, part = fract((y - foot + abs(x) * 3.0 - 3.0) / high) * high;
		cell = in_(abs(part - high * 0.5) - high * 0.5 + 1.2);
	}
	float round_ = form == 2 ? 0.92 : sqrt(max(0.0, 1.0 - x * x));

	// Empty glass, then the part that the plants fill, then what is used of it.
	vec3 glass = mix(vec3(0.030, 0.065, 0.085), vec3(0.075, 0.140, 0.175), round_);
	float there = under(y, y_made) * (1.0 - dark);
	glass = mix(glass, mix(vec3(0.12, 0.23, 0.28), vec3(0.23, 0.42, 0.50), round_), there);
	float lost = under(y, y_gone) * (1.0 - under(y, y_made));
	glass = mix(glass, mix(vec3(0.0), vec3(0.30, 0.09, 0.08), stripe), lost * 0.85 * (1.0 - dark));
	float lit = under(y, y_used);
	vec3 glow = light * (0.26 + 0.74 * round_) + (0.10 + 0.24 * light) * pow(round_, 5.0);
	glow *= 0.72 + 0.28 * smoothstep(0.0, 1.0, (y - foot) / max(y_used - foot, 1.0));
	float beyond = lit * (1.0 - under(y, y_made));
	glow = mix(glow, glow * mix(0.45, 1.0, stripe), beyond * low);
	glow *= 1.0 - low * 0.45 * (1.0 - beat);
	glow = mix(glow, vec3(0.17, 0.060, 0.055) * (0.4 + 0.6 * round_), dark);
	glass = mix(glass, glow, lit);

	// What comes: pale, from where it is now to where it will be.
	float more = under(y, y_used_then) * (1.0 - lit), short_ = more * (1.0 - under(y, y_made_then));
	glass = mix(glass, mix(vec3(0.74, 0.88, 0.94), vec3(1.0, 0.44, 0.36) * mix(0.55, 1.0, stripe), short_ / max(more, 0.001)) * (0.35 + 0.65 * round_), more * pale);
	float grows = under(y, y_made_then) * (1.0 - under(y, y_made)) * (1.0 - more) * (1.0 - lit);
	glass = mix(glass, vec3(0.55, 0.92, 0.72) * (0.35 + 0.65 * round_), grows * pale * 0.75);
	// While all of it is out a thin line climbs: at the mark the power is back.
	glass = mix(glass, vec3(0.42, 0.72, 0.86), dark * under(y, foot + (y_gone - foot) * back) * in_(abs(at.x - middle) - 1.2));
	// The surface, and the light that lies on the glass.
	float skin = in_(abs(y - y_used + 1.0) - 1.0) * step(0.004, used) * (1.0 - dark);
	glass = mix(glass, mix(light, vec3(1.0), 0.72), skin);
	if (form != 2) glass += vec3(0.42, 0.50, 0.54) * smoothstep(0.30, 0.0, abs(x + 0.45)) * 0.55;
	else glass *= 0.86 + 0.28 * smoothstep(1.0, -1.0, x);
	over(paint, glass, inside * cell);

	// Marks on the glass, at the side of the cards.
	float nearest = abs(h - round(h / step_) * step_) * long_;
	float line = in_(nearest - 0.6) * step(middle + (mod(round(h / step_), 2.0) < 0.5 ? -1.0 : wide * 0.4), at.x) * inside * step(0.5, round(h / step_));
	over(paint, mix(vec3(0.55, 0.70, 0.78), vec3(0.0, 0.05, 0.06), lit), line * 0.7);

	// Caps of steel hold the glass at both ends.
	if (form == 1) for (int n = 0; n < 2; n++) {
		float cap = box(at, vec2(middle, n == 0 ? foot + 1.0 : foot + long_ - 1.0), vec2(wide + 2.0, 4.0), 1.5);
		over(paint, vec3(0.0, 0.02, 0.03), in_(cap - 1.0));
		over(paint, mix(vec3(0.20, 0.29, 0.34), vec3(0.60, 0.72, 0.78), round_ * (0.6 + 0.4 * smoothstep(0.6, 0.0, abs(x + 0.4)))), in_(cap));
		over(paint, vec3(0.05, 0.09, 0.11), in_(cap) * in_(abs(y - (n == 0 ? foot + 1.0 : foot + long_ - 1.0)) - 0.6) * 0.8);
	}

	// How far the power goes: a collar of steel around it with a point towards it.
	vec3 white = mix(vec3(0.93, 0.98, 1.0), vec3(0.45, 0.52, 0.56), dark);
	float collar = box(at, vec2(middle, y_mark), vec2(wide + 2.5, 3.0), 1.0);
	over(paint, vec3(0.0, 0.02, 0.03), in_(collar - 1.0) * 0.9);
	over(paint, white * (0.62 + 0.38 * step(y_mark, y)), in_(collar));
	over(paint, vec3(0.05, 0.10, 0.13), in_(abs(y - y_mark) - 0.5) * in_(collar) * 0.8);
	float point = max(abs(y - y_mark) + (at.x - middle + wide + 1.0) * 0.8 + 0.0, 1.0 - at.x);
	over(paint, white, in_(point));
	// And where the mark will be.
	float then = in_(abs(y - y_made_then) - 1.0) * in_(abs(x) * wide - wide - 2.5) * step(0.004, abs(made_then - made));
	over(paint, white, then * pale);
	COLOR = as_shown(paint);
}
