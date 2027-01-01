// What a machine remembers of where it was: mud, dust, snow and water. One look for all of them, and a few numbers for each unit: docs/alive.md.
// Whoever includes this has fog.gdshaderinc already.
uniform sampler2D tells : filter_nearest, repeat_disable; // two points for each unit: mud, dust, snow, height of the water; how wet, hatch, turning, tool
uniform vec3 dust_paint = vec3(0.36, 0.26, 0.145); // of the ground here
uniform vec3 mud_paint = vec3(0.085, 0.058, 0.034);

// at: on the model, in m as it is drawn. along: from 1 at the front wheel to -1 at the last one. mark: 1 on the colour of the side. shine: how much of the skin is covered, and how much of it is wet.
vec3 dirtied(vec3 skin, vec3 at, vec3 way, vec4 dirt, float wet, float luck, float mark, float far, float along, bool belt, float whole, inout vec2 shine) {
	dirt.xyz *= whole;
	vec2 spot = (abs(way.y) > 0.6 ? at.xz : vec2(at.x + at.z, at.y * 1.15)) + 17.0 * luck;
	// Three sizes: large lumps, hand-wide ones, and grit that only shows from near. The picture has soft lumps and fine fibres, so two looks are enough: docs/speed.md.
	float broad = clamp((textureLod(paper_map, spot * 0.052, 0.0).r - 0.5) * 2.4 + 0.5, 0.0, 1.0), fine_ = 0.5, grit = 0.5, run = 0.5;
	if (far < 0.95) {
		vec2 small = texture(paper_map, spot * 0.43 + 0.43).rg;
		fine_ = clamp((small.r - 0.5) * 2.6 + 0.5, 0.0, 1.0);
		grit = clamp((small.g - 0.5) * 1.6 + 0.5, 0.0, 1.0);
		run = textureLod(paper_map, vec2((at.x + at.z) * 0.95 + luck, at.y * 0.055 + luck), 0.0).r; // stretched: what ran down
	}
	float rough = 0.40 * broad + 0.35 * fine_ + 0.25 * grit, up = smoothstep(0.45, 0.9, way.y), down = 1.0 - up;
	// Glass is dark and smooth: wipers and hands keep it clear, or it looks broken. Down where the wheels are, dark is rubber and steel.
	float clear_ = 1.0 - smoothstep(0.075, 0.030, dot(skin, vec3(0.33))) * smoothstep(1.0, 1.35, at.y);
	// Dust: a thin film, most of it low down. The turret and the marks of the side stay clean: one has to know at once whose it is.
	float low = smoothstep(2.0, 0.4, at.y), clean = 1.0 - mark * mix(0.92, 0.60, smoothstep(1.1, 0.5, at.y));
	float film = dirt.y * (0.05 + 0.58 * low * low + 0.16 * up * smoothstep(2.3, 1.5, at.y)) * (0.72 + 0.56 * rough);
	film = clamp(film, 0.0, 0.80) * clean * mix(0.55, 1.0, smoothstep(0.0, 0.06, dot(skin, vec3(0.33)))); // glass and rubber keep less, and on them one sees it more
	skin = mix(skin, dust_paint * (0.88 + 0.24 * grit), film);
	// Mud: thick on what runs, thrown up higher the farther back, in lumps as large as a hand and a plate, and it has run down from there.
	float back = smoothstep(0.35, -1.0, along), edge = 0.15 + (0.85 + 0.55 * back) * dirt.x, some = smoothstep(0.0, 0.25, dirt.x), high = at.y - edge;
	float thick = smoothstep(0.30, -0.40, high + 0.9 * (0.5 - rough)) * (0.45 + 0.55 * smoothstep(0.25, 0.60, rough)), thrown = 0.0;
	if (far < 0.95 && down > 0.3 && at.y < 2.0) {
		// Splashes lie in arcs that rise to the back. Each has a clear edge.
		vec2 fan = vec2(at.z + at.x + 0.55 * at.y, at.y * 0.62 - 0.22 * at.z) + 9.0 * luck;
		vec2 lies = textureLod(paper_map, fan * 0.21, 0.0).rg;
		float splash = lies.r + 0.14 * (lies.g - 0.5);
		thrown = smoothstep(0.0, 0.055, splash - 0.555 - 0.24 * max(high, 0.0) + 0.05 * back);
		// Runs: thin, long, and only below what lies there.
		thrown = max(thrown, 0.60 * smoothstep(0.57, 0.62, run) * smoothstep(0.75, 0.05, high));
	}
	float runs_on = smoothstep(0.95, 0.55, at.y); // wheels wear an even coat: patches on them look like bites
	thick = clamp(max(max(thick, 0.88 * thrown), 0.62 * runs_on), 0.0, 1.0) * some * clean * clear_ * smoothstep(2.0, 1.2, at.y) * (belt ? 0.72 : 1.0);
	// It has grain and lumps, is darker where it is thick, and lets the light and dark of the part below through, or a wheel would lose its shape.
	vec3 clay = mud_paint * mix(1.45, 0.90, wet) * (0.55 + 0.50 * grit + 0.45 * fine_) * (1.12 - 0.30 * thick) * mix(0.55, 1.15, smoothstep(0.0, 0.16, dot(skin, vec3(0.33))));
	skin = mix(skin, clay, 0.88 * thick);
	// Where the water stood it is washed below, and a pale line of silt stays when it has dried.
	if (dirt.w > 0.0) {
		float line = at.y - dirt.w - 0.10 * (broad - 0.5);
		skin = mix(skin, dust_paint * 1.25, 0.62 * (1.0 - wet) * clean * down * smoothstep(0.075, 0.02, abs(line + 0.03)) * (0.6 + 0.6 * fine_));
	}
	// Snow: lies on what looks up, with a soft edge. On what runs only lumps of it stick, and the steel stays dark: all white it looks like glass.
	float cold = dirt.z * max(up * smoothstep(0.18, 0.50, dirt.z * 0.75 + 0.35 * rough - 0.06) * (1.0 - 0.75 * runs_on), 0.75 * smoothstep(0.52, 0.72, rough) * smoothstep(1.1, 0.5, at.y));
	cold = clamp(cold * 1.5, 0.0, 0.95) * mix(1.0 - 0.92 * mark, 0.62 * (1.0 - 0.96 * mark), smoothstep(0.0, 0.06, far)) /* a white tank on white snow had no side any more, least of all from the height of play */ * mix(0.35, 1.0, smoothstep(0.004, 0.05, dot(skin, vec3(0.33)))); // the driver keeps his glass clear
	skin = mix(skin, vec3(0.62, 0.68, 0.75) * (0.86 + 0.2 * fine_), cold);
	// Water: dark and shining up to where it stood, and it runs down in streaks.
	float run_down = down * 0.5 * smoothstep(0.55, 0.8, run + 0.12);
	float damp = wet * smoothstep(dirt.w + 0.10 + run_down, dirt.w - 0.06, at.y + 0.18 * (rough - 0.5));
	skin *= 1.0 - 0.46 * damp;
	shine = vec2(clamp(film * 0.9 + thick + cold, 0.0, 1.0), damp) * whole;
	return skin;
}
