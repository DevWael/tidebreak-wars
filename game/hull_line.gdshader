shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_disabled, shadows_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"

// The line where a hull meets the sea: a wet dark edge and foam that comes and goes with the swell, also when the ship lies at anchor. Of a submarine
// it lies around the tower; its body is in hull_below.gdshader. One flat piece for each ship. See Sailing.Line.cs.
// INSTANCE_CUSTOM: half the width at the water, the stem, the stern, and how much of the body lies under the surface, 0 to 1. COLOR.r: its speed, COLOR.g: a number of its own, COLOR.b: how it turns, from 0 to 1 with 0.5 for straight on, COLOR.a: how hard it brakes.
uniform sampler2D sea_foam : filter_linear_mipmap, repeat_enable;
varying vec2 at;
varying vec2 on_map;
varying flat vec4 hull;
varying flat vec2 leeward; // where the wind blows to, seen from the ship
varying flat vec4 told;
varying flat float sight;
varying flat float mist;

void vertex() {
	hull = INSTANCE_CUSTOM;
	told = vec4(COLOR.rg, COLOR.b * 2.0 - 1.0, COLOR.a);
	leeward = vec2(dot(normalize(MODEL_MATRIX[0].xz), vec2(0.94, 0.34)), dot(normalize(MODEL_MATRIX[2].xz), vec2(0.94, 0.34)));
	at = VERTEX.xz * vec2(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[2].xyz));
	on_map = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
	sight = fog_of(MODEL_MATRIX[3].xyz).y;
	mist = mist_worn(MODEL_MATRIX[3].xyz);
}

// The level of the picture that the card would take itself. It is worked out before any branch, so a look may be left out; see Budget.cs for why not by textureGrad.
float level_of(vec2 x, vec2 y) { return 0.5 * log2(max(max(dot(x, x), dot(y, y)), 1e-12)); }

// How far a place is outside of a hull, about in m: sharp in front, a little narrower behind.
float outside(vec2 p, float wide, float half_) {
	float t = clamp((half_ - p.y) / (2.0 * half_), 0.0, 1.0);
	float shape = wide * sqrt(clamp(t / 0.40, 0.0, 1.0)) * mix(1.0, 0.80, smoothstep(0.7, 1.0, t));
	float beside = (abs(p.x) - shape) * mix(0.72, 1.0, smoothstep(0.0, 0.3, t)), ahead = abs(p.y) - half_;
	return ahead > 0.0 ? length(vec2(max(0.0, beside), ahead)) : max(beside, ahead);
}

