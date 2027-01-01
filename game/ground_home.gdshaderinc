// The ground on which a player builds: soft rises, dry and green patches, tufts, stones, cracks, dunes, worn ways and ditches, on each coast in its own way.
// Only ground_paint.glsl works it out, once for each page, so it costs nothing for a picture. LandPlan.Base.cs says where ways and ditches run.
// home_map, one point for each 2 m. r: how much it is home. g and b: the way to the nearest line, 128 + 8 x m. a: 64 x its kind + how strong it is.
// What is large differs softly, what is small may differ more: units must be found at once.

// The rows of HomeStyle.cs:              bay   coral ember estua fjord great malac nile  salt  storm sunk  wadd  white
const float RISES[13]   = float[13](      0.80, 0.70, 1.00, 0.80, 1.00, 0.55, 0.80, 0.60, 0.50, 1.00, 0.85, 0.55, 0.80); // how much the ground rolls
const float TUFTS[13]   = float[13](      0.55, 0.50, 0.30, 0.70, 0.75, 0.40, 0.60, 0.34, 0.36, 0.75, 0.44, 0.60, 0.16); // how much of it carries clumps of grass or scrub
const float DUNES[13]   = float[13](      0.00, 0.30, 0.00, 0.00, 0.00, 0.00, 0.00, 0.90, 0.40, 0.00, 0.60, 0.00, 0.52); // waves of sand or snow, some m wide
const float ROCKS[13]   = float[13](      0.10, 0.08, 0.75, 0.16, 0.55, 0.03, 0.08, 0.22, 0.22, 0.45, 0.42, 0.03, 0.25);
const float PLATES[13]  = float[13](      0.00, 0.00, 0.90, 0.00, 0.00, 0.18, 0.00, 0.10, 0.85, 0.00, 0.90, 0.00, 0.00); // broken ground, plates some m wide
const float POOLS[13]   = float[13](      0.10, 0.00, 0.00, 0.25, 0.10, 0.45, 0.30, 0.00, 0.00, 0.16, 0.00, 0.85, 0.00); // wet hollows
const float LITTER[13]  = float[13](      0.00, 0.35, 0.00, 0.55, 0.00, 0.80, 0.15, 0.00, 0.00, 0.00, 0.10, 0.00, 0.00); // leaves, straw, shells
const float TINT[13]    = float[13](      0.45, 0.74, 0.72, 0.58, 0.74, 0.60, 0.45, 0.82, 0.72, 0.42, 0.72, 0.42, 0.35); // how much of the colours below
const float EARTH[13]   = float[13](      0.70, 0.90, 0.00, 0.70, 0.00, 0.80, 1.00, 1.00, 0.90, 0.00, 1.00, 0.70, 0.00); // steep banks are earth and no rock
const float BEDS[13]    = float[13](      0.45, 0.35, 0.60, 0.45, 0.55, 0.22, 0.50, 1.00, 0.90, 0.60, 0.90, 0.25, 0.50); // how plainly one sees the layers of a bank: sandstone much, clay hardly
const float GULLIES[13] = float[13](      0.60, 0.18, 0.55, 0.40, 0.50, 0.60, 0.60, 0.55, 0.60, 0.55, 0.50, 0.55, 0.40); // and where rain has run down it
const float ROOTS[13]   = float[13](      0.60, 0.40, 0.00, 0.50, 0.00, 1.00, 0.80, 0.00, 0.00, 0.30, 0.00, 0.50, 0.00); // what hangs out of its upper edge
const float GREEN[13]   = float[13](      1.00, 0.00, 0.00, 0.00, 0.00, 0.00, 1.00, 0.00, 0.00, 1.00, 0.00, 1.00, 1.00); // the ground is green or white, and what is bare in it goes back to that
// What grows in broad drifts: long grass and flowers, sea grass, heather, dry grass.
const vec4 SPREAD[13] = vec4[13](vec4(0.230, 0.230, 0.070, 0.45), vec4(0.110, 0.165, 0.045, 0.60), vec4(0.0), vec4(0.0), vec4(0.165, 0.110, 0.095, 0.24), vec4(0.0), vec4(0.060, 0.115, 0.030, 0.50),
	vec4(0.300, 0.235, 0.115, 0.35), vec4(0.0), vec4(0.178, 0.112, 0.110, 0.24), vec4(0.0), vec4(0.110, 0.135, 0.048, 0.40), vec4(0.0));
// Dry and high, usual, low and moist, the clumps.
const vec3 HIGH[13] = vec3[13](vec3(0.250, 0.232, 0.112), vec3(0.500, 0.430, 0.300), vec3(0.150, 0.122, 0.100), vec3(0.270, 0.205, 0.092), vec3(0.285, 0.275, 0.180), vec3(0.300, 0.245, 0.130), vec3(0.235, 0.215, 0.110),
	vec3(0.470, 0.375, 0.235), vec3(0.480, 0.420, 0.330), vec3(0.225, 0.215, 0.120), vec3(0.430, 0.345, 0.225), vec3(0.235, 0.240, 0.115), vec3(0.560, 0.610, 0.680));
