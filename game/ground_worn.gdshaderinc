// What water, feet, wheels and time have done to the ground, each for a reason that one can see: hollows are moist and crests are dry, rain has combed the slopes, the wheels of a way
// run along it, tufts stand where nobody treads, roots and dead leaves lie under trees, and sheep have trodden steps into a hillside. Only ground_paint.glsl works it out, once for each page.

// The rows of HomeStyle.cs:              bay   coral ember estua fjord great malac nile  salt  storm sunk  wadd  white
const float MOIST[13]  = float[13](       0.60, 0.40, 0.55, 0.60, 0.65, 0.55, 0.60, 0.42, 0.50, 0.65, 0.48, 0.60, 0.40); // how plainly one sees where water stays and where it does not
const float COMBED[13] = float[13](       0.50, 0.45, 0.85, 0.55, 0.80, 0.45, 0.50, 0.85, 0.80, 0.70, 0.85, 0.40, 0.70); // how much rain or wind has drawn lines down the slopes
const float STEPS[13]  = float[13](       0.80, 0.45, 0.80, 0.65, 0.85, 0.50, 0.55, 0.85, 0.90, 0.85, 0.90, 0.55, 0.60); // low steps along the slopes: sheep tread them into a meadow, rain and wind into sand and rock
const float TWIGS[13]  = float[13](       0.40, 0.70, 0.12, 0.80, 0.45, 0.55, 0.75, 0.25, 0.25, 0.45, 0.25, 0.30, 0.25);
const float RIMS[13]   = float[13](       0.60, 0.40, 0.45, 0.40, 0.45, 0.50, 0.50, 0.30, 0.45, 0.70, 0.30, 0.45, 0.35); // long low edges on flat land: old shores, rims of lava, of snow and of dunes
const float LONG[13]   = float[13](       1.00, 0.55, 0.00, 0.80, 0.85, 0.35, 0.90, 0.00, 0.00, 1.00, 0.00, 0.90, 0.00); // long grass in patches, with an edge where the sheep and the boots have stopped
const float BLOOM[13]  = float[13](       1.00, 0.30, 0.00, 0.25, 0.55, 0.20, 0.45, 0.00, 0.00, 0.85, 0.00, 0.80, 0.00); // small flowers in the short grass
const float WET[13]    = float[13](       0.60, 0.15, 0.10, 0.70, 0.55, 0.80, 0.80, 0.00, 0.00, 0.70, 0.00, 0.90, 0.00); // puddles on bare ground
// Dead leaves.
const vec3 LEAF[13] = vec3[13](vec3(0.240, 0.165, 0.080), vec3(0.330, 0.255, 0.150), vec3(0.200, 0.140, 0.060), vec3(0.460, 0.270, 0.045), vec3(0.220, 0.145, 0.075), vec3(0.290, 0.220, 0.110), vec3(0.215, 0.140, 0.065),
	vec3(0.330, 0.250, 0.140), vec3(0.320, 0.245, 0.150), vec3(0.230, 0.155, 0.080), vec3(0.310, 0.235, 0.135), vec3(0.230, 0.170, 0.090), vec3(0.260, 0.215, 0.165));

float height_at(vec2 at) { return textureLod(form_map, at, 0.0).x; }

// Where long grass stands: undergrowth.gdshader asks the same, so its tufts grow there too.
float long_grass(vec2 ground, float size) { return 0.62 * paper_at(ground + 17.0, 27.0, size) + 0.38 * paper_at(ground.yx + 3.0, 8.0, size); }

// Small things drawn out long in one direction: the mean of a picture along a short line, about 0 to 1.
float combed(vec2 ground, vec2 way, float wide, float size) {
	float sum = 0.0, step_ = max(wide * 0.16, size);
	for (int k = -3; k <= 3; k++) sum += paper_at(ground + way * (float(k) * step_), wide, size);
	return clamp(0.5 + 2.0 * (sum / 7.0 - 0.5), 0.0, 1.0);
}

