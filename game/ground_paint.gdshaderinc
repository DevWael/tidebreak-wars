// What lies on the ground and does not change while one plays: the colour of the map, the grains of its materials and their bumps. Ground.gdshader works
// it out for each point of the screen, or ground_paint.glsl once for each point of a page, and ground_pages.gdshader only reads that. Both languages read this
// file, so it holds only what both know. Who includes it has named the pictures land_colour, share_0, share_1, colour_layers, detail_layers and paper_map.

// For each material: metres that one picture covers, how strong its pattern and its bumps are.
//                              sand  grass rock  wet   mud   rippl soil  mead  snow  ice   fores pavin deser grave salt  jungl
const float WIDE[16] = float[16](    5.2,  5.2,  7.0,  5.2,  9.0,  7.0,  6.0,  8.0,  7.0,  14.0, 6.0,  3.6,  9.0,  5.0,  8.0,  7.0);
const float PATTERN[16] = float[16]( 1.0,  1.0,  0.9,  0.9,  1.0,  1.0,  0.9,  1.0,  0.5,  0.9,  0.9,  0.9,  0.8,  0.7,  0.9,  0.9);
const float BUMPS[16] = float[16](   0.6,  1.0,  1.1,  0.9,  0.8,  1.0,  1.0,  0.9,  0.6,  0.5,  1.0,  1.0,  0.9,  1.0,  0.9,  1.0);
const float LAYER_SIZE = 512.0; // points of each picture along a side
struct Soil { vec4 colour; vec4 detail; };
struct Paint {
	vec3 colour;   // of dry ground
	vec3 bright;   // what the grains did to it
	vec4 detail;   // normal, normal, roughness, shade
	float bumps;   // how strong the normal is
	float specks;
	float open_sand, patches;
	ivec3 kinds;   // the materials, and how much of each one sees
	vec3 weight;
	vec3 land;     // the colour of the map
	float high;    // of a stone or a crack, in m: only the pages have them
	float paved;   // roads and yards: no weed, and little snow
};

// Shows the texture shifted and turned in another way for each number.
Soil turned(vec2 uv, float lod, float n, float patch_at) {
	float angle = patch_at * 2.4 + 0.6;
	mat2 turn = mat2(vec2(cos(angle), sin(angle)), vec2(-sin(angle), cos(angle)));
	vec3 where = vec3(turn * uv + patch_at * vec2(0.37, 0.61), n);
	Soil s;
	s.colour = textureLod(colour_layers, where, lod);
	s.detail = textureLod(detail_layers, where, lod);
	s.detail.rg = (s.detail.rg - 0.5) * turn + 0.5;
	return s;
}

// Every irregular patch of ground turns the texture in its own way, so the eye finds no grid. Only the narrow
// border between two patches needs both.
Soil soil(vec2 uv, float lod, int kind, float patch_at, float part) {
	float n = float(kind);
	uv /= WIDE[kind];
	lod -= log2(WIDE[kind]);
	if (part <= 0.0) return turned(uv, lod, n, patch_at);
	Soil b = turned(uv, lod, n, patch_at + 1.0);
	if (part >= 1.0) return b;
	Soil a = turned(uv, lod, n, patch_at);
	a.colour = mix(a.colour, b.colour, part);
	a.detail = mix(a.detail, b.detail, part);
	return a;
}

// What the grains of a material do to the colour of the map.
vec3 grains(Soil s, int kind, float close) {
	vec3 grain = s.colour.rgb * 2.0;
	return mix(vec3(1.0), grain * grain, PATTERN[kind] * (0.80 + 0.20 * close));
}

#define CONSIDER(share, kind) \
	if (kind == 0 || kind == 5 || kind == 12) p.open_sand += share; \
	if (kind >= 0) { \
		if (share > shares.x) { kinds = ivec3(kind, kinds.xy); shares = vec3(share, shares.xy); } \
		else if (share > shares.y) { kinds.yz = ivec2(kind, kinds.y); shares.yz = vec2(share, shares.y); } \
		else if (share > shares.z) { kinds.z = kind; shares.z = share; } \
	}

