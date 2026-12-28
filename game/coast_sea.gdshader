shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_disabled;
#include "res://coast_powers.gdshaderinc"
#include "res://weather.gdshaderinc"

// The sea around the coast: the colours of water.gdshader, with waves of a map and not of a battle. It rises and falls all the time.
uniform sampler2D height_map : filter_linear, repeat_disable;
uniform sampler2D foam_map : filter_linear_mipmap, repeat_enable;
uniform sampler2D grain : filter_linear_mipmap, repeat_enable;
uniform sampler2D floes : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D cloud_map2 : filter_linear_mipmap, repeat_enable;
uniform sampler2DArray waves : filter_linear_mipmap, repeat_enable;
uniform float level;
uniform vec3 to_sun;
uniform float cloud_shade = 0.35;
varying vec3 place;

void vertex() { place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

vec3 wave(vec2 uv, float speed) {
	float frame = TIME * speed;
	return mix(texture(waves, vec3(uv, mod(floor(frame), 16.0))), texture(waves, vec3(uv, mod(floor(frame) + 1.0, 16.0))), fract(frame)).rgb;
}

void fragment() {
	vec2 at = place.xz, uv = at / coast_size;
	float h = texture(height_map, uv).r, depth = level - h;
	if (depth < 0.0) discard;
	float uneven = texture(grain, at / 150.0).r * 2.0 - 1.0;
	float calm = smoothstep(0.0, 1.4, depth);
	vec3 big = wave(at / 34.0, 2.0), small = wave(vec2(-at.y, at.x) / 13.0 + 0.37, 2.6);
	// Wind comes in gusts: between them the sea is smooth. That also hides that the waves are one small picture over and over.
	float gust = smoothstep(0.42, 0.74, texture(cloud_map2, at.yx / 310.0 + TIME * vec2(0.004, 0.0015)).r + 0.22 * uneven);
	vec3 wide = wave(mat2(vec2(0.82, 0.57), vec2(-0.57, 0.82)) * at / 57.0, 1.5);
	big = mix(big, wide, 0.5 + 0.3 * uneven);
	vec2 lean = ((big.rg - 0.5) * 0.8 + (small.rg - 0.5) * 0.8) * mix(0.3, 1.0, calm) * (0.55 + 0.6 * gust);
	NORMAL_MAP = vec3(0.5 + lean, 1.0);
	vec3 wade = vec3(0.035, 0.235, 0.235), sail = vec3(0.007, 0.092, 0.120), deep = vec3(0.003, 0.026, 0.058);
	vec3 colour = mix(mix(wade, sail, smoothstep(0.5, 2.6, depth)), deep, smoothstep(4.0, 12.0, depth + 1.2 * uneven));
	colour *= 1.0 + 0.22 * uneven * smoothstep(1.0, 3.0, depth) + 0.9 * (lean.x + lean.y) * calm;
	float cover = mix(0.22, 0.84, smoothstep(0.0, 1.3, depth));
	cover = mix(cover, 0.98, smoothstep(1.6, 5.0, depth));

	// Surf that comes in, and a white line where the sea ends.
	float bubbles = texture(foam_map, at / 11.0 + 0.02 * vec2(sin(TIME * 0.5), cos(TIME * 0.4))).r, lace = texture(foam_map, at.yx / 29.0 - TIME * 0.004).r;
	float e = 1.0, steep = length(vec2(texture(height_map, (at + vec2(e, 0.0)) / coast_size).r - texture(height_map, (at - vec2(e, 0.0)) / coast_size).r, texture(height_map, (at + vec2(0.0, e)) / coast_size).r - texture(height_map, (at - vec2(0.0, e)) / coast_size).r)) / (2.0 * e);
	float shore = depth / max(steep, 0.05);
	float foam = smoothstep(1.9 + lace, 0.2, shore) * (0.30 + 0.7 * bubbles);
	float roll = fract(shore / 7.0 + TIME * 0.10 + 1.6 * uneven);
	foam += 0.38 * smoothstep(0.74, 0.97, roll) * smoothstep(13.0, 3.0, shore) * smoothstep(0.30, 0.75, 0.6 * lace + 0.6 * bubbles);
	foam += 0.30 * gust * smoothstep(0.46, 0.90, big.b * (0.6 + 0.8 * lace)) * smoothstep(3.0, 7.0, depth);
	foam = clamp(foam, 0.0, 1.0);

	vec3 marks = texture(marks_map, uv).rgb;
	float iced = 0.0;
	if (marks.g > 0.03) {
		vec2 drift = 1.5 * vec2(sin(TIME * 0.05 + uneven * 2.0), cos(TIME * 0.04 + uneven * 3.0));
		vec4 floe = texture(floes, (at + drift) / 52.0);
		iced = smoothstep(0.03, 0.05, floe.r) * smoothstep(0.30, 0.45, marks.g + 0.45 * (floe.g - 0.5));
		vec3 ice = mix(vec3(0.24, 0.45, 0.55), vec3(0.70, 0.78, 0.84), smoothstep(0.2, 0.8, floe.b + 0.3 * uneven + 0.2));
		colour = mix(colour, ice, iced);
		foam *= 1.0 - iced;
	}

	// Whose waters these are: a breath of colour along the shore, and a dotted border at sea.
	int region = int(texture(region_map, uv).r * 255.0 + 0.5);
	vec4 power = power_at(at, region);
	float edge = marks.b * 25.0, near = smoothstep(5.5, 0.6, depth) * (1.0 - iced);
	float stays = mix(1.0, 0.55, dim * (1.0 - clamp(lit[region], 0.0, 1.0)));
	colour = mix(colour, power.rgb * 0.30, 0.34 * near);
	float dots = smoothstep(1.05, 0.55, edge) * smoothstep(0.42, 0.58, fract((at.x + at.y) / 6.0 + 0.5 * sin(at.x * 0.08))) * 0.75;
	colour = mix(colour, vec3(0.62, 0.78, 0.84), 0.45 * dots * (1.0 - iced));
	float shadow = 1.0 - 0.8 * cloud_shade * smoothstep(0.34, 0.60, texture(cloud_map2, (at + TIME * vec2(2.6, 1.0)) / 520.0).r);

	vec3 look = normalize(CAMERA_POSITION_WORLD - place), half_way = normalize(look + to_sun);
	float spark = smoothstep(0.955, 0.995, dot(normalize(vec3(lean.x, 0.8, lean.y)), half_way)) * smoothstep(0.25, 0.75, bubbles) * (0.35 + 0.65 * lace) * gust * smoothstep(0.35, 0.8, lace + 0.3 * uneven);
	colour = mix(colour, vec3(0.80, 0.86, 0.86), foam);
	ALBEDO = colour * stays * shadow;
	ALPHA = clamp(max(mix(cover, 0.95, foam), iced), 0.0, 1.0) * smoothstep(0.0, 0.05, depth);
	vec3 glow = vec3(1.0, 0.95, 0.84) * spark * calm * (1.0 - foam) * 0.6 * (1.0 - night.x) * stays * shadow;
	glow += (mix(power.rgb, vec3(1.0, 0.95, 0.85), 0.5) * 1.2) * power.w * near;
	glow += power.rgb * clamp(lit[region], 0.0, 1.0) * 0.10 * near;
	if (night.x + night.y > 0.0) {
		vec3 light = lamps(at + lean * 7.0);
		glow += light * (colour + vec3(0.06)) * 1.2;
		float road = max(0.0, dot(normalize(vec3(lean.x * 0.55, 1.0, lean.y * 0.55)), normalize(look + night_moon.xyz)));
		glow += mix(MOON, EVENING, night.y) * night.z * (0.012 * pow(road, 80.0) + 0.16 * pow(road, 900.0) * lace * lace * gust) * calm * (1.0 - foam);
	}
	EMISSION = glow;
	ROUGHNESS = 0.25;
}