void fragment() {
	float half_ = 0.5 * (hull.y - hull.z), luck = told.g * 40.0;
	float off = outside(at, hull.x, half_);
	if (off > 3.1) discard; // neither foam nor rings reach farther
	// The wind blows as the smoke does (shots.gdshader): on the weather side the water breaks against the hull, in the lee it is calm.
	float weather_side = clamp(0.5 - 0.62 * dot(leeward, vec2(sign(at.x), 0.0)) * smoothstep(0.0, 0.6, abs(at.x)), 0.0, 1.0);
	vec2 drift = vec2(0.03, 0.02) * sin(TIME * 0.5 + luck), pattern = texture(sea_foam, on_map / 9.0 + drift).rb;
	vec2 pulled = vec2(dot(on_map, vec2(0.94, 0.34)) / 13.0, dot(on_map, vec2(-0.34, 0.94)) / 4.2);
	float size = log2(float(textureSize(sea_foam, 0).x)), level = level_of(dFdx(on_map), dFdy(on_map)) + size, level_pulled = level_of(dFdx(pulled), dFdy(pulled)) + size;
	// The sea breathes along the side: it is higher at the bow, then at the stern.
	float swell = 0.5 + 0.5 * sin(TIME * 1.1 + luck + at.y * 0.22 + 1.5 * pattern.y), late = 0.5 + 0.5 * sin(TIME * 1.1 - 1.5 + luck + at.y * 0.22 + 1.5 * pattern.y);
	// Never as wide everywhere: it gathers in some places, at the bow and at the stern, and is quite gone in others.
	float ends = smoothstep(0.55, 1.0, abs(at.y) / half_), gathers = smoothstep(0.30, 0.72, texture(sea_foam, vec2(at.y / 46.0 + luck, sign(at.x) * 0.21 + luck * 0.37 + TIME * 0.006)).b + 0.22 * ends);
	float strong = mix(0.85, 1.0, smoothstep(0.0, 0.3, told.r)) * mix(0.45, 1.15, weather_side) * mix(1.0, 1.25, hull.w) + 0.4 * told.r;
	// A hull that turns pushes water away with its bow to the one side and with its stern to the other. One that brakes runs into its own wave.
	strong += 1.3 * abs(told.z) * smoothstep(0.15, 0.85, at.y / half_ * sign(at.x) * sign(told.z)) + 1.5 * told.w * smoothstep(-0.2, 0.9, at.y / half_);
	gathers = max(gathers, 0.9 * clamp(abs(told.z) * 1.5 * smoothstep(0.1, 0.7, at.y / half_ * sign(at.x) * sign(told.z)) + told.w * 2.0 * smoothstep(0.0, 0.9, at.y / half_), 0.0, 1.0));
	// The fresh foam: threads around holes, thick only right at the side. The threads get thinner outward and dissolve, they do not end.
	float reach = mix(0.7, 1.6, swell) * strong * mix(0.25, 1.35, gathers);
	reach *= mix(1.0, mix(0.5, 1.0, smoothstep(0.0, 0.3, told.r + told.w)), smoothstep(half_ - 0.5, half_ + 0.3, abs(at.y))); // none runs ahead of a hull that lies still
	float much = (1.0 - smoothstep(-0.1, reach + 0.05, off)) * smoothstep(-1.5, -0.4, off);
	// A look is only taken where it is needed: most of the piece has no fresh foam, or lies outside of the veil.
	float bubbles = much > 0.004 ? textureLod(sea_foam, on_map / 1.15 + drift * 3.0, level - 0.202).r : 0.5;
	float wide_ = mix(1.6, 3.1, late) * mix(0.6, 1.0, weather_side) * mix(0.35, 1.0, gathers);
	float lace = much > 0.004 || (off > -1.0 && off < wide_) ? textureLod(sea_foam, on_map.yx / 3.1 - drift * 2.0, level - 1.632).r : 0.5; // the rings outside need none
	float web = 0.62 * lace + 0.38 * pattern.x;
	float foam = smoothstep(0.98 - 0.62 * much, 1.24 - 0.40 * much, web + 0.14 * bubbles) * smoothstep(0.0, 0.55, much) * mix(0.55, 1.0, bubbles);
	// The old foam: a thin veil that lags behind the swell, wider, and pulled out by the wind.
	float veil = off > -1.0 && off < wide_ ? textureLod(sea_foam, pulled - drift * 1.5 + 0.37, level_pulled).r : 0.0;
	float old = smoothstep(0.52, 1.05, veil + 0.18 * lace) * (1.0 - smoothstep(0.2, wide_, off)) * smoothstep(-1.0, 0.0, off) * 0.34 * (1.0 - foam);
	// Thin rings go out from it.
	float ring = smoothstep(0.75, 1.0, sin(off * 2.6 - TIME * 1.4 + luck + pattern.y * 2.0)) * smoothstep(3.4, 0.6, off) * smoothstep(0.1, 0.6, off) * 0.12 * smoothstep(0.25, 0.8, gathers) * smoothstep(0.35, 0.65, lace);
	// Wet and dark beside the hull.
	float dark = smoothstep(1.3, -0.1, off) * 0.50;
	float white = foam * 0.86 + old, all = white + ring + dark * (1.0 - foam);
	if (all < 0.003) discard; // less than the screen can show
	ALBEDO = mix(mix(vec3(0.004, 0.018, 0.028), vec3(0.34, 0.50, 0.53), ring / all), mix(vec3(0.33, 0.45, 0.47), vec3(0.66, 0.73, 0.74), foam * mix(0.5, 1.0, bubbles)), clamp(white / all, 0.0, 1.0)) * (1.0 - mist);
	ALPHA = clamp(all, 0.0, 1.0) * smoothstep(0.35, 0.8, sight) * (1.0 - 0.6 * mist);
	ROUGHNESS = 0.7;
	EMISSION = mist_colour.rgb * mist;
	if (night.x > 0.0) EMISSION += ALBEDO * lamps(on_map) * 0.6 + vec3(0.028, 0.085, 0.10) * night.x * foam;
}
