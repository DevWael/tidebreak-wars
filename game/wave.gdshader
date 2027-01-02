shader_type spatial;
render_mode world_vertex_coords, blend_mix, depth_draw_always, cull_disabled;
#include "res://fog.gdshaderinc"

// The wall of water of the High Dam: a sheet that moves with its front. Where the ground is higher than the water there is
// none, so it runs around hills and up every valley by itself. Points of the sheet: x along the way from the front, z across.
uniform sampler2D shape_map : filter_linear, repeat_disable;  // height of the ground, see Terrain
uniform sampler2D foam_map : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray waves : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D stops : filter_linear, repeat_disable;      // for each place across: how far high ground lets it run, in m
uniform vec4 world;
uniform vec3 start;
uniform vec2 ahead;     // 1 long
uniform float run;      // how far the front is, in m
uniform float half_wide;
uniform float soft = 13.0;  // over how many m it gets lower towards its ends
uniform float bow = 0.0;    // how far its ends hang back, in m
uniform float level;    // of the sea
uniform float height;   // of the crest above the sea, now
uniform float flood = 0.42; // how deep the water is that follows it over land, in m
uniform float wall = 5.0;    // how high it piles up over land, in m
uniform float thin;     // 0 a whole wave, 1 nothing is left of it
varying vec3 place;
varying vec3 upward;
varying float behind;   // m behind the front
varying float across;

const float TALL = 1.45;

float ground_at(vec2 at) { return textureLod(shape_map, (at - world.xy) / world.zw, 0.0).r; }

vec3 surface(vec2 p) {
	float edge = clamp((half_wide - abs(p.y)) / soft, 0.0, 1.0);
	edge = edge * edge * (3.0 - 2.0 * edge);
	// The front is no straight line, and the crest is not equally high.
	float ragged = textureLod(paper_map, vec2(p.y / 210.0 + 0.13, start.x * 0.01 + run * 0.0016), 0.0).r - 0.5;
	float lumps = textureLod(paper_map, vec2(p.y / 60.0, run * 0.006), 0.0).r - 0.5;
	float stop = textureLod(stops, vec2(p.y / (2.0 * half_wide) + 0.5, 0.5), 0.0).r;
	float front = min(run - bow * p.y * p.y / (half_wide * half_wide) + 11.0 * ragged - 7.0 * (1.0 - edge), stop + 2.0), after = front - p.x;
	float alive = exp(-max(0.0, run - stop) / 16.0);
	float rise = smoothstep(-2.0, 5.0, after);
	float body = after < 9.0 ? 1.0 : 0.13 + 0.87 * exp(-(after - 9.0) / 17.0);
	float high = height * alive * edge * rise * body * (1.0 + 0.55 * lumps) * smoothstep(105.0, 62.0, after);
	high *= 1.0 + (TALL - 1.0) * smoothstep(17.0, 7.0, after); // the crest of it stands higher than the water behind, which is what the rules count
	// The top falls forward over the foot.
	float over = height * 0.80 * smoothstep(0.55, 1.0, rise) * smoothstep(10.0, 4.0, after) * edge * alive * (1.0 + 0.8 * lumps);
	float y = level - 0.05 + high;
	// Over land it piles up in front, and leaves brown water behind that runs off slowly.
	vec2 at = start.xz + ahead * (p.x + over) + vec2(-ahead.y, ahead.x) * p.y;
	float ground = ground_at(at), room = smoothstep(0.5, -0.3, ground - level - height) * smoothstep(0.0, 1.0, height) * alive * edge;
	float pile = (wall + 2.6 * lumps) * rise * smoothstep(15.0, 6.0, after) + flood * (1.0 + 0.8 * lumps) * smoothstep(0.0, 6.0, after) * smoothstep(84.0, 34.0, after);
	if (ground > level - 0.5) y = max(y, ground + pile * room);
	return vec3(p.x + over, y, p.y);
}

