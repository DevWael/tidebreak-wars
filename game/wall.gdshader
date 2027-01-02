shader_type spatial;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://cloud_shade.gdshaderinc"
#include "res://paint.gdshaderinc"
#include "res://building_skin.gdshaderinc"

// Walls, gates, what is left of them, and what lies beside a gun: Mason.cs, docs/strongholds.md. UV2.x says what a face is made of, UV.x how light it is.
// CUSTOM0: the middle of its block, and how long that holds: up to 1.5 it can break off, 2 never, 2.5 a bar inside, 3 the core.
// INSTANCE_CUSTOM: how broken it is, where it was hit (see struck), whether its lamp burns, and for a stone what it is made of.
global uniform float snow_cover;
global uniform float dust_cover;

const int IS_CAST = 0, IS_STEEL = 1, IS_TEAM = 2, IS_RED = 3, IS_STRIPES = 4, IS_LAMP = 5, IS_BRICK = 6, IS_STONE = 7, IS_BAG = 8, IS_WOOD = 9, IS_ICE = 10, IS_SNOWY = 11, IS_BASKET = 12, IS_BOARDS = 13, IS_EARTH = 14, IS_BRASS = 15, IS_CORE = 16, IS_KHAKI = 17, IS_MUD = 18, IS_ROPE = 19, IS_BARS = 20;
const vec3 COLOUR[21] = {
	vec3(0.300, 0.286, 0.250), vec3(0.085, 0.097, 0.110), vec3(1.0), vec3(0.200, 0.040, 0.022), vec3(0.02), vec3(0.50, 0.28, 0.05), vec3(0.168, 0.080, 0.056),
	vec3(0.200, 0.188, 0.162), vec3(0.315, 0.245, 0.150), vec3(0.150, 0.092, 0.050), vec3(0.330, 0.520, 0.640), vec3(0.700, 0.750, 0.820), vec3(0.330, 0.275, 0.185),
	vec3(0.200, 0.192, 0.170), vec3(0.270, 0.195, 0.115), vec3(0.560, 0.350, 0.090), vec3(0.140, 0.122, 0.100), vec3(0.115, 0.118, 0.062), vec3(0.345, 0.225, 0.125), vec3(0.24, 0.19, 0.12), vec3(0.11, 0.045, 0.022)
};
// What grain it has from near: made_of in building_skin.gdshaderinc. How rough it is, and how much metal.
const ivec3 GRAIN[21] = {
	ivec3(10, 90, 0), ivec3(1, 50, 55), ivec3(1, 60, 0), ivec3(1, 62, 30), ivec3(1, 65, 0), ivec3(1, 40, 0), ivec3(9, 92, 0),
	ivec3(12, 92, 0), ivec3(3, 96, 0), ivec3(4, 88, 0), ivec3(10, 22, 0), ivec3(0, 85, 0), ivec3(3, 95, 0),
	ivec3(8, 90, 0), ivec3(12, 96, 0), ivec3(2, 30, 85), ivec3(12, 97, 0), ivec3(1, 70, 0), ivec3(12, 95, 0), ivec3(3, 95, 0), ivec3(2, 80, 40)
};

varying flat vec3 team;
varying flat float enemy;
varying flat float country;
varying flat vec4 state; // how hurt, the lamp, how pale inside, whether it is a loose stone
varying flat int sort;
varying flat vec3 lies; // light under the clouds, sight, mist
varying flat float fallen;
varying float soot;
varying float light;
varying vec3 body;
varying vec3 facing;
varying vec3 at;

float luck(vec2 p) { return fract(sin(dot(p, vec2(12.99, 78.23))) * 43758.55); }

