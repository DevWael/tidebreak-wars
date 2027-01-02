#include "res://light_around.gdshaderinc"
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://shock.gdshaderinc"
#include "res://wind.gdshaderinc"
#include "res://trails.gdshaderinc"
#include "res://one_hand.gdshaderinc"
#ifdef EARS
#define FOOT mix(0.34, 0.95, apart_)
#define TIP mix(1.75, 1.56, apart_)
#else
#define FOOT 0.52
#define TIP 1.16
#endif

// Grass, flowers, ferns and crops around the place that the player looks at: see Undergrowth.cs. There is one square of them, and
// each one stands where the endless repetition of this square comes nearest. The pictures of the ground say whether it grows
// there. So the whole map has grass, and none of it has to be kept anywhere.
uniform sampler2DArray leaves : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D shape_map : filter_linear, repeat_disable;  // height, slope
uniform sampler2D share_0 : filter_linear, repeat_disable;
uniform sampler2D share_1 : filter_linear, repeat_disable;
uniform sampler2D land_colour : source_color, filter_linear, repeat_disable;
uniform vec4 likes_0;      // on which of the eight materials of the map it grows, and how thick
uniform vec4 likes_1;
uniform vec4 dunes_0;      // sand that carries grass in clumps, above the highest water
uniform vec4 dunes_1;
uniform float flood;
uniform vec4 world;
uniform vec2 map_size;
uniform vec2 centre;       // where the player looks, in m
uniform float side = 120.0; // m
uniform float amount;      // 0 from far away
uniform float patches;     // 1: only in some places
uniform float blend = 0.7; // how much of the colour of the ground it takes
uniform sampler2D field_map : filter_nearest, repeat_disable; // the fields: see LandPlan.cs and ground_fields.gdshaderinc
uniform float homely;       // how thick it stands in a base on ground that carries none elsewhere: see HomeStyle.cs
uniform float straw;        // 1: on a dry coast grass is straw, and green would shine like paint
uniform float turf;         // 1: the short grass, which grows thick
uniform float sown;         // 1: stalks of corn, which stand only on fields
#ifdef EARS
uniform sampler2D ears : filter_linear_mipmap_anisotropic, repeat_enable; // a painted handful of corn or of blades on a card, see tools/blender/nature/ears.py
uniform float closed;       // 1: those that are seen from higher up too, where a field is one golden mass
#endif
uniform vec4 things[24];   // x, z, how wide, and 1 for a building, on which nothing grows, or 0.5 for what presses it down
global uniform vec2 sea_line;
global uniform float snow_cover;
varying vec3 tone;
varying float sight;
varying float mist;
#ifdef EARS
varying float apart_; // 0 from near to 1 from far away, where stems are thinner than a point and would leave bare ground
#endif

varying float open_sky;

