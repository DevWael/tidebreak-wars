shader_type spatial;
#include "res://fog.gdshaderinc"
#include "res://chart.gdshaderinc"

// The map says which colour every metre of ground has, as from an aeroplane, and which materials lie there. The
// materials add what the eye sees from near: grains, blades, bumps. The water level makes the ground dark and shiny.
uniform sampler2D land_colour : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D share_0 : filter_linear, repeat_disable;    // how much of the materials 0 to 3 of this map
uniform sampler2D share_1 : filter_linear, repeat_disable;    // and of 4 to 7
uniform int palette[8];                                       // which of the sixteen materials they are, or -1
uniform sampler2DArray colour_layers : filter_linear_mipmap_anisotropic, repeat_enable; // brightness (0.5: as around it), height
uniform sampler2DArray detail_layers : filter_linear_mipmap_anisotropic, repeat_enable; // normal, normal, roughness, shade
uniform sampler2D shape_map : filter_linear, repeat_disable;  // height, slope
uniform sampler2D shade_map : filter_linear, repeat_disable;  // dark in hollows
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

void vertex() { place = VERTEX; }

// For each material: metres that one picture covers, how strong its pattern and its bumps are.
//                            sand  grass rock  wet   mud   rippl soil  mead  snow  ice   fores pavin deser grave salt  jungl
const float WIDE[16] = {      5.2,  5.2,  7.0,  5.2,  9.0,  7.0,  6.0,  8.0,  7.0,  14.0, 6.0,  3.6,  9.0,  5.0,  8.0,  7.0};
const float PATTERN[16] = {   1.0,  1.0,  0.9,  0.9,  1.0,  1.0,  0.9,  1.0,  0.5,  0.9,  0.9,  0.9,  0.8,  0.7,  0.9,  0.9};
const float BUMPS[16] = {     0.6,  1.0,  1.1,  0.9,  0.8,  1.0,  1.0,  0.9,  0.6,  0.5,  1.0,  1.0,  0.9,  1.0,  0.9,  1.0};
struct Soil { vec4 colour; vec4 detail; };

// Shows the texture shifted and turned in another way for each number.
Soil turned(vec2 uv, vec2 dx, vec2 dy, float n, float patch) {
	float angle = patch * 2.4 + 0.6;
	mat2 turn = mat2(vec2(cos(angle), sin(angle)), vec2(-sin(angle), cos(angle)));
	vec3 where = vec3(turn * uv + patch * vec2(0.37, 0.61), n);
	Soil s = Soil(textureGrad(colour_layers, where, turn * dx, turn * dy), textureGrad(detail_layers, where, turn * dx, turn * dy));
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
	vec3 land = texture(land_colour, at).rgb;
	vec4 some = texture(share_0, at), more = texture(share_1, at);
	float shade = texture(shade_map, at).r * 1.99, uneven = texture(paper_map, place.xz / 190.0).r - 0.5;
	float patches = texture(paper_map, place.zx / 113.0).r * 9.0, patch = floor(patches), part = smoothstep(0.3, 0.7, fract(patches));
	bool hidden = level - place.y > 4.3; // the sea is opaque here, so nobody sees this ground
#ifdef WITHOUT_MATERIALS // for the speed test: see SpeedTest.cs
	hidden = true;
#endif
#ifdef WITHOUT_BLENDING
	part = step(0.5, part);
#endif
	vec3 up = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
	float height = place.y;

	// On cliffs the ground is laid on from the side, so it does not stretch.
	vec2 uv = up.y > 0.8 ? place.xz : abs(up.x) > abs(up.z) ? vec2(place.z, -height * 1.3) : vec2(place.x, -height * 1.3), dx = dFdx(place.xz), dy = dFdy(place.xz);

	// The higher material wins at the border: sand lies in the cracks of the rock. Materials that are not here cost nothing.
	float lift[8], top = 0.0;
	Soil found[8];
	for (int n = 0; n < 8; n++) {
		float share = n < 4 ? some[n] : more[n - 4];
		lift[n] = -9.0;
		if (share < 0.03 || palette[n] < 0 || hidden) continue;
		int kind = palette[n];
		found[n] = soil(uv / WIDE[kind], dx / WIDE[kind], dy / WIDE[kind], float(kind), patch, part);
		lift[n] = found[n].colour.a * 0.7 + share * 1.5;
		top = max(top, lift[n]);
	}
	float close = smoothstep(330.0, 60.0, -VERTEX.z), all = 0.0, bumps = 0.0; // from far away the pattern would show as blotches
	vec3 bright = vec3(0.0);
	vec4 detail = vec4(0.0);
	for (int n = 0; n < 8; n++) {
		float weight = max(0.0, lift[n] - (top - 0.30));
		if (weight <= 0.0) continue;
		int kind = palette[n];
		vec3 grain = found[n].colour.rgb * 2.0;
		bright += weight * mix(vec3(1.0), grain * grain, PATTERN[kind] * (0.35 + 0.65 * close));
		detail += weight * found[n].detail;
		bumps += weight * BUMPS[kind];
		all += weight;
	}
	if (all > 0.0) { bright /= all; detail /= all; bumps /= all; } else { bright = vec3(1.0); detail = vec4(0.5, 0.5, 1.0, 1.0); }
	// The colours of the map are a metre wide. In between, soft specks of all sizes keep the ground from looking smeared.
	float specks = (texture(paper_map, place.xz / 31.0).r - 0.5) * 0.30 + (texture(paper_map, place.zx / 11.0 + 0.3).r - 0.5) * 0.34 * close + (texture(paper_map, place.xz / 23.0).g - 0.5) * 0.30 * close;
	bright *= 1.0 + specks;
	// The sea leaves ripples in open sand, across the way the water ran.
	float open_sand = 0.0;
	for (int n = 0; n < 8; n++) if (palette[n] == 0 || palette[n] == 5 || palette[n] == 12) open_sand += n < 4 ? some[n] : more[n - 4];
	float seen = smoothstep(190.0, 60.0, -VERTEX.z) * clamp(open_sand, 0.0, 1.0) * step(0.8, up.y);
	float wander = texture(paper_map, place.xz / 47.0).r, crest = sin((place.x * 0.62 + place.z * 0.78 + 9.0 * wander) * 5.2);
	bright *= 1.0 + 0.11 * seen * crest * smoothstep(0.35, 0.6, texture(paper_map, place.zx / 71.0).r);
	vec3 colour = land * bright * mix(1.0, shade, 0.7) * mix(1.0, detail.a, 0.5);

	vec2 on_map = place.xz / map_size;
	float inside = step(0.0, min(min(on_map.x, on_map.y), min(1.0 - on_map.x, 1.0 - on_map.y)));
	float track = texture(trails, on_map).r * inside;
	colour *= 1.0 - 0.55 * track * (0.75 + 0.25 * step(0.4, fract(dot(place.xz, vec2(1.1, 0.9)))));

	float wet = smoothstep(wet_line + 0.18, wet_line - 0.12, height + 0.10 * uneven);
	colour *= mix(1.0, 0.68, wet) * mix(1.0, 0.72, smoothstep(level + 0.34, level + 0.10, height + 0.08 * uneven)); // darkest where waves still reach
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
	NORMAL_MAP = vec3(mix(detail.rg, vec2(0.5), 0.5 * wet), 1.0);
	NORMAL_MAP_DEPTH = 1.1 * bumps;
	ROUGHNESS = clamp(rough, 0.3, 1.0);
	SPECULAR = mix(0.2, 0.4, wet) * (1.0 - covered);
	AO = mix(1.0, min(shade, 1.0), 0.6);
	}
}