void vertex() {
	lies = vec3(mix(1.0, cloud_shadow(MODEL_MATRIX[3].xz), 0.6), fog_of(MODEL_MATRIX[3].xyz).y, mist_worn(MODEL_MATRIX[3].xyz));
	team = COLOR.rgb;
	enemy = enemy_of(COLOR.a);
	country = country_of(COLOR.a);
	float hurt = INSTANCE_CUSTOM.x, struck = INSTANCE_CUSTOM.y;
	sort = INSTANCE_CUSTOM.w > 0.5 ? int(INSTANCE_CUSTOM.w + 0.5) : int(UV2.x + 0.5);
	state = vec4(hurt, INSTANCE_CUSTOM.z, 0.0, INSTANCE_CUSTOM.w > 0.1 ? 1.0 : 0.0);
	light = UV.x;
	body = VERTEX;
	facing = NORMAL;
	fallen = 0.0;
	soot = 0.0;
	if (hurt > 0.03) {
		// Where the shot struck: below 50 how far along an arm, with 20 more when it came from the side of z > 0. From 50 on it is a tower, and the angle.
		vec3 pivot = CUSTOM0.xyz;
		float holds = CUSTOM0.w, side = 1.0, off, far;
		if (struck > 49.0) {
			vec2 to = vec2(sin(struck - 60.0), cos(struck - 60.0));
			off = 1.1 * (1.0 - dot(normalize(pivot.xz + to * 0.001), to));
			far = 1.1 * (1.0 - dot(VERTEX.xz, to) * 0.6);
			side = to.y > 0.0 ? 1.0 : -1.0;
		} else {
			side = struck > 9.0 ? 1.0 : -1.0;
			float along = struck > 9.0 ? struck - 20.0 : struck;
			off = abs(pivot.x - along);
			far = abs(VERTEX.x - along);
		}
		// Three steps, as with buildings. Each takes more height, and over a longer piece.
		vec3 step_ = vec3(smoothstep(0.20, 0.27, hurt), smoothstep(0.45, 0.53, hurt), smoothstep(0.70, 0.78, hurt));
		float deep = dot(step_, vec3(1.15, 0.95, 0.85)), wide = dot(step_, vec3(0.75, 0.75, 1.3)), own = luck(pivot.xz * 7.3 + pivot.y);
		float stands = 3.75 - deep * (1.0 - smoothstep(0.35 * wide, wide + 0.35, off));
		soot = smoothstep(0.02, 0.5, hurt) * (1.0 - smoothstep(0.5, 1.2 + 1.8 * hurt, far));
		if (deep > 0.01 && stands < 3.6) {
			if (holds > 2.9) VERTEX.y = min(VERTEX.y, max(0.45, stands - 0.55 + 0.6 * luck(vec2(pivot.x * 3.1, floor(VERTEX.z * 2.0)))));
			else if (holds > 2.4) { VERTEX.x += 0.25 * (own - 0.5) * max(0.0, VERTEX.y - 1.0); VERTEX.y = min(VERTEX.y, max(0.4, stands + 0.25 + 0.5 * own)); }
			else if (holds < 1.6) {
				fallen = smoothstep(0.0, 0.25, pivot.y + (1.0 - holds) * 0.9 - stands);
				if (fallen > 0.0) {
					// It lies at the foot of the wall, most of it on the side to which it was pushed.
					vec3 axis = normalize(vec3(own - 0.5, luck(pivot.zy) - 0.5, luck(pivot.yx * 3.0) - 0.47));
					float turn = (1.4 + 3.0 * own) * fallen, s = sin(turn), c = cos(turn), goes = luck(pivot.xy * 5.1) < 0.68 ? -side : side;
					mat3 roll;
					roll[0] = vec3(c + (1.0 - c) * axis.x * axis.x, (1.0 - c) * axis.x * axis.y + s * axis.z, (1.0 - c) * axis.x * axis.z - s * axis.y);
					roll[1] = vec3((1.0 - c) * axis.x * axis.y - s * axis.z, c + (1.0 - c) * axis.y * axis.y, (1.0 - c) * axis.y * axis.z + s * axis.x);
					roll[2] = vec3((1.0 - c) * axis.x * axis.z + s * axis.y, (1.0 - c) * axis.y * axis.z - s * axis.x, c + (1.0 - c) * axis.z * axis.z);
					vec3 bed = vec3(pivot.x + (own - 0.5) * 1.1, 0.16 + 0.34 * luck(pivot.yz), goes * (1.25 + 1.25 * luck(pivot.zx * 2.0)));
					if (struck > 49.0) bed.xz = normalize(pivot.xz + 0.01) * (1.9 + 0.9 * own);
					vec3 from = roll * (VERTEX - pivot) * mix(1.0, 0.66, fallen);
					VERTEX = mix(pivot, bed, fallen) + from;
					NORMAL = roll * NORMAL;
					TANGENT = roll * TANGENT;
				}
			}
		}
	}
	at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	float grain = texture(paper_map, at.xz * 0.11 + at.y * vec2(0.13, 0.09)).r;
	vec3 way = normalize(mat3(INV_VIEW_MATRIX) * NORMAL);
	float side = 1.0 - smoothstep(0.45, 0.75, way.y), high = body.y, hurt = state.x;
	ivec3 told = GRAIN[sort];
	vec3 skin = COLOUR[sort];
	float rough = float(told.y) * 0.01, metal = float(told.z) * 0.01, fine = 0.5;
	float wide = 1.41 * sqrt(length(cross(dFdx(body), dFdy(body)))), near = 1.0 - smoothstep(0.03, 0.13, wide), edge = smoothstep(1.05, 1.18, light);
	if (sort == IS_TEAM) skin = side_mark(team, enemy, at, 2.2, 0.0) * 0.95 + 0.01;
	else if (sort == IS_STRIPES) skin = mix(vec3(0.020), enemy > 0.5 ? vec3(0.66, 0.58, 0.46) : vec3(0.80, 0.42, 0.015), step(0.5, fract((at.x + at.z + (side > 0.5 ? high : 0.0)) * 0.55)));
	if (told.x > 0 && near > 0.0) {
		vec3 across, along;
		bool up;
		vec4 near_skin = wall_skin(body + (sort == IS_STONE || sort == IS_MUD || sort == IS_WOOD ? vec3(floor(body.x * 1.7) * 1.3, 0.0, 0.0) : vec3(0.0)), facing, told.x, across, along, up);
		fine = mix(0.5, near_skin.a, near);
		NORMAL = bumped(NORMAL, body, VERTEX, (across * (near_skin.r - 0.5) + along * (near_skin.g - 0.5)) * near * (told.x > 7 ? 1.3 : 0.9));
		if (told.x > 7 && sort != IS_ICE) skin = mix(skin, SECOND[told.x - 8 + (up ? 5 : 0)] * mix(0.7, 1.3, grain), 0.55 * near_skin.b * near);
		else if (told.x < 3) {
			// Edges lose their paint first, down to the steel.
			float bare = smoothstep(0.66 - 0.30 * edge, 0.74 - 0.30 * edge, near_skin.b) * near;
			skin = mix(skin, vec3(0.20, 0.17, 0.145), bare * 0.7);
		}
	}
	skin *= (0.74 + 0.52 * grain) * (1.0 + (fine - 0.5) * 1.5) * light;
	if (sort == IS_CAST || sort == IS_BOARDS) {
		// Rain leaves dark streaks below the edge, and the foot is dirty. Each panel has the holes by which it was lifted.
		skin *= 1.0 - side * 0.30 * smoothstep(0.50, 0.70, luck(vec2(floor((at.x + at.z) * 4.0), 3.0)) * smoothstep(0.6, 2.9, high));
		vec2 hole = vec2(abs(fract(body.x + 0.5) - 0.5), high - 2.1);
		skin *= 1.0 - 0.7 * side * smoothstep(0.075, 0.045, length(hole)) * (1.0 - state.w);
	} else if (sort == IS_BASKET) {
		// The wire around it, and the folds of the cloth.
		vec2 mesh_ = abs(fract(vec2(body.x + body.z, body.y) * 7.0) - 0.5);
		skin *= 1.0 - 0.45 * side * smoothstep(0.40, 0.47, max(mesh_.x, mesh_.y)) * near;
		skin *= 0.90 + 0.16 * sin(body.x * 21.0 + 2.0 * sin(body.y * 5.0)) * side;
	} else if (sort == IS_ICE) {
		// Clear where it is deep, white where it was sawn and along its edges.
		float front = clamp(dot(NORMAL, VIEW), 0.0, 1.0), cloudy = smoothstep(0.35, 0.75, grain + 0.5 * (fine - 0.5));
		skin = mix(mix(vec3(0.055, 0.190, 0.290), vec3(0.250, 0.480, 0.600), cloudy), vec3(0.62, 0.74, 0.82), clamp(0.75 * edge + 0.7 * pow(1.0 - front, 3.0) + 0.5 * (1.0 - side), 0.0, 1.0)) * (0.85 + 0.3 * grain);
	} else if (sort == IS_SNOWY) skin = vec3(0.66, 0.72, 0.80) * (0.88 + 0.2 * grain);
	else if (sort == IS_BAG) skin *= 0.92 + 0.12 * sin(body.x * 90.0) * near;
	// The ground climbs up its foot.
	skin = mix(skin, vec3(0.105, 0.085, 0.060), (1.0 - smoothstep(0.3, 0.6, snow_cover)) * 0.55 * smoothstep(0.7, 0.0, high) * side * (1.0 - state.w) * (1.0 - fallen) * (sort == IS_TEAM || sort == IS_LAMP ? 0.3 : 1.0));
	// Soot where it was hit, and bare places that glow for a while in the worst of it.
	float burnt = soot * smoothstep(0.62 - 0.40 * hurt, 0.80 - 0.40 * hurt, grain + 0.30 * (fine - 0.5) + 0.12);
	skin = mix(skin, skin * 1.25 + 0.02, 0.6 * fallen * (1.0 - metal));
	skin = mix(skin, vec3(0.022, 0.019, 0.017), burnt * 0.88 * (1.0 - 0.35 * fallen));
	float cracks = texture(paper_map, at.xz * 0.83 + at.y * vec2(0.71, 0.57)).r;
	float embers = smoothstep(0.66, 0.85, hurt) * burnt * smoothstep(0.55, 0.70, cracks) * (1.0 - 0.7 * fallen);
	// Snow and dust lie on what looks up.
	float flat_ = smoothstep(0.55, 0.85, way.y), snow = max(weather.y, min(1.0, snow_cover * 1.5)), dust = max(weather.z, dust_cover);
	if (snow + dust > 0.0 && sort != IS_SNOWY) {
		skin = mix(skin, vec3(0.62, 0.68, 0.76), flat_ * snow * smoothstep(0.66 - 0.35 * snow, 0.76 - 0.35 * snow, 1.0 - grain) * (sort == IS_TEAM ? 0.45 : 0.9));
		skin = mix(skin, DUST, flat_ * dust * 0.5 * (sort == IS_TEAM ? 0.3 : 1.0));
	}
	rough = mix(rough, 0.95, burnt) * (1.0 - 0.45 * weather.x);
	skin *= 1.0 - 0.28 * weather.x * (1.0 - metal);
	float sight = lies.y, mist = lies.z;
	ALBEDO = lies.x * remembered(skin, max(sight, 0.25)) * (1.0 - mist);
	ROUGHNESS = clamp(rough, 0.08, 1.0);
	METALLIC = metal * (1.0 - burnt);
	SPECULAR = sort == IS_ICE ? 0.7 : 0.35;
	// The sky lights the side that faces the player, as with buildings.
	EMISSION = remembered(skin, max(sight, 0.25)) * 0.40 * side * smoothstep(-0.6, -0.1, way.y) * min(light, 1.0);
	EMISSION += vec3(1.3, 0.26, 0.02) * embers * sight;
	EMISSION += mist_colour.rgb * mist * mix(0.62, 1.0, sight);
	if (sort == IS_LAMP) EMISSION += skin * (0.6 + 5.0 * state.y) * sight;
	if (sort == IS_TEAM) EMISSION += skin * 0.08 * sight;
	if (night.x > 0.0) EMISSION += skin * (lamps(at.xz) * 0.8 + night.x * (sort == IS_TEAM ? 0.30 : sort == IS_LAMP ? 4.0 : sort == IS_ICE ? 0.12 : 0.05)) * mix(0.15, 1.0, sight);
}