const vec3 MEAN[13] = vec3[13](vec3(0.150, 0.190, 0.074), vec3(0.215, 0.225, 0.100), vec3(0.082, 0.070, 0.062), vec3(0.185, 0.148, 0.080), vec3(0.175, 0.205, 0.092), vec3(0.205, 0.170, 0.092), vec3(0.128, 0.172, 0.062),
	vec3(0.370, 0.285, 0.170), vec3(0.330, 0.270, 0.195), vec3(0.138, 0.172, 0.076), vec3(0.320, 0.245, 0.155), vec3(0.150, 0.190, 0.078), vec3(0.480, 0.510, 0.550));
const vec3 DEEP[13] = vec3[13](vec3(0.098, 0.135, 0.054), vec3(0.150, 0.168, 0.072), vec3(0.046, 0.042, 0.041), vec3(0.125, 0.088, 0.050), vec3(0.128, 0.132, 0.084), vec3(0.128, 0.112, 0.068), vec3(0.085, 0.122, 0.046),
	vec3(0.265, 0.205, 0.125), vec3(0.225, 0.185, 0.140), vec3(0.092, 0.115, 0.058), vec3(0.215, 0.165, 0.108), vec3(0.092, 0.110, 0.060), vec3(0.390, 0.440, 0.505));
const vec3 TUFT[13] = vec3[13](vec3(0.115, 0.165, 0.048), vec3(0.140, 0.185, 0.060), vec3(0.105, 0.118, 0.046), vec3(0.335, 0.265, 0.120), vec3(0.190, 0.150, 0.110), vec3(0.260, 0.215, 0.095), vec3(0.090, 0.150, 0.040),
	vec3(0.185, 0.185, 0.095), vec3(0.180, 0.175, 0.105), vec3(0.128, 0.120, 0.066), vec3(0.190, 0.180, 0.100), vec3(0.130, 0.170, 0.058), vec3(0.190, 0.170, 0.125));

float row_of_home(float at, float wide, float size) { return sin(at * 6.28318 / wide) * smoothstep(2.6, 5.2, wide / size); } // see row_of
float paper_at(vec2 at, float wide, float size) { return textureLod(paper_map, at / wide, max(log2(size * 256.0 / wide), 0.0)).r; }
// Three turned layers, so that nothing comes back in a grid.
float rolling(vec2 at) {
	return 0.62 * paper_at(mat2(0.80, 0.60, -0.60, 0.80) * at + 31.0, 233.0, 9.0) + 0.38 * paper_at(mat2(0.28, 0.96, -0.96, 0.28) * at, 131.0, 5.0);
}

// On a steep bank a picture that is laid on from above is drawn out long. So it is laid on from the two sides, and where they meet they melt together.
float side_at(vec3 spot, float east, float wide, float size) {
	vec2 high = vec2(0.0, spot.y * 1.3);
	return mix(paper_at(vec2(spot.x, 3.0) + high, wide, size), paper_at(vec2(spot.z, 41.0) + high, wide, size), east);
}
// The large shape of a bank. x: how far it stands out, in m; y: the layer, 0 to 1; z: 1 on a rib and 0 in a gully that runs down between two; w: the joint between two layers.
vec4 bank_at(vec3 spot, float east, float size, int coast) {
	float high = spot.y + 2.6 * (paper_at(spot.xz, 83.0, 1.5) - 0.5) + 0.9 * (paper_at(spot.zx, 17.0, 0.4) - 0.5); // layers bend a little
	float bed = textureLod(paper_map, vec2(0.37, high / 11.0), max(log2(size * 23.0), 1.6)).r, layer = smoothstep(0.47, 0.53, bed);
	vec2 down = vec2(0.0, 0.22 * spot.y); // drawn out long from the top to the foot, as water runs, and never straight
	spot.xz += 3.4 * (textureLod(paper_map, spot.xz / 29.0, 2.5).rg - 0.5);
	float fine = max(log2(size * 20.0), 2.8), rib = mix(textureLod(paper_map, (vec2(spot.x, 3.0) + down) / 13.0, fine).r, textureLod(paper_map, (vec2(spot.z, 41.0) + down) / 13.0, fine).r, east);
	rib = smoothstep(0.34, 0.62, rib);
	return vec4(0.60 * GULLIES[coast] * rib + 0.34 * BEDS[coast] * layer + 0.05 * side_at(spot, east, 2.9, max(size, 0.03)), layer, rib, smoothstep(0.022, 0.006, abs(bed - 0.5)));
}

