shader_type spatial;
render_mode cull_disabled;
#include "res://light_around.gdshaderinc"
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://cloud_shade.gdshaderinc"
#include "res://shock.gdshaderinc"

// Rocks, wrecks and buildings. Plants: plant.gdshader. The same two textures as the units.
uniform sampler2D colour_map : source_color, filter_linear_mipmap_anisotropic; // A: glow
uniform sampler2D detail_map : filter_linear_mipmap_anisotropic;               // normal, normal, roughness, metal
uniform vec3 tint = vec3(1.0);
global uniform float snow_cover;
uniform float glow = 2.2;
uniform float windows;     // 1: people live here, and at night there is light behind the glass. 2: and only glass is smooth on it
global uniform vec2 sea_line; // the height of the sea, and up to where things are still wet from it
uniform float coast;       // 1: rock, which has the colour of the land around it and a belt of weed where the tide reaches
uniform sampler2D land_colour : source_color, filter_linear_mipmap, repeat_disable;
uniform vec4 world;
varying flat vec3 land;     // the colour of the ground around it
varying float shade;
varying float burnt;       // 0 a green tree, 1 charcoal: see Scenery.Trees.cs
varying flat float sight;
varying flat float ruin;      // 1: a house that was shot down: see Scenery.Houses.cs
varying float mist;
varying float tall;            // m over the foot of the house
varying flat float lit;       // 0: the people of this house have put out their lamps

float patches(vec2 at) {
	vec2 cell = floor(at), part = smoothstep(0.0, 1.0, fract(at));
	vec4 luck = fract(sin(vec4(dot(cell, vec2(12.99, 78.23)), dot(cell + vec2(1.0, 0.0), vec2(12.99, 78.23)), dot(cell + vec2(0.0, 1.0), vec2(12.99, 78.23)), dot(cell + vec2(1.0), vec2(12.99, 78.23)))) * 4375.85);
	return mix(mix(luck.x, luck.y, part.x), mix(luck.z, luck.w, part.x), part.y);
}

varying flat float under_cloud;

varying vec4 around;

void vertex() {
	under_cloud = cloud_shadow(MODEL_MATRIX[3].xz);
	shade = COLOR.r;
	land = coast > 0.0 ? textureLod(land_colour, (MODEL_MATRIX[3].xz - world.xy) / world.zw, 3.5).rgb : vec3(0.0);
	float own = fract(sin(dot(floor(MODEL_MATRIX[3].xz), vec2(12.99, 78.23))) * 437.58); // one house after the other lights its lamps in the evening
	lit = COLOR.a * (windows > 0.0 ? smoothstep(0.42 * own, 0.42 * own + 0.10, max(night.x, 0.75 * weather_falls.x)) : 1.0);
	burnt = COLOR.g * (1.0 - COLOR.b); // what is no tree of a wood is white
	ruin = COLOR.b * (1.0 - COLOR.g);
	if (ruin > 0.0) VERTEX *= vec3(1.0, 0.15 + 1.1 * patches(VERTEX.xz * 0.45 + MODEL_MATRIX[3].xz), 1.0); // the roof lies in its walls, higher here and lower there
	// It rises out of the clouds when somebody first sees its place, a little too far and back again.
	vec2 fog = fog_of(MODEL_MATRIX[3].xyz);
	float grown = uncovered(fog.x);
	VERTEX *= grown + 0.22 * sin(PI * grown) * grown;
	sight = fog.y;
	mist = mist_colour.a > 0.0 ? mist_over(MODEL_MATRIX[3].xz, MODEL_MATRIX[3].y, 0.42) * mix(0.85, 0.30, smoothstep(0.0, 9.0, VERTEX.y * length(MODEL_MATRIX[1].xyz))) : 0.0;
	vec3 stands_at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	tall = stands_at.y - MODEL_MATRIX[3].y;
	around = light_at_wall(stands_at, normalize(mat3(MODEL_MATRIX) * NORMAL), stands_at.y - MODEL_MATRIX[3].y);
}

