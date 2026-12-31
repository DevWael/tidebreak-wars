// Fire and smoke as gas really moves: four films that tools/pictures/fire.py has worked out, in one picture. Red is how hot it is, green how thick, blue how much
// light comes from the right and alpha how much from above. Effects.cs gives the picture to everything that draws puffs.
uniform sampler2D blaze_map : filter_linear_mipmap, repeat_disable;
const float BALL = 0.0, BURST = 1.0, FLAMES = 2.0, FUMES = 3.0;

vec4 one_of(float film, vec2 uv, float n) {
	vec2 cell = vec2(mod(n, 8.0), floor(n / 8.0)) + vec2(mod(film, 2.0), floor(film / 2.0)) * 8.0;
	return texture(blaze_map, (cell + clamp(uv, 0.004, 0.996)) / 16.0);
}

// A moment of a film. P is the place in the quad, from -1 to 1, with y upwards; n from 0 to 63.
vec4 film_at(float film, vec2 p, float n) {
	vec2 uv = vec2(p.x, -p.y) * 0.5 + 0.5;
	float first = floor(n), next = film == FLAMES ? mod(first + 1.0, 64.0) : min(first + 1.0, 63.0);
	return mix(one_of(film, uv, first), one_of(film, uv, next), n - first);
}

// The picture ends before its edge, or one would see the square.
float inside(vec2 p) { vec2 rim = smoothstep(1.0, 0.72, abs(p)); return rim.x * rim.y * smoothstep(1.12, 0.62, length(p)); }

// White heart, yellow, orange, and a rim of deep red that goes out in black.
vec3 burning(float heat) {
	vec3 light = vec3(0.30, 0.020, 0.002) * smoothstep(0.08, 0.22, heat);
	light = mix(light, vec3(1.60, 0.37, 0.024), smoothstep(0.13, 0.27, heat));
	light = mix(light, vec3(2.5, 1.12, 0.17), smoothstep(0.27, 0.50, heat));
	return mix(light, vec3(3.3, 2.5, 1.35), smoothstep(0.58, 0.90, heat));
}

// How hot one point of a blast looks: what lies in the folds goes out first, so there is dark smoke between the last fire.
float heat_of(vec4 gas) { return gas.r * mix(0.62 + 0.55 * gas.r, 1.38, smoothstep(0.25, 0.85, 0.5 * gas.a + 0.5 * gas.b)); }

// Pale smoke is dust: it has soft edges and little shade, or it would look like balls of cotton. 0 for soot, 1 for dust.
float dusty(vec3 colour) { return smoothstep(0.07, 0.30, dot(colour, vec3(0.3, 0.6, 0.1))); }

// Black smoke gets brown and then grey while it thins out. AGE from 0 to 1.
vec3 thinned(vec3 colour, float age, float dust) { return mix(colour, colour * 1.8 + vec3(0.050, 0.046, 0.042), (1.0 - dust) * smoothstep(0.25, 1.0, age)); }

// How much light falls on smoke. Way is where the sun is, seen in the picture.
float lit_from(vec4 gas, vec2 way) {
	float aside = way.x > 0.0 ? gas.b : 0.75 - 0.6 * gas.b, over = way.y > 0.0 ? gas.a : 0.75 - 0.6 * gas.a;
	return 0.34 + 1.05 * (abs(way.x) * aside + abs(way.y) * over) / max(abs(way.x) + abs(way.y), 0.2);
}

// Lamps and fires shine on smoke from below: only its lower folds get their light, and high up nothing is left of it. Up is where the sky is, seen in the picture.
float lamp_from(vec4 gas, vec2 up, float high) {
	float below = clamp(1.0 - (abs(up.x) * (up.x > 0.0 ? gas.b : 1.0 - gas.b) + abs(up.y) * (up.y > 0.0 ? gas.a : 1.0 - gas.a)) / max(abs(up.x) + abs(up.y), 0.2), 0.0, 1.0);
	return 1.7 * below * below * exp(-max(high - 2.0, 0.0) / 9.0);
}
