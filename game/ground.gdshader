shader_type spatial;

// Sand, grass, rock and reef, mixed by what Landscape painted. The water level makes the sand dark and shiny.
uniform sampler2DArray colour_layers : source_color, filter_linear_mipmap_anisotropic, repeat_enable; // A: height
uniform sampler2DArray detail_layers : filter_linear_mipmap_anisotropic, repeat_enable; // normal, normal, roughness, shade
uniform sampler2D layer_map : filter_linear, repeat_disable;  // texture patches, grass, rock, reef; the rest is sand
uniform sampler2D shape_map : filter_linear, repeat_disable;  // height, patches, shade, slope
uniform sampler2D trails : filter_linear, repeat_disable;     // tracks, foam
uniform sampler2D foam_map : filter_linear_mipmap, repeat_enable;
uniform vec4 world;      // corner and size of the painted world
uniform vec2 map_size;
uniform float level;     // height of the water in m
uniform float wet_line;  // the sand is still wet up to here
uniform float preview;   // 1 while the player looks at the tide preview
uniform float warning;   // 0 to 1, pulses before the flats flood
uniform bool full = true; // the Water setting: light on the seabed
varying vec3 place;
#include "res://fog.gdshaderinc"
#include "res://chart.gdshaderinc"

void vertex() { place = VERTEX; }

const vec3 GRASS = vec3(0.175, 0.215, 0.070); // its average
struct Soil { vec4 colour; vec4 detail; };

// Shows the texture shifted and turned in another way for each number.
Soil turned(vec2 uv, vec2 dx, vec2 dy, float n, float patch) {
	float angle = patch * 2.4 + 0.6;
	mat2 turn = mat2(vec2(cos(angle), sin(angle)), vec2(-sin(angle), cos(angle)));
	vec3 where = vec3(turn * uv + patch * vec2(0.37, 0.61), n);
	Soil s = Soil(textureGrad(colour_layers, where, turn * dx, turn * dy), textureGrad(detail_layers, where, turn * dx, turn * dy));
	// The grass has dark holes as big as a tank, which repeat. Its blurred self takes them out and leaves the blades.
	if (n == 1.0) s.colour.rgb += 0.85 * (GRASS - textureGrad(colour_layers, where, vec2(0.06, 0.0), vec2(0.0, 0.06)).rgb);
	s.detail.rg = (s.detail.rg - 0.5) * turn + 0.5;
	return s;
}

// Every irregular patch of ground turns the texture in its own way, so the eye finds no grid. Only the narrow
// border between two patches needs both.
Soil soil(vec2 uv, vec2 dx, vec2 dy, float n, float patch, float part) {
	if (part <= 0.0) return turned(uv, dx, dy, n, patch);
	Soil b = turned(uv, dx, dy, n, patch + 1.0);
	if (part >= 1.0) return b;
	Soil a = turned(uv, dx, dy, n, patch);
	return Soil(mix(a.colour, b.colour, part), mix(a.detail, b.detail, part));
}

