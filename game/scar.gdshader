shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled;
#include "res://weather.gdshaderinc"
#include "res://fog.gdshaderinc"

// Craters and burnt earth, all in one drawing: see Scars.cs. Each is a small grid that lies on the ground. The ground itself has no
// hole: for a crater the look goes on below the grid, step by step, until it meets the bowl, so that the near wall hides the bottom.
// COLOR: 0 crater or 1 burnt earth, seed, radius in m, how much of it is there. INSTANCE_CUSTOM: age in s, how full of water,
// how soft the sea has made it.
uniform sampler2D shape_map : filter_linear, repeat_disable;
uniform sampler2D land_colour : source_color, filter_linear_mipmap, repeat_disable;
uniform sampler2D lumps_map : filter_linear_mipmap, repeat_enable; // round lumps, fine noise
uniform vec4 world;
uniform float level; // of the sea, in m
uniform float now;   // the clock of the match
uniform vec3 to_sun;
uniform vec3 sky : source_color;

const float DEEP = 0.50, HIGH = 0.19; // of a new crater, in parts of its radius
varying vec3 place;
varying float ground;
varying vec3 up;
varying vec3 lamp_light;
varying vec3 seen; // found, in sight, mist
varying flat vec4 scar;
varying flat vec4 state;
varying flat vec2 middle;
varying flat float quiet; // how much the embers shine: less from the usual height

float ground_at(vec2 at) { return textureLod(shape_map, (at - world.xy) / world.zw, 0.0).r; }

void vertex() {
	scar = COLOR;
	state = INSTANCE_CUSTOM;
	middle = MODEL_MATRIX[3].xz;
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	ground = ground_at(place.xz);
	float reach = 1.5;
	up = normalize(vec3(ground_at(place.xz - vec2(reach, 0.0)) - ground_at(place.xz + vec2(reach, 0.0)), 2.0 * reach, ground_at(place.xz - vec2(0.0, reach)) - ground_at(place.xz + vec2(0.0, reach))));
	place.y = ground + 0.08 + (scar.x < 0.5 ? HIGH * scar.z * (1.0 - 0.8 * state.z) : 0.0);
	seen = vec3(fog_of(place), mist_colour.a > 0.0 ? mist_over(place.xz, max(ground, level), 0.5) : 0.0);
	quiet = mix(1.0, 0.22, smoothstep(60.0, 170.0, distance(MODEL_MATRIX[3].xyz, CAMERA_POSITION_WORLD)));
	lamp_light = night.x > 0.0 ? lamps(place.xz) : vec3(0.0);
	VERTEX.y = place.y;
	// A little nearer to the eye, so that no coarse triangle of the ground cuts through it.
	vec3 eye = (VIEW_MATRIX * vec4(place, 1.0)).xyz;
	POSITION = PROJECTION_MATRIX * vec4(eye * (1.0 - 0.45 / length(eye)), 1.0);
}

// The height of a crater, in parts of its radius: a bowl, a rim that is not even, and a slope outside.
float bowl(vec2 p) {
	float far = length(p);
	vec2 way = p / max(far, 0.001);
	float uneven = sin(way.x * 3.1 + way.y * 2.3 + scar.y * 40.0) * 0.6 + sin(way.y * 6.3 - way.x * 4.1 + scar.y * 71.0) * 0.4;
	far *= 1.0 + 0.10 * uneven;
	float hole = min(far / 0.92, 1.0), rim = (far - 1.0) / (far < 1.0 ? 0.15 : 0.34);
	float left = 1.0 - state.z;
	return (-DEEP * (1.0 - hole * hole * (1.35 - 0.35 * hole * hole * hole * hole)) + HIGH * (0.72 + 0.38 * uneven) * exp(-rim * rim)) * left * (0.35 + 0.65 * left);
}

float lump(vec2 at) { return textureLod(lumps_map, at, 1.0).r; }