void vertex() {
	vec2 p = vec2(run + VERTEX.x, VERTEX.z * half_wide), side = vec2(-ahead.y, ahead.x);
	vec3 a = surface(p), b = surface(p + vec2(0.7, 0.0)), c = surface(p + vec2(0.0, 0.7));
	vec3 n = normalize(cross(c - a, b - a));
	place = vec3(start.x + ahead.x * a.x + side.x * a.z, a.y, start.z + ahead.y * a.x + side.y * a.z);
	upward = vec3(ahead.x * n.x + side.x * n.z, n.y, ahead.y * n.x + side.y * n.z);
	behind = -VERTEX.x;
	across = p.y;
	VERTEX = place;
	NORMAL = upward;
}

void fragment() {
	float ground = ground_at(place.xz), deep = place.y - max(ground, level - 0.05);
	if (place.y - ground < 0.02 || deep < 0.03) discard;
	vec2 fog = fog_at(place.xz);
	if (fog.x < 0.02) discard;
	float high = clamp((place.y - level) / max(height * mix(1.0, TALL, smoothstep(17.0, 7.0, behind)), 0.5), 0.0, 1.2);
	vec3 big = texture(waves, vec3(place.xz / 21.0 + vec2(place.y / 13.0, TIME * 0.05), mod(floor(TIME * 7.0), 16.0))).rgb;
	vec3 n = normalize(upward + vec3(big.r - 0.5, 0.0, big.g - 0.5) * 1.1);
	float steep = 1.0 - clamp(upward.y, 0.0, 1.0);
	// Clear and green where it is thin, dark at the foot, and brown as soon as it runs over land.
	float land = smoothstep(level - 0.4, level + 1.2, ground);
	vec3 water = mix(vec3(0.006, 0.060, 0.072), vec3(0.035, 0.250, 0.235), smoothstep(0.35, 1.0, high));
	vec3 silt = mix(vec3(0.085, 0.060, 0.032), vec3(0.24, 0.185, 0.105), smoothstep(0.35, 1.0, high));
	vec3 colour = mix(water, silt, land * 0.82) * (0.8 + 0.9 * big.b);
	// Foam: the crest, threads that the wave pulls up its face, the roller at its foot, and lace on what follows.
	float lace = texture(foam_map, place.xz / 17.0 + vec2(TIME * 0.03, 0.0)).r, fine = texture(foam_map, place.zx / 6.1 - vec2(0.0, TIME * 0.05)).r;
	float threads = texture(foam_map, vec2(across / 9.0, place.y / 30.0 - TIME * 0.22)).r;
	float crest = smoothstep(0.66, 0.98, high + 0.30 * (lace - 0.5)) * smoothstep(mix(17.0, 11.0, step(1.0, flood)), 4.0, behind);
	float face = smoothstep(0.42, 0.75, threads) * smoothstep(0.25, 0.7, steep) * 0.75 * smoothstep(20.0, 8.0, behind);
	float foot = smoothstep(2.6, 0.2, deep + 1.6 * (lace - 0.5)) * smoothstep(9.0, 1.0, behind);
	float wide = texture(foam_map, place.xz / 41.0 - vec2(0.0, TIME * 0.02)).r;
	float tail = smoothstep(0.35, 1.0, 0.45 * lace + 0.35 * fine + 0.45 * wide) * smoothstep(3.0, 14.0, behind) * mix(0.62, 0.16, smoothstep(12.0, 75.0, behind));
	float foam = clamp(crest * (0.55 + 0.6 * fine) + face + foot + tail, 0.0, 1.0);
	colour = mix(colour, mix(vec3(0.82, 0.87, 0.87), vec3(0.70, 0.64, 0.53), land * 0.7), foam);
	ALBEDO = remembered(colour, max(fog.y, 0.5));
	// Light comes through the thin top.
	EMISSION = water * smoothstep(0.55, 1.0, high) * steep * 0.55 * (1.0 - foam) * (1.0 - land) * fog.y;
	vec3 seen = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
	NORMAL = dot(seen, VIEW) < 0.0 ? -seen : seen;
	ROUGHNESS = mix(0.16, 0.85, foam);
	SPECULAR = mix(0.45, 0.2, foam);
	float body = mix(0.62, 0.98, smoothstep(0.3, 2.2, deep));
	ALPHA = mix(body, 0.97, foam) * smoothstep(0.0, 0.45, deep) * (1.0 - thin) * fog.x;
}
