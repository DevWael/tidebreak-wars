shader_type spatial;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://cloud_shade.gdshaderinc"
#include "res://paint.gdshaderinc"

// Walls, gates and what is left of them. There are no pictures: UV2.x says what a face is made of, and the rest is drawn here.
// 0 concrete, 1 steel, 2 the colour of the side, 3 red steel, 4 warning stripes, 5 a lamp. UV2.y: how far up it is, from 0 to 1.
// INSTANCE_CUSTOM: how broken it is, a number of its own, whether its lamp burns, and for a stone what it is made of.
uniform int soviet; // 0: pale segments of NATO, 1: dark blocks of the Soviet Union

varying flat vec3 team;
varying flat float enemy;
varying flat float hurt;
varying flat float lamp;
varying flat float sort;
varying flat float fresh; // broken concrete is paler inside
varying flat float stone;
varying flat float sight;
varying flat float mist;
varying vec3 body;
varying vec3 facing;
varying vec3 at;

float luck(vec2 p) { return fract(sin(dot(p, vec2(12.99, 78.23))) * 43758.55); }

varying flat float under_cloud;

void vertex() {
	under_cloud = mix(1.0, cloud_shadow(MODEL_MATRIX[3].xz), 0.6);
	team = COLOR.rgb;
	enemy = enemy_of(COLOR.a);
	hurt = INSTANCE_CUSTOM.x;
	lamp = INSTANCE_CUSTOM.z;
	sort = INSTANCE_CUSTOM.w > 0.5 && UV2.x < 0.5 ? INSTANCE_CUSTOM.w : UV2.x;
	fresh = INSTANCE_CUSTOM.w > 0.1 && INSTANCE_CUSTOM.w < 0.5 ? (soviet == 1 ? 0.95 : 0.75) : 1.0;
	stone = INSTANCE_CUSTOM.w > 0.1 ? 1.0 : 0.0;
	body = VERTEX;
	facing = NORMAL;
	at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	sight = fog_of(MODEL_MATRIX[3].xyz).y;
	mist = mist_worn(MODEL_MATRIX[3].xyz);
	// Broken teeth along the top. Points at the same place go down together, so no gap opens.
	if (hurt > 0.2) {
		float bite = luck(floor(at.xz * 1.5 + 0.5)), deep = 0.30 * smoothstep(0.20, 0.30, hurt) + 0.35 * smoothstep(0.46, 0.54, hurt) + 0.45 * smoothstep(0.71, 0.79, hurt); // three steps, as with buildings
		VERTEX.y -= UV2.y * deep * (0.25 + 2.1 * bite * bite);
	}
}

