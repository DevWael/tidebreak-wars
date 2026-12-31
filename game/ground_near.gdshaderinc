// The ground from near: stones, shells, leaves, blades, cracks and ripples, each with a form that takes light. Only ground_paint.glsl reads this, once for each point
// of a page, so it may be dear. What is smaller than two points of the page fades out: from the usual height nothing flickers.

struct Near {
	float high;  // in m, over the ground around it
	vec2 lean;   // how much it rises to the east and to the south
	vec3 own;    // the colour of what lies there
	float cover; // how much of the ground it hides
	float dark;  // 1 in the open, less beside and between things
};

uvec2 stirred(uvec2 v) {
	v = v * 1664525u + 1013904223u;
	v.x += v.y * 1664525u; v.y += v.x * 1664525u;
	v ^= v >> 16u;
	v.x += v.y * 1664525u; v.y += v.x * 1664525u;
	return v ^ (v >> 16u);
}
// Four numbers by chance for a field, 0 to 1.
vec4 chance(ivec2 field, int kind) {
	uvec2 a = stirred(uvec2(field + 40000) + uvec2(kind * 7919, kind * 104729)), b = stirred(a + 77u);
	return vec4(a & 65535u, b & 65535u) / 65535.0;
}
float shows(float wide, float size) { return smoothstep(1.2, 3.2, wide / size); }

// Whatever is higher lies on top.
void lay(inout Near n, float high, vec2 lean, vec3 own, float cover) {
	if (cover <= 0.0 || high < n.high) return;
	n.high = mix(n.high, high, cover);
	n.lean = mix(n.lean, lean, cover);
	n.own = mix(n.own, own, cover);
	n.cover = max(n.cover, cover);
}

// Each thing has a field with its middle in it and reaches no further than half a field out of it, so a look at four fields finds them all.

// Stones with broken sides. wide: of a field, in m. much: how many fields have one.
void stones(inout Near n, vec2 at, float wide, float much, float size, vec3 land, int kind) {
	float see = shows(wide * 0.5, size);
	if (see <= 0.0 || much <= 0.0) return;
	vec2 p = at / wide;
	ivec2 here = ivec2(ceil(p - 1.5));
	for (int z = 0; z <= 1; z++) for (int x = 0; x <= 1; x++) {
		ivec2 field = here + ivec2(x, z);
		vec4 luck = chance(field, kind), more = chance(field, kind + 1);
		if (luck.x > much) continue;
		float round_it = wide * (0.13 + 0.21 * luck.y * luck.y), turn = 6.2832 * luck.z;
		vec2 off = (p - vec2(field) - 0.25 - 0.5 * more.xy) * wide;
		mat2 to = mat2(cos(turn), -sin(turn), sin(turn), cos(turn));
		vec2 q = to * off * vec2(1.0, 1.15 + 0.6 * more.z), side = vec2(1.0, 0.0);
		float edge = -1.0;
		for (int s = 0; s < 5; s++) {
			float a = 1.2566 * float(s) + 0.9 * fract(luck.w * float(s * 7 + 3)), far = 0.80 + 0.25 * fract(more.w * float(s * 5 + 2));
			vec2 way = vec2(cos(a), sin(a));
			float d = dot(q, way) / far;
			if (d > edge) { edge = d; side = way / far; }
		}
		float ring = length(q), d = mix(ring, edge, 0.6) / round_it;
		if (d > 2.2) continue;
		n.dark *= 1.0 - 0.50 * see * exp(-3.2 * max(d - 1.0, 0.0)) * smoothstep(2.2, 1.6, d);
		vec2 rise = -(mix(q / max(ring, 0.0001), side, 0.6)) * 2.0 * d * d * d * 0.62; // the top is nearly flat and the sides are steep
		rise = rise * to * vec2(1.0, 1.0);
		float soft = clamp((1.0 - d) * round_it / size + 0.5, 0.0, 1.0);
		vec3 own = mix(land * 1.05, vec3(0.30, 0.285, 0.265), 0.55) * (0.62 + 0.95 * more.x * more.x + 0.25 * (more.y - 0.5));
		lay(n, round_it * 0.62 * (1.0 - 0.5 * d * d * d * d), rise + (more.zw - 0.5) * 0.35, own, soft * see);
	}
}

