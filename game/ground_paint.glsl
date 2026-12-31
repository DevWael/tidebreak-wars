#[compute]
#version 450
// Paints one page of the ground, see GroundPages.cs. What it paints is in ground_paint.gdshaderinc, the same as in ground.gdshader.
layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;
layout(set = 0, binding = 0) uniform sampler2D land_colour;
layout(set = 0, binding = 1) uniform sampler2D share_0;
layout(set = 0, binding = 2) uniform sampler2D share_1;
layout(set = 0, binding = 3) uniform sampler2D form_map;
layout(set = 0, binding = 4) uniform sampler2DArray colour_layers;
layout(set = 0, binding = 5) uniform sampler2DArray detail_layers;
layout(set = 0, binding = 6) uniform sampler2D paper_map;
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
	float unused;
} given;
#define PALETTE(n) given.palette[n >> 2][n & 3]
#include "one_hand_colour.gdshaderinc"
#include "ground_paint.gdshaderinc"

const float PAGE_BUMPS = 1.2; // as in pages.gdshaderinc

void main() {
	ivec2 point = ivec2(gl_GlobalInvocationID.xy);
	if (any(greaterThanEqual(point, ivec2(given.across)))) return;
	vec2 ground = given.corner + (vec2(point - given.rim) + 0.5) * given.size, at = (ground - given.world.xy) / given.world.zw;
	vec4 form = textureLod(form_map, at, 0.0);
	vec3 up = vec3(form.y, sqrt(max(0.04, 1.0 - form.y * form.y - form.z * form.z)), form.z);
	// How far away a camera is that sees this page as fine as it is, with 1440 lines and the usual lens.
	float away = given.size * 1978.0;
	Paint p = painted(vec3(ground.x, form.x, ground.y), at, 1.0 / given.world.zw, up, form.w, given.size * given.sharper, smoothstep(330.0, 60.0, away), false, smoothstep(190.0, 60.0, away));
	// A breath of noise hides the steps of 8 bits.
	float noise = (fract(52.9829189 * fract(dot(vec2(point), vec2(0.06711056, 0.00583715)))) - 0.5) / 255.0;
	imageStore(page_colour, ivec3(point, given.page), vec4(sqrt(clamp(p.colour * 0.5, 0.0, 1.0)) + noise, clamp(p.specks * 0.5 + 0.5, 0.0, 1.0)));
	imageStore(page_form, ivec3(point, given.page), vec4((p.detail.rg - 0.5) * p.bumps / PAGE_BUMPS + 0.5, p.detail.b, p.paved));
}
