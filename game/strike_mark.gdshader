shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
#include "res://fog.gdshaderinc"
#include "res://night.gdshaderinc"

// Marks of great heat: see StrikeMarks.cs. INSTANCE_CUSTOM: kind (0 glass, 1 the star of lightning, 2 heat in a hole, 3 ash, 4 burnt for ever, 5 mud, 6 sand, 7 a rift that glows, 8 one with cold light, 9 a snow of ash, 10 a furrow; its last number is how long it takes to get whole, in tens of seconds, 11 the print of a giant's foot), age in seconds, age from 0 to 1 (4: how hot it was), a number of its own (4: washed).
uniform sampler2D shape_map : filter_linear, repeat_disable; // height of the ground, see Terrain
uniform vec4 world;
varying vec2 at;
varying flat vec4 mark;
varying flat float size;
varying flat float broad;
varying vec3 place;
varying flat float seen;
varying flat float washed; // 4: how high the sea has been there since
varying float ground;

void vertex() {
	mark = INSTANCE_CUSTOM;
	at = VERTEX.xz;
	size = length(MODEL_MATRIX[0].xyz);
	broad = length(MODEL_MATRIX[2].xyz);
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	ground = textureLod(shape_map, (place.xz - world.xy) / world.zw, 0.0).r;
	VERTEX.y = ground + 0.12;
	washed = mark.w;
	if (mark.x > 3.5 && mark.x < 4.5) mark.w = fract(dot(MODEL_MATRIX[3].xz, vec2(0.137, 0.071)));
	vec2 fog = fog_of(MODEL_MATRIX[3].xyz);
	seen = smoothstep(0.4, 0.8, fog.x) * mix(0.35, 1.0, fog.y);
}

// From white hot to dark red and out.
vec3 hot(float heat) {
	vec3 light = mix(vec3(0.0), vec3(0.65, 0.05, 0.01), smoothstep(0.02, 0.25, heat));
	light = mix(light, vec3(2.0, 0.50, 0.06), smoothstep(0.22, 0.55, heat));
	return mix(light, vec3(3.0, 2.2, 1.2), smoothstep(0.60, 1.0, heat));
}