// Shells: a fan with ribs. Leaves: longer than wide, with a rib in the middle.
void litter(inout Near n, vec2 at, float wide, float much, float size, bool leaves, int kind) {
	float see = shows(wide * 0.35, size);
	if (see <= 0.0 || much <= 0.0) return;
	vec2 p = at / wide;
	ivec2 here = ivec2(ceil(p - 1.4));
	for (int z = 0; z <= 1; z++) for (int x = 0; x <= 1; x++) {
		ivec2 field = here + ivec2(x, z);
		vec4 luck = chance(field, kind), more = chance(field, kind + 1);
		if (luck.x > much) continue;
		float large = wide * (0.14 + 0.18 * luck.y), turn = 6.2832 * luck.z;
		vec2 off = (p - vec2(field) - 0.2 - 0.6 * more.xy) * wide;
		mat2 to = mat2(cos(turn), -sin(turn), sin(turn), cos(turn));
		vec2 q = to * off / large;
		vec3 own;
		float d, high;
		vec2 rise;
		if (leaves) {
			float thin = 0.42 * (1.0 - 0.75 * q.x * q.x * sign(q.x) * 0.5);
			d = length(vec2(q.x, q.y / thin));
			float rib = smoothstep(0.10, 0.0, abs(q.y));
			own = mix(vec3(0.20, 0.095, 0.030), vec3(0.23, 0.175, 0.055), more.z) * (0.45 + 0.8 * more.w) * (1.0 - 0.3 * rib);
			rise = vec2(0.35 * q.x, 0.9 * sign(q.y) * (0.5 - rib));
			high = 0.012 + 0.01 * luck.w;
		} else {
			float a = atan(q.y, q.x + 0.75);
			d = length(q) * (1.0 + 0.10 * smoothstep(0.4, 1.0, abs(a)));
			float ribs = sin(a * 16.0);
			own = mix(vec3(0.62, 0.57, 0.48), mix(vec3(0.52, 0.31, 0.24), vec3(0.24, 0.24, 0.29), step(0.6, more.z)), step(0.45, more.z) * 0.8) * (0.65 + 0.4 * more.w) * (0.88 + 0.12 * ribs);
			rise = -q * 0.9 + 0.30 * cos(a * 16.0) * vec2(-sin(a), cos(a));
			high = large * 0.35 * (1.0 - 0.5 * d * d);
		}
		if (d > 1.7) continue;
		n.dark *= 1.0 - 0.40 * see * smoothstep(1.7, 1.0, d);
		lay(n, high, rise * to, own, clamp((1.0 - d) * large * 0.5 / size + 0.5, 0.0, 1.0) * see);
	}
}

