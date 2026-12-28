// What the sea and the wet ground beside it have in common: the swell that SeaField.cs worked out for this map, the tongues of water
// that run up the beach, and the sky that both show as mirrors. Needs fog.gdshaderinc and weather.gdshaderinc.
uniform sampler2D swell_map : filter_linear, repeat_disable; // when a crest comes, how strong it is; the same for a sea one metre higher
uniform sampler2D low_map : filter_linear, repeat_disable;   // rills, and how deep a pool is
uniform float swell_part;  // how far the sea is between those two heights
uniform float swell_there; // 0 until the picture is ready
uniform float flow;        // the time of the waves: it stands still while somebody holds the sea
uniform vec3 to_sun;
uniform vec3 sky_top;      // the light of the sky above, and near the horizon
uniform vec3 sky_far;
uniform vec4 glitter;      // where the sun would have to stand to glitter in the middle of the view, and how strongly
uniform float dawn;        // mist of the morning on the water, 0 to 1
global uniform vec4 cloud_shade; // how far the clouds have moved, x and z in m; how dark their shadows are; 1 / how many m one picture covers

const float SURGE = 6.0;     // seconds from one crest to the next
const float LONGEST = 1000.0; // see SeaField.cs

// How many crests have passed a place, and how strong they are there.
vec2 swell_at(vec2 uv, float uneven) {
	vec4 both = textureLod(swell_map, uv, 0.0);
	vec2 one = mix(both.rg, both.ba, swell_part);
	return vec2((flow - one.x * LONGEST) / SURGE + 1000.0 + 0.55 * uneven, one.y * swell_there);
}

// How far the edge of the water is above the level of the sea now, in m, how old this tongue is (0 to 1), and how far it runs, in m along the beach.
// It climbs quickly and slides back slowly. No more than a film of water: the ground that it wets counts as dry in the rules, and looks like it.
vec3 swash(vec2 at, float slope, vec2 swell) {
	float number = floor(swell.x), age = swell.x - number;
	float lobes = textureLod(paper_map, at / 61.0 + mod(number, 16.0) * vec2(0.37, 0.61), 0.0).r;
	float reach = (0.7 + 4.6 * swell.y) * (0.25 + 1.5 * lobes) * (1.0 + 0.5 * weather.w);
	float up = age < 0.24 ? sin(age / 0.24 * 1.5708) : 0.5 + 0.5 * cos((age - 0.24) / 0.76 * 3.1416);
	return vec3(min(reach * clamp(slope, 0.006, 0.4), 0.26) * up - 0.02 * step(0.001, swell_there), age, reach);
}

// The part of the sun that clouds leave, 1 in the open.
float cloud_shadow(vec2 at) {
	if (cloud_shade.z <= 0.0) return 1.0;
	return 1.0 - cloud_shade.z * smoothstep(0.30, 0.78, textureLod(cloud_map, (at + cloud_shade.xy) * cloud_shade.w, 2.0).g);
}

// The sky in a mirror that lies flat or leans a little. way: from the eye to the place.
vec3 sky_in(vec3 way, vec3 up) {
	vec3 back = reflect(way, up);
	return mix(sky_far, sky_top, sqrt(clamp(back.y, 0.0, 1.0)));
}

// How thick the mist of the morning lies on low ground and water.
float dawn_mist(vec2 at, float uneven) {
	float bank = textureLod(paper_map, (at + cloud_shade.xy * 0.6) / 140.0, 0.0).r;
	return smoothstep(0.25, 0.80, bank + 0.35 * uneven);
}