void fragment() {
	vec4 colour = texture(colour_map, UV), detail = texture(detail_map, UV);
	vec3 skin = colour.rgb * tint * shade;
	if (coast > 0.0) {
		vec3 on = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
		float light = dot(skin, vec3(0.3, 0.55, 0.15));
		// Green land has grey rocks with a breath of moss, sand has warm ones.
		vec3 stone = mix(vec3(dot(land, vec3(0.3, 0.55, 0.15))), land, land.g > land.r ? 0.35 : 0.85);
		skin = mix(skin, stone * light * 5.2, 0.62 * coast);
		float uneven = 0.5 * (patches(on.xz * 0.9) - 0.5), weed = smoothstep(2.05, 1.45, on.y + uneven) * smoothstep(0.45, 0.62, patches(on.xz * 1.3 + on.y) + 0.12);
		skin = mix(skin, vec3(0.050, 0.058, 0.022) * (0.5 + 2.2 * light), 0.72 * weed * coast);
		skin *= mix(1.0, 0.55, coast * smoothstep(sea_line.y + 0.15, sea_line.y - 0.1, on.y + 0.4 * uneven));
	}
	skin = mix(skin, vec3(0.020, 0.017, 0.015) + 0.05 * colour.r, burnt);
	if (ruin > 0.0) {
		vec2 on = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz;
		float hole = 0.62 * patches(on * 0.55) + 0.26 * patches(on * 1.7) + 0.12 * patches(on * 5.0);
		skin = mix(skin * (0.45 + 1.1 * patches(on * 3.1)), vec3(0.030, 0.024, 0.020), smoothstep(0.50, 0.60, hole));
	}
	// Snow lies on whatever looks up.
	if (snow_cover > 0.0) skin = mix(skin, vec3(0.74, 0.79, 0.84), snow_cover * smoothstep(0.15, 0.75, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y));
	if (weather.x + weather.z > 0.0) skin = mix(skin * (1.0 - 0.28 * weather.x), DUST, 0.45 * weather.z * smoothstep(0.15, 0.75, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y));
	if (ash_fall.w > 0.0) skin = mix(skin, ASH, 0.85 * ash_at((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz) * smoothstep(0.25, 0.8, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y));
	ALBEDO = under_cloud * remembered(skin, sight) * (1.0 - mist);
	NORMAL_MAP = vec3(detail.rg, 1.0);
	ROUGHNESS = clamp(detail.b, 0.3, 1.0);
	METALLIC = detail.a * 0.7;
	AO = around.a;
	EMISSION = colour.rgb * colour.a * glow * mix(0.3, 1.0, sight) * (1.0 - 0.5 * mist) + mist_colour.rgb * mist * mix(0.62, 1.0, sight) + skin * around.rgb * under_cloud * max(sight, 0.25);
	if (weather.x > 0.0) { // what is nearly black would sink into dark ground in the rain: there the flat tops of walls mirror the grey sky, and roofs a little. Slate and pale stone stay dark and wet
		float looks_up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y, top = smoothstep(0.84, 0.97, looks_up), edge_on = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
		float black = smoothstep(mix(0.060, 0.120, top), mix(0.020, 0.050, top), dot(skin, vec3(0.3, 0.6, 0.1)));
		EMISSION += (vec3(0.17, 0.20, 0.23) * (0.16 * top + 0.10 * smoothstep(0.35, 0.60, looks_up) + 0.30 * edge_on * edge_on * edge_on) + 0.6 * skin) * (0.10 * top + 0.90 * black) * weather.x * around.a * (1.0 - burnt) * (1.0 - 0.8 * night.x) * mix(0.3, 1.0, sight) * (1.0 - mist);
	}
	float lamp_hour = max(night.x, 0.75 * weather_falls.x); // people light their lamps in the rain too
	if (lamp_hour > 0.0) {
		vec3 at = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
		if (night.x > 0.0) EMISSION += skin * lamps(at.xz) * mix(0.12, 0.85, sight);
		EMISSION += colour.rgb * colour.a * glow * night.x;
		if (windows > 0.0) {
			// Glass is smooth and nothing else on a house is, so stone and slate, which are as grey, stay dark. What is smooth and brown is a shutter or a door:
			// light comes through its cracks, but not at the foot of the house.
			float side = 1.0 - smoothstep(0.25, 0.5, abs((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y)), bright = dot(colour.rgb, vec3(0.3, 0.6, 0.1)), glass = smoothstep(0.46, 0.40, detail.b) * smoothstep(0.26, 0.17, bright);
			glass *= mix(0.55 * smoothstep(2.6, 3.4, tall), 1.0, smoothstep(0.70, 0.88, colour.b / max(colour.r, 0.004)));
			EMISSION += vec3(1.0, 0.50, 0.16) * 1.5 * (1.0 + 1.7 * over_white) * glass * side * lamp_hour * lit * step(0.38, night_luck(floor(at.xz / 2.6) + floor(at.y / 2.8))) * mix(0.45, 1.0, sight);
		}
	}
}
