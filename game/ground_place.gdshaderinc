// One small place on each coast that a player remembers: a floor of little stones, a labyrinth, a warm spring. LandPlan.Place.cs says where it lies and what stands
// around it. Only ground_paint.glsl works it out, once for each page that it touches, so it costs nothing for a picture. Nothing of it is in the way of anybody.

// A line of single stones. d: how far off the line, s: how far along it, wide: of one stone, all in m. way: across the line.
void stone_row(inout Near n, float d, float s, float wide, float size, vec2 way, vec3 own, int kind) {
	float one = floor(s / (wide * 1.25));
	vec4 luck = chance(ivec2(int(one), kind), 801);
	vec2 off = vec2(d + 0.20 * wide * (luck.x - 0.5), (fract(s / (wide * 1.25)) - 0.5) * wide * 1.25);
	float round_it = wide * (0.40 + 0.16 * luck.y), far = length(off * vec2(1.0, 0.85 + 0.3 * luck.z)) / round_it;
	far += 0.14 * sin(atan(off.y, off.x) * 5.0 + 6.0 * luck.w);
	if (far > 2.2) return;
	float see = mix(0.75, 1.0, shows(wide, size));
	n.dark *= 1.0 - 0.45 * see * exp(-3.0 * max(far - 1.0, 0.0)) * smoothstep(2.2, 1.6, far);
	vec2 along = vec2(-way.y, way.x);
	lay(n, 0.30 * wide * (1.0 - 0.5 * far * far), -(way * off.x + along * off.y) / round_it * 0.9 * far, own * (0.70 + 0.6 * luck.z), clamp((1.0 - far) * round_it / size + 0.5, 0.0, 1.0) * see);
}

// Water in a round hollow. d: m to its rim, less than 0 inside.
void pool_at(inout vec3 colour, inout vec2 lean, inout float rough, inout Near n, float d, vec3 shallow, vec3 deep, vec3 rim, float how_deep) {
	float water = smoothstep(0.12, -0.12, d);
	colour = mix(colour, rim, 0.85 * smoothstep(1.3, 0.25, d));
	colour = mix(colour, mix(shallow, deep, smoothstep(0.0, -how_deep, d)), water);
	lean *= 1.0 - water;
	rough = mix(rough, 0.10, water);
	n.cover *= 1.0 - water;
	n.dark = mix(n.dark, 1.0, water);
}

