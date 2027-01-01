shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_disabled, shadows_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"

// The water that a ship moves, one flat piece for each: a bow wave that curls along the hull, the two arms behind it, low waves
// between them and boiling water at the stern. It bends when the ship turns. The foam that stays longer is in Trails.cs. See Sailing.cs.
// INSTANCE_CUSTOM: speed 0 to 1, half the width at the water, the stem and the stern in m from the middle. COLOR.r: how it turns, COLOR.g: a number of its own.
uniform sampler2D sea_foam : filter_linear_mipmap, repeat_enable; // see tools/make_sea.py
const float REACHES = 3.0; // hulls behind the bow, see Sailing.cs

varying vec2 at;
varying vec2 on_map;
varying flat vec4 hull;
varying flat float bend;
varying flat float luck;
varying flat float sight;
varying flat float mist;

void vertex() {
	hull = INSTANCE_CUSTOM;
	bend = (COLOR.r - 0.5) * 0.04;
	luck = COLOR.g * 40.0;
	at = VERTEX.xz * vec2(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[2].xyz)) + vec2(0.0, hull.z + (hull.z - hull.w) * (0.05 - 0.5 * (REACHES + 0.05)));
	// The piece is no wider than what is seen of it: ahead of the arms it would only be thrown away again, point by point.
	float back = hull.z - at.y, behind = max(0.0, hull.w - at.y), wide_here = 1.6 + hull.y * 0.45 + 0.43 * max(back, 0.0), half_wide = abs(at.x), aside = bend * behind * behind;
	at.x = clamp(aside + sign(at.x) * wide_here, -half_wide, half_wide);
	VERTEX.x = at.x / length(MODEL_MATRIX[0].xyz);
	vec3 place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	on_map = place.xz;
	sight = fog_of(MODEL_MATRIX[3].xyz).y;
	mist = mist_worn(MODEL_MATRIX[3].xyz);
}

// The level of the picture that the card would take itself. It is worked out before any branch, so a look may be left out; see Budget.cs for why not by textureGrad.
float level_of(vec2 x, vec2 y) { return 0.5 * log2(max(max(dot(x, x), dot(y, y)), 1e-12)); }

float hump(float x, float wide) { x /= wide; return exp(-x * x); }

void fragment() {
	float pace = hull.x, wide = hull.y, length_ = hull.z - hull.w;
	float s = hull.z - at.y;                       // behind the stem
	float behind = max(0.0, at.y < hull.w ? hull.w - at.y : 0.0);
	float side = at.x - bend * behind * behind;    // the way it came was a curve
	float x = abs(side), t = s / length_;
	float out_by = x - wide * 0.45 - 0.33 * s; // outside of the arms the sea is as it was
	if (out_by > 1.5 + 0.10 * s || s < -1.0) discard;
	float level = level_of(dFdx(on_map), dFdy(on_map)) + log2(float(textureSize(sea_foam, 0).x));
	float shape = wide * sqrt(clamp(t / 0.42, 0.0, 1.0));      // half the width of the hull here
	float own = pace * pace;
	// The curl at the bow, thick in front, thin beside the hull.
	float curl = hump(x - shape - 0.15 - 0.45 * t, 0.30 + 0.60 * t) * smoothstep(-0.03, 0.02, t) * smoothstep(0.95, 0.0, t);
	// Two screws throw up two streams that run into one farther back; a narrow hull has one.
	float streams = wide * 0.44 * smoothstep(1.6, 2.4, wide) * smoothstep(0.9, 0.15, behind / length_);
	float boil = hump(x - streams, (wide - streams) * (0.55 + 0.55 * behind / length_)) * smoothstep(-0.5, 0.8, hull.w + 0.6 - at.y) * smoothstep(1.1, 0.0, behind / length_);
	// The water stands up white at the stem and falls back along the bow.
	float stands = hump(x - shape - 0.10, 0.45 + 0.75 * t / 0.25) * smoothstep(-0.05, 0.0, t) * smoothstep(0.34, 0.06, t);
	float last = smoothstep(REACHES, 0.9, t), body = hump(out_by + 0.02 * s, 0.5 + 0.060 * s) * smoothstep(0.02, 0.35, t) * last;
	float arms = hump(out_by, 0.45 + 0.045 * s) * smoothstep(0.02, 0.22, t) * smoothstep(2.4, 0.3, t), inside = smoothstep(0.0, -3.0, out_by) * smoothstep(1.0, 1.25, t) * last;
	float rest = max(max(curl * mix(pace, own, 0.5) * 1.05, stands * own * 1.35), boil * pace * 0.9);
	// Where neither foam nor a wave can be seen no picture is looked into.
	if (max(rest, arms * own * 0.92) < 0.03 && (body * 0.75 + inside * 0.30) * own < 0.006) discard;
	vec2 pattern = textureLod(sea_foam, on_map / 15.0, level - 3.907).rb;
	// The arms: rows of short crests that lie across them, each a little later than the one before it. They get wide and low.
	float apart = 1.8 + 0.075 * length_;
	float broken = 0.35 + 0.9 * pattern.y; // no row is as strong as its neighbour
	float wander = (pattern.y - 0.5) * 3.4, turn = (s * 0.62 - x * 0.95) * 6.2832 / apart + TIME * 1.5 + luck + wander;
	float crest = 0.5 + 0.5 * sin(turn);
	float arm = arms * mix(1.0, 0.15 + 0.85 * pow(crest, 1.6), smoothstep(0.35, 1.5, t));
	// Long low waves between the arms, bent backwards, and the water that the screws throw up.
	float long_turn = (s + 0.022 * side * side) * 6.2832 / (0.26 * length_) - TIME * 0.8 + wander;
	float near = clamp(max(rest, arm * own * 0.92), 0.0, 1.0);
	float lace = near > 0.03 ? textureLod(sea_foam, on_map.yx / 3.3, level - 1.723).r : 0.0, foam = smoothstep(0.98 - near, 1.55 - near, 0.55 * pattern.x + 0.55 * lace) * smoothstep(0.0, 0.4, near);
	// Waves without foam show by the light: the side towards the sky is bright, the other one dark.
	float tilt = (cos(turn) * body * 0.75 + cos(long_turn) * inside * 0.30) * own * broken, lit = step(0.0, tilt);
	float wave_seen = abs(tilt) * mix(0.42, 0.24, lit) * (1.0 - foam);
	float all = foam * 0.92 + wave_seen;
	if (all < 0.003) discard; // less than the screen can show: no light is worked out for it
	ALBEDO = mix(mix(vec3(0.0, 0.020, 0.040), vec3(0.30, 0.52, 0.56), lit), vec3(0.74, 0.81, 0.82), foam * 0.92 / all) * (1.0 - mist);
	ALPHA = all * smoothstep(0.35, 0.8, sight) * (1.0 - 0.6 * mist);
	ROUGHNESS = 0.8;
	EMISSION = mist_colour.rgb * mist;
	if (night.x > 0.0) EMISSION += ALBEDO * lamps(on_map) * 0.6 + vec3(0.02, 0.05, 0.06) * night.x;
}
