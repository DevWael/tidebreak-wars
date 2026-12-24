shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled;

// The sea. Colour tells the depth: clear where a tank can wade, green where ships can sail, dark blue in the basins.
uniform sampler2D shape_map : filter_linear, repeat_disable;  // height, patches, shade, slope of the ground
uniform sampler2D trails : filter_linear, repeat_disable;     // tracks, foam
uniform sampler2D foam_map : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray waves : filter_linear_mipmap_anisotropic, repeat_enable; // 16 frames: normal, normal, whitecaps
uniform vec4 world;
uniform vec2 map_size;
uniform float level;
uniform float preview;
varying vec3 place;

void vertex() { place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

vec3 wave(vec2 uv, float speed) {
	float frame = TIME * speed;
	return mix(texture(waves, vec3(uv, mod(floor(frame), 16.0))), texture(waves, vec3(uv, mod(floor(frame) + 1.0, 16.0))), fract(frame)).rgb;
}

void fragment() {
	vec4 shape = texture(shape_map, (place.xz - world.xy) / world.zw);
	float depth = level - shape.r;
	if (depth < 0.0) discard;
	vec2 uv = place.xz;
	float calm = smoothstep(0.0, 1.6, depth); // small waves in the shallows

	vec3 big = wave(uv / 46.0, 2.0), small = wave(vec2(-uv.y, uv.x) / 17.0 + 0.37, 2.6);
	vec2 lean = (big.rg - 0.5) * 0.9 + (small.rg - 0.5) * 0.7;
	NORMAL_MAP = vec3(0.5 + lean * mix(0.25, 0.75, calm), 1.0);

	vec3 wade = vec3(0.16, 0.42, 0.40), sail = vec3(0.012, 0.155, 0.185), deep = vec3(0.003, 0.030, 0.075);
	vec3 colour = mix(mix(wade, sail, smoothstep(0.5, 1.5, depth)), deep, smoothstep(2.9, 6.0, depth + 0.4 * shape.g));
	colour *= 1.0 + 0.35 * shape.g * smoothstep(1.0, 3.0, depth);
	float cover = mix(0.18, 0.62, smoothstep(0.0, 0.9, depth));
	cover = mix(cover, 0.97, smoothstep(0.9, 2.6, depth));

	// Foam: a band along the shore that breathes, waves rolling in, whitecaps far out, and what ships leave behind.
	float bubbles = texture(foam_map, uv / 9.0 + 0.02 * vec2(sin(TIME * 0.5), cos(TIME * 0.4))).r;
	float lace = texture(foam_map, uv.yx / 23.0 - TIME * 0.006).r;
	float shore = depth / max(shape.a, 0.035); // distance to the beach in m
	float breath = 0.5 + 0.5 * sin(TIME * 0.9 + 3.0 * shape.g + 0.05 * (uv.x - uv.y));
	float foam = smoothstep(1.6 + 1.3 * breath, 0.2, shore) * smoothstep(0.10, 0.45, bubbles + 0.35 * smoothstep(1.2, 0.0, shore));
	float roll = fract(shore / 7.0 + TIME * 0.11 + 0.8 * shape.g);
	foam += 0.75 * smoothstep(0.80, 0.97, roll) * smoothstep(11.0, 3.0, shore) * smoothstep(0.12, 0.5, lace + 0.4 * bubbles);
	foam += 0.45 * smoothstep(0.55, 1.0, big.b * (0.7 + 0.6 * lace)) * smoothstep(2.0, 5.0, depth);
	vec2 on_map = place.xz / map_size;
	float inside = step(0.0, min(min(on_map.x, on_map.y), min(1.0 - on_map.x, 1.0 - on_map.y)));
	float wake = texture(trails, on_map).g * inside;
	foam += smoothstep(0.12, 0.75, wake * (0.45 + 1.1 * max(bubbles, lace)));
	foam = clamp(foam, 0.0, 1.0);

	// Water that turns back into land at Ebb.
	float stripe = smoothstep(0.55, 0.60, fract((place.x + place.z) / 7.0)) * preview * step(-1.2, shape.r) * inside;
	colour = mix(colour, vec3(0.80, 0.55, 0.18), stripe * 0.7);
	float outside = max(max(-place.x, place.x - map_size.x), max(-place.z, place.z - map_size.y));
	float dim = mix(1.0, 0.72, smoothstep(0.0, 6.0, outside));

	ALBEDO = mix(colour, vec3(0.86, 0.90, 0.90), foam) * dim;
	ALPHA = clamp(mix(cover, 0.95, foam) * smoothstep(0.0, 0.05, depth), 0.0, 1.0);
	ROUGHNESS = mix(0.10, 0.75, foam);
	SPECULAR = mix(0.5, 0.2, foam);
}