void vertex() {
	vec2 home = MODEL_MATRIX[3].xz, root = home + side * round((centre - home) / side), at = (root - world.xy) / world.zw;
	float luck = INSTANCE_CUSTOM.x, border = 0.0;
	if (patches > 0.0) {
		// Flowers stand in a row where a field ends, as the plough has left them: who is near to an edge is drawn to it.
		vec2 point = vec2(2.0) / world.zw;
		vec4 near_ = textureLod(field_map, at, 0.0);
		float here = near_.b;
		if (near_.r > 0.06 && here > 0.35 && here < 0.65) {
			vec2 down = vec2(textureLod(field_map, at + vec2(point.x, 0.0), 0.0).b - textureLod(field_map, at - vec2(point.x, 0.0), 0.0).b, textureLod(field_map, at + vec2(0.0, point.y), 0.0).b - textureLod(field_map, at - vec2(0.0, point.y), 0.0).b);
			if (length(down) > 0.05) { root -= normalize(down) * (here * 31.9 - 16.0 + 0.5 + 1.1 * (luck - 0.4)); at = (root - world.xy) / world.zw; border = 1.0; }
		}
	}
	float high = textureLod(shape_map, at, 0.0).r;
	vec4 some = textureLod(share_0, at, 0.0), more = textureLod(share_1, at, 0.0);
	float grows = dot(some, likes_0) + dot(more, likes_1);
	float dune = dot(some, dunes_0) + dot(more, dunes_1);
	vec4 told = textureLod(field_map, at, 0.0);
	int crop = int(told.r * 255.0 + 0.5) / 16;
	bool vines = crop == 13 && (int(told.r * 255.0 + 0.5) & 15) > 9;
	float field = crop > 0 ? smoothstep(-0.4, 0.8, (told.b * 255.0 - 128.0) / 8.0) : 0.0, high_ = 1.0;
	vec3 corn = vec3(0.0);
	vec2 row_way = vec2(0.0);
	float slim = 1.0, half_ = 0.0; // the ears are on the left half of the picture, and the blades on the right
	if (sown > 0.5) {
		// Ripe corn, young corn, rice, rape: how high it stands and its colour.
		vec4 as = crop == 2 ? vec4(0.335, 0.245, 0.100, 1.0) : crop == 11 ? vec4(0.40, 0.35, 0.065, 1.05) : crop == 9 ? vec4(0.285, 0.225, 0.072, 0.85) : crop == 8 ? vec4(0.160, 0.265, 0.070, 0.75) : crop == 5 ? vec4(0.125, 0.205, 0.062, 0.42) : crop == 14 ? vec4(0.092, 0.190, 0.036, 0.34) : crop == 15 ? vec4(0.150, 0.205, 0.075, 1.55) : crop == 3 ? vec4(0.26, 0.215, 0.125, 0.16) : crop == 6 ? vec4(0.105, 0.185, 0.066, 0.36) : vines ? vec4(0.088, 0.150, 0.046, 1.25) : vec4(0.0);
		corn = as.rgb;
		high_ = as.a;
		grows = as.a > 0.0 ? 1.4 * field : 0.0;
		bool ripe = crop == 2 || crop == 9, bladed = crop == 8 || crop == 11 || crop == 15 || crop == 5 || crop == 14; // rice, rape, cane, young corn and clover have blades
#ifdef EARS
		if (!ripe && !bladed) grows = 0.0;
		half_ = bladed ? 0.5 : 0.0;
#else
		if (ripe || bladed) grows = 0.0;
#endif
		// What is sown in rows stands in the rows that ground_fields.gdshaderinc paints.
		float apart = crop == 5 ? 0.9 : crop == 6 ? 1.05 : vines ? 2.4 : 0.0;
		if (apart > 0.0) {
			float turn_ = told.g * 255.0 / 255.99 * PI;
			row_way = vec2(cos(turn_), sin(turn_));
			vec2 over = vec2(-row_way.y, row_way.x);
			float v = dot(root, over) + 0.5 * (textureLod(paper_map, root / 19.0 + 0.31, 0.0).r - 0.5); // bent as they are there
			root += over * ((floor(v / apart) + 0.25) * apart - v);
			slim = vines ? 0.42 : 0.30;
			if (crop == 6) { // another kind in each bed
				float own = float(int(told.r * 255.0 + 0.5) & 15) / 15.0, kind = fract(sin(floor(v / 4.2 + own * 7.0) * 12.99 + own * 78.2) * 4375.85);
				corn = kind < 0.3 ? vec3(0.085, 0.165, 0.062) : kind < 0.55 ? vec3(0.160, 0.220, 0.085) : kind < 0.75 ? vec3(0.125, 0.160, 0.105) : vec3(0.20, 0.215, 0.095);
				if (kind > 0.88 || abs(abs(fract(v / 8.4 + own * 3.5) - 0.5) - 0.5) * 8.4 < 0.8) grows = 0.0; // this bed is dug over
				high_ *= 0.6 + 0.9 * fract(kind * 7.0);
			}
		}
	} else if (crop != 12 && crop != 13) grows *= 1.0 - field;
	if (crop == 0) grows *= 1.0 - told.b; // a place that LandPlan.Place.cs keeps clear
	if (dune > 0.0) {
		dune *= smoothstep(flood + 0.3, flood + 1.6, high);
		grows += dune * (0.12 + 1.1 * smoothstep(0.50, 0.66, textureLod(paper_map, root / 47.0 + 0.6, 0.0).r));
	}
	// In a base it stands in loose drifts.
	float based = crop == 0 && root.x > 0.0 ? told.g : 0.0;
	if (homely > 0.0) grows = mix(grows, max(grows, homely) * (0.15 + 1.3 * smoothstep(0.44, 0.62, textureLod(paper_map, mat2(vec2(0.6, 0.8), vec2(-0.8, 0.6)) * root / 61.0, 0.0).r)), based * smoothstep(flood, flood + 0.4, high));
	// Tufts stand together, with open ground between them: where the ground has long grass, see long_grass in ground_worn.gdshaderinc.
	if (sown < 0.5) {
		float long_ = 0.62 * textureLod(paper_map, (root + 17.0) / 27.0, 0.0).r + 0.38 * textureLod(paper_map, (root.yx + 3.0) / 8.0, 0.0).r;
		grows *= mix(0.48, 1.70, smoothstep(0.48, 0.55, long_)) * (1.0 + 0.4 * turf);
	}
	if (patches > 0.0) grows = max(grows * smoothstep(0.62, 0.74, textureLod(paper_map, root / 83.0 + 0.2, 0.0).r), 0.95 * border * smoothstep(0.40, 0.56, textureLod(paper_map, root / 37.0 + 0.7, 0.0).r) * step(flood, high));
	float size = smoothstep(luck, luck + 0.18, grows) * amount * smoothstep(0.5, 0.40, max(abs(root.x - centre.x), abs(root.y - centre.y)) / side) * step(sea_line.x + 0.05, high) * (1.0 - 0.9 * smoothstep(0.1, 0.6, weather.y));
	vec2 fog = fog_of(vec3(root.x, high, root.y));
	size *= uncovered(fog.x);
	vec2 press = vec2(0.0);
	float laid = 0.0;
	if (size > 0.0) {
		vec2 inside = step(vec2(0.0), root) * step(root, map_size);
		// Where something drove it lies flat, this way and that, and it stays so.
		laid = smoothstep(0.24, 0.42, trail_at(clamp(root, vec2(0.0), map_size - 0.01)).r) * inside.x * inside.y;
		float lies = 6.28318 * (textureLod(paper_map, root / 29.0, 0.0).r * 2.0 + 0.07 * luck);
		press = vec2(cos(lies), sin(lies)) * laid * 0.75;
		size *= 1.0 - 0.30 * laid;
		for (int n = 0; n < 24; n++) {
			vec2 off = root - things[n].xy;
			float near = smoothstep(things[n].z, things[n].z * 0.7, length(off));
			if (things[n].w > 0.75) size *= 1.0 - near;
			else if (things[n].w > 0.0) press += normalize(off + 0.01) * near;
		}
	}
	mat3 turn = mat3(MODEL_MATRIX);
#ifdef EARS
	// A card looks at the camera and leans back from it, and its ears nod the way the wind goes.
	vec2 right = normalize(INV_VIEW_MATRIX[0].xz), away = vec2(right.y, -right.x);
	if (dot(wind_way(), right) < 0.0) UV.x = 1.0 - UV.x;
	UV.x = half_ + 0.5 * mix(0.004, 0.996, UV.x);
	vec2 wide_ = normalize(right + away * 0.9 * (fract(luck * 53.0) - 0.5));
	vec3 rel = length(turn[1]) * size * vec3(wide_.x * VERTEX.x + away.x * 0.30 * VERTEX.y, VERTEX.y * high_, wide_.y * VERTEX.x + away.y * 0.30 * VERTEX.y);
#else
	vec3 rel = turn * (VERTEX * vec3(1.0, high_, 1.0)) * size;
#endif
	if (slim < 1.0) { vec2 over = vec2(-row_way.y, row_way.x); rel.xz -= over * dot(rel.xz, over) * (1.0 - slim); }
	float up = max(rel.y, 0.0), gust = 0.0;
	if (size > 0.0) {
		vec2 way = wind_way();
		gust = gust_at(root, way, weather.w) * (1.0 - laid);
		vec3 wash = rotor_wash(root);
		vec2 lean = way * (0.03 + 0.62 * gust * (1.0 + 0.34 * waves_at(root, way)) + 0.45 * weather.w * (1.0 - laid)) + wash.xy * (1.3 + 0.4 * sin(TIME * 17.0 + root.x)) + 1.6 * press;
		if (shock_one.w + shock_two.w > 0.0) lean += pushed(root) * 1.5;
		float flat_ = length(lean);
		// The foot stands firm and the tip goes far. Every leaf of a tuft answers a little later than the one beside it.
		float give = up * mix(0.45, 1.15, COLOR.b);
		rel.xz += lean / max(flat_, 0.001) * give * min(flat_, 1.4) * 0.75;
		rel.xz += vec2(-way.y, way.x) * give * (0.015 + 0.13 * gust) * sin(TIME * (2.1 + 1.7 * COLOR.g) + COLOR.g * 40.0 + root.x);
		rel.y -= give * min(0.85, 0.42 * flat_ * flat_);
		rel.y *= 1.0 - 0.70 * laid;
	}
	VERTEX = transpose(turn) * (vec3(root.x, high - 0.03, root.y) + rel - MODEL_MATRIX[3].xyz) / dot(turn[1], turn[1]);
	NORMAL = normalize(vec3(0.0, 1.0, 0.0) + 0.35 * NORMAL);
	sight = fog.y;
	mist = mist_colour.a > 0.0 ? mist_over(root, high, 0.42) * 0.85 : 0.0;
	vec3 land = land_tone(textureLod(land_colour, at, 0.0).rgb);
	// No two tufts have the same green: fresh, bluish and dry ones in broad drifts, and among them each its own. Petals (alpha 0) keep their colour.
	float drift = textureLod(paper_map, root / 61.0 + 0.4, 0.0).r + 0.34 * (fract(luck * 37.0) - 0.5) + 0.16 * (COLOR.g - 0.5);
	vec3 green = mix(mix(vec3(0.80, 0.97, 0.92), vec3(0.94, 1.06, 0.78), smoothstep(0.34, 0.50, drift)), vec3(1.32, 1.10, 0.80), smoothstep(0.54, 0.74, drift));
	// Every fifth tuft is dry, and carries pale seed at its tips.
	green = mix(green, vec3(1.55, 1.18, 0.72) * (1.0 + 0.5 * smoothstep(0.72, 0.95, COLOR.b)), step(0.80, fract(luck * 91.7)) * (1.0 - sown));
	// The foot has the colour of the ground, so it grows out of it.
	tone = mix(vec3(1.0), mix(vec3(1.0), land * 3.5, blend) * mix(vec3(1.10, 0.90, 0.80), green, smoothstep(0.0, 0.42, COLOR.b)), COLOR.a) * mix(0.55, 1.12, COLOR.r) * (0.86 + 0.30 * luck) * (0.93 + 0.50 * gust * COLOR.r + 0.12 * laid);
#ifdef EARS
	apart_ = closed * smoothstep(26.0, 50.0, length((VIEW_MATRIX * vec4(root.x, high, root.y, 1.0)).xyz));
#endif
	tone *= mix(vec3(1.0), vec3(0.52, 0.58, 0.60), min(dune, 1.0)); // grey and green on the sand
	if (sown > 0.5) tone = corn * mix(FOOT, TIP, COLOR.b) * (0.80 + 0.40 * COLOR.g) * (0.90 + 0.84 * gust * COLOR.b + 0.22 * laid) * (0.90 + 0.2 * luck);
	tone *= 1.0 - 0.28 * weather.x;
	float white = max(snow_cover, weather.y) * smoothstep(0.3, 1.0, COLOR.r);
	tone = mix(tone, vec3(2.6, 2.8, 3.0), white * 0.6);
	open_sky = mix(light_around(root).a, 1.0, smoothstep(0.5, 7.0, 0.0));
}