void fragment() {
	float far = length(at), age = mark.y, leaves = mark.x > 3.5 && mark.x < 4.5 ? 1.0 : smoothstep(1.0, 0.75, mark.z);
	vec2 lumps = texture(paper_map, place.xz / 23.0 + mark.w).rg, fine = texture(paper_map, place.zx / 6.5).rg;
	float cracks = pow(clamp(1.0 - 3.2 * abs(lumps.x + 0.35 * fine.x - 0.68), 0.0, 1.0), 3.0);
	vec3 colour = vec3(0.0);
	float cover = 0.0;
	if (mark.x < 0.5) {
		// Molten sand. A crust grows over it, and in its cracks it stays hot for longest.
		float edge = smoothstep(1.0, 0.70, far + 0.35 * (lumps.x - 0.5) + 0.2 * (fine.x - 0.5));
		float heat = exp(-age / 3.2) * (0.62 + 0.38 * edge) + 0.75 * cracks * exp(-age / 13.0);
		vec3 half_way = normalize(normalize(CAMERA_POSITION_WORLD - place) + vec3(0.45, 0.74, 0.50));
		float shine = pow(max(0.0, dot(normalize(vec3(fine.x - 0.5, 1.0, lumps.x - 0.5)), half_way)), 60.0);
		vec3 glass = mix(vec3(0.020, 0.026, 0.026), vec3(0.075, 0.105, 0.095), fine.x) + vec3(0.55, 0.62, 0.62) * shine * (1.0 - night.x);
		colour = glass + hot(clamp(heat, 0.0, 1.0) * edge);
		cover = edge * 0.90;
	} else if (mark.x < 1.5) {
		// Branches that run out from the middle and get thinner.
		float angle = atan(at.y, at.x), wave = 0.9 * sin(far * 7.0 + mark.w * 30.0) + 0.5 * sin(far * 17.0 + mark.w * 70.0);
		float arms = abs(fract((angle + wave * 0.20) / TAU * 7.0) - 0.5) * 2.0, twigs = abs(fract((angle - wave * 0.28) / TAU * 17.0 + 0.3) - 0.5) * 2.0;
		float reach = 0.72 + 0.28 * sin(floor((angle + wave * 0.20) / TAU * 7.0) * 2.7 + mark.w * 9.0);
		float line = smoothstep(0.17 * (1.1 - far), 0.0, (1.0 - arms) * far * 1.4) * smoothstep(reach, reach - 0.25, far);
		line = max(line, 0.8 * smoothstep(0.11 * (1.0 - far), 0.0, (1.0 - twigs) * far * 1.1) * smoothstep(0.75, 0.35, far));
		float heart = smoothstep(0.26, 0.10, far + 0.12 * (fine.x - 0.5));
		float body = clamp(line + heart, 0.0, 1.0);
		float heat = exp(-age / 3.2) * body;
		colour = vec3(0.022, 0.020, 0.022) + hot(heat) + vec3(0.35, 0.75, 1.9) * body * exp(-age / 0.7);
		cover = body * 0.95;
	} else if (mark.x > 10.5) {
		// Pressed earth with a bank around it: dark on the side of the sun, light on the other. Near the sea water stands in it.
		// The foot has four toes, and the earth between them stays; its bank is clods and gaps, never a drawn circle.
		float toes = 0.5 + 0.5 * cos(4.0 * atan(at.y, at.x) + mark.w * TAU), between = smoothstep(0.55, 0.05, toes) * smoothstep(0.22, 0.60, far);
		float rim = far + 0.34 * between + 0.34 * (lumps.x - 0.5) + 0.20 * (fine.x - 0.5), bank = smoothstep(0.60, 0.72, rim) * smoothstep(0.98, 0.76, rim), sole = smoothstep(0.70, 0.60, rim);
		vec2 turned = (place.xz - (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xz) / size; // the mark is turned by luck, the sun is not
		float side = dot(turned, vec2(0.67, 0.74)) / max(far, 0.1);
		colour = mix(vec3(0.052, 0.038, 0.024) * (0.7 + 0.6 * fine.x), vec3(0.24, 0.19, 0.125) * (0.55 + 0.75 * clamp(0.5 + 0.7 * side, 0.0, 1.0)), bank);
		colour = mix(colour, vec3(0.055, 0.105, 0.11), sole * smoothstep(1.6, 0.3, ground)) * mix(vec3(1.0), LEFT, night.x);
		cover = max(0.66 * sole * (0.55 + 0.45 * fine.x), 0.42 * bank * smoothstep(0.42, 0.72, 0.5 * lumps.y + 0.5 * fine.x + 0.25 * side)) * smoothstep(1.0, 0.90, far) * (1.0 - 0.55 * smoothstep(0.15, 0.8, mark.z));
	} else if (mark.x > 9.5) {
		// Torn open from one end to the other: a deep line of melted ground between two banks of burnt earth. Its middle stays hot for longest.
		float along = at.x * size, since = age - (at.x * 0.5 + 0.5) * mark.w * 10.0;
		float thin = clamp(broad / 9.0, 0.35, 1.0); // a narrow one is cut by a ray: its melted line is thin too, and cools sooner
		float off = abs(at.y * broad + thin * (2.6 * (lumps.x - 0.5) + 1.2 * sin(along * 0.19) + 0.8 * (fine.x - 0.5))), end = smoothstep(size, size - 7.0, abs(along) + 5.0 * (lumps.y - 0.5));
		float core = smoothstep(3.6 * thin, 1.4 * thin, off + 1.6 * thin * (fine.x - 0.5)), burnt = smoothstep(broad * 0.95, broad * 0.35, off + 5.0 * (lumps.y - 0.5));
		float heat = core * (0.55 * exp(-since / (5.0 * thin)) + 0.42 * exp(-since / (38.0 * thin))) + 0.75 * cracks * burnt * exp(-since / (26.0 * thin));
		colour = mix(vec3(0.085, 0.060, 0.036), vec3(0.016, 0.014, 0.013), max(burnt * 0.8, core)) * (0.6 + 0.8 * fine.x) * mix(vec3(1.0), LEFT, night.x) + hot(clamp(heat, 0.0, 1.0));
		cover = max(core * 0.97, burnt * 0.86) * end * smoothstep(0.0, 0.25, since);
	} else if (mark.x > 8.5) {
		// Ash that has come down like snow: thin, pale, and the ground shows through.
		float drift = smoothstep(0.32, 0.72, 0.40 * lumps.x + 0.30 * lumps.y + 0.30 * fine.x);
		colour = mix(vec3(0.13, 0.125, 0.12), vec3(0.34, 0.33, 0.325), drift) * mix(vec3(1.0), LEFT, night.x);
		cover = smoothstep(1.0, 0.10, far + 0.55 * (lumps.x - 0.5)) * mix(0.10, 0.58, drift) * smoothstep(0.0, 24.0, age);
	} else if (mark.x > 6.5) {
		// The ground breaks: cracks run out from the middle, twigs grow out of them, and what is below shines through.
		float angle = atan(at.y, at.x), cold = step(7.5, mark.x), metres = far * size;
		// So many m the cracks go aside, never more than they could at that distance from the middle.
		float aside = (2.2 * sin(metres * 0.21 + mark.w * 30.0) + 1.0 * sin(metres * 0.62 + mark.w * 70.0) + 3.0 * (lumps.x - 0.5)) / (metres + 5.0);
		float turn = (angle + mark.w * TAU + aside) / TAU, number = floor(turn * 9.0), ends = 0.62 + 0.38 * fract(sin(number * 12.9 + mark.w * 40.0) * 43.7);
		float runs = smoothstep(-0.2, 5.2, age), wide = mix(2.5, 0.5, far / ends) * smoothstep(0.0, 1.5, age - 4.5 * far) * (0.75 + 0.5 * fine.x) * clamp(size / 52.0, 0.36, 1.0);
		float line = smoothstep(wide, wide * 0.35, abs(fract(turn * 9.0) - 0.5) * TAU / 9.0 * metres) * smoothstep(ends * runs, ends * runs - 0.05, far);
		float twig = (angle - 1.6 * aside + 0.10 * sin(metres * 0.35 + number)) / TAU, thin = wide * 0.5;
		line = max(line, 0.85 * smoothstep(thin, thin * 0.3, abs(fract(twig * 20.0 + mark.w) - 0.5) * TAU / 20.0 * metres) * smoothstep(0.85 * ends * runs, 0.8 * ends * runs - 0.06, far) * smoothstep(0.20, 0.34, far));
		float shade = smoothstep(1.0, 0.25, far / max(runs, 0.05)) * (0.35 + 0.45 * cracks + 0.3 * (0.5 - lumps.y)); // the earth between them is lifted and dark
		float beat = 0.82 + 0.18 * sin(age * 5.0 - far * 9.0), open = 0.25 + 0.75 * smoothstep(0.30, 0.62, 0.6 * fine.x + 0.4 * lumps.y + 0.25 * (1.0 - far)), heat = line * open * (0.44 * exp(-age / 45.0) + 0.40 * exp(-age / 9.0)) * mix(beat, 1.0, smoothstep(8.0, 14.0, age));
		colour = vec3(0.030, 0.024, 0.019) + mix(hot(clamp(heat, 0.0, 1.0)), vec3(0.22, 0.75, 1.55) * line * (1.1 * exp(-age / 9.0) + 0.5 * exp(-age / 40.0)) * beat, cold);
		cover = max(line * 0.96, clamp(1.35 * shade, 0.0, 0.84)) * smoothstep(1.0, 0.92, far);
	} else if (mark.x > 5.5) {
		// Sand that a storm has left: long drifts across its way, with the ground between them.
		float ripple = 0.5 + 0.5 * sin(place.x * 0.55 + place.z * 0.42 + 9.0 * lumps.x), drift = smoothstep(0.35, 0.75, 0.55 * lumps.y + 0.25 * fine.x + 0.25 * ripple);
		colour = mix(vec3(0.36, 0.19, 0.075), vec3(0.62, 0.37, 0.165), drift * (0.6 + 0.4 * ripple)) * mix(vec3(1.0), LEFT, night.x);
		cover = smoothstep(1.0, 0.3, far + 0.6 * (lumps.x - 0.5)) * mix(0.30, 0.88, drift) * smoothstep(0.0, 5.0, age);
	} else if (mark.x > 4.5) {
		// What a flood leaves: brown mud with puddles that shine, and it dries up from its edge.
		float edge = smoothstep(1.0, 0.45, far + 1.0 * (lumps.x - 0.5) + 0.4 * (fine.x - 0.5) + 0.35 * mark.z), puddle = smoothstep(0.545, 0.63, 0.72 * texture(paper_map, place.zx / 74.0).r + 0.20 * lumps.y + 0.08 * fine.y) * smoothstep(0.8, 0.2, mark.z); // few and wide, not a speckle
		vec3 half_way = normalize(normalize(CAMERA_POSITION_WORLD - place) + vec3(0.45, 0.74, 0.50));
		float shine = pow(max(0.0, dot(normalize(vec3(0.25 * (fine.x - 0.5), 1.0, 0.25 * (lumps.x - 0.5))), half_way)), 24.0);
		colour = mix(vec3(0.078, 0.053, 0.030), vec3(0.080, 0.118, 0.135), puddle) * (0.7 + 0.6 * fine.x) + vec3(0.30, 0.34, 0.36) * shine * (0.15 + puddle) * (1.0 - night.x);
		colour *= mix(vec3(1.0), LEFT, night.x);
		cover = edge * mix(0.78, 0.9, puddle) * smoothstep(0.5, 4.0, age);
	} else if (mark.x > 3.5) {
		// Earth that was burnt black and thrown outwards in rays, brown and singed further out. Between the rays the grass still stands.
		float round_ = atan(at.y, at.x) / TAU;
		float rays = 0.60 * textureLod(paper_map, vec2(round_ * 2.0 + mark.w, far * 0.07), 0.0).r + 0.40 * textureLod(paper_map, vec2(round_ * 7.0 - mark.w, far * 0.16), 0.0).g;
		rays = mix(0.5 + 0.22 * (lumps.x - 0.5) + 0.10 * (fine.x - 0.5), rays, smoothstep(0.2, 0.7, mark.z)); // what only fell and burnt leaves no star
		float reach = far + 1.5 * (0.5 - rays) * smoothstep(0.15, 0.8, far) + 0.30 * (0.5 - lumps.x);
		float burnt = smoothstep(0.74, 0.36, reach), singed = smoothstep(0.98, 0.50, reach);
		colour = mix(vec3(0.120, 0.086, 0.050), vec3(0.019, 0.016, 0.014), burnt) * (0.55 + 0.9 * fine.x);
		colour = mix(colour, vec3(0.105, 0.100, 0.095), 0.55 * burnt * smoothstep(8.0, 45.0, age) * smoothstep(0.52, 0.72, 0.6 * lumps.y + 0.4 * fine.y)); // ash
		colour *= mix(vec3(1.0), LEFT, night.x);
		float heat = (0.80 * cracks * burnt * exp(-age / 11.0) + 0.75 * smoothstep(0.45, 0.05, reach) * exp(-age / 3.5)) * mark.z;
		colour += hot(clamp(heat, 0.0, 1.0));
		cover = max(0.95 * burnt, 0.78 * singed) * smoothstep(0.0, 0.35, age) * smoothstep(1.0, 0.86, far) * smoothstep(-0.10, 0.30, ground - washed + 0.5 * (fine.x - 0.5)); // where the sea has been it is gone
	} else if (mark.x > 2.5) {
		// Ash lies in soft drifts, pale on top of dark.
		float drift = smoothstep(0.30, 0.75, 0.40 * lumps.x + 0.35 * lumps.y + 0.25 * fine.x);
		colour = mix(vec3(0.075, 0.070, 0.068), vec3(0.24, 0.23, 0.225), drift) * mix(vec3(1.0), LEFT, night.x);
		cover = smoothstep(1.02, 0.45, far + 0.5 * (lumps.x - 0.5)) * mix(0.65, 0.92, drift) * smoothstep(0.0, 3.0, age);
	} else {
		// Only light: the hole itself is one of Scars.cs.
		float throat = smoothstep(0.85, 0.10, far + 0.25 * (fine.x - 0.5)), heat = clamp(throat * 0.95 * (0.35 + 0.65 * fine.x) * exp(-age / 3.0) + 0.70 * cracks * smoothstep(1.0, 0.5, far) * exp(-age / 9.0), 0.0, 1.0); // the ground cools first, its cracks last
		colour = hot(heat);
		cover = smoothstep(0.03, 0.30, heat);
	}
	cover *= leaves * seen;
	ALBEDO = colour * mix(1.0, 0.75, night.x) * cover;
	ALPHA = cover;
	ALBEDO = shining(ALBEDO);
}