// Blades that lie and stand in all directions, bent, the tips lighter.
void blades(inout Near n, vec2 at, float wide, float much, float size, vec3 land, float wind, int kind) {
	float see = shows(wide * 0.13, size);
	if (see <= 0.0 || much <= 0.0) return;
	vec2 p = at / wide;
	ivec2 here = ivec2(ceil(p - 1.5));
	for (int z = 0; z <= 1; z++) for (int x = 0; x <= 1; x++) for (int b = 0; b < 8; b++) {
		vec4 luck = chance(here + ivec2(x, z), kind + b * 2);
		if (luck.x > much) continue;
		vec4 more = chance(here + ivec2(x, z), kind + b * 2 + 1);
		float turn = wind + 3.6 * (luck.y - 0.5), thick = wide * (0.024 + 0.022 * more.z), long_it = wide * (0.46 + 0.46 * luck.w);
		vec2 way = vec2(cos(turn), sin(turn)), beside = vec2(-way.y, way.x), off = (p - vec2(here + ivec2(x, z)) - more.xy) * wide;
		float t = dot(off, way) / long_it + 0.5;
		if (t < -0.05 || t > 1.05) continue;
		t = clamp(t, 0.0, 1.0);
		float aside = dot(off, beside) - (luck.z - 0.5) * 0.40 * long_it * t * t, half_wide = max(thick * (1.0 - 0.85 * t * t), 0.0001), d = abs(aside) / half_wide;
		// What is thinner than a point covers only a part of it.
		float cover = clamp((half_wide - abs(aside)) / size + 0.5, 0.0, 1.0) * min(1.0, 2.2 * half_wide / size);
		n.dark *= 1.0 - 0.055 * see * smoothstep(half_wide * 2.0 + size, half_wide, abs(aside + 0.4 * thick)) * (1.0 - t);
		vec3 own = mix(land, dot(land, vec3(0.30, 0.59, 0.11)) * vec3(0.98, 1.22, 0.34), 0.45) * (1.00 + 0.80 * t + 0.20 * step(0.0, aside)) * mix(vec3(0.86, 1.16, 0.70), vec3(1.42, 1.22, 0.88), more.w * more.w);
		lay(n, wide * (0.08 + 0.4 * t) * (0.4 + 0.6 * more.w), beside * sign(aside) * -0.18 * min(d, 1.0) + way * 0.12, own, cover * see * 0.9);
	}
}

// Dry ground breaks into plates. Gives how deep the crack is, 0 to 1, and which way the edge leans.
vec3 cracks(vec2 at, float wide, float gap, float size, int kind) {
	float see = shows(gap * 2.0, size);
	if (see <= 0.0) return vec3(0.0);
	vec2 p = at / wide;
	ivec2 here = ivec2(floor(p));
	vec2 first = vec2(9.0), nearest = vec2(0.0);
	for (int z = -1; z <= 1; z++) for (int x = -1; x <= 1; x++) {
		vec2 to = vec2(here + ivec2(x, z)) + 0.15 + 0.7 * chance(here + ivec2(x, z), kind).xy - p;
		if (dot(to, to) < dot(first, first)) first = to;
	}
	float edge = 9.0;
	for (int z = -1; z <= 1; z++) for (int x = -1; x <= 1; x++) {
		vec2 to = vec2(here + ivec2(x, z)) + 0.15 + 0.7 * chance(here + ivec2(x, z), kind).xy - p;
		if (dot(to - first, to - first) < 0.0001) continue;
		float d = dot(0.5 * (first + to), normalize(to - first));
		if (d < edge) { edge = d; nearest = normalize(to - first); }
	}
	edge *= wide;
	float deep = smoothstep(gap, gap * 0.25, edge), rim = smoothstep(gap * 2.6, gap, edge) * (1.0 - 0.5 * deep);
	return vec3(deep, -nearest * rim * 0.9) * see;
}

// What each material has:        sand  grass rock  wet   mud   rippl soil  mead  snow  ice   fores pavin deser grave salt  jungl
const float STONES[16] = float[16](0.10, 0.10, 0.45, 0.08, 0.10, 0.05, 0.55, 0.05, 0.00, 0.00, 0.22, 0.12, 0.50, 1.00, 0.06, 0.12);
const float SHELLS[16] = float[16](0.30, 0.00, 0.00, 0.34, 0.10, 0.26, 0.00, 0.00, 0.00, 0.00, 0.00, 0.00, 0.02, 0.04, 0.00, 0.00);
const float LEAVES[16] = float[16](0.00, 0.06, 0.00, 0.00, 0.03, 0.00, 0.10, 0.10, 0.00, 0.00, 0.95, 0.03, 0.00, 0.03, 0.00, 0.85);
const float BLADES[16] = float[16](0.00, 1.00, 0.04, 0.00, 0.00, 0.00, 0.12, 1.00, 0.00, 0.00, 0.25, 0.00, 0.00, 0.02, 0.00, 0.55);
const float CRACKS[16] = float[16](0.00, 0.00, 0.75, 0.00, 0.70, 0.00, 0.22, 0.00, 0.00, 0.55, 0.00, 0.30, 0.10, 0.00, 1.00, 0.00);
const float RIBS[16] = float[16](  0.55, 0.00, 0.00, 0.60, 0.10, 1.00, 0.00, 0.00, 0.45, 0.00, 0.00, 0.00, 0.65, 0.00, 0.00, 0.00);
#define SHARE(table) dot(weight, vec3(table[kinds.x], table[max(kinds.y, 0)], table[max(kinds.z, 0)]))

