// The painted ground: see GroundPages.cs. It lies in pages of 256 x 256 points, each with a rim of two and a second picture of half the size. Level 0 has 128 points
// for each m, and each level after it half as many. A small list for each level says which page lies at a place, or which coarser one until that is painted.
uniform sampler2DArray page_colour : filter_linear_mipmap, repeat_disable; // the root of half the colour, specks
uniform sampler2DArray page_form : filter_linear_mipmap, repeat_disable;   // bumps, bumps, roughness, how high it is or that it is paved
uniform sampler2DArray page_list : filter_nearest, repeat_disable;         // page, page * 256, its level
uniform float page_lod;   // from how far away it is to the level that is as fine as the screen
const float PAGE_BUMPS = 1.2, LAYER_SIZE = 512.0;

struct Paint { vec3 colour; vec3 bright; vec4 detail; float bumps; float specks; float open_sand; float patches; float paved; float high; };

Paint page_at(vec2 spot, float want) {
	want = clamp(want, 0.0, 9.999);
	vec2 from = spot - world.xy;
	float fit = floor(want);
	vec3 entry = floor(texelFetch(page_list, ivec3(ivec2(from / exp2(fit + 1.0)) & ivec2(63), int(fit)), 0).rgb * 255.0 + 0.5);
	vec3 where = vec3((fract(from / exp2(entry.b + 1.0)) * 256.0 + 2.0) / 260.0, entry.r + 256.0 * entry.g);
	float part = clamp(want - entry.b, 0.0, 1.0);
	vec4 colour = textureLod(page_colour, where, part), form = textureLod(page_form, where, part);
	Paint p;
	p.colour = colour.rgb * colour.rgb * 2.0;
	p.specks = colour.a * 2.0 - 1.0;
	p.bright = vec3(1.0 + 1.5 * p.specks); // only the snow asks for it
	p.detail = vec4(form.rgb, 1.0);
	p.bumps = PAGE_BUMPS;
	p.paved = form.a < 0.06 ? 1.0 : form.a < 0.28 ? 0.5 : 0.0;
	p.high = form.a < 0.33 ? 0.0 : (form.a - 0.66) / 4.0; // in m: a stone, or a crack
	p.open_sand = 0.0; // only a camera under water asks for these two, and it has no pages
	p.patches = 0.0;
	return p;
}
