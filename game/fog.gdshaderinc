// What the player knows of the map. Fog.cs paints it; every shader that draws something on the battlefield reads it.
global uniform sampler2D fog_map : filter_linear, repeat_disable; // found, in sight now; one point for each 4 m
global uniform sampler2D paper_map : filter_linear_mipmap, repeat_enable; // large soft lumps, fine fibres
global uniform float fog_on; // 0 where nothing is hidden: the speed test and development pictures

const vec2 FOG_SIZE = vec2(448.0, 400.0); // the map in m

// The world goes on outside the map. It counts as known a little beyond the known part of the border.
float fog_beyond(vec2 at) {
	vec2 out_by = max(max(-at, at - FOG_SIZE), vec2(0.0));
	return smoothstep(74.0, 46.0, length(out_by));
}

// For whole objects: known, in sight.
vec2 fog_of(vec3 root) {
	vec2 fog = textureLod(fog_map, root.xz / FOG_SIZE, 0.0).rg;
	return mix(vec2(1.0), fog * fog_beyond(root.xz), fog_on);
}

// For the ground and the sea: four looks in between the points give round borders instead of steps.
vec2 fog_at(vec2 at) {
	if (fog_on < 0.5) return vec2(1.0);
	vec2 size = FOG_SIZE / 4.0, p = at / 4.0 - 0.5, cell = floor(p), f = p - cell;
	vec2 w0 = (1.0 - f) * (1.0 - f) * (1.0 - f), w1 = 4.0 - 6.0 * f * f + 3.0 * f * f * f, w3 = f * f * f, w2 = 6.0 - w0 - w1 - w3;
	vec2 left = w0 + w1, right = w2 + w3, a = (cell - 0.5 + w1 / left) / size, b = (cell + 1.5 + w3 / right) / size;
	vec2 fog = textureLod(fog_map, a, 0.0).rg * left.x * left.y + textureLod(fog_map, vec2(b.x, a.y), 0.0).rg * right.x * left.y
		+ textureLod(fog_map, vec2(a.x, b.y), 0.0).rg * left.x * right.y + textureLod(fog_map, b, 0.0).rg * right.x * right.y;
	return fog / 36.0 * fog_beyond(at);
}

// Ground that was seen before and is not in sight now: darker, with most of its colour gone.
vec3 remembered(vec3 colour, float sight) {
	vec3 memory = mix(vec3(dot(colour, vec3(0.30, 0.55, 0.15))), colour, 0.42) * vec3(0.36, 0.40, 0.45);
	return mix(memory, colour, sight);
}
