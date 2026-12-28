shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_disabled, shadows_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"

// The water that a ship moves, one flat piece for each: a bow wave that curls along the hull, the two arms behind it, low waves
// between them and boiling water at the stern. It bends when the ship turns. The foam that stays longer is in Trails.cs. See Sailing.cs.
// INSTANCE_CUSTOM: speed 0 to 1, half the width at the water, the stem and the stern in m from the middle. COLOR.r: how it turns, COLOR.g: a number of its own.
uniform sampler2D foam_map : filter_linear_mipmap, repeat_enable;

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
	at = VERTEX.xz * vec2(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[2].xyz)) + vec2(0.0, (hull.z + hull.w) * 0.5 - 0.425 * (hull.z - hull.w));
	vec3 place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	on_map = place.xz;
	sight = fog_of(MODEL_MATRIX[3].xyz).y;
	mist = mist_worn(MODEL_MATRIX[3].xyz);
}

float hump(float x, float wide) { x /= wide; return exp(-x * x); }

void fragment() {
	float pace = hull.x, wide = hull.y, length_ = hull.z - hull.w;
	float s = hull.z - at.y;                       // behind the stem
	float behind = max(0.0, at.y < hull.w ? hull.w - at.y : 0.0);
	float side = at.x + bend * behind * behind;    // the way it came was a curve
	float x = abs(side), t = s / length_;
	float bubbles = texture(foam_map, on_map / 9.0).r, lace = texture(foam_map, on_map.yx / 23.0 + 0.3).r;
	float shape = wide * sqrt(clamp(t / 0.42, 0.0, 1.0));      // half the width of the hull here
	float own = pace * pace;
	// The curl at the bow, thick in front, thin beside the hull.
	float curl = hump(x - shape - 0.15 - 0.45 * t, 0.30 + 0.60 * t) * smoothstep(-0.03, 0.02, t) * smoothstep(0.95, 0.0, t);
	// The arms: rows of short crests that lie across them, each a little later than the one before it. They get wide and thin.
	float out_by = x - wide * 0.45 - 0.33 * s, apart = 1.5 + 0.055 * length_;
	float crest = pow(0.5 + 0.5 * sin((s * 0.62 - x * 0.95) * 6.2832 / apart + TIME * 1.5 + luck), 1.6);
	float arm = hump(out_by, 0.30 + 0.036 * s) * (0.18 + 0.82 * crest) * smoothstep(0.02, 0.30, t) * smoothstep(1.85, 0.45, t);
	// Long low waves between the arms, and the water that the screws throw up.
	float inside = smoothstep(0.0, -3.0, out_by) * smoothstep(1.0, 1.25, t) * smoothstep(1.85, 1.2, t);
	float swell = pow(0.5 + 0.5 * sin((s + 0.02 * side * side) * 6.2832 / (0.22 * length_) - TIME * 0.8), 2.0) * inside;
	float boil = hump(x, wide * (0.62 + 0.55 * behind / length_)) * smoothstep(-0.5, 0.8, hull.w + 0.6 - at.y) * smoothstep(0.80, 0.0, behind / length_);
	float near = clamp(max(max(curl * mix(pace, own, 0.5) * 1.15, arm * own * 1.05), boil * pace * 0.80), 0.0, 1.0);
	float foam = smoothstep(1.0 - near, 1.40 - near, 0.22 + 0.62 * bubbles + 0.30 * lace) * smoothstep(0.0, 0.25, near);
	foam = max(foam, 0.11 * swell * own * smoothstep(0.35, 0.75, lace));
	ALBEDO = vec3(0.80, 0.86, 0.86) * (1.0 - mist);
	ALPHA = foam * 0.92 * smoothstep(0.35, 0.8, sight) * (1.0 - 0.6 * mist);
	ROUGHNESS = 0.8;
	EMISSION = mist_colour.rgb * mist;
	if (night.x > 0.0) EMISSION += ALBEDO * lamps(on_map) * 0.6 + vec3(0.02, 0.05, 0.06) * night.x;
}