// Clumps of grass or scrub, or low bushes: round, ragged, dark at the foot and light on top. wide: of the field that holds one, in m.
void clumps(inout Near n, vec2 at, float wide, float much, float size, vec3 own, vec3 land, int kind) {
	float see = shows(wide * 0.30, size);
	if (see <= 0.0 || much <= 0.0) return;
	vec2 p = at / wide;
	ivec2 here = ivec2(ceil(p - 1.5));
	float torn = paper_at(at, wide * 2.3, size), torn_too = paper_at(at.yx + 9.0, wide * 0.9, size);
	for (int z = 0; z <= 1; z++) for (int x = 0; x <= 1; x++) {
		vec4 luck = chance(here + ivec2(x, z), kind), more = chance(here + ivec2(x, z), kind + 1);
		if (luck.x > much) continue;
		float round_it = wide * (0.13 + 0.25 * luck.y * luck.y);
		vec2 off = (p - vec2(here + ivec2(x, z)) - 0.15 - 0.7 * more.xy) * wide;
		float d = length(off * vec2(1.0, 0.8 + 0.5 * luck.z)) / round_it + 1.1 * (torn - 0.5) + 1.5 * (torn_too - 0.5);
		if (d > 2.0) continue;
		n.dark *= 1.0 - 0.26 * see * smoothstep(1.7, 0.9, d);
		float turn = atan(off.y, off.x), leaves_ = sin(turn * 11.0 + 9.0 * luck.w + 5.0 * torn_too) * sin(turn * 7.0 + 5.0 * more.x), spread = shows(round_it * 0.35, size) * smoothstep(0.12, 0.6, d); // from near one sees single leaves that go out from the root
		vec3 is = mix(own, dot(own, vec3(0.30, 0.59, 0.11)) * vec3(1.32, 1.05, 0.50), 0.7 * more.z * more.z) * max(0.66, 0.74 + 0.30 * smoothstep(1.0, 0.1, d) + 0.5 * (torn_too - 0.5) + 0.34 * leaves_ * spread) * (0.88 + 0.28 * more.w);
		d += 0.30 * leaves_ * spread;
		lay(n, 0.05 * smoothstep(1.0, 0.3, d), -off / round_it * 0.20 * smoothstep(0.0, 0.7, d), mix(is, land, 0.12), smoothstep(1.0, 1.0 - 0.16 - 1.2 * size / round_it, d) * see * 0.94);
	}
}

// The nearest line: how far off it is in m, its kind and how strong it is. Each of the four points around knows a point of the line, and which way it lies there.
vec4 line_at(vec2 at, vec2 ground) {
	ivec2 whole = textureSize(home_map, 0);
	vec2 p = at * vec2(whole) - 0.5, part = fract(p);
	ivec2 first = ivec2(floor(p));
	float far = 99.0, kind = 0.0, strong = 0.0, all = 0.0;
	for (int z = 0; z <= 1; z++) for (int x = 0; x <= 1; x++) {
		vec4 told = texelFetch(home_map, clamp(first + ivec2(x, z), ivec2(0), whole - 1), 0) * 255.0;
		float weight = (x == 0 ? 1.0 - part.x : part.x) * (z == 0 ? 1.0 - part.y : part.y);
		if (told.a < 1.0) continue;
		vec2 to = (told.gb - 128.0) / 8.0, off = (part - vec2(float(x), float(z))) * 2.0 - to; // 2 m for each point
		vec2 out_ = length(to) > 0.3 ? normalize(to) : vec2(0.0);
		// Across the line it is exact. Along it a point knows no more than its own bit, or a line would go on beyond its end.
		float d = length(to) > 0.3 ? abs(dot(off, out_)) + max(abs(dot(off, vec2(-out_.y, out_.x))) - 1.5, 0.0) : length(off) * 0.7;
		if (weight > 0.001 && d < far) { far = d; kind = floor(told.a / 64.0 + 0.001); }
		strong += weight * mod(told.a, 64.0) / 63.0;
		all += weight;
	}
	return vec4(far, kind, strong, all);
}