// Twigs and straws, some bent, lying as they fell.
void twigs(inout Near n, vec2 at, float wide, float much, float size, vec3 own, int kind) {
	float see = shows(wide * 0.07, size);
	if (see <= 0.0 || much <= 0.0) return;
	vec2 p = at / wide;
	ivec2 here = ivec2(ceil(p - 1.5));
	for (int z = 0; z <= 1; z++) for (int x = 0; x <= 1; x++) {
		vec4 luck = chance(here + ivec2(x, z), kind), more = chance(here + ivec2(x, z), kind + 1);
		if (luck.x > much) continue;
		float turn = 6.2832 * luck.y, long_it = wide * (0.25 + 0.45 * luck.z), thick = wide * (0.012 + 0.016 * more.w);
		vec2 way = vec2(cos(turn), sin(turn)), beside = vec2(-way.y, way.x), off = (p - vec2(here + ivec2(x, z)) - 0.25 - 0.5 * more.xy) * wide;
		float t = clamp(dot(off, way) / long_it + 0.5, 0.0, 1.0), ends = abs(dot(off, way)) - 0.5 * long_it;
		float aside = dot(off, beside) - (more.z - 0.5) * 0.5 * long_it * t * (1.0 - t);
		if (ends > 0.02) continue;
		n.dark *= 1.0 - 0.45 * see * smoothstep(thick * 2.6 + size, thick, abs(aside + thick * 0.8));
		lay(n, thick * 1.5, beside * clamp(aside / thick, -1.0, 1.0) * -0.9, own * (0.6 + 0.9 * more.x), clamp((thick - abs(aside)) / size + 0.5, 0.0, 1.0) * see);
	}
}

// Stones that lie in the ground and not on it: only their top looks out, earth has come up on one side, moss and a tuft on the other.
void sunken_stones(inout Near n, vec2 at, float wide, float much, float size, vec3 stone, vec3 land, vec3 moss, int kind) {
	float see = shows(wide * 0.45, size);
	if (see <= 0.0 || much <= 0.0) return;
	vec2 p = at / wide;
	ivec2 here = ivec2(ceil(p - 1.5));
	float torn = paper_at(at, wide * 1.3, size) - 0.5, torn_too = paper_at(at.yx + 5.0, wide * 0.45, size) - 0.5;
	for (int z = 0; z <= 1; z++) for (int x = 0; x <= 1; x++) {
		vec4 luck = chance(here + ivec2(x, z), kind), more = chance(here + ivec2(x, z), kind + 1);
		if (luck.x > much) continue;
		float round_it = wide * (0.16 + 0.22 * luck.y * luck.y), turn = 6.2832 * luck.z;
		vec2 off = (p - vec2(here + ivec2(x, z)) - 0.25 - 0.5 * more.xy) * wide, way = vec2(cos(turn), sin(turn));
		vec2 q = vec2(dot(off, way), dot(off, vec2(-way.y, way.x)) * (1.15 + 0.7 * more.z));
		float corner = max(abs(q.x) * 1.08, abs(q.x) * 0.5 + abs(q.y) * 0.95), d = mix(length(q), corner, 0.55) / round_it + 0.55 * torn + 0.35 * torn_too;
		if (d > 2.0) continue;
		// The side on which the earth lies high has no shade, the other has a crack full of it.
		float side = dot(off, way) / max(length(off), 0.001);
		n.dark *= 1.0 - see * 0.28 * smoothstep(0.35, -0.5, side) * smoothstep(1.45, 0.98, d) * step(0.9, d);
		vec3 is = stone * (0.95 + 0.50 * more.w) * (1.0 + 1.1 * torn_too + 0.5 * torn);
		is = mix(is, moss, 0.75 * smoothstep(-0.1, -0.7, side + 1.2 * torn) * smoothstep(0.25, 0.8, d));
		is = mix(is, land, smoothstep(0.55, 1.0, d + 0.45 * side)); // dust and earth on its foot
		vec2 rise = -off / round_it * 0.30 * smoothstep(0.2, 1.0, d) * (1.0 - 0.6 * max(side, 0.0)) + (more.xy - 0.5) * 0.25;
		lay(n, round_it * 0.20, rise, is, clamp((1.0 - d) * round_it * 0.8 / size + 0.5, 0.0, 1.0) * see);
	}
}

