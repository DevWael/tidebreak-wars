// Fields, and where people walk every day: LandPlan.cs says where they lie. Only ground_paint.glsl works it out, once for each page. From the usual height a
// field is a calm patch with the lines of its work; its rows come when one is near enough to see them.
// field_map, one point for each 2 m. r: crop x 16 + luck. g: the way of its rows. b: 128 + 8 x the metres to its edge. a: how much is trodden.

// A row that is thinner than two points of the page is only its mean, or it would come back as broad stripes that nobody has ploughed.
float row_of(float at, float wide, float size) { return sin(at * 6.28318 / wide) * smoothstep(2.6, 5.2, wide / size); }

vec3 fields(vec3 colour, vec3 grain, inout vec2 lean, inout float rough, inout float stands, vec2 ground, vec2 at, vec4 form, float size, float flood) {
	ivec2 whole = textureSize(field_map, 0);
	vec2 bent = (textureLod(paper_map, ground / 13.0, 0.0).rg - 0.5) * 1.1; // no edge is drawn with a ruler
	vec4 smooth_ = textureLod(field_map, at + bent / (vec2(whole) * 2.0), 0.0);
	float fine = log2(size) + 8.0;
	float middle = textureLod(paper_map, ground.yx / 71.0 + 0.57, max(fine - 6.1, 0.0)).r, small = textureLod(paper_map, ground / 19.0 + 0.31, max(fine - 4.2, 0.0)).r, tufts = textureLod(paper_map, ground / 5.3 + 0.21, max(fine - 2.4, 0.0)).r;
	float dry = smoothstep(flood - 0.1, flood + 0.4, form.x);
	// Trodden: bare earth where the grass has given up, with an edge of tufts.
	float ragged = smoothstep(0.26, 0.62, smooth_.a + 0.42 * (small - 0.5) + 0.34 * (tufts - 0.5)) * dry;
	// On bare ground a path is paler than what lies around it, for feet have pressed it smooth, and loose earth lies dark along its sides. There it has a clear edge, or it would be one more stain.
	float pale = smoothstep(-0.004, 0.026, colour.r - colour.g), much = smooth_.a + 0.22 * (small - 0.5) + 0.26 * (tufts - 0.5);
	float trod = smoothstep(0.38, 0.62, much) * dry, light = dot(colour, vec3(0.30, 0.59, 0.11));
	vec3 earth = mix(vec3(0.225, 0.172, 0.108), vec3(0.30, 0.245, 0.165), small) * (0.72 + 0.55 * tufts);
	colour = mix(colour, earth, 0.80 * ragged * (1.0 - pale) * mix(1.0, 0.55, smoothstep(0.10, 0.25, light)));
	bool desert = given.coast == 8 || given.coast == 10; // Salt Coast, Sunken Harbour: in HomeStyle.cs
	colour *= 1.0 - (desert ? -0.20 : given.coast == 0 ? 0.16 : 0.44) * dry * smoothstep(0.16, 0.46, much) * (1.0 - trod) * mix(0.5, 1.0, pale);
	// Through grass it is bare earth, and a little lighter than the grass, or one would not see it from the height of play.
	vec3 smoothed = mix(vec3(1.22, 0.96, 0.66) * max(light * 1.75, 0.16), min(colour * (given.coast == 7 ? 1.85 : given.coast == 0 ? 1.18 :  mix(1.85, 1.15, smoothstep(0.22, 0.42, light))) + vec3(0.03, 0.026, 0.018), vec3(1.25, 1.08, 0.84)), pale);
	// On sand that is almost white paler feet do not show. There the sand is swept away, and the firm grey-brown ground lies open, as on the roads.
	if (desert) smoothed = mix(smoothed, colour * vec3(0.56, 0.58, 0.63), pale);
	colour = mix(colour, smoothed * (0.92 + 0.16 * tufts), 0.90 * trod);

	vec4 told = texelFetch(field_map, clamp(ivec2((at + bent / (vec2(whole) * 2.0)) * vec2(whole)), ivec2(0), whole - 1), 0);
	int both = int(told.r * 255.0 + 0.5), crop = both / 16;
	if (crop == 0) return colour;
	float luck = float(both % 16) / 15.0, turn = told.g * 255.0 / 255.99 * 3.14159265, edge = (smooth_.b * 255.0 - 128.0) / 8.0;
	// From high above its edge is soft and ragged, and the passes of the machine are a breath: a field may never catch the eye before a tank does.
	// On black earth between canals each strip ends where the water begins.
	float high_up = smoothstep(0.045, 0.13, size) * mix(0.22, 1.0, dry);
	float inside = smoothstep(-0.4 - 0.9 * high_up, 0.5 + 1.5 * high_up, edge + 2.6 * high_up * (tufts - 0.5) + 1.4 * high_up * (small - 0.5)) * smoothstep(0.30, 0.50, form.x); // black earth is sown although it floods
	// The strip around it: longer grass, a little darker, and a trodden line just outside of it.
	colour *= 1.0 - 0.16 * smoothstep(-2.6, -0.6, edge) * (1.0 - inside);
	// And a ditch: its bed lies in the shade, and what was dug out of it lies light beside it. Here and there a gate goes across.
	float dug = dry * smoothstep(0.34, 0.46, middle) * smoothstep(0.55, 0.35, length(form.yz)), ditch = smoothstep(0.85, 0.20, abs(edge + 0.15 + 0.5 * (small - 0.5))), heaped = smoothstep(0.75, 0.15, abs(edge + 1.35 + 0.5 * (small - 0.5)));
	if (inside <= 0.0) return colour * (1.0 - 0.34 * ditch * dug + 0.15 * heaped * dug);
	vec2 along = vec2(cos(turn), sin(turn)), across = vec2(-along.y, along.x);
	float u = dot(ground, along), v = dot(ground, across) + 0.5 * (small - 0.5);
	float lane = 2.0 * abs(fract(v / 11.0 + luck) - 0.5); // 0 in the middle of a pass of the machine, 1 at its side
	float pass = floor(v / 11.0 + luck), odd = mix(mod(pass, 2.0), 0.5, 0.62 * high_up);
	float wheels = smoothstep(0.55, 0.15, abs(abs(v - (pass - luck + 0.5) * 11.0) - 0.9)) * smoothstep(0.5, 0.2, size); // two lines of wheels
	float head = smoothstep(5.0, 3.6, edge); // where they turn
	vec3 own = colour;
	float far_off = smoothstep(0.045, 0.13, size);
	float bump = 0.0, way = 0.0, shine = 0.0, hides = 0.92;
	if (crop == 1) { // ploughed
		head *= 1.0 - far_off; // from above only the long furrows
		float row = row_of(mix(v, u, head), 1.1, size) * (1.0 - 0.65 * far_off);
		own = mix(vec3(0.122, 0.094, 0.062), vec3(0.172, 0.134, 0.088), 0.5 + 0.5 * row) * (0.86 + 0.18 * odd) * (0.82 + 0.40 * middle);
		way = 0.42 * smoothstep(2.6, 5.2, 1.1 / size) * cos(mix(v, u, head) * 6.28318 / 1.1);
	} else if (crop == 2) { // ripe corn, laid down by the wind here and there
		float laid = smoothstep(0.60, 0.70, middle + 0.25 * (small - 0.5));
		own = mix(vec3(0.315, 0.245, 0.108), vec3(0.385, 0.305, 0.140), tufts) * (0.90 + 0.22 * small) * (1.0 - 0.14 * laid) * (1.0 + 0.05 * row_of(v, 0.5, size));
		own = mix(own, vec3(0.24, 0.19, 0.095), 0.75 * wheels * (1.0 - head));
		own = mix(own, vec3(0.30, 0.30, 0.12), 0.5 * smoothstep(0.45, 0.62, 1.0 - middle));
	} else if (crop == 3) { // stubble
		own = mix(vec3(0.285, 0.236, 0.134), vec3(0.340, 0.286, 0.166), odd) * (0.86 + 0.24 * small) * (1.0 + 0.10 * row_of(v, 0.7, size));
		own = mix(own, vec3(0.19, 0.215, 0.085), 0.40 * smoothstep(0.50, 0.70, middle + 0.2 * (tufts - 0.5)));
	} else if (crop == 4) { // mown grass, one pass this way and one that way
		own = mix(vec3(0.162, 0.205, 0.074), vec3(0.186, 0.224, 0.083), odd * 0.8 + 0.2 * smoothstep(0.75, 1.0, lane)) * (0.84 + 0.32 * small) * (0.86 + 0.28 * tufts);
		own = mix(own, vec3(0.36, 0.33, 0.165), 0.55 * smoothstep(0.13, 0.03, abs(lane - 0.5) + 0.12 * (tufts - 0.5)) * smoothstep(0.42, 0.60, tufts)); // hay in rows
	} else if (crop == 5) { // young corn in rows
		float row = row_of(v, 0.9, size);
		own = mix(vec3(0.150, 0.112, 0.068), vec3(0.125, 0.205, 0.062), clamp(0.62 + 0.42 * row + 0.5 * (middle - 0.5), 0.0, 1.0)) * (0.90 + 0.2 * small);
		own = mix(own, vec3(0.170, 0.128, 0.080), 0.7 * wheels);
		way = 0.20 * smoothstep(2.6, 5.2, 0.9 / size) * cos(v * 6.28318 / 0.9);
	} else if (crop == 6) { // vegetables: another kind in each bed
		float bed = floor(v / 4.2 + luck * 7.0), kind = fract(sin(bed * 12.99 + luck * 78.2) * 4375.85), row = row_of(v, 1.05, size), spot = row_of(u, 0.9, size);
		vec3 leaf = kind < 0.3 ? vec3(0.110, 0.190, 0.075) : kind < 0.55 ? vec3(0.185, 0.245, 0.095) : kind < 0.75 ? vec3(0.150, 0.180, 0.120) : kind < 0.88 ? vec3(0.27, 0.27, 0.12) : vec3(0.165, 0.120, 0.078);
		float gap = smoothstep(0.42, 0.49, abs(fract(v / 4.2 + luck * 7.0) - 0.5));
		leaf = mix(leaf, vec3(0.160, 0.195, 0.090), 0.35);
		own = mix(mix(vec3(0.150, 0.118, 0.076), leaf, clamp(0.66 + 0.30 * row + 0.16 * spot, 0.0, 1.0)), vec3(0.20, 0.155, 0.10), gap) * (0.90 + 0.2 * small);
		if (given.coast == 5 || given.coast == 7 || given.coast == 10) { // beside the villages of the deltas water runs between two beds, and its banks are of mud
			float away = abs(abs(fract(v / 8.4 + luck * 3.5) - 0.5) - 0.5) * 8.4 + 0.3 * (small - 0.5), some_ = smoothstep(0.46, 0.60, textureLod(paper_map, ground.yx / 53.0 + 0.3, 0.0).r + 0.25 * (luck - 0.5)), dug_ = smoothstep(0.42 + size, 0.22, away) * some_ * mix(0.9, 0.42, far_off);
			own = mix(mix(own, vec3(0.185, 0.140, 0.090), 0.7 * some_ * smoothstep(0.80 + size, 0.50, away)), vec3(0.105, 0.130, 0.095), dug_);
			shine = 0.8 * dug_;
		}
		way = 0.25 * smoothstep(2.6, 5.2, 1.05 / size) * cos(v * 6.28318 / 1.05);
	} else if (crop >= 7 && crop <= 9) { // rice: in water, green, and ripe. A low dyke of earth goes around it
		float row = row_of(v, 0.8, size) * 0.5 + row_of(u, 0.8, size) * 0.5, tall = crop == 7 ? 0.30 + 0.35 * middle : crop == 8 ? 0.80 + 0.16 * middle : 0.97;
		vec3 leaf = crop == 9 ? vec3(0.40, 0.335, 0.115) : mix(vec3(0.120, 0.230, 0.055), vec3(0.185, 0.290, 0.080), small);
		vec3 water = mix(vec3(0.090, 0.110, 0.092), vec3(0.150, 0.180, 0.170), middle);
		float leaves_ = clamp(tall + 0.45 * row * (crop == 7 ? 1.0 : 0.3), 0.0, 1.0);
		own = mix(water, leaf * (0.88 + 0.24 * tufts), leaves_);
		shine = 1.0 - leaves_;
		float dyke = smoothstep(1.7, 1.0, edge);
		own = mix(own, mix(vec3(0.20, 0.165, 0.095), vec3(0.155, 0.195, 0.070), smoothstep(0.35, 0.6, small)), dyke);
		shine *= 1.0 - dyke;
		way = -0.5 * dyke * smoothstep(2.2, 4.0, 1.0 / size);
	} else if (crop == 10) { // salt pans
		vec3 pan = luck < 0.35 ? vec3(0.60, 0.60, 0.58) : luck < 0.6 ? vec3(0.42, 0.40, 0.36) : luck < 0.8 ? vec3(0.34, 0.38, 0.37) : vec3(0.44, 0.33, 0.29);
		own = pan * (0.82 + 0.36 * middle);
		shine = luck < 0.35 ? 0.1 : 0.75;
		float dyke = smoothstep(1.6, 0.9, edge);
		own = mix(own, vec3(0.32, 0.27, 0.19) * (0.8 + 0.4 * small), dyke);
		shine *= 1.0 - dyke;
	} else if (crop == 11) { // rape in flower
		own = mix(vec3(0.44, 0.39, 0.075), vec3(0.54, 0.48, 0.115), tufts) * (0.86 + 0.26 * small);
		own = mix(own, vec3(0.20, 0.235, 0.070), 0.45 * smoothstep(0.52, 0.68, middle));
		own = mix(own, vec3(0.22, 0.20, 0.075), 0.7 * wheels * (1.0 - head));
	} else if (crop == 14 && luck > 0.66) { // cotton: dark leaves in rows, and white where it is open
		float row = row_of(v, 1.0, size);
		own = mix(vec3(0.120, 0.090, 0.055), vec3(0.078, 0.135, 0.042), clamp(0.72 + 0.32 * row, 0.0, 1.0)) * (0.88 + 0.24 * small);
		own = mix(own, vec3(0.42, 0.41, 0.36), 0.30 * smoothstep(0.56, 0.74, tufts) * (0.6 + 0.4 * row));
	} else if (crop == 14) { // clover, the greenest thing in Egypt, cut strip by strip
		own = mix(vec3(0.070, 0.165, 0.026), vec3(0.105, 0.215, 0.040), small) * (0.86 + 0.28 * tufts);
		own = mix(own, vec3(0.120, 0.160, 0.050), 0.55 * step(0.5, fract(u / 26.0 + luck * 5.0)));
	} else if (crop == 15) { // sugar cane: high, grey green, with lanes
		own = mix(vec3(0.098, 0.150, 0.048), vec3(0.175, 0.225, 0.085), tufts) * (0.84 + 0.30 * small) * (1.0 - 0.28 * smoothstep(0.90, 0.98, lane));
	} else if (crop == 13 && both % 16 > 9) { // vines: dark rows on light earth that somebody hoes
		float row = row_of(v, 2.4, size), leafy = smoothstep(-0.10, 0.55, row + 0.5 * (tufts - 0.5));
		own = mix(mix(vec3(0.215, 0.168, 0.106), vec3(0.262, 0.212, 0.140), small), mix(vec3(0.070, 0.118, 0.034), vec3(0.108, 0.160, 0.050), tufts), 2.4 / size > 3.5 ? leafy : 0.5) * (0.90 + 0.2 * middle);
		way = 0.20 * smoothstep(2.6, 5.2, 2.4 / size) * cos(v * 6.28318 / 2.4);
	} else if (crop == 13) { // under fruit trees
		own = mix(vec3(0.150, 0.190, 0.068), vec3(0.205, 0.225, 0.092), odd * 0.6 + 0.4 * small) * (0.88 + 0.24 * tufts);
	} else { // pasture: short, with darker tufts that no cow wants, and a bare corner at the trough
		own = mix(colour, vec3(0.120, 0.172, 0.058), 0.5) * mix(vec3(1.10, 1.08, 0.92), vec3(0.74, 0.86, 0.74), smoothstep(0.56, 0.66, tufts)); // greener than outside of the hedge
		hides = 0.9;
	}
	if (crop == 2 || crop == 9) own *= mix(0.46, 1.0, smoothstep(0.006, 0.05, size)); // between the stems it is dark
	own *= mix(vec3(1.0), clamp(grain, 0.5, 1.7), crop == 12 ? 0.0 : 0.55); // the small things of the ground go on in it
	own = mix(own, colour, 0.18 * high_up);
	own = mix(own, vec3(dot(own, vec3(0.30, 0.59, 0.11))) * vec3(1.05, 1.02, 0.80), 0.20 * high_up); // far away all green is a little grey
	// Under snow only the lines of the work show. Snow is blue where sand is not.
	float snowed = smoothstep(0.26, 0.40, colour.b);
	// An army has to be found on it at once: from high above no crop is much brighter or darker than the others.
	float far_up = smoothstep(0.045, 0.13, size), tone = dot(own, vec3(0.30, 0.59, 0.11));
	own *= mix(1.0, clamp(tone, 0.115, 0.215) / max(tone, 0.01), 0.60 * far_up);
	own = mix(own, vec3(0.175, 0.180, 0.090), 0.14 * far_up);
	hides *= inside * (1.0 - 0.86 * snowed);
	if (crop != 7) stands = max(stands, (crop == 1 ? 0.03 : 0.08) * smoothstep(0.2, 0.7, inside)); // the ground shader sees no wet mud through what grows here
	colour = mix(colour, own * mix(1.0, form.w, 0.6), hides);
	colour *= 1.0 - 0.34 * ditch * dug + 0.15 * heaped * dug;
	// Flowers at the edge, where no plough comes: from near dots, from high above only a breath of their colour.
	float verge = smoothstep(1.3, 0.2, abs(edge + 0.5)) * smoothstep(0.44, 0.58, textureLod(paper_map, ground / 37.0 + 0.7, 0.0).r) * dry * (1.0 - snowed);
	vec2 dots = floor(ground * 3.2);
	float bloom = fract(sin(dot(dots, vec2(12.99, 78.23))) * 43758.55), dot_ = size < 0.10 ? step(0.74, bloom) * smoothstep(0.42, 0.25, length(fract(ground * 3.2) - 0.5)) : 0.11;
	colour = mix(colour, bloom < 0.83 || size >= 0.10 ? vec3(0.42, 0.35, 0.10) : bloom < 0.93 ? vec3(0.46, 0.45, 0.40) : vec3(0.36, 0.075, 0.05), 0.75 * verge * dot_);
	lean = mix(lean, lean * 0.35 + across * way, hides);
	rough = mix(rough, mix(0.95, 0.16, shine), hides);
	return colour;
}