/// at: in m. calm: 0 on slopes, where nothing lies. beach: 1 where the sea comes, 0 above it.
Near from_near(vec2 at, ivec3 kinds, vec3 weight, vec3 land, float size, float calm, float beach) {
	Near n = Near(0.0, vec2(0.0), land, 0.0, 1.0);
	if (kinds.x < 0 || size > 0.3) return n;
	// Things lie in groups, with bare ground between them.
	float group = smoothstep(0.34, 0.66, textureLod(paper_map, at / 17.0, 0.0).r), other = smoothstep(0.36, 0.62, textureLod(paper_map, at.yx / 9.0 + 0.4, 0.0).r);
	vec2 bent = at + (textureLod(paper_map, at / 5.3, 0.0).rg - 0.5) * 0.35;

	float ribs = SHARE(RIBS) * calm;
	if (ribs > 0.0) {
		// Ripples as wind and water make them: they wander, fork and fade away.
		float wander = textureLod(paper_map, at / 13.0, 0.0).r * 9.0 + textureLod(paper_map, at.yx / 37.0, 0.0).r * 14.0;
		vec2 way = normalize(vec2(0.62, 0.78));
		float wave = mix(0.17, 0.30, beach), phase = dot(at, way) * 6.2832 / wave + wander * 1.6, see = shows(wave * 0.45, size) * ribs * (0.25 + 0.75 * other);
		float crest = sin(phase + 0.45 * sin(phase));
		n.high += 0.010 * see * crest;
		n.lean += way * see * cos(phase + 0.45 * sin(phase)) * 0.42;
		n.dark *= 1.0 - 0.16 * see * smoothstep(0.2, -1.0, crest);
	}
	float broken = SHARE(CRACKS);
	if (broken > 0.0) {
		vec3 large = cracks(bent, 0.62, 0.016, size, 501), small = cracks(bent * 1.0 + 7.0, 0.19, 0.006, size, 503) * 0.6 * other;
		float much = smoothstep(0.02, 0.35, broken * (0.35 + 0.9 * group));
		vec3 both = (large + small) * much;
		n.high -= 0.03 * both.x;
		n.lean += both.yz * 0.8;
		n.dark *= 1.0 - 0.62 * clamp(both.x, 0.0, 1.0);
	}
	float grown = SHARE(BLADES) * calm;
	if (grown > 0.0) {
		float wind = 6.2832 * textureLod(paper_map, at / 41.0, 0.0).r;
		blades(n, at, 0.16, grown * (0.72 + 0.28 * group), size, land, wind, 101);
		blades(n, at + 3.7, 0.30, grown * (0.35 + 0.60 * other), size, land * 1.06, wind + 0.8, 121);
	}
	litter(n, at, 0.17, SHARE(LEAVES) * calm * (0.30 + 0.70 * other), size, true, 201);
	litter(n, at + 0.09, 0.13, SHARE(LEAVES) * calm * 0.7 * group, size, true, 211);
	litter(n, at, 0.15, SHARE(SHELLS) * calm * beach * (0.10 + 0.90 * other * group), size, false, 221);
	litter(n, at + 0.31, 0.34, SHARE(SHELLS) * calm * beach * 0.35 * group, size, false, 231);
	float stony = SHARE(STONES) * calm;
	stones(n, at, 0.085, stony * (0.15 + 0.85 * group), size, land, 301);
	stones(n, at + 1.3, 0.28, stony * (0.05 + 0.75 * other * group), size, land, 311);
	stones(n, at + 2.9, 0.95, stony * 0.42 * group * group, size, land, 321);
	return n;
}