void fragment() {
	float grain = texture(paper_map, at.xz * 0.11 + at.y * vec2(0.13, 0.09)).r, fine = texture(paper_map, vec2(at.x + at.z, at.y) * 0.45).g;
	float side = 1.0 - smoothstep(0.45, 0.75, facing.y), high = body.y;
	vec3 skin;
	float rough = 0.92, metal = 0.0;
	if (sort < 0.5) {
		skin = soviet == 1 ? vec3(0.150, 0.142, 0.122) : vec3(0.360, 0.350, 0.325);
		skin *= fresh * (0.72 + 0.56 * grain + 0.22 * (fine - 0.5));
		// Rain leaves dark streaks, and the foot is dirty.
		skin *= 1.0 - side * 0.35 * smoothstep(0.52, 0.72, texture(paper_map, vec2((at.x + at.z) * 0.35, at.y * 0.03)).r);
		skin = mix(skin, vec3(0.105, 0.085, 0.060), 0.65 * smoothstep(0.75, 0.0, high) * side * (1.0 - stone));
		// Joints: tall segments for NATO, two rows of blocks for the Soviet Union.
		float joint;
		if (soviet == 1) {
			float low = step(high, 1.7);
			joint = min(abs(fract((body.x + low * 0.5) / 1.0 + 0.5) - 0.5) * 1.0, abs(high - 1.7));
			joint = mix(joint, 1.0, 1.0 - side);
			skin *= 0.86 + 0.28 * luck(vec2(floor(at.x + at.z), low));
		} else {
			joint = min(abs(body.x), min(2.0 - abs(body.x), 9.0));
			joint = min(joint, mix(9.0, abs(high - 1.95) * 1.6, side));
			vec2 hole = vec2(abs(abs(body.x) - 1.0) - 0.62, high - 1.35);
			skin *= 1.0 - 0.6 * side * smoothstep(0.10, 0.06, length(hole)) * step(UV.x, 0.5);
		}
		if (UV.x < 0.5) skin *= mix(0.42, 1.0, smoothstep(0.03, 0.075, joint));
	} else if (sort < 1.5) {
		skin = vec3(0.105, 0.120, 0.135) * (0.75 + 0.5 * grain);
		skin *= mix(0.6, 1.0, smoothstep(0.02, 0.05, abs(fract(body.x) - 0.5)));
		rough = 0.5; metal = 0.55;
	} else if (sort < 2.5) {
		skin = side_mark(team, enemy, at, 2.2, 0.0) * (0.75 + 0.35 * grain) + 0.01;
		rough = 0.6;
	} else if (sort < 3.5) {
		skin = mix(vec3(0.190, 0.044, 0.024), vec3(0.085, 0.048, 0.030), smoothstep(0.42, 0.62, grain)) * (0.8 + 0.4 * fine);
		skin *= mix(0.55, 1.0, smoothstep(0.025, 0.06, abs(fract(body.x * 1.0 + 0.5) - 0.5)));
		rough = 0.7; metal = 0.35;
	} else if (sort < 4.5) {
		float stripe = step(0.5, fract((at.x + at.z + (side > 0.5 ? high : 0.0)) * 0.55));
		skin = mix(vec3(0.020), soviet == 1 ? vec3(0.62, 0.56, 0.46) : vec3(0.80, 0.42, 0.015), stripe) * (0.7 + 0.45 * grain);
		rough = 0.65;
	} else skin = soviet == 1 ? vec3(0.45, 0.03, 0.02) : vec3(0.50, 0.28, 0.05);
	// Soot and bare places where it was hit, more and more of them, and cracks between.
	float burnt = smoothstep(0.88 - 0.62 * hurt, 1.0 - 0.62 * hurt, grain + 0.35 * fine) * smoothstep(0.08, 0.3, hurt);
	float crack = smoothstep(0.030, 0.012, abs(fine - 0.5)) * smoothstep(0.3, 0.6, hurt) * (1.0 - metal);
	skin = mix(skin, vec3(0.022, 0.019, 0.017), max(burnt * 0.88, crack * 0.8));
	skin *= 1.0 - 0.45 * hurt;
	float embers = smoothstep(0.70, 0.85, hurt) * burnt * smoothstep(0.52, 0.62, fine);
	if (weather.y + weather.z > 0.0) skin = powdered(skin, facing.y, sort > 1.5 && sort < 2.5 ? 0.2 : 0.8);
	ALBEDO = under_cloud * remembered(skin, max(sight, 0.25)) * (1.0 - mist);
	ROUGHNESS = rough;
	METALLIC = metal;
	SPECULAR = 0.35;
	// The sky lights the side that faces the player, as with buildings.
	EMISSION = remembered(skin, max(sight, 0.25)) * 0.40 * side * smoothstep(-0.6, -0.1, facing.y);
	EMISSION += vec3(1.3, 0.26, 0.02) * embers * sight;
	EMISSION += mist_colour.rgb * mist * mix(0.62, 1.0, sight);
	if (sort > 4.5) EMISSION += skin * lamp * 5.0 * sight;
	if (sort > 1.5 && sort < 2.5) EMISSION += skin * 0.08 * sight;
	if (night.x > 0.0) EMISSION += skin * (lamps(at.xz) * 0.8 + night.x * (sort > 1.5 && sort < 2.5 ? 0.30 : sort > 4.5 ? 4.0 * lamp : 0.05)) * mix(0.15, 1.0, sight);
}
