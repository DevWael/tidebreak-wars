shader_type spatial;
#include "res://light_around.gdshaderinc"
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://cloud_shade.gdshaderinc"
#include "res://shock.gdshaderinc"
#include "res://trails.gdshaderinc"

// Small things of the land: see LandView.cs. All of them wear the same two pictures. What a tank has driven over, and what stood where a building came, lies
// flat: the marks in the ground say so (Trails.cs), so nobody has to look for it. Boats swim when the sea comes.
uniform sampler2D colour_map : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D detail_map : filter_linear_mipmap_anisotropic; // normal, normal, roughness, metal
uniform vec2 map_size;
global uniform vec2 sea_line; // the height of the sea, and up to where things are still wet from it
global uniform float snow_cover;
varying flat vec4 state;  // shade, in sight, in the clouds, how flat
varying float mist;
varying vec4 around;

void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz;
	vec2 fog = fog_of(root);
	float flat_ = 0.0, there = smoothstep(0.30, 0.65, fog.x);
	if (root.x > 1.6 && root.z > 1.6 && root.x < map_size.x - 1.6 && root.z < map_size.y - 1.6) {
		// A tank leaves two tracks, and nothing between them: so look beside the root too.
		float most = trail_at(root.xz).r;
		for (int n = 0; n < 4; n++) most = max(most, trail_at(root.xz + 1.5 * vec2(float(n % 2) * 2.0 - 1.0, float(n / 2) * 2.0 - 1.0)).r);
		flat_ = smoothstep(0.03, 0.075, most);
		there *= 1.0 - smoothstep(0.80, 0.93, most); // a building stands here now
	}
	mat3 turn = mat3(MODEL_MATRIX);
	float size = length(turn[1]);
	vec3 rel = turn * VERTEX;
	// Broken: low, spread out, every corner a little elsewhere.
	float luck = fract(sin(dot(VERTEX.xz, vec2(12.99, 78.23))) * 4375.85);
	rel = mix(rel, vec3(rel.x * 1.22, min(rel.y, 0.10 + 0.16 * luck) , rel.z * 1.22), flat_);
	vec3 stands_at = root;
	if (INSTANCE_CUSTOM.y > 0.5) {
		float afloat = smoothstep(0.0, 0.35, sea_line.x + 0.05 - root.y) * (1.0 - flat_), own = INSTANCE_CUSTOM.z * 40.0;
		stands_at.y = max(root.y, sea_line.x - 0.22);
		// It lies on one side on the sand, and rides upright on the water.
		float lean = mix(0.20 * sign(sin(own)), 0.05 * sin(TIME * 1.3 + own), afloat), nod = 0.04 * sin(TIME * 0.9 + own * 1.7) * afloat;
		vec3 ahead = normalize(turn[2]), side = normalize(turn[0]);
		rel.y += -dot(rel, side) * lean + dot(rel, ahead) * nod;
		stands_at.xz += afloat * (0.5 * vec2(sin(TIME * 0.21 + own), cos(TIME * 0.17 + own)));
	}
	rel *= there + 0.22 * sin(PI * there) * there;
	vec3 at = stands_at + rel;
	VERTEX = (inverse(MODEL_MATRIX) * vec4(at, 1.0)).xyz;
	state = vec4(INSTANCE_CUSTOM.x, fog.y, cloud_shadow(root.xz), flat_);
	mist = mist_colour.a > 0.0 ? mist_over(root.xz, root.y, 0.42) * mix(0.85, 0.30, smoothstep(0.0, 9.0, rel.y)) : 0.0;
	around = light_at_wall(at, normalize(turn * NORMAL), rel.y);
}

void fragment() {
	vec4 colour = texture(colour_map, UV), detail = texture(detail_map, UV);
	vec3 up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, on = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec3 skin = colour.rgb * state.x * (1.0 - 0.35 * state.w);
	skin *= 1.0 - 0.22 * smoothstep(sea_line.y + 0.10, sea_line.y - 0.15, on.y); // wet from the sea
	skin = mix(skin, vec3(0.17, 0.145, 0.10), 0.28 * smoothstep(110.0, 200.0, length(VERTEX))); // from high above small things are quieter than an army
	if (snow_cover > 0.0) skin = mix(skin, vec3(0.74, 0.79, 0.84), snow_cover * smoothstep(0.15, 0.75, up.y));
	if (weather.x + weather.z > 0.0) skin = mix(skin * (1.0 - 0.28 * weather.x), DUST, 0.45 * weather.z * smoothstep(0.15, 0.75, up.y));
	if (ash_fall.w > 0.0) skin = mix(skin, ASH, 0.85 * ash_at(on.xz) * smoothstep(0.25, 0.8, up.y));
	ALBEDO = state.z * remembered(skin, state.y) * (1.0 - mist);
	NORMAL_MAP = vec3(detail.rg, 1.0);
	ROUGHNESS = clamp(detail.b - 0.3 * weather.x, 0.3, 1.0);
	METALLIC = detail.a * 0.7;
	AO = around.a;
	EMISSION = mist_colour.rgb * mist * mix(0.62, 1.0, state.y) + skin * around.rgb * state.z * max(state.y, 0.25);
	if (night.x > 0.0) EMISSION += skin * lamps(on.xz) * mix(0.12, 0.85, state.y);
}
