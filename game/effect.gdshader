shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

// All shots, fire, smoke and spray in one drawing. INSTANCE_CUSTOM: kind, age 0 to 1, seed, turn.
// 8 a whole blast and 9 a flame that stands and burns: see shots.gdshader.
// A piece of lightning (7) lies like a streak and is as bright at both ends: white in the middle, with a wide glow.
// Puffs (0 light, 1 fire, 2 smoke, 3 spray) face the camera. Streaks (4 muzzle flash, 5 spark, 6 tracer) lie along
// the third axis of their place and are as wide as the first; they never get thinner than a point of the screen.
#include "res://night.gdshaderinc"
#include "res://living.gdshaderinc"
uniform bool clears = false; // smoke is thin before whoever lives and is seen
#include "res://blaze.gdshaderinc"
uniform sampler2D lumps_map : filter_linear_mipmap, repeat_enable; // round lumps, fine noise

varying flat vec4 puff;
varying flat vec4 paint;
varying flat vec3 lit_by; // at night: the light of fires and lamps on smoke
varying flat vec2 light_way; // where the sun is, seen in the turned picture
varying flat vec3 sky_way; // where the sky is in it, and how high the puff is

void vertex() {
	puff = INSTANCE_CUSTOM;
	paint = COLOR;
	vec3 middle = (VIEW_MATRIX * MODEL_MATRIX[3]).xyz;
	float size = length(MODEL_MATRIX[0].xyz);
	if (night.x + night.y > 0.0 && puff.x > 1.5 && puff.x < 3.5) {
		paint.rgb = dusked(paint.rgb);
		lit_by = lamps(MODEL_MATRIX[3].xz) * vec3(0.10, 0.095, 0.09);
	} else lit_by = vec3(0.0);
	light_way = vec2(0.0);
	sky_way = vec3(0.0, 1.0, MODEL_MATRIX[3].y);
	if (puff.x > 3.5 && puff.x < 7.5) {
		vec3 along = (VIEW_MATRIX * vec4(MODEL_MATRIX[2].xyz, 0.0)).xyz;
		vec2 across = normalize(vec2(-along.y, along.x) + vec2(0.0001, 0.0));
		// abs: the picture is drawn standing on its head, so that number is below 0, and without abs no least width works
		float point = -middle.z * 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y);
		middle += along * VERTEX.y + vec3(across * VERTEX.x * max(size, 1.5 * point), 0.0);
	} else {
		bool fire = puff.x > 0.5 && puff.x < 1.5;
		float turn = fire ? 0.5 * sin(puff.w * 3.0) : puff.w, s = sin(turn), c = cos(turn); // flames lick upwards
		middle.xy += vec2(c * VERTEX.x - s * VERTEX.y, s * VERTEX.x + c * VERTEX.y) * size;
		// Nearer to the eye by its own size, middle the same point of the screen, or the ground would cut it in half.
		middle *= 1.0 - min(size * 1.05, 0.6 * length(middle)) / length(middle);
		vec2 sun = (VIEW_MATRIX * vec4(0.45, 0.74, 0.50, 0.0)).xy; // the same sun as in Terrain
		light_way = vec2(c * sun.x + s * sun.y, c * sun.y - s * sun.x);
		sky_way.xy = vec2(s, c);
		if (clears && puff.x > 1.5 && puff.x < 2.5) paint.a *= clear_of(CAMERA_POSITION_WORLD, MODEL_MATRIX[3].xyz, MODEL_MATRIX[3].xyz, MODEL_MATRIX[3].y - 4.0);
	}
	POSITION = PROJECTION_MATRIX * vec4(middle, 1.0);
}