// place: where its middle is, how it is turned, and how wide it is, in m.
vec3 remembered_place(vec3 colour, inout vec2 lean, inout float rough, inout float stands, vec2 ground, float size, int coast, vec4 place) {
	vec2 q = ground - place.xy;
	float wide = place.w, r = length(q);
	if (wide <= 0.0 || r > wide * 1.6) return colour;
	float c = cos(place.z), s = sin(place.z), small = paper_at(ground, 11.0, size), fine = paper_at(ground.yx + 3.0, 3.1, size), broad = paper_at(ground + 7.0, 29.0, size);
	vec2 out_ = q / max(r, 0.01);
	mat2 turn = mat2(c, -s, s, c);
	q = turn * q;
	float angle = atan(q.y, q.x), around = angle * r, soft = smoothstep(1.35, 1.0, (r + 5.0 * (small - 0.5)) / wide); // it grows out of the land around it
	Near n = Near(0.0, vec2(0.0), colour, 0.0, 1.0);
	vec3 earth = mix(MEAN[coast], HIGH[coast], 0.55), granite = vec3(0.34, 0.33, 0.31) * (0.8 + 0.5 * fine);
	// Feet have worn the ground here.
	float worn = soft * (0.25 + 0.55 * smoothstep(0.35, 0.65, small));

	if (coast == 0) { // Bay: a ring of old stones, a ditch around it, and a meadow full of flowers inside
		float ditch = exp(-pow((r - wide * 0.94 - 0.8 * (small - 0.5)) / 1.0, 2.0)), bank = exp(-pow((r - wide * 1.10 - 0.8 * (small - 0.5)) / 0.9, 2.0)), there = smoothstep(0.50, 0.62, 0.6 * broad + 0.4 * small); // most of it has been ploughed away long ago
		ditch *= there; bank *= there;
		colour *= 1.0 - 0.28 * ditch + 0.14 * bank;
		lean += turn[0] * 0.0 + out_ * vec2(1.0, -1.0) * 0.55 * (r - wide * 0.94) * ditch;
		float inside = smoothstep(wide * 0.95, wide * 0.40, r + 7.0 * (small - 0.5) + 5.0 * (broad - 0.5));
		colour = mix(colour, vec3(0.130, 0.190, 0.060) * (0.7 + 0.7 * fine), 0.7 * inside);
		for (int k = 0; k < 3; k++) { // daisies, buttercups and poppies
			vec2 p = ground / 0.42 + float(k) * 3.7;
			vec4 luck = chance(ivec2(floor(p)), 811 + k);
			float d = length(fract(p) - 0.25 - 0.5 * luck.xy) * 0.42, much = k == 2 ? 0.14 : 0.34;
			vec3 petal = k == 0 ? vec3(0.78, 0.77, 0.70) : k == 1 ? vec3(0.72, 0.55, 0.06) : vec3(0.50, 0.085, 0.045);
			colour = mix(colour, petal, inside * step(luck.z, much * smoothstep(0.35, 0.6, small + 0.2 * (broad - 0.5))) * smoothstep(0.085 + 0.5 * size, 0.045, d) * mix(1.0, 0.55, smoothstep(0.05, 0.2, size)));
		}
	} else if (coast == 1) { // Coral Isles: a pool of clear water in white sand
		float d = length(q * vec2(0.80, 1.40)) - wide * 0.50 + 8.0 * (small - 0.5) + 4.0 * (broad - 0.5) + 0.5 * (fine - 0.5);
		colour = mix(colour, vec3(0.50, 0.45, 0.33) * (0.82 + 0.36 * fine), 0.75 * smoothstep(5.0, 1.5, d + 2.0 * (small - 0.5)));
		pool_at(colour, lean, rough, n, d, vec3(0.215, 0.330, 0.265), vec3(0.050, 0.140, 0.140), vec3(0.50, 0.45, 0.34), 4.2);
		if (d > -0.3) stones(n, ground, 0.9, 0.5 * smoothstep(1.8, 0.2, abs(d - 0.5)), size, vec3(0.5), 821);
	} else if (coast == 2) { // Ember: a warm spring. What the water leaves behind makes its rings
		float d = length(q * vec2(0.74, 1.30)) - wide * 0.46 + 7.5 * (small - 0.5) + 3.0 * (broad - 0.5) + 0.5 * (fine - 0.5), far = d / (wide * 0.5);
		float steps = far * 9.0, step_ = fract(steps), lip = smoothstep(0.80, 0.95, step_) * smoothstep(0.20, 0.08, size);
		vec3 crust = mix(vec3(0.335, 0.285, 0.195), vec3(0.225, 0.155, 0.090), smoothstep(0.05, 0.45, far));
		crust = mix(crust, vec3(0.155, 0.110, 0.080), smoothstep(0.45, 1.0, far)) * (0.82 + 0.35 * fine) * (1.0 + 0.22 * lip);
		float lies = smoothstep(1.0, 0.72, far + 0.5 * (small - 0.5));
		colour = mix(colour, crust * 0.85, mix(0.85, 0.45, smoothstep(0.1, 0.8, far)) * lies);
		lean += out_ * vec2(1.0, -1.0) * (lip * 0.5 - 0.12) * lies * step(0.0, d) * shows(0.5, size);
		pool_at(colour, lean, rough, n, d, vec3(0.150, 0.190, 0.160), vec3(0.045, 0.085, 0.090), vec3(0.250, 0.215, 0.155), wide * 0.36);
	} else if (coast == 3) { // Amber Estuary: all leaves of one old tree, in a ring on the grass
		float lies = smoothstep(wide * 1.10, wide * 0.15, length((q - vec2(wide * 0.30, 0.0)) * vec2(0.70, 1.35)) // the wind has carried them to one side
			 + 9.0 * (small - 0.5) + 2.0 * (fine - 0.5));
		vec3 gold = mix(vec3(0.56, 0.37, 0.045), vec3(0.50, 0.225, 0.030), smoothstep(0.42, 0.62, 0.5 * small + 0.5 * broad));
		colour = mix(colour, gold * (0.50 + 0.62 * fine), mix(0.85, 0.50, smoothstep(0.06, 0.20, size)) * smoothstep(0.10, 0.75, lies)); // from far away a breath, or it looks like a fire
		Near leaf = Near(0.0, vec2(0.0), gold, 0.0, 1.0);
		litter(leaf, ground, 0.26, lies, size, true, 831);
		litter(leaf, ground + 0.13, 0.20, lies, size, true, 833);
		n = leaf;
		n.own = mix(leaf.own * vec3(3.1, 2.7, 1.4), gold * 1.15, 0.3);
	} else if (coast == 4) { // Fjords: a ship of stones
		float half_ = wide * 1.0, beam = wide * 0.36, x = q.x / half_, rim = beam * (1.0 - x * x), d = (abs(q.y) - rim) / sqrt(1.0 + pow(2.0 * beam * x / half_, 2.0));
		if (abs(x) > 1.0) d = length(vec2(abs(q.x) - half_, q.y));
		float inside = smoothstep(0.3, -0.8, d + 0.6 * (small - 0.5));
		colour = mix(colour, vec3(0.150, 0.165, 0.072) * (0.7 + 0.7 * fine), 0.35 * inside);
		vec2 across = normalize(vec2(2.0 * beam * x / half_, sign(q.y)) + 0.0001) * turn;
		if (0.55 * small + 0.45 * broad + 0.10 * sin(q.x * 0.9 + sign(q.y)) < 0.53) stone_row(n, d + 0.5 * (small - 0.5), q.x + sign(q.y) * 300.0, 0.95, size, across, granite * 1.25, 841);
		if (d < -0.4) stone_row(n, q.x - 0.5, q.y, 0.6, size, vec2(1.0, 0.0) * turn, granite, 843); // where its mast stood
	} else if (coast == 5) { // Great Delta: a pond full of lotus
		float d = length(q * vec2(0.86, 1.1)) - wide * 0.66 + 7.0 * (small - 0.5) + 3.0 * (broad - 0.5);
		colour = mix(colour, mix(vec3(0.120, 0.165, 0.050), vec3(0.235, 0.185, 0.110), smoothstep(0.4, 0.6, fine)), 0.85 * smoothstep(2.4, 1.0, d));
		pool_at(colour, lean, rough, n, d, vec3(0.085, 0.125, 0.095), vec3(0.028, 0.070, 0.072), vec3(0.120, 0.095, 0.058), 3.0);
		if (d < 0.0) for (int k = 0; k < 2; k++) {
			float cell = k == 0 ? 1.25 : 0.82;
			vec2 p = (k == 0 ? mat2(0.88, 0.47, -0.47, 0.88) : mat2(0.55, -0.84, 0.84, 0.55)) * (ground + 1.1 * (textureLod(paper_map, ground / 9.0, 2.0).rg - 0.5)) / cell + float(k) * 5.3;
			vec4 luck = chance(ivec2(floor(p)), 851 + 2 * k), more = chance(ivec2(floor(p)), 852 + 2 * k);
			vec2 off = (fract(p) - 0.32 - 0.36 * luck.xy) * cell;
			float leaf = length(off) / (cell * (0.16 + 0.17 * luck.w)), slit = abs(mod(atan(off.y, off.x) + 6.2832 * more.x, 6.2832) - 3.1416);
			float there = step(luck.z, 0.88 * smoothstep(0.40, 0.56, small + 0.25 * (broad - 0.5) + 0.10)) * smoothstep(-0.3, -1.0, d) * smoothstep(1.0 + 1.5 * size, 1.0 - 1.5 * size, leaf) * smoothstep(0.06, 0.16, slit);
			vec3 green = mix(vec3(0.075, 0.185, 0.060), vec3(0.165, 0.260, 0.085), more.y) * (0.80 + 0.35 * leaf);
			colour = mix(colour, green, 0.94 * there);
			rough = mix(rough, 0.55, there);
			lean += off / cell * vec2(-0.5, 0.5) * there;
			float flower = step(more.z, 0.20) * there * smoothstep(0.58 + 2.0 * size, 0.40, leaf + 0.14 * cos(8.0 * atan(off.y, off.x)));
			colour = mix(colour, mix(vec3(0.80, 0.62, 0.20), mix(vec3(0.78, 0.40, 0.50), vec3(0.80, 0.68, 0.70), smoothstep(0.1, 0.5, leaf)), smoothstep(0.08, 0.16, leaf)), flower);
		}
	} else if (coast == 6) { // Malacca: a spring in the green, with stones to step across
		float d = length(q * vec2(0.80, 1.25)) - wide * 0.54 + 7.0 * (small - 0.5) + 0.7 * (fine - 0.5);
		colour = mix(colour, mix(vec3(0.060, 0.105, 0.032), vec3(0.120, 0.170, 0.050), fine), 0.80 * smoothstep(4.0, 1.0, d + 2.0 * (small - 0.5)));
		pool_at(colour, lean, rough, n, d, vec3(0.105, 0.155, 0.085), vec3(0.030, 0.075, 0.062), vec3(0.070, 0.070, 0.042), 3.6);
		float way = q.x + 1.6 * sin(q.y * 0.35);
		colour = mix(colour, earth * 0.85, 0.75 * smoothstep(0.9, 0.3, abs(way) + 0.5 * (small - 0.5)) * smoothstep(0.0, 1.0, d) * soft);
		if (d < 1.2) stone_row(n, way, q.y, 1.15, size, vec2(1.0, 0.0) * turn, vec3(0.27, 0.28, 0.235) * (0.8 + 0.5 * fine), 861);
		stones(n, ground, 1.3, 0.75 * smoothstep(1.3, 0.1, abs(d - 0.2)), size, vec3(0.18, 0.22, 0.14), 863);
		// Blossoms have fallen from above.
		vec2 p = ground / 0.5;
		vec4 luck = chance(ivec2(floor(p)), 865);
		colour = mix(colour, vec3(0.74, 0.30, 0.40), step(luck.z, 0.30 * smoothstep(0.42, 0.66, broad + 0.3 * (small - 0.5))) * smoothstep(0.11 + 0.5 * size, 0.05, length(fract(p) - 0.25 - 0.5 * luck.xy) * 0.5) * soft * mix(0.9, 0.25, smoothstep(0.06, 0.16, size)));
	} else if (coast == 7) { // Nile Delta: a board for an old game, three rows of ten, for somebody very large
		vec2 cell = vec2(wide * 0.185), p = q / cell + vec2(5.0, 1.5);
		vec2 in_cell = abs(fract(p) - 0.5) * cell.x;
		float outside = max(abs(q.x) - 5.0 * cell.x, abs(q.y) - 1.5 * cell.x);
		float gone = smoothstep(0.54, 0.45, 0.55 * broad + 0.45 * small + 0.05 * smoothstep(-1.5, 0.5, outside)); // sand has come over it
		vec4 luck = chance(ivec2(floor(p)), 871);
		vec3 slab = mix(vec3(0.56, 0.46, 0.31), vec3(0.45, 0.35, 0.22), step(0.5, fract(0.5 * (floor(p.x) + floor(p.y))))) * (0.86 + 0.26 * luck.x) * (0.84 + 0.34 * fine);
		float joint = smoothstep(0.10 + size, 0.04, cell.x * 0.5 - max(in_cell.x, in_cell.y)), frame = smoothstep(0.9, 0.7, outside) * step(0.0, outside) * step(0.45, small);
		if (floor(p.y) == 1.0 && (floor(p.x) == 5.0 || floor(p.x) == 9.0 || floor(p.x) == 0.0)) slab = mix(slab, vec3(0.10, 0.20, 0.235), 0.85 * smoothstep(0.16 + size, 0.10, abs(length(in_cell) - cell.x * 0.24))); // three squares have a sign
		if (floor(p.y) == 0.0 && floor(p.x) == 7.0) slab = mix(slab, vec3(0.10, 0.20, 0.235), 0.85 * smoothstep(0.12 + size, 0.06, abs(abs(q.y + cell.x) - 0.25))); // and one has water
		slab = mix(slab, vec3(0.60, 0.50, 0.35) * (0.85 + 0.3 * fine), frame);
		float lies = gone * smoothstep(0.95, 0.80, outside);
		colour = mix(colour, slab * (1.0 - 0.55 * joint * (1.0 - frame)), 0.93 * lies);
		n.dark *= 1.0 - 0.40 * gone * smoothstep(1.9, 0.95, outside) * step(0.95, outside);
		lean = mix(lean, (luck.yz - 0.5) * 0.10, lies);
	} else if (coast == 8) { // Salt Coast: a rose red pool with white rims, one inside the other
		float d = length(q * vec2(0.72, 1.38)) - wide * 0.52 + 8.0 * (small - 0.5) + 3.0 * (broad - 0.5) + 0.4 * (fine - 0.5);
		float ring = smoothstep(0.35, 0.05, abs(fract(d / 1.5 + 0.25 * small) - 0.5)) * smoothstep(-4.5, 0.0, d);
		colour = mix(colour, vec3(0.52, 0.48, 0.42) * (0.84 + 0.30 * fine), 0.70 * smoothstep(5.0, 0.6, d + 2.5 * (small - 0.5)));
		pool_at(colour, lean, rough, n, d, vec3(0.50, 0.425, 0.380), vec3(0.385, 0.290, 0.262), vec3(0.56, 0.52, 0.46), 4.0);
		colour = mix(colour, vec3(0.76, 0.69, 0.67), 0.60 * smoothstep(0.24, 0.08, size) * ring * smoothstep(0.3, -0.3, d));
	} else if (coast == 9) { // Storm Coast: what is left of a croft, two rooms and a yard, and nettles where people have lived
		vec2 half_ = vec2(wide * 0.62, wide * 0.26), a = abs(q) - half_;
		float d = max(a.x, a.y), kept = smoothstep(0.62, 0.50, 0.55 * small + 0.45 * broad), inside = smoothstep(0.2, -0.6, d + 0.8 * (small - 0.5));
		colour = mix(colour, earth * (0.72 + 0.4 * fine), 0.55 * inside * smoothstep(0.35, 0.6, fine + 0.4 * (small - 0.5)));
		colour = mix(colour, vec3(0.070, 0.112, 0.036) * (0.7 + 0.7 * fine), 0.75 * smoothstep(3.6, 0.8, abs(d) + 3.0 * (small - 0.5)) * (1.0 - 0.6 * inside));
		bool door = abs(q.x - wide * 0.14) < 1.0 && q.y > 0.0;
		vec3 wall = granite * 1.05;
		if (!door && kept > 0.35) {
			bool side = a.x > a.y;
			vec2 over = side ? vec2(sign(q.x), 0.0) : vec2(0.0, sign(q.y));
			float along = (side ? q.y : q.x) + (side ? 50.0 : 90.0) * (over.x + over.y) + 200.0;
			stone_row(n, d + 0.28, along, 0.66, size, over * turn, wall, 881);
			stone_row(n, d - 0.28, along + 0.4, 0.72, size, over * turn, wall, 883);
		}
		if (d < -0.5 && kept > 0.2) stone_row(n, q.x + wide * 0.16, q.y + 40.0, 0.62, size, vec2(1.0, 0.0) * turn, wall * 0.9, 885); // the wall between the rooms
		stones(n, ground, 0.8, 0.45 * smoothstep(3.0, 0.5, abs(d)), size, wall, 887); // what has fallen
	} else if (coast == 10) { // Sunken Harbour: the floor of a hall, made of ten thousand little stones
		float tile = 0.17;
		// Its round picture reaches out of the corner that is left of the room, so no player sees a whole ring and takes it for a place to capture.
		vec2 on = (floor(q / tile) + 0.5) * tile + vec2(wide * 0.98, -wide * 0.55), room = abs(q) - vec2(wide * 0.78, wide * 0.50);
		float a = atan(on.y, on.x), f = length(on) / wide;
		vec3 ivory = vec3(0.60, 0.54, 0.42), blue = vec3(0.055, 0.150, 0.215), teal = vec3(0.100, 0.290, 0.290), red = vec3(0.330, 0.115, 0.060), ochre = vec3(0.50, 0.33, 0.115), own = ivory;
		float ray = abs(fract(a * 16.0 / 6.28318) - 0.5) * 2.0; // 0 to 1
		if (f < 0.10) own = ochre;
		else if (f < 0.12) own = blue;
		else if (f < 0.44) own = ray > (f - 0.12) / 0.32 ? (mod(floor(a * 16.0 / 6.28318), 2.0) == 0.0 ? red : ochre) : ivory;
		else if (f < 0.47) own = blue;
		else if (f < 0.66) { // waves that run around
			float w = fract(a * 14.0 / 6.28318), h = (f - 0.47) / 0.19;
			vec2 curl = vec2((w - 0.55) * 1.5, h - 0.55);
			own = h < 0.28 + 0.34 * smoothstep(0.0, 0.5, w) * step(w, 0.62) || abs(length(curl) - 0.26) < 0.09 && curl.y > -0.16 ? teal : ivory;
		} else if (f < 0.69) own = blue;
		else if (f < 0.90) { // two bands that are plaited
			float w = a * 18.0 / 6.28318 * 3.14159, h = (f - 0.795) / 0.105, one = abs(h - 0.55 * sin(w)), two = abs(h + 0.55 * sin(w));
			own = one < 0.17 ? red : two < 0.17 ? ochre : min(one, two) < 0.27 ? ivory : blue * 0.9;
		} else if (f < 0.93) own = ivory;
		else own = mod(floor(f * 9.0), 3.0) == 0.0 ? blue : ivory;
		vec4 luck = chance(ivec2(floor(q / tile)), 891);
		vec2 in_ = abs(fract(q / tile) - 0.5) * tile;
		float joint = smoothstep(tile * 0.34, tile * 0.5, max(in_.x, in_.y)) * shows(tile * 0.6, size);
		own = mix(own, mix(ivory, earth, 0.5) * (0.35 + 0.65 * dot(own, vec3(0.30, 0.59, 0.11)) / 0.53), 0.45); // the sun has bleached it
		own *= (0.80 + 0.36 * luck.x) * (1.0 - 0.55 * joint) * (0.82 + 0.36 * small);
		float lies = smoothstep(0.62, 0.52, 0.50 * broad + 0.50 * small + 0.10 * (fine - 0.5) + 0.10 * smoothstep(0.6, 1.0, r / wide)) * smoothstep(0.3, 0.0, max(room.x, room.y) + 2.5 * (small - 0.5)) * step(0.03, luck.y);
		colour = mix(colour, mix(own, earth, 0.10), 0.94 * lies);
		lean = mix(lean, (luck.zw - 0.5) * 0.16, lies);
		rough = mix(rough, 0.50, lies);
		bool side = room.x > room.y;
		vec2 over = side ? vec2(sign(q.x), 0.0) : vec2(0.0, sign(q.y));
		if (small < 0.50) stone_row(n, max(room.x, room.y) - 0.4, (side ? q.y : q.x) + 200.0 + 60.0 * over.x + 90.0 * over.y, 0.9, size, over * turn, vec3(0.46, 0.41, 0.32), 893); // the foot of its walls
	} else if (coast == 11) { // Wadden Sea: where an old ship has come to rest, its pool and its weed
		float d = length(q * vec2(0.62, 1.5)) - wide * 0.44 + 6.0 * (small - 0.5) + 0.6 * (fine - 0.5);
		colour = mix(colour, mix(vec3(0.200, 0.165, 0.110), vec3(0.300, 0.255, 0.175), fine), 0.88 * smoothstep(4.2, 1.2, d + 1.6 * (small - 0.5)));
		pool_at(colour, lean, rough, n, d, vec3(0.170, 0.180, 0.140), vec3(0.100, 0.135, 0.140), vec3(0.110, 0.090, 0.060), 2.6);
		litter(n, ground, 0.40, 0.8 * smoothstep(3.6, 0.6, d) * step(0.0, d), size, false, 901);
		colour = mix(colour, vec3(0.075, 0.085, 0.030), 0.7 * smoothstep(0.55, 0.15, abs(d - 1.5 + 0.9 * (fine - 0.5))) * smoothstep(0.4, 0.6, small));
	} else if (coast == 12) { // White Sea: a labyrinth of stones, which people have laid on this shore for three thousand years
		r = length(q * vec2(0.92, 1.28)) + 1.6 * (small - 0.5); // nobody has drawn it with a cord
		float gap = wide / 7.0, turns = r / gap - angle / 6.28318, lane = (fract(turns) - 0.5) * gap;
		colour = mix(colour, vec3(0.400, 0.440, 0.500) * (0.82 + 0.35 * fine), 0.75 * smoothstep(wide * 1.05, wide * 0.9, r)); // trodden snow
		colour = mix(colour, vec3(0.255, 0.240, 0.190), 0.50 * smoothstep(0.42, 0.62, small) * smoothstep(wide, wide * 0.8, r));
		float entry = smoothstep(0.8, 1.1, abs(q.y)) + step(q.x, 0.0); // the way in
		float snowed = smoothstep(0.44, 0.58, 0.5 * small + 0.3 * broad + 0.2 * fine + 0.22 * smoothstep(-0.1, 0.35, (q.y + 0.4 * q.x) / wide)); // most of all over one half, so no ring is whole
		 // here the snow lies over it
		if (r > gap * 0.9 && r < wide && entry > 0.5 && snowed < 0.6 && (q.y + 0.4 * q.x) / wide < 0.20 * (small - 0.5) - 0.12) stone_row(n, lane, around + floor(turns) * 37.0, 0.72, size, out_, vec3(0.300, 0.300, 0.305) * (0.8 + 0.5 * fine) + 0.25 * snowed + 0.10 * smoothstep(0.55, 0.75, small), 911 + int(floor(turns)));
	}
	colour = mix(colour, n.own * (0.85 + 0.3 * fine), n.cover) * n.dark;
	lean = mix(lean, vec2(-n.lean.x, n.lean.y), n.cover);
	rough = mix(rough, 0.78, n.cover);
	stands = max(stands, n.high * n.cover);
	return colour;
}
