shader_type spatial;

// Sand, grass, rock and wet sand, mixed by what Landscape painted. The water level makes the sand dark and shiny.
uniform sampler2DArray colour_layers : source_color, filter_linear_mipmap_anisotropic, repeat_enable; // A: height
uniform sampler2DArray detail_layers : filter_linear_mipmap_anisotropic, repeat_enable; // normal, normal, roughness, shade
uniform sampler2D layer_map : filter_linear, repeat_disable;  // sand, grass, rock, wet
uniform sampler2D shape_map : filter_linear, repeat_disable;  // height, patches, shade, slope
uniform sampler2D trails : filter_linear, repeat_disable;     // tracks, foam
uniform sampler2D foam_map : filter_linear_mipmap, repeat_enable;
uniform vec4 world;      // corner and size of the painted world
uniform vec2 map_size;
uniform float level;     // height of the water in m
uniform float wet_line;  // the sand is still wet up to here
uniform float preview;   // 1 while the player looks at the tide preview
uniform float warning;   // 0 to 1, pulses before the flats flood
varying vec3 place;

void vertex() { place = VERTEX; }

// Two sizes of the same texture hide that it repeats.
vec4 layer_colour(vec2 uv, float n) {
	vec4 near = texture(colour_layers, vec3(uv / 5.0, n));
	vec4 wide = texture(colour_layers, vec3(vec2(uv.y, -uv.x) / 17.3, n));
	return mix(near, wide, 0.45);
}

void fragment() {
	vec2 at = (place.xz - world.xy) / world.zw;
	vec4 share = texture(layer_map, at), shape = texture(shape_map, at);
	vec2 uv = place.xz;
	vec3 up = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);

	vec4 sand = layer_colour(uv, 0.0), grass = layer_colour(uv, 1.0), damp = layer_colour(uv, 3.0);
	vec4 sand_d = texture(detail_layers, vec3(uv / 5.0, 0.0)), grass_d = texture(detail_layers, vec3(uv / 5.0, 1.0)), damp_d = texture(detail_layers, vec3(uv / 5.0, 3.0));
	// Rock on cliffs is laid on from the side, so it does not stretch.
	vec2 side = abs(up.x) > abs(up.z) ? vec2(place.z, -place.y) : vec2(place.x, -place.y);
	float flat_part = smoothstep(0.55, 0.85, up.y);
	vec4 rock = mix(texture(colour_layers, vec3(side / 6.5, 2.0)), layer_colour(uv, 2.0), flat_part);
	vec4 rock_d = mix(texture(detail_layers, vec3(side / 6.5, 2.0)), texture(detail_layers, vec3(uv / 6.0, 2.0)), flat_part);

	// The higher layer wins at the border: sand lies in the cracks of the rock.
	vec4 lift = vec4(sand.a * 0.6, grass.a, rock.a * 1.1, damp.a * 0.5) * 0.55 + share * 1.4;
	lift *= step(vec4(0.02), share);
	float top = max(max(lift.x, lift.y), max(lift.z, lift.w));
	vec4 mixed = max(lift - (top - 0.28), vec4(0.0));
	mixed /= dot(mixed, vec4(1.0));

	vec3 sand_colour = sand.rgb * vec3(1.12, 1.06, 0.98), damp_colour = damp.rgb * vec3(1.55, 1.45, 1.32);
	vec3 grass_colour = grass.rgb * mix(vec3(0.70, 0.80, 0.62), vec3(1.02, 0.92, 0.66), clamp(0.5 + 0.7 * shape.y, 0.0, 1.0));
	vec3 rock_colour = rock.rgb * vec3(1.25, 1.18, 1.08);
	// Seaweed and slime mark how high the sea comes.
	rock_colour = mix(rock_colour, rock_colour * vec3(0.52, 0.56, 0.42), smoothstep(3.5, 2.7, place.y + 0.5 * shape.y));
	vec3 colour = sand_colour * mixed.x + grass_colour * mixed.y + rock_colour * mixed.z + damp_colour * mixed.w;
	vec4 detail = sand_d * mixed.x + grass_d * mixed.y + rock_d * mixed.z + damp_d * mixed.w;
	colour *= (0.92 + 0.16 * shape.y) * mix(1.0, shape.z, 0.8) * mix(1.0, detail.a, 0.6);

	vec2 on_map = place.xz / map_size;
	float inside = step(0.0, min(min(on_map.x, on_map.y), min(1.0 - on_map.x, 1.0 - on_map.y)));
	float track = texture(trails, on_map).r * inside * (1.0 - mixed.z);
	colour *= 1.0 - 0.42 * track * (0.75 + 0.25 * step(0.4, fract(dot(place.xz, vec2(1.1, 0.9)))));

	float wet = smoothstep(wet_line + 0.18, wet_line - 0.12, place.y + 0.12 * (sand.a - 0.4)) * (1.0 - 0.7 * mixed.y);
	colour *= mix(1.0, 0.62, wet);
	float rough = mix(detail.b, detail.b * 0.42, wet);

	float below = level - place.y;
	if (below > 0.0) {
		// Light dances on the ground under shallow water.
		float glint = min(texture(foam_map, uv / 13.0 + TIME * vec2(0.013, 0.009)).r, texture(foam_map, uv.yx / 11.0 - TIME * vec2(0.011, 0.014)).r);
		colour += colour * 2.2 * glint * smoothstep(0.0, 0.3, below) * smoothstep(3.0, 0.4, below);
	}

	// Ground a tank can use now, but not at Flood.
	float stripe = smoothstep(0.55, 0.60, fract((place.x + place.z) / 7.0)) * inside;
	float floods = step(place.y, 1.8) * step(level - 1.2, place.y) * stripe;
	colour = mix(colour, vec3(0.03, 0.20, 0.75), floods * preview * 0.75);
	colour = mix(colour, vec3(0.75, 0.12, 0.02), floods * warning * 0.5);
	// Outside the map it is a little darker, so the border is clear.
	float outside = max(max(-place.x, place.x - map_size.x), max(-place.z, place.z - map_size.y));
	colour *= mix(1.0, 0.72, smoothstep(0.0, 6.0, outside));

	ALBEDO = colour;
	NORMAL_MAP = vec3(mix(detail.rg, vec2(0.5), 0.5 * wet * (1.0 - mixed.z)), 1.0);
	NORMAL_MAP_DEPTH = 1.1;
	ROUGHNESS = clamp(rough, 0.12, 1.0);
	SPECULAR = mix(0.25, 0.5, wet);
	AO = mix(1.0, shape.z, 0.6);
}
