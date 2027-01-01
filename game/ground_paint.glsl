#[compute]
#version 450
// Paints one page of the ground: see GroundPages.cs. What it paints is in ground_paint.gdshaderinc, the same as in ground.gdshader.
layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;
layout(set = 0, binding = 0) uniform sampler2D land_colour;
layout(set = 0, binding = 1) uniform sampler2D share_0;
layout(set = 0, binding = 2) uniform sampler2D share_1;
layout(set = 0, binding = 3) uniform sampler2D form_map;
layout(set = 0, binding = 4) uniform sampler2DArray colour_layers;
layout(set = 0, binding = 5) uniform sampler2DArray detail_layers;
layout(set = 0, binding = 6) uniform sampler2D paper_map;
layout(set = 0, binding = 7) uniform sampler2D field_map; // LandPlan.cs
layout(set = 0, binding = 8) uniform sampler2D home_map; // LandPlan.Base.cs
layout(rgba8, set = 1, binding = 0) uniform restrict writeonly image2DArray page_colour;
layout(rgba8, set = 1, binding = 1) uniform restrict writeonly image2DArray page_form;
layout(push_constant, std430) uniform Given {
	vec4 world;       // corner and size of the painted world
	ivec4 palette[2];
	vec2 corner;      // of the page, in m
	float size;       // m for each point
	int page;
	int across;       // points along a side, with the rim
	int rim;
	float sharper;    // reading the page makes it a little softer again
	float bare;       // development only: 1 without what lies on the ground, to compare it with ground.gdshader
	int coast;        // the row in ground_home.gdshaderinc, or -1
	layout(offset = 96) vec4 place; // the remembered place that is nearest: its middle, how it is turned, how wide it is, or 0
} given;
#define PALETTE(n) given.palette[n >> 2][n & 3]
#include "one_hand_colour.gdshaderinc"
#include "ground_paint.gdshaderinc"
#include "ground_near.gdshaderinc"
#include "ground_wide.gdshaderinc"
#include "ground_home.gdshaderinc"
#include "ground_worn.gdshaderinc"
#include "ground_fields.gdshaderinc"
#include "ground_place.gdshaderinc"

const float PAGE_BUMPS = 1.2; // as in pages.gdshaderinc

void main() {
	ivec2 point = ivec2(gl_GlobalInvocationID.xy);
	if (any(greaterThanEqual(point, ivec2(given.across)))) return;
	vec2 ground = given.corner + (vec2(point - given.rim) + 0.5) * given.size, at = (ground - given.world.xy) / given.world.zw;
	vec4 form = textureLod(form_map, at, 0.0);
	vec3 up = vec3(form.y, sqrt(max(0.04, 1.0 - form.y * form.y - form.z * form.z)), form.z);
	// How far away a camera is that sees this page as fine as it is, with 1440 lines and the usual lens.
	float away = given.size * 1978.0;
	Paint p = painted(vec3(ground.x, form.x, ground.y), at, 1.0 / given.world.zw, up, form.w, given.size * given.sharper, smoothstep(330.0, 60.0, away), false, smoothstep(190.0, 60.0, away), textureLod(paper_map, ground / 31.0, log2(given.size * given.sharper) + 3.05).r);
	vec2 lean = (p.detail.rg - 0.5) * 2.0 * p.bumps;
	// What one sees from near lies on it.
	// The grains make the colour of the map lighter or darker on the whole: what lies there must follow, or it is dirt.
	vec3 usual = p.kinds.x < 0 ? vec3(1.0) : textureLod(colour_layers, vec3(0.5, 0.5, float(p.kinds.x)), 9.0).rgb * 2.0;
	float open = p.kinds.x < 0 ? 1.0 : mix(1.0, textureLod(detail_layers, vec3(0.5, 0.5, float(p.kinds.x)), 9.0).a, 0.5);
	usual = max(mix(vec3(1.0), usual * usual, p.kinds.x < 0 ? 0.0 : PATTERN[p.kinds.x]), 1.0) * open;
	Near n = from_near(ground, p.kinds, p.weight, p.land * usual * mix(1.0, form.w, 0.7), given.size, smoothstep(0.80, 0.92, up.y), smoothstep(4.6, 3.2, form.x));
	if (given.bare > 0.5) n = Near(0.0, vec2(0.0), p.land, 0.0, 1.0);
	p.colour = mix(p.colour, n.own * (0.75 + 0.25 * p.bright), n.cover) * n.dark;
	lean = lean * (1.0 - 0.7 * n.cover) + vec2(-n.lean.x, n.lean.y);
	p.detail.b = mix(p.detail.b, 0.72, n.cover);
	if (given.bare < 0.5 && p.kinds.x >= 0) p.colour = from_afar(p.colour, ground, at, 1.0 / given.world.zw, form, p.kinds, p.weight, given.size, 3.0);
	if (given.bare < 0.5 && given.coast >= 0) p.colour = home(p.colour, dot(p.weight, vec3(is_bare(p.kinds.x), is_bare(p.kinds.y), is_bare(p.kinds.z))), lean, p.detail.b, n.high, ground, at, form, up, given.size, given.coast, 3.0);
	if (given.bare < 0.5 && given.coast >= 0 && p.kinds.x >= 0) p.colour = worn(p.colour, dot(p.weight, vec3(is_bare(p.kinds.x), is_bare(p.kinds.y), is_bare(p.kinds.z))), lean, p.detail.b, n.high, ground, at, 1.0 / given.world.zw, form, up, given.size, given.coast, 3.0);
	if (given.bare < 0.5 && p.kinds.x >= 0) p.colour = fields(p.colour, p.bright, lean, p.detail.b, n.high, ground, at, form, given.size, 3.0);
	if (given.bare < 0.5 && given.coast >= 0) p.colour = remembered_place(p.colour, lean, p.detail.b, n.high, ground, given.size, given.coast, given.place);
	// A breath of noise hides the steps of 8 bits.
	float noise = (fract(52.9829189 * fract(dot(vec2(point), vec2(0.06711056, 0.00583715)))) - 0.5) / 255.0;
	imageStore(page_colour, ivec3(point, given.page), vec4(sqrt(clamp(p.colour * 0.5, 0.0, 1.0)) + noise, clamp(p.specks * 0.5 + 0.5, 0.0, 1.0)));
	imageStore(page_form, ivec3(point, given.page), vec4(clamp(lean / (2.0 * PAGE_BUMPS) + 0.5, 0.0, 1.0), p.detail.b, p.paved > 0.0 ? 0.25 * (1.0 - p.paved) : clamp(0.66 + n.high * 4.0, 0.33, 1.0)));
}