// lean: as in pages, east turned round. stands: how high it is, so that no wet mud shines through.
// bare: how much of it is a way or a yard in the map.
vec3 home(vec3 colour, float bare, inout vec2 lean, inout float rough, inout float stands, vec2 ground, vec2 at, vec4 form, vec3 up, float size, int coast, float flood) {
	float is_home = textureLod(home_map, at, 0.0).r;
	float much = is_home * smoothstep(flood - 0.15, flood + 0.35, form.x) * smoothstep(0.80, 0.93, up.y);
	// A steep bank: first its large shape, a few layers and the gullies between its ribs, then the soft foot of what has fallen down, and only a little grain.
	float plain = coast == 7 ? smoothstep(9.0, 6.5, form.x) : 1.0; // what stands higher in Egypt is a pyramid: calm sides, and its courses of stone stay
	float torn_edge = up.y > 0.97 ? 0.0 : plain * (0.30 * (paper_at(ground + 17.0, 2.7, size) - 0.5) + 0.25 * (paper_at(ground.yx, 9.0, size) - 0.5));
	float steep = smoothstep(0.95, 0.87, up.y + torn_edge) * smoothstep(-2.5, -1.0, form.x);
	if (steep > 0.0) {
		vec3 spot = vec3(ground.x, form.x, ground.y);
		vec2 falls = -up.xz / up.y, metre = 1.0 / vec2(textureSize(form_map, 0)); // how the ground rises to the east and to the south; the picture of its form has one point for each m
		float east = smoothstep(0.30, 0.70, up.x * up.x / max(up.x * up.x + up.z * up.z, 0.0001)), step_ = max(0.25, 1.5 * size), lean_of = max(length(falls), 0.05);
		vec2 below = up.xz / max(length(up.xz), 0.001) * 3.0 * metre;
		float foot = smoothstep(0.25, 0.80, 1.0 - (form.x - textureLod(form_map, at + below, 0.0).x) / (3.0 * lean_of)), edge = smoothstep(0.25, 0.80, 1.0 - (textureLod(form_map, at - below, 0.0).x - form.x) / (3.0 * lean_of));
		foot *= plain; edge *= plain;
		vec4 here = bank_at(spot, east, size, coast);
		// Each step goes as far along the bank as it would on level ground, or nearly upright rock would be all folds.
		vec2 rise = vec2(bank_at(spot + normalize(vec3(1.0, falls.x, 0.0)) * step_, east, size, coast).x, bank_at(spot + normalize(vec3(0.0, falls.y, 1.0)) * step_, east, size, coast).x) - here.x;
		float lump = side_at(spot, east, 9.0, size), crumb = side_at(spot + 7.0, east, 2.1, size), hard = plain * (1.0 - 0.75 * foot), from_high = smoothstep(0.045, 0.13, size);
		float tone = 0.62 + 0.80 * BEDS[coast] * (here.y - 0.5) * hard + 0.30 * GULLIES[coast] * (here.z - 0.5) * hard + 0.9 * (lump - 0.5);
		vec3 earth = mix(DEEP[coast], HIGH[coast], clamp(tone, 0.0, 1.0)) * (1.0 + 0.6 * (crumb - 0.5) + 0.5 * (lump - 0.5)) * vec3(1.34, 1.14, 0.93);
		earth *= mix(vec3(1.0), mix(vec3(0.96, 1.02, 1.08), vec3(1.10, 0.97, 0.84), here.y), 0.8 * BEDS[coast] * hard);
		earth *= (1.0 + 0.40 * BEDS[coast]) * (1.0 - 0.38 * BEDS[coast] * here.w * hard);
		// Roots hang out below the turf, and there its shadow lies.
		float thread = mix(textureLod(paper_map, vec2(spot.x, 0.10 * spot.y) / 2.9, max(log2(size * 88.0), 1.0)).r, textureLod(paper_map, vec2(spot.z, 0.10 * spot.y) / 2.9, max(log2(size * 88.0), 1.0)).r, east);
		earth *= 1.0 - edge * (0.18 + 0.42 * ROOTS[coast] * smoothstep(0.52, 0.60, thread) * (1.0 - from_high));
		// What is nearly upright is rock: grey, and on green coasts with moss on its ledges.
		float rocky = smoothstep(0.66, 0.44, up.y), pale = dot(earth, vec3(0.30, 0.59, 0.11));
		earth = mix(earth, pale * vec3(1.14, 1.05, 0.93), mix(0.20, 0.80, GREEN[coast]) * rocky);
		earth = mix(earth, MEAN[coast] * (0.70 + 0.6 * crumb), 0.60 * GREEN[coast] * rocky * smoothstep(0.50, 0.60, 0.6 * lump + 0.4 * here.y));
		earth *= 1.0 - 0.16 * smoothstep(0.35, 0.0, abs(form.x - flood + 0.15 + 0.5 * (lump - 0.5))) - 0.07 * smoothstep(flood, flood - 0.5, form.x); // the sea reaches so far: a dark line
		float own_earth = EARTH[coast] * steep * mix(0.94, 0.80, foot);
		if (coast == 1) { // Coral Isles: a foot of clean sand that the sea has washed, and above it dry grass
			earth = mix(earth, mix(DEEP[coast], MEAN[coast], lump) * (0.75 + 0.9 * crumb) * vec3(1.20, 1.05, 0.85), 0.62 * smoothstep(0.38, 0.62, 0.6 * lump + 0.5 * crumb));
			own_earth *= smoothstep(flood - 0.3, flood + 0.5, form.x + 0.8 * (lump - 0.5));
		}
		if (coast == 7) own_earth *= mix(1.0, smoothstep(0.10, 0.21, (colour.r - colour.g) / max(colour.r, 0.02)), plain); // along the river and the fields the banks are green and moist: desert earth lay on them in spots
		// Where a bank is rock in the map it keeps that, with the same large shape.
		colour *= mix(1.0, 1.0 + (0.34 * BEDS[coast] * (here.y - 0.5) + 0.40 * GULLIES[coast] * (here.z - 0.5)) * hard, steep * (1.0 - EARTH[coast]));
		colour = mix(colour, earth, own_earth);
		vec2 shape = vec2(-rise.x, rise.y) * 0.85 / step_ * hard * mix(1.0, 0.6, from_high);
		shape *= mix(0.4, 1.0, smoothstep(0.92, 0.78, up.y)) / (1.0 + 0.7 * length(shape)); // no gully is a black crack, and a gentle slope in low sun has hardly any
		lean = mix(lean + shape * steep * 0.7, shape + 0.25 * lean, own_earth);
		rough = mix(rough, 0.95, own_earth);
	}
	if (much <= 0.004) return colour;
	// Each is two pictures of different size, turned against each other: one alone comes back every few m, and from above that is a weave or a grid of dots.
	vec2 turned_ = mat2(0.79, 0.61, -0.61, 0.79) * ground;
	float small = 0.5 + 0.72 * (paper_at(ground + 5.0, 19.0, size) + paper_at(turned_ + 9.0, 31.0, size) - 1.0), fine = 0.5 + 0.72 * (paper_at(ground.yx + 2.0, 6.7, size) + paper_at(turned_ + 4.0, 10.3, size) - 1.0);
	float grit = 0.5 + 0.72 * (paper_at(ground + 3.0, 2.3, size) + paper_at(turned_, 3.7, size) - 1.0) * smoothstep(0.11, 0.04, size);
	// Soft rises: no triangle moves, but the light lies on them.
	float gone_way = GREEN[coast] * smoothstep(0.02, 0.40, bare) * smoothstep(0.48, 0.95, is_home + 1.3 * (small - 0.5) + 0.8 * (fine - 0.5)); // an old way that a base has swallowed: bit by bit, or it would end blunt
	lean *= 1.0 - gone_way * much;
	float roll = rolling(ground), step_ = 2.5;
	vec2 rise = vec2(rolling(ground + vec2(step_, 0.0)), rolling(ground + vec2(0.0, step_))) - roll;
	rise *= 9.0 * RISES[coast] / step_;
	float high = (roll - 0.5) * 4.0; // about -1 to 1

	// The colours: dry on the rises, moist in the hollows, with an edge of tufts.
	// Outside of the bases the large patches are weaker than the grain: armies stand there, and the eye has to find them and no brown spots.
	float broad = much * mix(0.55, coast == 3 ? 0.62 : coast == 4 || coast == 9 ? 0.72 : 1.0 /* between leaves of three colours the dry and the moist looked like camouflage, and no yellow tank was found on it */, smoothstep(0.84, 1.0, is_home)), drift = high + 0.9 * (small - 0.5) + 0.8 * (fine - 0.5);
	vec3 own = mix(MEAN[coast], HIGH[coast], smoothstep(0.10, 0.55, drift));
	own = mix(own, DEEP[coast], smoothstep(-0.12, -0.60, drift));
	float light = dot(colour, vec3(0.30, 0.59, 0.11)), is = dot(own, vec3(0.30, 0.59, 0.11));
	float grain = clamp(light / max(dot(MEAN[coast], vec3(0.30, 0.59, 0.11)), 0.02), 0.75, 1.3); // what the map says, light or dark, stays a little
	colour = mix(colour, own * mix(1.0, grain, 0.45 * (1.0 - gone_way)) * (0.90 + 0.40 * (grit - 0.5) + 0.30 * (fine - 0.5)), mix(TINT[coast], coast == 12 ? 1.0 : 0.90, gone_way) * broad);
	colour = mix(colour, SPREAD[coast].rgb * (0.80 + 0.8 * (grit - 0.25)), SPREAD[coast].a * broad * smoothstep(0.50, 0.60, paper_at(mat2(0.28, 0.96, -0.96, 0.28) * ground + 80.0, 127.0, 1.0) + 0.45 * (small - 0.5) + 0.35 * (fine - 0.5)));

	Near n = Near(0.0, vec2(0.0), colour, 0.0, 1.0);
	float patch_ = smoothstep(-0.35, 0.45, high + 1.1 * (small - 0.5)), group = smoothstep(0.40, 0.62, paper_at(mat2(0.6, 0.8, -0.8, 0.6) * ground, 61.0, size) + 0.3 * (fine - 0.5));

	float dunes = DUNES[coast] * min(1.0, much * 2.0); // as strong beside the base as in it
	if (dunes > 0.0) {
		// The wind has blown it into waves: long on this side, short and steep on that one. They fork, and fade away.
		vec2 way = normalize(vec2(0.80, 0.60));
		float bend = 9.0 * paper_at(ground, 197.0, 8.0) + 3.0 * paper_at(ground.yx, 71.0, 4.0), see = dunes * smoothstep(0.38, 0.72, paper_at(ground.yx + 40.0, 139.0, size) + 0.25 * (small - 0.5));
		float phase = dot(ground, way) * 6.2832 / 7.5 + bend * 2.2, wave = sin(phase + 0.7 * sin(phase)), tiny = dot(ground, way) * 6.2832 / 0.85 + bend * 2.0 + 9.0 * small;
		rise += way * cos(phase + 0.7 * sin(phase)) * 0.26 * see;
		rise += way * cos(tiny) * 0.08 * see * shows(0.42, size);
		colour *= 1.0 + see * (0.17 * wave + 0.03 * sin(tiny) * shows(0.42, size));
	}
	float plates = PLATES[coast] * much * smoothstep(0.30, 0.62, 1.0 - patch_ + 0.5 * (group - 0.4));
	if (plates > 0.0) {
		vec2 bent = ground + (textureLod(paper_map, ground / 9.0, 0.0).rg - 0.5) * 1.6;
		vec3 large = cracks(bent, 3.1, 0.13, size, 701), less = cracks(bent + 3.0, 1.05, 0.045, size, 703);
		vec3 both = (large + 0.7 * less) * plates;
		n.dark *= 1.0 - 0.62 * clamp(both.x, 0.0, 1.0);
		rise += both.yz * 0.7;
		if (coast == 8) colour = mix(colour, vec3(0.62, 0.60, 0.56), 0.55 * plates * (broad / max(much, 0.01)) * smoothstep(0.35, 0.62, small)); // salt lies on it
	}
	if (coast == 2) {
		// Tongues of black lava that came down here long ago: a hard skin in ropes and folds, over the soil, with fire in its deepest cracks.
		vec2 bent = ground + 26.0 * (vec2(rolling(ground * 1.7), rolling(ground.yx * 1.7 + 60.0)) - 0.5);
		float tongue = paper_at(mat2(0.80, 0.60, -0.60, 0.80) * bent * vec2(1.0, 0.55), 151.0, 2.0) + 0.16 * (fine - 0.5) + 0.10 * (small - 0.5), skin = smoothstep(0.525, 0.575, tongue) * much;
		if (skin > 0.0) {
			vec2 folds = ground + 9.0 * (textureLod(paper_map, ground / 43.0, 0.0).rg - 0.5);
			float rope = sin(dot(folds, vec2(0.6, 0.8)) * 6.2832 / 1.5 + 7.0 * small), see = shows(0.7, size);
			colour = mix(colour, vec3(0.030, 0.028, 0.030) * (1.0 + 0.45 * rope * see) * (0.7 + 0.9 * grit) + 0.022 * smoothstep(0.45, 0.70, fine), 0.90 * skin);
			rise += vec2(0.6, 0.8) * cos(dot(folds, vec2(0.6, 0.8)) * 6.2832 / 1.5 + 7.0 * small) * 0.30 * skin * see;
			colour = mix(colour, mix(vec3(0.090, 0.110, 0.034), vec3(0.165, 0.175, 0.060), fine), 0.66 * skin * smoothstep(0.44, 0.68, paper_at(ground.yx + 50.0, 53.0, size) + 0.5 * (fine - 0.5))); // moss
			vec3 crack = cracks(folds, 4.6, 0.20, size, 731);
			n.dark *= 1.0 - 0.5 * crack.x * skin;
			rise += crack.yz * 0.6 * skin;
			float fire = 0.55 * mix(0.25, 1.0, smoothstep(0.84, 1.0, is_home)) /* fire only in a base: elsewhere it looks like ground that burns */ * smoothstep(0.35, 0.8, crack.x) * skin * smoothstep(0.62, 0.68, tongue + 0.05 * (small - 0.5)) * smoothstep(0.42, 0.56, paper_at(ground + 9.0, 39.0, size));
			colour = mix(colour, mix(vec3(0.62, 0.17, 0.02), vec3(1.35, 0.46, 0.06), smoothstep(0.6, 1.0, crack.x)), fire);
		}
	}
	float paddy = 0.0;
	if (coast == 5) {
		// Rice has stood here: plots behind low dykes, stubble in rows, and in some the water still stands.
		vec2 p = mat2(0.94, 0.34, -0.34, 0.94) * (ground + 3.0 * (textureLod(paper_map, ground / 61.0, 2.0).rg - 0.5)), plot = vec2(26.0, 17.0);
		p.x += 11.0 * mod(floor(p.y / plot.y), 2.0);
		vec2 lot = floor(p / plot), in_lot = abs(fract(p / plot) - 0.5) * plot;
		vec4 luck = chance(ivec2(lot) + 300, 751);
		float edge = min(plot.x * 0.5 - in_lot.x, plot.y * 0.5 - in_lot.y), dyke = smoothstep(0.95, 0.45, edge + 0.6 * (fine - 0.5)), row = row_of_home(p.y + 0.3 * small, 0.62, size * 1.9);
		vec3 straw = mix(vec3(0.225, 0.185, 0.092), vec3(0.330, 0.270, 0.135), luck.x);
		if (luck.y > 0.62) straw = mix(vec3(0.130, 0.165, 0.052), vec3(0.170, 0.205, 0.066), luck.x); // new green
		colour = mix(colour, straw * (0.85 + 0.35 * small) * (1.0 + 0.24 * row) * (0.8 + 0.8 * (grit - 0.25)), 0.72 * much);
		colour = mix(colour, mix(vec3(0.115, 0.150, 0.048), vec3(0.240, 0.190, 0.115), smoothstep(0.35, 0.60, small)), 0.80 * dyke * much);
		rise += vec2(0.0, 0.10) * row * much;
		n.dark *= 1.0 - 0.28 * smoothstep(1.7, 1.0, edge) * (1.0 - dyke) * much;
		paddy = luck.z > 0.90 ? (1.0 - dyke) * much * smoothstep(0.34, 0.44, small + 0.12 * (fine - 0.5) + 0.20 * luck.w) : 0.0;
	}
	if (coast == 10) {
		// The old town goes on under the sand: walls of its houses, a hand high, and floors of slabs. Wind has laid some open and covered others.
		float turn = 0.42;
		vec2 p = mat2(cos(turn), sin(turn), -sin(turn), cos(turn)) * (ground + 0.7 * (textureLod(paper_map, ground / 29.0, 0.0).rg - 0.5)), lot = floor(p / vec2(15.0, 11.0)), in_lot = fract(p / vec2(15.0, 11.0)) * vec2(15.0, 11.0);
		vec4 luck = chance(ivec2(lot) + 300, 741);
		float open_ = smoothstep(0.55, 0.63, paper_at(ground + 21.0, 149.0, 2.0) + 0.20 * (fine - 0.5) + 0.12 * (small - 0.5) + 0.10 * (luck.x - 0.5)) * much;
		if (open_ > 0.0) {
			// The street lies along the lots; each house has two or three rooms.
			vec2 room = in_lot - vec2(3.0, 0.4), far = abs(room - vec2(5.8, 4.9)) - vec2(5.8, 4.9);
			float outer = abs(max(far.x, far.y)), inner = min(abs(room.x - 3.4 - 4.5 * luck.y), room.x > 3.4 + 4.5 * luck.y ? abs(room.y - 3.0 - 3.6 * luck.z) : 99.0);
			if (max(far.x, far.y) > 0.0) inner = 99.0;
			float wall = min(outer, inner), stone_ = floor(dot(in_lot, vec2(1.0, 1.0)) / 0.9), gone = step(0.24, chance(ivec2(floor(p / 1.1)), 743).x), top = smoothstep(0.46 + 0.5 * size, 0.40, wall) * gone;
			bool house = max(far.x, far.y) < 0.0, street = in_lot.x < 3.0;
			vec2 slab = street ? vec2(1.5, 0.95) : vec2(0.9), tile = floor(p / slab), in_tile = abs(fract(p / slab) - 0.5) * slab;
			vec4 own_luck = chance(ivec2(tile) + 900, 745);
			float joint = smoothstep(0.07 + size, 0.03, min(slab.x, slab.y) * 0.0 + min(slab.x * 0.5 - in_tile.x, slab.y * 0.5 - in_tile.y)) * shows(0.5, size), laid = (street ? 0.85 : luck.w > 0.35 ? 0.75 : 0.0) * step(0.18, own_luck.x) * smoothstep(0.25, 0.6, paper_at(ground.yx + 6.0, 17.0, size) + 0.25);
			colour = mix(colour, vec3(0.44, 0.40, 0.32) * (0.72 + 0.42 * own_luck.y) * (1.0 - 0.5 * joint) * (0.85 + 0.4 * (grit - 0.4)), 0.78 * laid * open_);
			n.dark *= 1.0 - 0.45 * open_ * gone * smoothstep(1.1, 0.45, wall) * (1.0 - top);
			colour = mix(colour, vec3(0.56, 0.50, 0.39) * (0.80 + 0.5 * (fine - 0.3)), (0.92 - 0.30 * smoothstep(0.05, 0.14, size)) * top * open_); // from high above it is only a breath
			rise += (chance(ivec2(floor(p / 1.1)), 747).xy - 0.5) * 0.35 * top * open_;
			n.high = max(n.high, 0.0);
		}
	}
	// Some parts are quiet and some are full, and from above the small dark things are only a breath: evenly spread they look like pepper.
	float full = smoothstep(0.42, 0.60, paper_at(mat2(0.96, 0.28, -0.28, 0.96) * ground + 23.0, 113.0, 1.5) + 0.25 * (small - 0.5)), breath = 1.0 - 0.45 * smoothstep(0.05, 0.12, size);
	float grows = TUFTS[coast] * much * mix(0.08, 1.25, full);
	clumps(n, ground, 2.7, grows * (0.02 + 0.95 * group * group), size, mix(colour, TUFT[coast], breath), colour, 711);
	clumps(n, ground + 1.7, 1.15, grows * (0.04 + 0.90 * group * (0.3 + patch_)), size, mix(colour, TUFT[coast] * 1.12, breath), colour, 715);
	float stony = ROCKS[coast] * much * smoothstep(0.15, 0.75, high + 0.9 * (small - 0.5) + 0.35);
	float heap = smoothstep(0.50, 0.66, paper_at(mat2(-0.6, 0.8, -0.8, -0.6) * ground + 50.0, 43.0, size) + 0.25 * (fine - 0.5)); // stones lie where something has brought them
	vec3 stone = coast == 2 ? vec3(0.035, 0.033, 0.034) : colour * 1.1;
	stones(n, ground + 0.7, 2.3, stony * mix(0.15, 1.2, full) * (0.03 + 0.70 * heap), size, stone, 721);
	stones(n, ground + 5.1, 0.80, stony * mix(0.15, 1.2, full) * (0.05 + 0.95 * heap), size, stone, 725);
	if (coast == 2) n.own = mix(n.own, n.own * 0.45, n.cover * step(0.06, n.high)); // black rock
	float loose = LITTER[coast] * much;
	if (loose > 0.0) {
		// From above it is a breath of colour that has gathered in drifts.
		float lies = smoothstep(0.50, 0.68, paper_at(ground.yx + 13.0, 31.0, size) + 0.5 * (fine - 0.5) + 0.3 * (grit - 0.5));
		vec3 leaf = coast == 3 ? mix(vec3(0.42, 0.20, 0.035), vec3(0.46, 0.33, 0.06), small) : coast == 5 ? vec3(0.40, 0.33, 0.17) : coast == 1 ? vec3(0.52, 0.47, 0.37) : vec3(0.26, 0.19, 0.09);
		colour = mix(colour, leaf * (0.8 + 0.8 * (grit - 0.2)), (coast == 3 ? 0.20 : 0.42) * loose * lies);
	}

	// Water that stands in the hollows, and mud around it.
	float pools = POOLS[coast] * much, deep = pools * smoothstep(0.02, -0.55, high + 0.55 * (small - 0.5) + 0.35 * (fine - 0.5) + 0.55), mud = smoothstep(0.02, 0.44, deep), water = max(smoothstep(0.38, 0.66, deep), 0.62 * paddy);

	vec4 line = line_at(at, ground);
	float strong = clamp(line.z, 0.0, 1.0) * smoothstep(flood - 0.1, flood + 0.3, form.x), side = 0.0;
	if (line.y == 3.0) {
		// A creek: long grass at its edge, low banks and a little water. Everybody drives through it, and one has to see that: so it is as flat as a puddle, one sees its
		// floor, and every some steps there is a ford, trodden wide, where the water is only a shine on the mud. But it goes on, or the creek would be in pieces.
		float ford = smoothstep(0.53, 0.63, paper_at(ground.yx + 11.0, 47.0, 1.0) + 0.10 * (small - 0.5));
		float d = (line.x + 0.5 * (small - 0.5) + 0.35 * (fine - 0.5)) / max(strong * (0.8 + 0.5 * small), 0.1); // it begins and ends narrow
		float bed = smoothstep(0.90, 0.35, d) * step(0.04, strong) * mix(0.66, 0.40, ford), bank = smoothstep(1.9, 0.7, d) * min(1.0, strong * 2.0);
		colour = mix(colour, TUFT[coast] * vec3(0.72, 0.78, 0.70), 0.50 * smoothstep(3.0, 1.5, d) * strong * (1.0 - ford));
		colour = mix(colour, mix(vec3(0.090, 0.080, 0.052), vec3(0.205, 0.170, 0.112) * (0.80 + 0.8 * (grit - 0.25)), ford), mix(0.46, 0.66, ford) * max(bank, ford * smoothstep(3.4, 1.6, d) * min(1.0, strong * 2.0)));
		n.cover *= 1.0 - bank;
		water = max(water * (1.0 - bank), bed);
		mud = max(mud, bank * mix(0.7, 0.2, ford));
	} else if (coast == 2 && line.y == 2.0) {
		// Ember: the ground has torn open here. Black crust on both sides, and between them it glows.
		float open_ = step(0.05, strong) * smoothstep(0.30, 0.46, paper_at(ground.yx + 3.0, 11.0, size) + 0.2 * strong), d = (line.x + 1.1 * (fine - 0.5) + 0.8 * (grit - 0.5)) / max(strong, 0.2);
		float crust = smoothstep(2.6, 1.0, line.x + 1.8 * (fine - 0.5) + 1.2 * (grit - 0.5)) * step(0.05, strong), glow = smoothstep(0.30, 0.10, d) * open_;
		colour = mix(colour, vec3(0.026, 0.023, 0.023) * (0.6 + 1.1 * grit), 0.92 * crust);
		n.cover *= 1.0 - crust;
		colour = mix(colour, vec3(0.26, 0.042, 0.008), 0.75 * smoothstep(0.60, 0.22, d) * open_);
		colour = mix(colour, mix(vec3(0.72, 0.15, 0.015), vec3(1.45, 0.58, 0.10), smoothstep(0.14, -0.10, d)), glow);
	} else if (line.y > 0.5) {
		bool wheels = line.y == 1.0;
		float d = line.x + 0.55 * (small - 0.5) + 0.25 * (fine - 0.5), worn = smoothstep(wheels ? 1.7 + 1.3 * strong : 0.9, wheels ? 1.1 : 0.3, d + 1.2 * (fine - 0.5)) * strong;
		vec3 dirt = coast == 2 ? vec3(0.150, 0.125, 0.105) : coast == 12 ? vec3(0.40, 0.46, 0.55) : mix(HIGH[coast], dot(HIGH[coast], vec3(0.30, 0.59, 0.11)) * vec3(1.22, 1.0, 0.70), 0.7) * 0.92;
		colour = mix(colour, dirt * (0.84 + 0.5 * (grit - 0.35)), (wheels ? 0.80 : 0.60) * worn);
		n.cover *= 1.0 - 0.85 * worn;
		n.dark = mix(n.dark, 1.0, 0.8 * worn);
		if (wheels) {
			// Two ruts, and between them what the wheels have left standing.
			float rut = smoothstep(0.42, 0.14, abs(line.x + 0.20 * (small - 0.5) - 0.95)) * strong;
			colour *= 1.0 - 0.46 * rut * (0.6 + 0.8 * small);
			colour = mix(colour, TUFT[coast], 0.38 * smoothstep(0.50, 0.15, line.x) * strong * smoothstep(0.38, 0.6, fine) * (coast == 12 || coast == 2 ? 0.2 : 1.0));
			mud = max(mud, POOLS[coast] * rut * smoothstep(0.45, 0.62, small));
			water = max(water, POOLS[coast] * rut * smoothstep(0.58, 0.66, small));
		}
	}
	colour = mix(colour, n.own * (0.85 + 0.3 * grit), n.cover) * n.dark;
	colour *= mix(vec3(1.0), vec3(0.66, 0.62, 0.56), mud);
	// The sky lies in it, brighter here and there as the clouds are, and at its rim one sees the ground through it.
	float cloud = smoothstep(0.36, 0.62, 0.35 * small + 0.65 * paper_at(ground.yx, 67.0, 0.8));
	vec3 sky = mix(vec3(0.085, 0.150, 0.205), vec3(0.250, 0.345, 0.420), cloud);
	// A flooded plot is a hand deep, brown and green with mud and seedlings. As pale as the sky it looked like a hole, with the clouds of the unknown land below it.
	float plot_ = paddy > 0.0 ? smoothstep(0.0, 0.3, paddy) : 0.0;
	sky = mix(sky, mix(vec3(0.052, 0.072, 0.050), vec3(0.090, 0.118, 0.098), cloud), plot_);
	colour = mix(colour, sky, 0.92 * smoothstep(0.0, 0.85, water));
	lean = mix(lean * (1.0 - 0.6 * n.cover) + vec2(-rise.x - n.lean.x, rise.y + n.lean.y) * mix(much, 1.0, n.cover), vec2(0.0), water);
	rough = mix(mix(rough, 0.55, 0.7 * mud), mix(0.10, 0.42, plot_), water);
	stands = max(stands, n.high * n.cover);
	return colour;
}
