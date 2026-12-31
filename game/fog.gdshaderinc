// What the player knows of the map. Fog.cs paints it; every shader that draws something on the battlefield reads it.
global uniform sampler2D fog_map : filter_linear, repeat_disable; // found, in sight now; one point for each 4 m
global uniform sampler2D paper_map : filter_linear_mipmap, repeat_enable; // large soft lumps, fine fibres
global uniform float fog_on; // 0 where nothing is hidden: the speed test and development pictures

#if CURRENT_RENDERER != RENDERER_COMPATIBILITY
global uniform sampler2D fog_smooth : filter_linear, repeat_disable; // the same with round borders, one point for each 2 m: FogSmooth.cs
global uniform float fog_smooth_there;
#endif

global uniform vec2 fog_size; // the map in m

// The world goes on outside the map. It counts as known a little beyond the known part of the border, with an uneven edge.
// Moves a place outside along the border and tells how much of it is known at most.
float fog_beyond(inout vec2 at) {
	vec2 out_by = max(max(-at, at - fog_size), vec2(0.0));
	float far = length(out_by);
	if (far <= 0.0) return 1.0;
	float uneven = textureLod(paper_map, at / 260.0, 0.0).r - 0.5;
	at += (at.x < 0.0 || at.x > fog_size.x ? vec2(0.0, 1.0) : vec2(1.0, 0.0)) * min(far, 40.0) * (2.0 * uneven);
	return smoothstep(66.0, 26.0, far + 46.0 * uneven);
}

// For whole objects: known, in sight.
vec2 fog_of(vec3 root) {
	vec2 at = root.xz;
	float most = fog_beyond(at);
	return mix(vec2(1.0), textureLod(fog_map, at / fog_size, 0.0).rg * most, fog_on);
}

// How far a thing has come up at a place that is known this much. The clouds lie on ground and sea alone (clouds.gdshaderinc: until 0.98),
// so whatever stands there earlier stands on top of them: huts, towers and trees on the clouds.
float uncovered(float found) { return smoothstep(0.78, 0.94, found); }

// For the ground and the sea, with round borders instead of steps: one look, or four in between the points where nobody has smoothed it before.
vec2 fog_at(vec2 at) {
	if (fog_on < 0.5) return vec2(1.0);
	float most = fog_beyond(at);
#if CURRENT_RENDERER != RENDERER_COMPATIBILITY
	if (fog_smooth_there > 0.5) return textureLod(fog_smooth, at / fog_size, 0.0).rg * most;
#endif
	vec2 size = fog_size / 4.0, p = at / 4.0 - 0.5, cell = floor(p), f = p - cell;
	vec2 w0 = (1.0 - f) * (1.0 - f) * (1.0 - f), w1 = 4.0 - 6.0 * f * f + 3.0 * f * f * f, w3 = f * f * f, w2 = 6.0 - w0 - w1 - w3;
	vec2 left = w0 + w1, right = w2 + w3, a = (cell - 0.5 + w1 / left) / size, b = (cell + 1.5 + w3 / right) / size;
	vec2 fog = textureLod(fog_map, a, 0.0).rg * left.x * left.y + textureLod(fog_map, vec2(b.x, a.y), 0.0).rg * right.x * left.y
		+ textureLod(fog_map, vec2(a.x, b.y), 0.0).rg * left.x * right.y + textureLod(fog_map, b, 0.0).rg * right.x * right.y;
	return fog / 36.0 * most;
}

// Ground that was seen before and is not in sight now: darker, with most of its colour gone.
vec3 remembered(vec3 colour, float sight) {
	vec3 memory = mix(vec3(dot(colour, vec3(0.30, 0.55, 0.15))), colour, 0.62) * vec3(0.38, 0.43, 0.51) + vec3(0.004, 0.006, 0.008);
	return mix(memory, colour, sight);
}
