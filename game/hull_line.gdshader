shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_disabled, shadows_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"

// The line where a hull meets the sea: a wet dark edge and foam that comes and goes with the swell, also when the ship lies at anchor. Of a submarine one sees
// the whole body dark through the water. One flat piece for each ship. See Sailing.Line.cs.
// INSTANCE_CUSTOM: half the width at the water, the stem, the stern, and how much of the body lies under the surface, 0 to 1. COLOR.r: its speed, COLOR.g: a number of its own, COLOR.b: how long all of it is.
uniform sampler2D sea_foam : filter_linear_mipmap, repeat_enable;
varying vec2 at;
varying vec2 on_map;
varying flat vec4 hull;
varying flat vec3 told;
varying flat float sight;
varying flat float mist;

void vertex() {
	hull = INSTANCE_CUSTOM;
	told = COLOR.rgb;
	at = VERTEX.xz * vec2(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[2].xyz));
	on_map = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
	sight = fog_of(MODEL_MATRIX[3].xyz).y;
	mist = mist_worn(MODEL_MATRIX[3].xyz);
}

// How far a place is outside of a hull, about in m: sharp in front, a little narrower behind.
float outside(vec2 p, float wide, float half_) {
	float t = clamp((half_ - p.y) / (2.0 * half_), 0.0, 1.0);
	float shape = wide * sqrt(clamp(t / 0.40, 0.0, 1.0)) * mix(1.0, 0.80, smoothstep(0.7, 1.0, t));
	float beside = abs(p.x) - shape, ahead = abs(p.y) - half_;
	return ahead > 0.0 ? length(vec2(max(0.0, abs(p.x) - 0.5 * shape), ahead)) : beside * mix(0.72, 1.0, smoothstep(0.0, 0.3, t));
}

void fragment() {
	float half_ = 0.5 * (hull.y - hull.z), luck = told.g * 40.0;
	float off = outside(at, hull.x, half_);
	vec2 pattern = texture(sea_foam, on_map / 9.0 + vec2(0.03, 0.02) * sin(TIME * 0.5 + luck)).rb;
	// The sea breathes along the side: it is higher at the bow, then at the stern.
	float swell = 0.5 + 0.5 * sin(TIME * 1.1 + luck + at.y * 0.22 + 1.5 * pattern.y);
	float reach = mix(0.35, 0.95, swell) * mix(1.0, 1.7, hull.w) + 0.5 * told.r;
	float band = smoothstep(reach, 0.0, off) * smoothstep(-1.5, -0.4, off);
	float foam = smoothstep(1.02 - band, 1.30 - band, pattern.x + 0.22 * swell) * step(0.02, band);
	// Thin rings go out from it.
	float ring = smoothstep(0.75, 1.0, sin(off * 2.6 - TIME * 1.4 + luck + pattern.y * 2.0)) * smoothstep(3.4, 0.6, off) * smoothstep(0.1, 0.6, off) * 0.16;
	// Wet and dark beside the hull, and the body that lies below.
	float dark = smoothstep(1.3, -0.1, off) * 0.42;
	float below = smoothstep(1.1, -0.7, outside(at, told.b * 0.105, told.b * 0.5)) * hull.w * 0.74;
	dark = max(dark, below);
	float all = max(foam * 0.9 + ring + dark * (1.0 - foam), 0.001);
	ALBEDO = mix(mix(vec3(0.004, 0.018, 0.028), vec3(0.34, 0.50, 0.53), ring / all), vec3(0.74, 0.81, 0.82), clamp(foam * 0.9 / all, 0.0, 1.0)) * (1.0 - mist);
	ALPHA = clamp(all, 0.0, 1.0) * smoothstep(0.35, 0.8, sight) * (1.0 - 0.6 * mist);
	ROUGHNESS = 0.7;
	EMISSION = mist_colour.rgb * mist;
	if (night.x > 0.0) EMISSION += ALBEDO * lamps(on_map) * 0.6 + vec3(0.015, 0.035, 0.045) * night.x * foam;
}