vec3 worn(vec3 colour, float bare, inout vec2 lean, inout float rough, inout float stands, vec2 ground, vec2 at, vec2 metre, vec4 form, vec3 up, float size, int coast, float flood) {
	float dry = smoothstep(flood - 0.1, flood + 0.35, form.x), water = smoothstep(0.42, 0.20, rough); // pools have been laid already
	if (dry <= 0.0) return colour;
	float free_ = dry * (1.0 - water), slope = length(up.xz) / max(up.y, 0.2), gentle = smoothstep(0.75, 0.40, slope);
	float small = paper_at(ground + 40.0, 17.0, size), fine = paper_at(ground.yx + 8.0, 4.3, size), grit = paper_at(ground + 2.0, 1.7, size), broad = paper_at(mat2(0.6, 0.8, -0.8, 0.6) * ground + 11.0, 57.0, size);
	vec3 green = vec3(0.30, 0.59, 0.11);

	// No dry ground is so dark that a unit is lost on it. Lava is meant to be black.
	float light = dot(colour, green);
	if (coast != 2) colour *= mix(1.0, 0.125 / max(light, 0.02), 0.55 * smoothstep(0.120, 0.050, light) * free_);

	// Where water gathers and where it runs off, as the land really lies: two rings of six places each.
	float near = 0.0, wide = 0.0;
	for (int k = 0; k < 6; k++) {
		vec2 to = vec2(cos(float(k) * 1.0472), sin(float(k) * 1.0472));
		near += height_at(at + to * 7.0 * metre) / 6.0;
		wide += height_at(at + to.yx * 24.0 * metre) / 6.0;
	}
	float hollow = clamp((near - form.x) * 1.5, -1.0, 1.0) * 0.6 + clamp((wide - form.x) * 0.42, -1.0, 1.0) * 0.7 + 0.30 * (small - 0.5) + 0.16 * (fine - 0.5);
	float low = smoothstep(0.10, 0.62, hollow) * free_, high = smoothstep(-0.10, -0.62, hollow) * free_, from_high = smoothstep(0.045, 0.13, size);
	// Armies stand on large calm ground: from the height of play the large differences are only a breath, and what is small comes when one is near.
	float much = MOIST[coast] * (1.0 - 0.6 * bare) * (1.0 - 0.50 * from_high);
	colour = mix(colour, mix(DEEP[coast], colour * 0.72, 0.5), low * much);
	colour = mix(colour, mix(HIGH[coast], colour * 1.18, 0.5), high * much * 0.85);

	// The edge of what is trodden. Which way it runs says the map: across from bare to green.
	vec4 bare_0 = vec4(is_bare(PALETTE(0)), is_bare(PALETTE(1)), is_bare(PALETTE(2)), is_bare(PALETTE(3))), bare_1 = vec4(is_bare(PALETTE(4)), is_bare(PALETTE(5)), is_bare(PALETTE(6)), is_bare(PALETTE(7)));
	float east = 0.0, south = 0.0, all = 0.0;
	for (int k = 0; k < 4; k++) {
		vec2 to = k == 0 ? vec2(1.0, 0.0) : k == 1 ? vec2(-1.0, 0.0) : k == 2 ? vec2(0.0, 1.0) : vec2(0.0, -1.0), one = at + to * 2.6 * metre;
		float is = share_of(textureLod(share_0, one, 0.0), textureLod(share_1, one, 0.0), bare_0, bare_1);
		east += is * to.x; south += is * to.y; all += is * 0.25;
	}
	vec2 across = vec2(east, south);
	float sharp = length(across);
	across = sharp > 0.02 ? across / sharp : vec2(0.0, 1.0);

	// On some coasts the map calls all of the land earth, and the home has painted it green: there only a way is bare.
	float swallowed = GREEN[coast] * smoothstep(0.80, 0.97, textureLod(home_map, at, 0.0).r); // a base has swallowed the yards and ways in it
	float naked = GREEN[coast] > 0.5 ? bare * (1.0 - swallowed) : bare * smoothstep(0.04, 0.20, sharp);
	// Long grass and short turf between it. The edge has a height: light on the side of the sun, and a dark foot on the other.
	float stands_long = LONG[coast] * free_ * gentle * (1.0 - naked) * (1.0 - 0.25 * smoothstep(0.10, 0.30, size));
	if (stands_long > 0.01) {
		float here = long_grass(ground, size), frayed = 0.045 * from_high, tall = smoothstep(0.495 - frayed, 0.535 + frayed, here + 1.2 * frayed * (fine + grit - 1.0)), blade_ = combed(ground, normalize(vec2(0.8, 0.45)), 1.3, size);
		vec2 to = vec2(long_grass(ground + vec2(0.5, 0.0), size), long_grass(ground + vec2(0.0, 0.5), size)) - here;
		float rim = smoothstep(0.045, 0.010, abs(here - 0.500)) * smoothstep(0.40, 0.12, size);
		// From the height of play it is the ripe heads that one sees, lighter and drier than the turf, and thin where the patch ends.
		vec3 ripe = mix(TUFT[coast], HIGH[coast], coast == 3 ? 0.0 : 0.55 * from_high * smoothstep(0.52, 0.60, here + 0.10 * (fine - 0.5)));
		colour = mix(colour, mix(ripe * (coast == 3 ? 1.1 : 0.92), colour, 0.22) * (0.70 + 0.50 * blade_ + 0.25 * (broad - 0.5)), 0.86 * stands_long * tall);
		colour *= 1.0 + stands_long * (0.14 * (1.0 - tall) - 0.26 * rim * (1.0 - tall));
		lean += clamp(vec2(-to.x, to.y) * 5.0, -0.10, 0.10) * rim * stands_long;
		// Flowers come up where the grass is short, in drifts.
		float bloom = BLOOM[coast] * stands_long * (1.0 - tall) * smoothstep(0.50, 0.66, paper_at(ground + 90.0, 31.0, size) + 0.25 * (small - 0.5));
		if (bloom > 0.01) for (int k = 0; k < 2; k++) {
			float cell = k == 0 ? 0.55 : 0.38;
			vec2 p = ground / cell + 5.0 * float(k);
			vec4 luck = chance(ivec2(floor(p)), 941 + k);
			float d = length(fract(p) - 0.25 - 0.5 * luck.xy) * cell, drift = step(0.5, paper_at(ground.yx + 60.0, 47.0, 1.0));
			vec3 petal = k == 0 ? vec3(0.66, 0.65, 0.58) : mix(vec3(0.62, 0.48, 0.07), vec3(0.42, 0.20, 0.38), drift);
			colour = mix(colour, petal, bloom * step(luck.z, 0.45) * smoothstep(0.060 + 0.6 * size, 0.030, d) * mix(0.95, 0.58, smoothstep(0.02, 0.07, size)));
		}
	}

	// Rain and wind have combed the slopes: lines that run down, stones and soil between them.
	float falls = smoothstep(0.045, 0.22, slope) * free_ * COMBED[coast] * (1.0 - 0.35 * from_high);
	if (falls > 0.01) {
		vec2 down = normalize(up.xz + vec2(0.0001)), over = vec2(-down.y, down.x);
		float line = combed(ground, down, 6.1, size), less = combed(ground.yx, down.yx, 2.3, size);
		float both = (line - 0.5) * 0.65 + (less - 0.5) * 0.45 * smoothstep(0.14, 0.05, size);
		colour *= 1.0 + 0.62 * falls * both;
		colour = mix(colour, mix(HIGH[coast], DEEP[coast], 0.35) * (0.8 + 0.5 * grit), 0.40 * falls * smoothstep(0.10, 0.30, both));
		float beside = combed(ground + over * 0.35, down, 6.1, size) - line;
		lean += vec2(-over.x, over.y) * beside * 1.1 * falls * smoothstep(0.20, 0.06, size);
	}
	// Flat land has an old edge here and there, a foot high: it winds, breaks off and goes on. Its lip is light, its foot lies in the shade, and the land below is a little moister.
	float level_ = RIMS[coast] * free_ * smoothstep(0.16, 0.07, slope) * mix(0.62, 1.15, from_high) * (1.0 - 0.85 * bare * (1.0 - step(GREEN[coast], 0.5)));
	if (level_ > 0.01) {
		float roll = rolling(ground), here = roll + 0.010 * (small - 0.5) + 0.006 * (fine - 0.5);
		vec2 rises = vec2(rolling(ground + vec2(3.0, 0.0)), rolling(ground + vec2(0.0, 3.0))) - roll;
		float steep_ = max(length(rises) / 3.0, 0.0012), broken = smoothstep(0.40, 0.54, 0.65 * broad + 0.35 * small);
		for (int k = 0; k < 2; k++) {
			float d = (here - (k == 0 ? 0.475 : 0.560)) / steep_; // m above the edge, or below it
			if (abs(d) > 16.0) continue;
			float riser = smoothstep(1.5, 0.3, abs(d)), lip = smoothstep(2.0, 0.5, abs(d - 2.2)), foot = smoothstep(2.2, 0.4, abs(d + 1.9)), below = smoothstep(-15.0, -2.0, d) * step(d, 0.0);
			colour *= 1.0 + level_ * broken * (0.15 * lip - 0.17 * max(foot, 0.7 * riser) * (0.55 + 0.9 * grit) - 0.07 * below);
			colour = mix(colour, mix(HIGH[coast], colour, 0.4) * (0.85 + 0.4 * grit), 0.40 * level_ * broken * riser);
			vec2 way = rises / max(length(rises), 0.0001);
			lean += vec2(-way.x, way.y) * mix(0.20, 0.03, from_high) * riser * level_ * broken;
		}
	}
	// Low steps along a slope, one above the other: a light lip, a shaded riser, and trodden earth between. From the height of play they say how the land lies.
	float tread = STEPS[coast] * smoothstep(0.050, 0.130, slope) * gentle * free_ * smoothstep(0.34, 0.52, broad + 0.2 * (small - 0.5)) * (1.0 - bare * 0.6);
	if (tread > 0.01) {
		float tall = mix(0.55, 1.0, smoothstep(0.10, 0.30, slope)), stair = fract((form.x + 1.1 * (small - 0.5) + 0.4 * (fine - 0.5)) / tall), sees = smoothstep(1.0, 2.4, tall / slope / (size * 5.0));
		float riser = smoothstep(0.20, 0.08, abs(stair - 0.50)) * sees, lip = smoothstep(0.16, 0.05, abs(stair - 0.74)) * sees, path = smoothstep(0.30, 0.10, abs(stair - 0.12)) * sees;
		colour *= 1.0 + tread * (0.18 * lip - 0.16 * riser);
		colour = mix(colour, mix(HIGH[coast], colour, 0.45) * (0.85 + 0.35 * grit), 0.42 * tread * path);
		vec2 down = normalize(up.xz + vec2(0.0001));
		lean += vec2(down.x, -down.y) * mix(0.20, 0.04, from_high) * tread * riser; // more, and a low sun makes a black scrap of it
	}

	float edge = smoothstep(0.12, 0.60, sharp) * free_ * gentle, road = bare * free_ * gentle * (1.0 - swallowed);
	vec2 along = vec2(-across.y, across.x);
	Near n = Near(0.0, vec2(0.0), colour, 0.0, 1.0);
	if (road > 0.02) {
		// Wheels have drawn lines along the way, and water stands in the deepest.
		float track = combed(ground, along, 1.9, size), deep = (track - 0.5) * smoothstep(0.08, 0.35, sharp);
		colour *= 1.0 + 0.36 * road * deep;
		lean += vec2(-across.x, across.y) * (combed(ground + across * 0.14, along, 1.9, size) - track) * 1.6 * road * smoothstep(0.12, 0.04, size) * smoothstep(0.08, 0.35, sharp);
		float stands_here = WET[coast] * road * smoothstep(0.10, 0.28, sharp) * smoothstep(0.63, 0.73, 0.50 * paper_at(ground + 21.0, 9.0, size) + 0.38 * small + 0.10 * fine + 0.14 * (1.0 - track) + 0.14 * max(hollow, 0.0)); // only on a way, where wheels have pressed it down
		float mud = smoothstep(0.02, 0.45, stands_here), pool = smoothstep(0.42, 0.62, stands_here) * smoothstep(0.16, 0.08, slope);
		colour *= mix(vec3(1.0), vec3(0.60, 0.56, 0.50), 0.85 * mud);
		colour = mix(colour, mix(vec3(0.085, 0.110, 0.125), vec3(0.215, 0.265, 0.295), smoothstep(0.35, 0.65, broad + 0.3 * (small - 0.5))), mix(0.90, 0.30, smoothstep(0.10, 0.25, size)) * pool);
		rough = mix(mix(rough, 0.5, 0.7 * mud), 0.10, pool);
		lean *= 1.0 - pool;
		water = max(water, pool);
	}
	// Under trees: dead leaves, bare earth between the roots, and no grass. told.b says how deep in their shade: LandPlan.Shade.
	vec4 told = textureLod(field_map, at, 0.0);
	float under = told.r * 255.0 < 15.5 && told.b < 0.62 && !any(greaterThan(textureGather(field_map, at, 2), vec4(0.62))) ? told.b / 0.55 : 0.0; // next to what is kept clear the blend would look like shade, and draw a ring
	if (under > 0.02) {
		vec2 point = 1.0 / vec2(textureSize(field_map, 0)), to_trunk = vec2(textureLod(field_map, at + vec2(point.x, 0.0), 0.0).b - textureLod(field_map, at - vec2(point.x, 0.0), 0.0).b, textureLod(field_map, at + vec2(0.0, point.y), 0.0).b - textureLod(field_map, at - vec2(0.0, point.y), 0.0).b);
		float lies = smoothstep(0.10, 0.55, under + 0.5 * (small - 0.5) + 0.4 * (fine - 0.5)) * free_;
		vec3 floor_ = mix(mix(DEEP[coast], vec3(0.135, 0.095, 0.055), coast == 12 ? 0.4 : 0.6), LEAF[coast], 0.45 * smoothstep(0.35, 0.65, grit)) * (0.7 + 0.6 * fine);
		colour = mix(colour, floor_, 0.72 * lies);
		if (length(to_trunk) > 0.004) {
			vec2 way = normalize(to_trunk);
			float root = smoothstep(0.60, 0.74, combed(ground, way, 2.1, size)) * smoothstep(0.35, 0.75, under) * shows(0.22, size) * free_;
			colour = mix(colour, vec3(0.185, 0.145, 0.105) * (0.7 + 0.6 * grit), 0.7 * root);
			n.dark *= 1.0 - 0.35 * smoothstep(0.50, 0.62, combed(ground + vec2(0.07), way, 2.1, size)) * smoothstep(0.35, 0.75, under) * (1.0 - root) * shows(0.22, size);
		}
		litter(n, ground, 0.24, 0.85 * lies, size, true, 951);
		litter(n, ground + 0.11, 0.17, 0.75 * lies, size, true, 953);
		n.own = mix(n.own, n.own * LEAF[coast] / vec3(0.14, 0.09, 0.03), n.cover * 0.7);
	}
	n.own = mix(colour, n.own, step(0.001, n.cover));
	float open_ = free_ * gentle * (1.0 - water);
	// Tufts along every edge that nobody treads on. Grass holds on to a stone or a rim, so there it is highest.
	vec3 blade = mix(TUFT[coast], colour, 0.25);
	clumps(n, ground + 2.3, 0.85, 0.80 * edge * (1.0 - water) * smoothstep(0.38, 0.55, small + 0.15) * (coast == 12 ? 0.35 : 1.0), size, blade, colour, 961);
	clumps(n, ground + 4.1, 1.60, 0.45 * edge * (1.0 - water) * smoothstep(0.45, 0.60, small), size, blade * 0.92, colour, 965);
	// From the height of play the border is a fringe of taller plants with a dark foot, here thick and there open: calm inside, rich at the edge.
	clumps(n, ground + 6.7, 3.1, 0.62 * edge * (1.0 - water) * smoothstep(0.42, 0.56, 0.6 * small + 0.4 * broad) * (coast == 12 ? 0.25 : 1.0), size, mix(blade, DEEP[coast], 0.45), colour, 968);
	colour *= 1.0 + 0.10 * edge * bare * from_high;
	colour *= 1.0 - mix(0.16, 0.30, from_high) * edge * (1.0 - bare) * (1.0 - water) * smoothstep(0.35, 0.60, small + 0.3 * (fine - 0.5));
	float heap = smoothstep(0.50, 0.68, paper_at(ground + 70.0, 37.0, size) + 0.35 * (fine - 0.5) + 0.20 * high + 0.14 * falls);
	vec3 stone = coast == 2 ? vec3(0.060, 0.056, 0.055) : mix(vec3(dot(HIGH[coast], green)) * vec3(1.12, 1.08, 1.01) * (GREEN[coast] > 0.5 ? 1.2 : 0.85), HIGH[coast] * 0.95, 0.45);
	vec3 moss = coast == 2 || GREEN[coast] > 0.5 && coast != 12 || coast == 4 ? vec3(0.105, 0.130, 0.038) : DEEP[coast];
	float stony = (0.10 + 0.9 * ROCKS[coast]) * open_ * heap;
	sunken_stones(n, ground + 1.1, 1.9, 0.60 * stony, size, stone, colour, moss, 971);
	sunken_stones(n, ground + 3.3, 0.62, 0.75 * stony + 0.10 * road, size, stone, colour, moss, 975);
	twigs(n, ground, 0.75, TWIGS[coast] * open_ * (0.10 + 0.55 * smoothstep(0.50, 0.70, small) + 0.5 * under), size, mix(vec3(0.20, 0.155, 0.105), HIGH[coast], 0.4), 981);
	twigs(n, ground + 0.4, 0.42, TWIGS[coast] * open_ * (0.05 + 0.60 * smoothstep(0.52, 0.66, fine)), size, mix(vec3(0.30, 0.24, 0.14), HIGH[coast], 0.5), 985);

	// What the last high water left from near: straw, weed and bits of wood in one torn line.
	float line = (form.x - flood - 0.10 - 0.30 * (small - 0.5) * clamp(slope * 6.0, 0.2, 1.0)) / max(slope, 0.03), wrack = smoothstep(1.1, 0.2, abs(line)) * smoothstep(0.46, 0.60, 0.5 * fine + 0.5 * broad) * smoothstep(0.45, 0.25, slope) * smoothstep(-0.2, 0.1, form.x - flood + 0.2);
	if (wrack > 0.01) {
		colour = mix(colour, vec3(0.085, 0.066, 0.040) * (0.6 + 0.9 * grit), 0.45 * wrack);
		twigs(n, ground + 0.2, 0.55, wrack, size, vec3(0.34, 0.29, 0.21), 991);
		twigs(n, ground + 0.9, 0.34, wrack, size, vec3(0.10, 0.085, 0.040), 993);
	}
	colour = mix(colour, n.own * (0.85 + 0.3 * grit), n.cover) * mix(1.0, n.dark, 1.0 - water);
	lean = lean * (1.0 - 0.6 * n.cover) + vec2(-n.lean.x, n.lean.y) * n.cover;
	rough = mix(rough, 0.85, n.cover * (1.0 - water));
	stands = max(stands, n.high * n.cover);
	return colour;
}
