// The paint of the ten countries, for units and buildings. The shader that includes this has fog.gdshaderinc already.
// COLOR.a of an instance is 2 x country + 1 for an enemy: see Paint.cs. Country 10 is nobody's: plain enamel.

float country_of(float code) { return floor(code / 2.0 + 0.01); }
float enemy_of(float code) { return step(0.5, code - 2.0 * country_of(code)); }

// Three colours for each: the ground colour, the large patches and the small marks. In linear light, in the order of countries.csv.
const vec3 COATS[30] = {
	vec3(0.290, 0.330, 0.365), vec3(0.120, 0.150, 0.185), vec3(0.440, 0.480, 0.510), // United States: the greys of aircraft and carriers
	vec3(0.105, 0.150, 0.055), vec3(0.150, 0.075, 0.032), vec3(0.018, 0.018, 0.016), // France: green, brown and black
	vec3(0.150, 0.165, 0.100), vec3(0.030, 0.050, 0.036), vec3(0.200, 0.075, 0.030), // Germany: grey-green with dark and rust-red dabs
	vec3(0.500, 0.400, 0.260), vec3(0.190, 0.120, 0.065), vec3(0.120, 0.165, 0.070), // Pakistan: stone, with brown and green like the hills
	vec3(0.270, 0.330, 0.190), vec3(0.075, 0.125, 0.065), vec3(0.420, 0.370, 0.220), // Ukraine: small squares of green and straw
	vec3(0.680, 0.720, 0.750), vec3(0.200, 0.240, 0.270), vec3(0.055, 0.068, 0.078), // Russia: snow, with splinters of grey
	vec3(0.260, 0.250, 0.085), vec3(0.085, 0.110, 0.035), vec3(0.024, 0.030, 0.014), // China: squares of olive and yellow-green
	vec3(0.580, 0.400, 0.210), vec3(0.260, 0.130, 0.055), vec3(0.700, 0.560, 0.360), // Egypt: warm sand with broad brown bands
	vec3(0.270, 0.220, 0.085), vec3(0.024, 0.028, 0.014), vec3(0.420, 0.370, 0.200), // North Korea: olive-brown with tiger stripes
	vec3(0.330, 0.330, 0.250), vec3(0.120, 0.170, 0.170), vec3(0.055, 0.060, 0.050)  // Iran: squares of stone grey and sea green
};
// How the patches lie: size in m, how much longer than wide, size of the squares in m (0: smooth edges), how much the large patches cover.
const vec4 PATTERNS[10] = {
	vec4(7.0, 1.6, 0.0, 0.40), vec4(6.0, 1.3, 0.0, 0.48), vec4(2.0, 1.0, 0.0, 0.56), vec4(5.0, 1.5, 0.0, 0.42), vec4(4.0, 1.4, 0.30, 0.50),
	vec4(5.5, 1.0, 0.0, 0.42), vec4(4.4, 1.2, 0.34, 0.48), vec4(8.5, 4.6, 0.0, 0.44), vec4(4.6, 4.2, 0.0, 0.46), vec4(4.8, 1.8, 0.42, 0.46)
};

// The coat at a place on the model. "at" is in m on the model, so the paint moves with it. Big things get bigger patches.
vec3 coat_of(float country, vec3 at, vec3 facing, float size, float blur) {
	int n = int(country + 0.5);
	vec4 pattern = PATTERNS[n];
	vec3 way = abs(facing);
	// Laid on from the side that faces it, and the sides continue the roof.
	vec2 flat_at = way.y > 0.55 ? at.xz : way.x > way.z ? vec2(at.x + at.y * sign(at.x), at.z) : vec2(at.x, at.z + at.y * sign(at.z));
	flat_at /= size;
	if (pattern.z > 0.0) flat_at = (floor(flat_at / pattern.z) + 0.5) * pattern.z;
	vec2 spot = vec2(flat_at.x * (n == 7 || n == 8 ? 0.35 : 1.0) + flat_at.y * (n == 7 || n == 8 ? 0.94 : 0.2), flat_at.y * (n == 7 || n == 8 ? 0.35 : 1.0) - flat_at.x * (n == 7 || n == 8 ? 0.94 : 0.2));
	vec2 wide = spot / pattern.x / vec2(1.0, pattern.y) * 0.24 + vec2(0.13, 0.37) * float(n);
	float large = textureLod(paper_map, wide, 2.0).r, small = textureLod(paper_map, wide * 2.3 + vec2(0.41, 0.17), 2.0).r;
	if (n == 5) { // splinters: straight edges
		vec2 cut = spot / 2.6;
		large = 0.5 + 0.22 * (fract(cut.x + 0.62 * cut.y + 0.31 * floor(cut.y * 0.8)) - fract(cut.y * 0.8 - 0.35 * cut.x + 0.27 * floor(cut.x)));
		small = 0.5 + 0.22 * (fract(cut.x * 1.7 - 0.9 * cut.y) - fract(cut.y * 1.3 + 0.7 * cut.x + 0.2));
	}
	float edge = pattern.z > 0.0 ? 0.002 : 0.010;
	edge += 0.05 * blur;
	vec3 coat = COATS[n * 3];
	coat = mix(coat, COATS[n * 3 + 1], smoothstep(0.5 - edge, 0.5 + edge, large - 0.5 + 0.5 + 0.32 * (pattern.w - 0.5)));
	coat = mix(coat, COATS[n * 3 + 2], smoothstep(0.5 - edge, 0.5 + edge, small - 0.085));
	return coat;
}

// The second sign of an enemy, for eyes that do not tell red from blue: his marks have dark slanting bars, own ones are plain.
vec3 side_mark(vec3 team, float enemy, vec3 at, float size, float far) {
	float across = (at.x * 0.8 + at.z + at.y * 0.6) / size;
	float bar = smoothstep(0.70, 0.74, abs(fract(across / 1.9) * 2.0 - 1.0));
	return mix(team * (1.0 + 0.35 * enemy), vec3(0.022, 0.016, 0.014), bar * enemy * (1.0 - 0.6 * far));
}