void fragment() {
	// Nobody has been here yet: the ground is an old chart, and nothing else of it is worked out.
	vec2 fog = fog_at(place.xz);
	float covered = fog.x > 0.9 ? 0.0 : chart_cover(fog.x, place.xz);
	vec3 sheet = covered > 0.0 ? chart(on_sheet(place, CAMERA_POSITION_WORLD)) : vec3(0.0);
	if (covered >= 1.0) {
		ALBEDO = vec3(0.0);
		EMISSION = sheet;
		ROUGHNESS = 1.0;
		SPECULAR = 0.0;
	} else {
	vec2 at = (place.xz - world.xy) / world.zw;
	vec4 share = texture(layer_map, at), shape = texture(shape_map, at);
	float patches = share.x * 6.0, patch = floor(patches), part = smoothstep(0.3, 0.7, fract(patches));
	share.x = max(0.0, 1.0 - share.y - share.z - share.w);
	if (level - place.y > 4.3) share = vec4(0.0); // the sea is opaque here, so nobody sees this ground
	vec3 up = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
	float height = place.y;

	// Rock on cliffs is laid on from the side, so it does not stretch.
	vec2 side = up.y > 0.8 ? place.xz : abs(up.x) > abs(up.z) ? vec2(place.z, -height * 1.3) : vec2(place.x, -height * 1.3);
	vec2 uv = place.xz / 5.2, dx = dFdx(uv), dy = dFdy(uv), rock_dx = dFdx(place.xz) / 7.0, rock_dy = dFdy(place.xz) / 7.0;

	// The higher layer wins at the border: sand lies in the cracks of the rock. Layers that are not here cost nothing.
	vec4 lift = vec4(0.0), detail = vec4(0.0);
	vec3 sand = vec3(0.0), grass = vec3(0.0), rock = vec3(0.0), reef = vec3(0.0);
	vec4 sand_d = vec4(0.0), grass_d = vec4(0.0), rock_d = vec4(0.0), reef_d = vec4(0.0);
	// From far away the texture would show as blotches, so there the large patches take over.
	float close = smoothstep(260.0, 70.0, -VERTEX.z);
	float earth = smoothstep(2.6, 4.5, height);                          // bare ground high up is brown, the beach is pale
	float damp = smoothstep(1.35, 0.85, height + 0.25 * shape.y);        // the flats never dry completely
	if (share.x > 0.02) {
		Soil s = soil(uv, dx, dy, 0.0, patch, part);
		sand = mix(vec3(0.40, 0.31, 0.20), s.colour.rgb, 0.45 + 0.4 * close) * mix(mix(vec3(1.38, 1.36, 1.38), vec3(0.97, 0.96, 0.97), damp), vec3(0.92, 0.80, 0.68), earth);
		sand_d = s.detail;
		lift.x = s.colour.a * 0.33 + share.x * 1.4;
	}
	if (share.y > 0.02) {
		Soil s = soil(uv, dx, dy, 1.0, patch, part);
		// Fresh green, olive and straw, in large soft patches.
		vec3 tint = mix(vec3(0.62, 0.76, 0.70), vec3(1.14, 0.94, 0.92), clamp(0.5 + 1.1 * shape.y, 0.0, 1.0));
		grass = mix(GRASS, max(s.colour.rgb, vec3(0.02)), 0.35 + 0.5 * close) * tint;
		grass_d = s.detail;
		lift.y = s.colour.a * 1.1 - 0.25 + share.y * 1.4;
	}
	if (share.z > 0.02) {
		vec4 c = textureGrad(colour_layers, vec3(side / 7.0, 2.0), rock_dx, rock_dy);
		// Seaweed and slime mark how high the sea comes.
		rock = c.rgb * mix(vec3(1.62, 1.52, 1.38), vec3(0.90, 0.94, 0.76), smoothstep(3.4, 2.8, height + 0.5 * shape.y) * step(up.y, 0.9));
		rock_d = textureGrad(detail_layers, vec3(side / 7.0, 2.0), rock_dx, rock_dy);
		lift.z = c.a * 0.6 + share.z * 1.4;
	}
	if (share.w > 0.02) {
		Soil s = soil(uv, dx, dy, 2.0, patch, part);
		reef = mix(vec3(0.17, 0.14, 0.10), s.colour.rgb, 0.8) * vec3(1.20, 1.10, 0.98);
		reef_d = s.detail;
		lift.w = s.colour.a * 0.9 + share.w * 1.4;
	}
	float top = max(max(lift.x, lift.y), max(lift.z, lift.w));
	vec4 mixed = max(lift - (top - 0.28), vec4(0.0));
	mixed /= dot(mixed, vec4(1.0));
	vec3 colour = sand * mixed.x + grass * mixed.y + rock * mixed.z + reef * mixed.w;
	detail = sand_d * mixed.x + grass_d * mixed.y + rock_d * mixed.z + reef_d * mixed.w;
	colour *= (1.0 + 0.10 * shape.y) * mix(1.0, shape.z, 0.8) * mix(1.0, detail.a, 0.6);

	vec2 on_map = place.xz / map_size;
	float inside = step(0.0, min(min(on_map.x, on_map.y), min(1.0 - on_map.x, 1.0 - on_map.y)));
	float track = texture(trails, on_map).r * inside * (1.0 - mixed.z);
	colour *= 1.0 - 0.55 * track * (0.75 + 0.25 * step(0.4, fract(dot(place.xz, vec2(1.1, 0.9)))));

	float wet = smoothstep(wet_line + 0.18, wet_line - 0.12, height + 0.08 * shape.y);
	colour *= mix(1.0, 0.68, wet) * mix(1.0, 0.72, smoothstep(level + 0.34, level + 0.10, height + 0.06 * shape.y)); // darkest where waves still reach
	float rough = mix(detail.b, 0.45, wet);

	float below = level - height;
	if (full && below > 0.0) {
		// Light dances on the ground under shallow water.
		float glint = min(texture(foam_map, place.xz / 13.0 + TIME * vec2(0.013, 0.009)).r, texture(foam_map, place.zx / 11.0 - TIME * vec2(0.011, 0.014)).r);
		colour += colour * 2.2 * glint * smoothstep(0.0, 0.3, below) * smoothstep(3.0, 0.4, below);
	}

	// Ground a tank can use now, but not at Flood.
	float stripe = smoothstep(0.55, 0.60, fract((place.x + place.z) / 7.0)) * inside;
	float floods = step(height, 1.8) * step(level - 1.2, height) * stripe;
	colour = mix(colour, vec3(0.01, 0.11, 0.62), floods * preview * 0.88);
	colour = mix(colour, vec3(0.72, 0.09, 0.01), floods * warning * 0.6);
	// Outside the map it is a little darker, so the border is clear.
	float outside = max(max(-place.x, place.x - map_size.x), max(-place.z, place.z - map_size.y));
	colour *= mix(1.0, 0.72, smoothstep(0.0, 6.0, outside));
	if (fog.x < 0.9) colour = fresh_ink(colour, fog.x, place.xz);
	colour = remembered(colour, fog.y);

	ALBEDO = colour * (1.0 - covered);
	EMISSION = sheet * covered;
	NORMAL_MAP = vec3(mix(detail.rg, vec2(0.5), 0.5 * wet * (1.0 - mixed.z)), 1.0);
	NORMAL_MAP_DEPTH = 1.1 - 0.5 * mixed.x;
	ROUGHNESS = clamp(rough, 0.3, 1.0);
	SPECULAR = mix(0.2, 0.4, wet) * (1.0 - covered);
	AO = mix(1.0, shape.z, 0.6);
	}
}
