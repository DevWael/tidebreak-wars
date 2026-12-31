// What a machine remembers of where it was: mud, dust, snow and water. One look for all of them, and a few numbers for each unit: docs/alive.md.
// Whoever includes this has fog.gdshaderinc already.
uniform sampler2D tells : filter_nearest, repeat_disable; // two points for each unit: mud, dust, snow, height of the water; how wet, hatch, turning, tool
uniform vec3 dust_paint = vec3(0.36, 0.26, 0.145); // of the ground here
uniform vec3 mud_paint = vec3(0.085, 0.058, 0.034);

// at: on the model, in m as it is drawn. shine: how much of the skin is covered, and how much of it is wet.
vec3 dirtied(vec3 skin, vec3 at, vec3 way, vec4 dirt, float wet, float luck, float mark, float far, bool belt, float whole, inout vec2 shine) {
	dirt.xyz *= whole;
	vec2 spot = (abs(way.y) > 0.6 ? at.xz : vec2(at.x + at.z, at.y * 1.15)) + 17.0 * luck;
	// Three sizes of one picture: large lumps, hand-wide ones, and grit that only shows from near.
	float broad = clamp((textureLod(paper_map, spot * 0.052, 0.0).r - 0.5) * 2.4 + 0.5, 0.0, 1.0), fine_ = 0.5, grit = 0.5;
	if (far < 0.95) {
		fine_ = clamp((textureLod(paper_map, spot * 0.37 + 0.43, 0.0).r - 0.5) * 2.6 + 0.5, 0.0, 1.0);
		grit = clamp((texture(paper_map, spot * 3.1 + 0.21).r - 0.5) * 2.0 + 0.5, 0.0, 1.0);
	}
	float rough = 0.40 * broad + 0.35 * fine_ + 0.25 * grit, up = smoothstep(0.45, 0.9, way.y), down = 1.0 - up;
	// Dust: a thin film over everything, most below and on what is flat. It is even: only its grit shows.
	float low = smoothstep(2.4, 0.4, at.y), film = dirt.y * (0.13 + 0.50 * low * low + 0.30 * up) * (0.72 + 0.56 * rough);
	film = clamp(film, 0.0, 0.80) * (1.0 - 0.50 * mark) * mix(0.55, 1.0, smoothstep(0.0, 0.06, dot(skin, vec3(0.33)))); // glass and rubber keep less, and on them one sees it more
	skin = mix(skin, dust_paint * (0.88 + 0.24 * grit), film);
	// Mud: thick on what runs, thinner and thinner upwards, and drops of it above. It dries paler than it came.
	float edge = 0.20 + 1.05 * dirt.x, high = at.y - edge + 0.9 * (0.5 - rough), some = smoothstep(0.0, 0.25, dirt.x);
	float thick = smoothstep(0.55, -0.45, high) * (0.35 + 0.65 * smoothstep(0.22, 0.62, rough + 0.35 * smoothstep(0.3, -0.4, high))) * some;
	float drops = smoothstep(0.72, 0.86, 0.6 * grit + 0.4 * fine_ + 0.10 * broad - 0.16 * max(at.y - edge, 0.0)) * smoothstep(0.1, 0.5, dirt.x) * down * step(at.y, 3.0);
	thick = clamp(max(thick, 0.65 * drops), 0.0, 1.0) * (1.0 - 0.35 * mark) * (belt ? 0.72 : 1.0);
	skin = mix(skin, mud_paint * mix(1.45, 0.90, wet) * (0.80 + 0.40 * grit), 0.90 * thick);
	// Snow: lies on what looks up, with a soft edge, and packs between the wheels.
	float cold = dirt.z * max(up * smoothstep(0.18, 0.50, dirt.z * 0.75 + 0.35 * rough - 0.06), 0.9 * smoothstep(0.30 + 0.7 * dirt.z, 0.05 + 0.5 * dirt.z, at.y + 0.6 * (rough - 0.5)));
	cold = clamp(cold * 1.5, 0.0, 0.95) * (1.0 - 0.45 * mark) * mix(0.35, 1.0, smoothstep(0.004, 0.05, dot(skin, vec3(0.33)))); // the driver keeps his glass clear
	skin = mix(skin, vec3(0.62, 0.68, 0.75) * (0.86 + 0.2 * fine_), cold);
	// Water: dark and shining up to where it stood, and it runs down in streaks.
	float run_down = down * 0.5 * smoothstep(0.55, 0.8, textureLod(paper_map, vec2(spot.x * 0.42, at.y * 0.03 + luck), 0.0).r + 0.12);
	float damp = wet * smoothstep(dirt.w + 0.10 + run_down, dirt.w - 0.06, at.y + 0.18 * (rough - 0.5));
	skin *= 1.0 - 0.46 * damp;
	shine = vec2(clamp(film * 0.9 + thick + cold, 0.0, 1.0), damp) * whole;
	return skin;
}