// spot: the place on the ground. at: the same in the pictures of the map. up: how the ground leans. size: how many m one point covers. close: 1 from near, 0 from far away.
// lump: the paper at 31 m. hidden: the sea lies over it, its colour is enough there. seen: how well one sees the ripples in open sand.
Paint painted(vec3 spot, vec2 at, vec2 metre, vec3 up, float shade, float size, float close, bool hidden, float seen, float lump) {
	Paint p;
	float fine = log2(size), paper = fine + 8.0; // the paper has 256 points
	// The map has a colour for each metre. Pulled about by a hand's breadth its steps are gone.
	vec2 fibre = textureLod(paper_map, spot.xz / 23.0, paper - 4.52).rg;
	vec3 land = land_tone(textureLod(land_colour, at + (fibre - 0.5) * 3.2 * metre, max(fine, 0.0)).rgb);
	vec4 some = textureLod(share_0, at, 0.0), more = textureLod(share_1, at, 0.0);
	p.patches = textureLod(paper_map, spot.zx / 113.0, paper - 6.82).r * 9.0;
	float patch_at = floor(p.patches), part = smoothstep(0.3, 0.7, fract(p.patches));
#ifdef WITHOUT_BLENDING
	part = step(0.5, part);
#endif
	// On cliffs the ground is laid on from the side, so it does not stretch.
	// The line where one side takes over from the other is torn, or it would be a seam.
	vec2 uv = up.y > 0.8 + 0.3 * (fibre.r - 0.5) ? spot.xz : abs(up.x) + 0.9 * (fibre.g - 0.5) > abs(up.z) ? vec2(spot.z, -spot.y * 1.3) : vec2(spot.x, -spot.y * 1.3);
	float lod = fine + log2(LAYER_SIZE);

	// The three materials with the largest shares: no place needs more, and most have one. Three variables instead of a
	// list of eight, because a list has to stay in memory, and then the graphics card works at far fewer points at once.
	p.open_sand = 0.0;
	ivec3 kinds = ivec3(-1);
	vec3 shares = vec3(0.03);
	CONSIDER(some.r, PALETTE(0)) CONSIDER(some.g, PALETTE(1)) CONSIDER(some.b, PALETTE(2)) CONSIDER(some.a, PALETTE(3))
	CONSIDER(more.r, PALETTE(4)) CONSIDER(more.g, PALETTE(5)) CONSIDER(more.b, PALETTE(6)) CONSIDER(more.a, PALETTE(7))
	p.paved = kinds.x == 11 ? 1.0 : kinds.x == 13 ? 0.5 : 0.0;
	p.bumps = 0.0;
	p.high = 0.0;
	p.kinds = kinds;
	p.weight = vec3(1.0, 0.0, 0.0);
	p.land = land;
	p.bright = vec3(1.0);
	p.detail = vec4(0.5, 0.5, 1.0, 1.0);
	if (!hidden && kinds.x >= 0) {
		// The higher material wins at the border: sand lies in the cracks of the rock.
		Soil a = soil(uv, lod, kinds.x, patch_at, part);
		vec3 lift = vec3(a.colour.a * 0.7 + shares.x * 1.5, -9.0, -9.0);
		if (kinds.y < 0) {
			p.bright = grains(a, kinds.x, close);
			p.detail = a.detail;
			p.bumps = BUMPS[kinds.x];
		} else {
			Soil b = soil(uv, lod, kinds.y, patch_at, part), c = b;
			lift.y = b.colour.a * 0.7 + shares.y * 1.5;
			if (kinds.z >= 0) { c = soil(uv, lod, kinds.z, patch_at, part); lift.z = c.colour.a * 0.7 + shares.z * 1.5; }
			vec3 weight = max(vec3(0.0), lift - (max(lift.x, max(lift.y, lift.z)) - 0.30));
			weight /= weight.x + weight.y + weight.z;
			int third = max(kinds.z, 0);
			p.weight = weight;
			p.bright = weight.x * grains(a, kinds.x, close) + weight.y * grains(b, kinds.y, close) + weight.z * grains(c, third, close);
			p.detail = weight.x * a.detail + weight.y * b.detail + weight.z * c.detail;
			p.bumps = dot(weight, vec3(BUMPS[kinds.x], BUMPS[kinds.y], BUMPS[third]));
		}
	}
	// Small paving stones, each as clean as the next, were a fine net over every yard. So dust and trodden earth lie on them, and they only show in patches, where feet and wheels have swept them.
	if (p.paved > 0.0 && !hidden) {
		float cleaned = 0.55 * lump + 0.45 * fibre.g;
		float show = mix(0.16, 0.80, smoothstep(0.50, 0.62, cleaned));
		p.bright = mix(vec3(1.0) + 0.55 * (cleaned - 0.5), p.bright, show);
		p.detail = mix(vec4(0.5, 0.5, p.detail.b, 1.0), p.detail, show);
	}
	// The colours of the map are a metre wide. In between, soft specks of all sizes keep the ground from looking smeared.
	p.specks = (lump - 0.5) * 0.12 + ((textureLod(paper_map, spot.zx / 11.0 + 0.3, paper - 3.46).r - 0.5) * 0.40 + (fibre.g - 0.5) * 0.44) * (0.62 + 0.38 * close);
	p.bright *= 1.0 + p.specks;
	// The sea leaves ripples in open sand, across the way the water ran.
	seen *= clamp(p.open_sand, 0.0, 1.0) * step(0.8, up.y);
	if (seen > 0.0) {
		float wander = textureLod(paper_map, spot.xz / 47.0, 0.0).r, crest = sin((spot.x * 0.62 + spot.z * 0.78 + 9.0 * wander) * 5.2);
		p.bright *= 1.0 + 0.11 * seen * crest * smoothstep(0.35, 0.6, textureLod(paper_map, spot.zx / 71.0, 0.0).r);
	}
	p.colour = land * p.bright * mix(1.0, shade, 0.7) * mix(1.0, p.detail.a, 0.5);
	return p;
}
