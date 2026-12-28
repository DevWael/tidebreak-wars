shader_type spatial;
#include "res://coast_powers.gdshaderinc"
#include "res://weather.gdshaderinc"

// The ground of the coast, as on a table: tools/coast/land.py made it. The cut sides of the table show its layers.
uniform sampler2D colour_map : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D height_map : filter_linear, repeat_disable;     // in m
uniform sampler2D grain : filter_linear_mipmap, repeat_enable;
uniform sampler2D cloud_map2 : filter_linear_mipmap, repeat_enable;
uniform float level;
uniform float cloud_shade = 0.35;
varying vec3 place;
varying float side;

void vertex() { place = VERTEX; side = 1.0 - COLOR.r; }

float high(vec2 at) { return texture(height_map, at / coast_size).r; }

void fragment() {
	vec2 at = place.xz;
	if (side > 0.01) {
		float strata = sin(place.y * 2.1 + 1.6 * sin(at.x * 0.05 + at.y * 0.07)) * 0.5 + 0.5;
		ALBEDO = mix(vec3(0.050, 0.038, 0.028), vec3(0.120, 0.090, 0.060), strata) * smoothstep(-15.0, 0.0, place.y);
		ROUGHNESS = 0.95;
	} else {
		float e = 0.7, h = high(at);
		vec3 up = normalize(vec3(high(at - vec2(e, 0.0)) - high(at + vec2(e, 0.0)), 2.0 * e, high(at - vec2(0.0, e)) - high(at + vec2(0.0, e))));
		NORMAL = normalize((VIEW_MATRIX * vec4(up, 0.0)).xyz);
		vec3 colour = texture(colour_map, at / coast_size).rgb;
		float speck = texture(grain, at / 9.0).r - 0.5, speck2 = texture(grain, at / 37.0).r - 0.5;
		colour *= 1.0 + 0.34 * speck + 0.22 * speck2;
		float wet = smoothstep(level + 0.75, level + 0.05, h);
		colour *= mix(1.0, 0.62, wet);
		float below = level - h;
		if (below > 0.0) colour += colour * 1.4 * smoothstep(0.62, 0.85, texture(grain, at / 6.0 + TIME * 0.012).r) * smoothstep(0.0, 0.2, below) * smoothstep(2.5, 0.3, below);

		int region = int(texture(region_map, at / coast_size).r * 255.0 + 0.5);
		vec3 marks = texture(marks_map, at / coast_size).rgb;
		vec4 power = power_at(at, region);
		float dry = smoothstep(level - 0.3, level + 0.3, h), edge = marks.b * 25.0;
		float bright = dot(colour, vec3(0.3, 0.55, 0.15));
		float strong = 1.0 - min(colour.r, min(colour.g, colour.b)) / max(0.02, max(colour.r, max(colour.g, colour.b)));
		float sandy = smoothstep(0.22, 0.45, strong) * smoothstep(0.12, 0.35, bright);
		colour = mix(colour, vec3(bright), 0.6 * sandy * dry); // a little blue on orange sand would be grey, so the sand steps back first
		float stays = mix(1.0, 0.45, dim * (1.0 - clamp(lit[region], 0.0, 1.0)));
		// The ground keeps its own look. The colour of the power lies over it like glass, and thick along the border.
		colour = mix(colour, (power.rgb * 1.35 + 0.02) * (0.02 + 0.85 * bright), min(0.72, mix(0.30, 0.55, max(night.x, night.y * 0.6)) + 0.42 * sandy) * dry);
		float coastal = smoothstep(6.0, 1.0, h - level) * 0.75, rim = max(0.45 * smoothstep(22.0, 5.0, edge) + 0.55 * smoothstep(8.0, 1.0, edge), coastal) * dry, line = smoothstep(1.5, 0.7, edge) * smoothstep(0.15, 0.45, edge) * dry;
		colour = mix(colour, power.rgb * 0.55, 0.72 * rim);
		float breath = 0.5 + 0.5 * sin(TIME * 3.0 - edge * 0.9);
		float shadow = 1.0 - cloud_shade * smoothstep(0.34, 0.60, texture(cloud_map2, (at + TIME * vec2(2.6, 1.0)) / 520.0).r);
		ALBEDO = colour * stays * shadow;
		vec3 glow = power.rgb * (0.50 * line + 0.10 * rim) * stays;
		glow += mix(power.rgb, vec3(1.0, 0.92, 0.70), 0.45) * clamp(lit[region], 0.0, 1.0) * (0.12 + 0.55 * breath) * smoothstep(4.5, 0.3, edge) * dry;
		glow += (power.rgb * 0.10 + 0.02) * max(0.0, lit[region] - 1.0) * dry;
		glow += (mix(power.rgb, vec3(1.0, 0.95, 0.85), 0.32) * 2.3) * power.w * dry;
		if (night.x + night.y > 0.0) glow += (colour * 1.6 + LAMP * 0.10) * lamps(at) * dry;
		EMISSION = glow;
		ROUGHNESS = mix(0.93, 0.5, wet);
		SPECULAR = 0.25;
	}
}