void fragment() {
	vec3 look = normalize(place - CAMERA_POSITION_WORLD);
	vec2 p = (place.xz - middle) / scar.z;
	bool crater = scar.x < 0.5;
	float height = 0.0, age = state.x;
	vec3 lean = up;
	if (crater) {
		// Eight steps down along the look, and then the place between the last two.
		vec2 slide = look.xz / max(0.25, -look.y);
		float top = (place.y - ground) / scar.z, step_down = (top + DEEP * 1.12) / 8.0, over = 0.0, h = top, reached = 0.0;
		vec2 q = p;
		for (int n = 0; n < 8; n++) {
			if (reached < 0.5) {
				float gap = h - bowl(q);
				if (gap <= 0.0) { float back = clamp(gap / (gap - over), 0.0, 1.0) * step_down; h += back; q -= slide * back; reached = 1.0; }
				else { over = gap; h -= step_down; q += slide * step_down; }
			}
		}
		p = q;
		height = h;
	}
	float far = length(p), angle = atan(p.y, p.x);
	vec2 at = middle + p * scar.z, spot = at / 5.3 + scar.y * 7.0;
	float clods = lump(spot), clods_x = lump(spot + vec2(0.025, 0.0)), clods_y = lump(spot + vec2(0.0, 0.025));
	vec4 fine = textureLod(paper_map, crater ? at / 9.0 + scar.y : p * 0.20 + scar.y * 5.0, 0.0);
	vec3 land = textureLod(land_colour, (at - world.xy) / world.zw, 1.0).rgb;
	// Thrown up from below: darker and browner than what lay on top.
	vec3 earth = mix(land * 0.50, vec3(0.105, 0.070, 0.042), 0.62), colour;
	float cover, rough = 0.95, water = 0.0, snowy = smoothstep(0.35, 0.60, min(land.r, min(land.g, land.b))) + weather.y;
	vec3 shine = vec3(0.0);
	if (crater) {
		float e = 0.05, left = 1.0 - state.z;
		vec2 slope = vec2(bowl(p + vec2(e, 0.0)) - bowl(p - vec2(e, 0.0)), bowl(p + vec2(0.0, e)) - bowl(p - vec2(0.0, e))) / (2.0 * e);
		slope += vec2(clods_x - clods, clods_y - clods) * 4.5 * (0.4 + 0.6 * smoothstep(0.3, 0.9, far)) * left;
		lean = normalize(up + vec3(-slope.x, 0.0, -slope.y));
		// Whether the rim stands before the sun.
		float dark = 0.0;
		vec2 to = to_sun.xz / max(0.3, to_sun.y);
		for (int n = 0; n < 5; n++) { float rise = 0.07 + 0.13 * float(n); dark = max(dark, smoothstep(0.0, 0.09, bowl(p + to * rise) - height - rise)); }
		// Rays of thrown earth, broken into clods the further they flew.
		float rays = 0.5 + 0.5 * sin(angle * 7.0 + scar.y * 50.0 + 1.7 * sin(angle * 3.0 + scar.y * 90.0));
		rays = 0.45 * rays * rays + 0.55 * pow(0.5 + 0.5 * sin(angle * 17.0 + 2.0 * sin(angle * 4.0 + scar.y * 30.0)), 2.0);
		float out_by = (far - 1.0) / (0.30 + 1.15 * rays);
		cover = smoothstep(1.0, 0.25, out_by + 0.9 * (0.62 - clods)) * (1.0 - 0.75 * state.z);
		colour = earth * (0.62 + 0.75 * clods) * (0.8 + 0.5 * fine.g);
		colour *= mix(1.0, 0.42, smoothstep(-0.06, -DEEP * 0.8, height)); // damp at the bottom
		colour = mix(colour, vec3(0.012, 0.011, 0.010), (1.0 - 0.45 * smoothstep(20.0, 90.0, age)) * 0.85 * smoothstep(1.65, 0.5, far + 0.5 * (clods - 0.5)) * left);
		colour *= 1.0 - 0.62 * dark;
		// Water in it: rain, or what the sea has left. While the sea stands over the ground it is drawn over all this.
		float full = max(state.y, 0.30 * weather.x), stands = level < ground ? max(mix(-DEEP, -0.10, full) * left, (level - ground) / scar.z) : -9.0;
		if (full < 0.02 && level < ground - DEEP * scar.z) stands = -9.0;
		water = smoothstep(0.0, 0.035, stands - height) * step(far, 1.0);
		float damp = max(smoothstep(0.16, 0.0, height - stands) * step(-5.0, stands), max(weather.x * 0.8, step(ground, level)));
		colour *= mix(1.0, 0.55, damp);
		rough = mix(rough, 0.5, damp);
		if (water > 0.0) {
			float deep = clamp((stands - height) * 3.0, 0.0, 1.0);
			vec2 ripple = 0.030 * vec2(sin(at.x * 3.1 + now * 1.3 + 5.0 * fine.r), sin(at.y * 3.4 - now * 1.1 + 5.0 * fine.r));
			vec3 mirror = normalize(vec3(ripple.x, 1.0, ripple.y));
			lean = normalize(mix(lean, mirror, water));
			colour = mix(colour, mix(colour * 0.7, vec3(0.010, 0.028, 0.030), 0.35 + 0.6 * deep), water);
			// The sky in it, and the sun when it stands right.
			vec3 back = reflect(look, mirror);
			float sharp = pow(max(0.0, dot(back, to_sun)), 160.0);
			shine = (sky * (0.17 + 0.5 * pow(1.0 - max(0.0, back.y), 3.0)) * (0.55 + 0.4 * back.z + 1.1 * smoothstep(0.35, 0.75, textureLod(paper_map, at / 37.0 + ripple * 0.6 + back.xz * 0.2, 0.0).r)) + vec3(1.0, 0.92, 0.78) * sharp * 0.9 * (1.0 - night.x)) * water * (1.0 - 0.75 * night.x);
			rough = mix(rough, 0.15, water);
		}
	} else {
		float small = fine.r, body = 1.05 - far + 0.95 * (small - 0.5) + 0.24 * (clods - 0.55) + 0.12 * sin(angle * 5.0 + scar.y * 60.0) * far;
		float black = smoothstep(0.0, 0.34, body);
		colour = mix(earth * 0.40, vec3(0.022, 0.018, 0.015), smoothstep(0.05, 0.4, body)) * (0.7 + 0.6 * clods);
		// Grey ash comes when it is cold, in the hollows of the lumps, and the wind takes it from the edge.
		float ash = smoothstep(6.0, 40.0, age) * smoothstep(0.42, 0.80, 0.60 * clods + 0.40 * fine.g + 0.22 * body);
		colour = mix(colour, vec3(0.085, 0.082, 0.078) * (0.5 + 0.9 * clods), 0.75 * ash);
		// It cools from outside to inside: first the edge glows, then only veins.
		float edge = smoothstep(0.0, 0.07, body) * smoothstep(0.24, 0.08, body), vein = pow(clamp(1.0 - 3.4 * abs(clods - 0.50 - 0.10 * (small - 0.5)), 0.0, 1.0), 3.0) * black;
		float inner = smoothstep(0.35, 0.80, body);
		float heat = 0.25 * edge * exp(-age / 1.2) + 0.85 * vein * inner * exp(-max(0.0, age - 1.0) / 2.6) + 0.5 * black * exp(-age / 0.8); // embers glow in its middle
		heat *= 0.86 + 0.14 * sin(now * 2.3 + clods * 17.0);
		shine = mix(vec3(0.75, 0.05, 0.004), vec3(2.6, 0.80, 0.12), smoothstep(0.25, 0.95, heat)) * smoothstep(0.30, 0.95, heat) * 0.16;
		shine *= quiet; // from the usual height its veins are only crumbs, as fine and bright as who flies over them
		// Snow has melted a little further than the fire went.
		float melted = clamp(snowy, 0.0, 1.0) * smoothstep(-0.38, -0.20, body) * 0.8;
		// Around it the ground is singed: brown, and dark with soot, and thin at its edge.
		float singed = 0.72 * smoothstep(1.62, 0.55, far + 0.55 * (clods - 0.5) + 0.35 * (small - 0.5) + 0.14 * sin(angle * 7.0 + scar.y * 90.0));
		cover = max(max(mix(0.74, 0.90, quiet) * black, melted), 0.85 * singed); // from the usual height it is lighter, so that who fights on it stands out
		colour = mix(mix(vec3(0.062, 0.043, 0.026), vec3(0.036, 0.029, 0.023), smoothstep(1.5, 0.8, far)), colour, black);
		lean = normalize(up + vec3(clods - clods_x, 0.0, clods - clods_y) * 2.2);
		rough = mix(0.95, 0.6, max(weather.x, melted * (1.0 - black)));
		colour *= mix(1.0, 0.6, weather.x);
	}
	float alpha = clamp(cover * scar.w * (1.0 - seen.z) * smoothstep(0.70, 0.97, seen.x), 0.0, 1.0);
	if (alpha < 0.003) discard; // less than the screen can show: no light and no shadow is worked out for it
	float powder = weather.y * smoothstep(20.0, 70.0, age) * smoothstep(0.55, 0.95, lean.y) * (1.0 - water);
	colour = mix(colour, SNOW, powder * 0.88);
	shine *= 1.0 - powder;
	colour *= 1.0 + 0.9 * night.x; // or it would be a black hole in the dark
	ALBEDO = remembered(colour, seen.y);
	EMISSION = (shine + colour * lamp_light) * mix(0.10, 1.0, seen.y);
	NORMAL = normalize((VIEW_MATRIX * vec4(lean, 0.0)).xyz);
	ROUGHNESS = rough;
	SPECULAR = 0.25;
	ALPHA = alpha;
}