void fragment() {
	vec2 p = vec2(UV.x, 1.0 - UV.y) * 2.0 - 1.0;
	float far = length(p), age = puff.y;
	bool fire = puff.x > 0.5 && puff.x < 1.5, smoke = puff.x > 1.5 && puff.x < 2.5, blast = puff.x > 7.5 && puff.x < 8.5, flame = puff.x > 8.5;
	// All that is made of gas looks into its film here, once for all kinds: each is mirrored by its own luck.
	float side = fract(puff.z * (fire ? 9.0 : 7.0)) < 0.5 ? 1.0 : -1.0;
	vec4 gas = vec4(0.0);
	if (fire || smoke || blast || flame) {
		float film = puff.z < 0.5 ? BALL : BURST, n = 5.0 + 32.0 * age;
		vec2 at = vec2(p.x * side, p.y);
		if (fire) at = vec2(at.x, at.y + 0.10) * 0.80;
		else if (smoke) { film = FUMES; at *= mix(0.56, 0.84, age); n = 14.0 + 49.0 * age; }
		else if (blast) { at *= 0.84; n = 2.0 + 61.0 * pow(age, 0.78); }
		else { film = FLAMES; n = mod(puff.w, 64.0); }
		gas = film_at(film, at, n);
	}
	if (puff.x < 0.5) {
		ALBEDO = paint.rgb * pow(max(0.0, 1.0 - far), 2.2) * paint.a * (1.0 - age * age);
		ALPHA = 0.0;
	} else if (puff.x < 1.5) {
		float cover = inside(p) * smoothstep(0.02, 0.5, gas.g) * smoothstep(1.0, 0.72, age);
		ALBEDO = (burning(heat_of(gas) * (1.0 - 0.25 * age)) + vec3(0.030, 0.026, 0.024) * lit_from(gas, light_way)) * cover * paint.rgb;
		ALPHA = cover * mix(0.72, 0.95, age);
	} else if (puff.x < 2.5) {
		float dust = dusty(paint.rgb);
		float cover = inside(p) * mix(smoothstep(0.0, 0.8, gas.g), 0.85 * gas.g * gas.g, dust) * paint.a * smoothstep(1.0, 0.50, age) * smoothstep(0.0, 0.14, age), lit = mix(lit_from(gas, light_way * vec2(side, 1.0)), 0.95, 0.55 * dust);
		ALBEDO = (thinned(paint.rgb, age, dust) * lit * mix(1.0, 0.5, night.x * (1.0 - dust)) + lit_by * lamp_from(gas, sky_way.xy * vec2(side, 1.0), sky_way.z)) * cover;
		ALPHA = cover;
	} else if (puff.x < 3.5) {
		vec2 at = p * 0.21 + vec2(puff.z, puff.z * 7.3);
		vec2 lumps = texture(lumps_map, at + vec2(0.0, -age * 0.03)).rg;
		float body = 1.0 - far + 0.85 * (lumps.r - 0.55) + 0.25 * (lumps.g - 0.5);
		// Drops: fine grains that fly apart.
		float grain = texture(lumps_map, at * 4.0).g;
		float cover = smoothstep(-0.05, 0.85, body) * smoothstep(0.10 + 0.45 * age, 0.60 + 0.45 * age, grain + 0.35 * body) * paint.a * smoothstep(1.0, 0.5, age);
		// White where the sun meets it, and the colour of the sea in its own shade below.
		float lit = clamp(0.50 + 0.72 * dot(p, light_way) + 1.8 * (lumps.r - 0.5), 0.0, 1.0);
		ALBEDO = (paint.rgb * mix(vec3(0.26, 0.45, 0.55), vec3(1.06), lit) + lit_by * 2.0) * cover;
		ALPHA = cover;
	} else if (puff.x > 7.5 && puff.x < 8.5) {
		float cover = inside(p) * smoothstep(0.0, 0.7, gas.g) * smoothstep(1.0, 0.42, age);
		ALBEDO = (burning(heat_of(gas)) + paint.rgb * lit_from(gas, light_way * vec2(side, 1.0)) + lit_by * lamp_from(gas, sky_way.xy * vec2(side, 1.0), sky_way.z)) * cover;
		ALPHA = cover;
	} else if (puff.x > 8.5) {
		float cover = smoothstep(0.02, 0.75, gas.g) * paint.a;
		ALBEDO = (burning(gas.r * mix(1.30, 0.95, smoothstep(-0.7, 0.8, p.y))) * paint.rgb + vec3(0.02)) * cover;
		ALPHA = cover * 0.80;
	} else if (puff.x < 4.5) {
		// A tongue of fire out of the barrel, widest near the muzzle.
		float along = 0.5 + 0.5 * p.y;
		float wide = max(sqrt(clamp(along, 0.0, 1.0)) * (1.0 - along) * 2.2, 0.01); // never 0: that gives a broken point, which the glow blows up
		float tongue = smoothstep(wide, wide * 0.15, abs(p.x)) * smoothstep(0.0, 0.04, along);
		ALBEDO = mix(paint.rgb * vec3(1.5, 0.9, 0.6), vec3(2.0, 1.25, 0.40), tongue * tongue) * tongue * (1.0 - 0.6 * age);
		ALPHA = tongue * 0.9 * (1.0 - age);
	} else if (puff.x > 6.5) {
		float wide = abs(p.x), end = smoothstep(1.0, 0.94, abs(p.y));
		float glow = pow(max(0.0, 1.0 - wide), 2.5), core = smoothstep(0.26, 0.10, wide), now = 1.0 - age * age;
		ALBEDO = (paint.rgb * glow + vec3(2.4, 2.5, 3.2) * core * end) * now;
		ALPHA = 0.55 * core * end * now;
	} else {
		float line = smoothstep(1.0, 0.2, abs(p.x)) * smoothstep(-1.0, 0.7, p.y) * smoothstep(1.0, 0.9, p.y);
		ALBEDO = mix(paint.rgb, vec3(1.0), line * line * 0.35) * line * 2.4 * (1.0 - age * age);
		ALPHA = line * 0.8 * (1.0 - age);
	}
	ALBEDO = shining(ALBEDO);
}