void fragment() {
#ifdef EARS
	vec4 ear = texture(ears, UV);
	if (ear.a < mix(0.4, 0.20, apart_)) discard;
	vec3 colour = tone * ear.r * mix(vec3(1.0), vec3(0.88, 0.94, 1.15), apart_); // from above as the ground is painted
#else
	vec3 colour = sown > 0.5 ? tone : min(texture(leaves, vec3(fract(UV.x), UV.y, floor(UV.x))).rgb * tone, vec3(0.85));
#endif
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	// The sun is stronger there, and the grass would be paler than its ground. But dark is darker too, and a field would be a black hole in the meadow.
	colour = sown > 0.5 ? mix(colour, vec3(dot(colour, vec3(0.30, 0.59, 0.11))), 0.12) * 1.45 + 0.03 : colour * vec3(0.50, 0.54, 0.46);
#endif
	colour = mix(colour, dot(colour, vec3(0.30, 0.59, 0.11)) * vec3(1.08, 0.90, 0.56), straw * (1.0 - sown));
	colour = mix(colour, vec3(dot(colour, vec3(0.30, 0.59, 0.11))) * vec3(1.02, 1.05, 0.72), 0.34 * (1.0 - sown)) * mix(0.86, 1.0, sown); // no leaf is greener than the meadow it stands in
	NORMAL = FRONT_FACING ? NORMAL : -NORMAL;
	// What lies between the corners of one that is thinner than a point may be a huge number, and the glow makes a disc of it: see gull.gdshader.
	ALBEDO = clamp(remembered(colour, sight) * (1.0 - mist), 0.0, 1.0);
	BACKLIGHT = clamp(colour * vec3(0.8, 0.8, 0.3) * 0.5 * mix(0.3, 1.0, sight), 0.0, 1.0);
	ROUGHNESS = mix(0.85, 0.4, weather.x);
	SPECULAR = 0.2;
	AO = open_sky;
	EMISSION = mist_colour.rgb * mist * mix(0.62, 1.0, sight);
	if (night.x > 0.0) EMISSION += colour * lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz) * mix(0.12, 0.85, sight);
}
