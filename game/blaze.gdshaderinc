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
float inside(vec2 p) { vec2 rim = smoothstep(1.0, 0.72, abs(p)); return rim.x * rim.y; }

// White heart, yellow, orange, and a rim of deep red that goes out in black.
vec3 burning(float heat) {
	vec3 light = vec3(0.62, 0.034, 0.002) * smoothstep(0.07, 0.24, heat);
	light = mix(light, vec3(1.75, 0.36, 0.022), smoothstep(0.17, 0.36, heat));
	light = mix(light, vec3(2.5, 1.12, 0.17), smoothstep(0.33, 0.56, heat));
	return mix(light, vec3(3.3, 2.5, 1.35), smoothstep(0.58, 0.90, heat));
}

// How much light falls on smoke. Way is where the sun is, seen in the picture.
float lit_from(vec4 gas, vec2 way) {
	float aside = way.x > 0.0 ? gas.b : 0.75 - 0.6 * gas.b, over = way.y > 0.0 ? gas.a : 0.75 - 0.6 * gas.a;
	return 0.34 + 1.05 * (abs(way.x) * aside + abs(way.y) * over) / max(abs(way.x) + abs(way.y), 0.2);
}
