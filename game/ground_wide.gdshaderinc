// What makes the ground alive from the usual height: broad, quiet differences in the grass, ground that is worn beside the ways, moist seams below slopes and
// along roads, and the lines of weed that the highest water leaves. Only ground_paint.glsl works it out, once for each page. All of it stays within a few
// hundredths of the brightness, except the seams and the weed, which are narrow: units must be found at once.

float is_grass(int kind) { return kind == 1 || kind == 7 ? 1.0 : kind == 10 || kind == 15 ? 0.6 : 0.0; }
float is_bare(int kind) { return kind < 0 || kind == 1 || kind == 7 || kind == 8 || kind == 10 || kind == 15 ? 0.0 : 1.0; } // every map builds its ways of something else, so all that carries no plants counts
float is_open(int kind) { return kind == 0 || kind == 3 || kind == 5 || kind == 12 || kind == 13 ? 1.0 : 0.0; }
float share_of(vec4 some, vec4 more, vec4 first, vec4 second) { return dot(some, first) + dot(more, second); }

// ground: the place in m. metre: one m in the pictures of the map. form: height and slope there. size: how many m one point covers.
vec3 from_afar(vec3 colour, vec2 ground, vec2 at, vec2 metre, vec4 form, ivec3 kinds, vec3 weight, float size, float flood) {
	float grass = 0.0, open = 0.0;
	for (int n = 0; n < 3; n++) if (kinds[n] >= 0) { grass += weight[n] * is_grass(kinds[n]); open += weight[n] * is_open(kinds[n]); }
	float fine = log2(size) + 8.0;
	float broad = textureLod(paper_map, ground / 197.0 + 0.13, fine - 7.6).r, middle = textureLod(paper_map, ground.yx / 71.0 + 0.57, fine - 6.1).r, small = textureLod(paper_map, ground / 19.0 + 0.31, fine - 4.2).r;

	// Six places around: does the green end there, and does the ground rise?
	vec4 bare_0 = vec4(is_bare(PALETTE(0)), is_bare(PALETTE(1)), is_bare(PALETTE(2)), is_bare(PALETTE(3))), bare_1 = vec4(is_bare(PALETTE(4)), is_bare(PALETTE(5)), is_bare(PALETTE(6)), is_bare(PALETTE(7)));
	float here = share_of(textureLod(share_0, at, 0.0), textureLod(share_1, at, 0.0), bare_0, bare_1), near = 0.0, wide = 0.0, rise = 0.0;
	for (int n = 0; n < 6; n++) {
		vec2 to = vec2(cos(float(n) * 1.0472 + 0.3), sin(float(n) * 1.0472 + 0.3)), one = at + to * 1.8 * metre, two = at + to * 3.6 * metre;
		near += share_of(textureLod(share_0, one, 0.0), textureLod(share_1, one, 0.0), bare_0, bare_1) / 6.0;
		wide += share_of(textureLod(share_0, two, 0.0), textureLod(share_1, two, 0.0), bare_0, bare_1) / 6.0;
		rise += (textureLod(form_map, at + to * 3.0 * metre, 0.0).x - form.x) / 6.0;
	}

	// Meadows: open fields are fresh, with bluish drifts some houses wide. Dry grass has a cause: it stands on slopes and near what is bare. Its border is made of tufts.
	float tufts = textureLod(paper_map, ground / 7.3 + 0.21, fine - 2.9).r;
	float drift = 0.40 * broad + 0.26 * middle + 0.14 + 0.62 * smoothstep(0.05, 0.30, length(form.yz)) * (0.4 + broad) * 0.5 + 0.22 * wide + 0.24 * (tufts - 0.5) + 0.12 * (small - 0.5);
	vec3 green = mix(vec3(0.84, 0.95, 0.90), vec3(0.95, 1.05, 0.90), smoothstep(0.41, 0.49, drift));
	green = mix(green, vec3(1.13, 1.07, 0.88), smoothstep(0.58, 0.68, drift));
	green *= 1.0 + 0.16 * (small - 0.5);
	colour *= mix(vec3(1.0), green, grass);

	// Beside a way or a yard the grass is trodden, most where people and wheels leave it.
	float worn = smoothstep(0.08, 0.42, wide + 0.60 * (small - 0.5) + 0.30 * (middle - 0.5)) * grass;
	float light = dot(colour, vec3(0.30, 0.59, 0.11));
	colour = mix(colour, light * vec3(1.27, 1.05, 0.62), 0.55 * worn);
	// Where the green ends, earth and dead leaves gather: a narrow dark seam, broken here and there.
	float both = mix(here, near, 0.5), edge = smoothstep(0.45, 0.95, 4.0 * both * (1.0 - both)) * smoothstep(0.30, 0.55, small) * smoothstep(0.62, 0.38, here);
	colour *= 1.0 - 0.30 * edge;

	// Dry ground above the sea is never so dark that a unit is lost on it: heath and bog are lifted, and what is dark there becomes small clumps of heather.
	float dry = smoothstep(flood + 0.2, flood + 0.8, form.x);
	light = dot(colour, vec3(0.30, 0.59, 0.11));
	float dark = dry * smoothstep(0.105, 0.035, light);
	colour *= mix(1.0, 0.085 / max(light, 0.02), 0.62 * dark) * (1.0 - 0.26 * dark * smoothstep(0.52, 0.60, tufts));
	// Ways are pale and even, also where the map has only a breath of them: units gather there.
	light = dot(colour, vec3(0.30, 0.59, 0.11));
	float way = dry * smoothstep(0.25, 0.65, here) * smoothstep(0.35, 0.18, length(form.yz)) * (1.0 - open);
	colour = mix(colour, vec3(1.16, 1.0, 0.76) * max(light, 0.19), 0.45 * way);

	// The foot of a slope is moist and dark, and its upper edge is bare and light.
	float seam = clamp(rise * 1.6, -1.0, 1.0);
	colour *= seam > 0.0 ? mix(vec3(1.0), vec3(0.66, 0.69, 0.68), seam * (0.70 + 0.6 * (small - 0.5))) : vec3(1.0 - 0.13 * seam);

	// The highest water leaves a line of weed and straw on the beach, and an older, thinner one above it.
	float slope = max(length(form.yz), 0.02), high = form.x + 0.55 * (middle - 0.5) * slope * 12.0 + (small - 0.5) * slope * 5.0;
	float first = abs(high - flood - 0.10) / slope, second = abs(high - flood - 0.42) / slope;
	float torn = textureLod(paper_map, ground / 6.1 + 0.7, fine - 2.6).r;
	float weed = smoothstep(0.5 + 2.2 * small, 0.25, first) * smoothstep(0.42, 0.60, 0.6 * torn + 0.5 * middle) + 0.5 * smoothstep(0.9, 0.2, second) * smoothstep(0.46, 0.62, torn);
	weed *= open * smoothstep(0.35, 0.15, slope);
	return mix(colour, vec3(0.085, 0.066, 0.040), 0.62 * clamp(weed, 0.0, 1.0));
}
