shader_type spatial;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://cloud_shade.gdshaderinc"

// A dune that walks: it grows out of the ground in one gate while it sinks in another. DuneModel.cs makes the sheet and knows the same heights.
// UV.x: metres behind the crest. UV2.x: when in its rise this point comes up, UV2.y: the height of the ground below it. COLOR.r: how deep the sand is here.
uniform float raised;           // 0: it is not there, 1: it lies there
uniform float blows;            // how much sand runs over it now
uniform float now;
varying vec3 place;
varying flat float under_cloud;
varying float up;

void vertex() {
	up = smoothstep(0.0, 1.0, clamp(raised * 1.5 - UV2.x * 0.5, 0.0, 1.0));
	VERTEX.y = mix(UV2.y - 0.5, VERTEX.y, up);
	NORMAL = normalize(mix(vec3(0.0, 1.0, 0.0), NORMAL, up));
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	under_cloud = cloud_shadow(place.xz);
}

void fragment() {
	vec2 fog = fog_at(place.xz);
	if (raised <= 0.0 || fog.x < 0.5) discard;
	float broad = texture(paper_map, place.xz / 47.0).r, grain = texture(paper_map, place.xz / 1.9).r, lump = texture(paper_map, place.xz / 13.0).r;
	vec3 flat_way = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	float lee = smoothstep(0.10, 0.34, flat_way.x);        // the steep side that looks away from the wind
	vec3 colour = mix(vec3(0.655, 0.385, 0.165), vec3(0.840, 0.590, 0.315), smoothstep(0.30, 0.70, broad * 0.6 + lump * 0.4));
	colour = mix(colour, vec3(0.480, 0.205, 0.082), 0.50 * lee);
	colour = mix(colour, vec3(0.190, 0.088, 0.061), 0.30 * smoothstep(0.56, 0.74, texture(paper_map, place.xz * vec2(0.045, 0.011)).r) * (1.0 - lee)); // streaks of dark sand
	// Ripples across the wind, which the avalanches of the steep side wipe out.
	float wave = (place.x * 0.97 + place.z * 0.22) * 2.1 + 5.0 * lump;
	float ripple = sin(wave) * (1.0 - lee) * smoothstep(260.0, 60.0, length(VERTEX));
	colour *= 1.0 + 0.055 * ripple + 0.16 * (grain - 0.5);
	float runs = blows * smoothstep(0.45, 0.75, texture(paper_map, vec2(place.x / 21.0 - now * 0.9, place.z / 7.0)).r);
	colour = mix(colour, vec3(0.90, 0.66, 0.38), 0.55 * runs);
	NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(-0.13 * cos(wave) * (1.0 - lee), 0.0, (grain - 0.5) * 0.10, 0.0)).xyz);
	ALBEDO = remembered(colour * under_cloud, fog.y);
	ROUGHNESS = 0.94;
	SPECULAR = 0.15;
}
