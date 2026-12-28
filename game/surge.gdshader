shader_type spatial;
render_mode world_vertex_coords, blend_mix, depth_draw_never, cull_disabled;
#include "res://fog.gdshaderinc"

// The round wave that runs away from where a mountain fell into the sea. A ring of points: x is how far behind (below 0) or before
// the crest, z where on the circle, from 0 to 1. It stands on the sea and breaks at the shore by itself.
uniform sampler2D shape_map : filter_linear, repeat_disable;
uniform sampler2D foam_map : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D stops : filter_nearest, repeat_enable;      // for each way around the circle: how far high ground lets it run, in m
uniform vec4 world;
uniform vec3 middle;
uniform float run;
uniform float height;
uniform float level;
varying vec3 place;
varying float before;
varying float round_;

float ground_at(vec2 at) { return textureLod(shape_map, (at - world.xy) / world.zw, 0.0).r; }
float high_at(float x, float around) {
	float lumps = textureLod(paper_map, vec2(around * 5.0, run * 0.004), 0.0).r - 0.5;
	return height * (1.0 + 0.8 * lumps) * smoothstep(7.0, 1.0, x) * (x > 0.0 ? 1.0 : 0.10 + 0.90 * exp(x / 9.0)) * smoothstep(-70.0, -30.0, x);
}

void vertex() {
	before = VERTEX.x;
	round_ = VERTEX.z;
	float ragged = 7.0 * (textureLod(paper_map, vec2(round_ * 7.0, 0.31), 0.0).r - 0.5), far = max(0.5, run + before + ragged), a = round_ * 6.2831853;
	vec2 out_ = vec2(cos(a), sin(a));
	float y = high_at(before, round_), slope = (high_at(before + 0.6, round_) - y) / 0.6;
	place = vec3(middle.x + out_.x * far, level + y, middle.z + out_.y * far);
	VERTEX = place;
	NORMAL = normalize(vec3(-out_.x * slope, 1.0, -out_.y * slope));
}

void fragment() {
	float deep = place.y - ground_at(place.xz);
	vec2 fog = fog_at(place.xz);
	if (deep < 0.05 || fog.x < 0.02 || height < 0.05) discard;
	// Behind higher ground there is none of it, as in the rules.
	if (distance(place.xz, middle.xz) > textureLod(stops, vec2(round_, 0.5), 0.0).r) discard;
	float high = clamp((place.y - level) / max(height, 0.4), 0.0, 1.0), lace = texture(foam_map, place.xz / 15.0).r, fine = texture(foam_map, place.zx / 5.3 + TIME * 0.03).r;
	float foam = smoothstep(0.62, 0.95, high + 0.35 * (lace - 0.5)) + smoothstep(1.6, 0.2, deep) * 0.8 + smoothstep(0.42, 0.9, 0.6 * lace + 0.5 * fine) * smoothstep(3.0, -3.0, before) * smoothstep(-65.0, -8.0, before);
	foam = clamp(foam, 0.0, 1.0);
	vec3 water = mix(vec3(0.008, 0.060, 0.075), vec3(0.040, 0.245, 0.245), high);
	ALBEDO = remembered(mix(water, vec3(0.83, 0.88, 0.90), foam), max(fog.y, 0.5));
	ROUGHNESS = mix(0.18, 0.85, foam);
	SPECULAR = 0.45;
	ALPHA = max(0.86 * smoothstep(0.02, 0.35, high), foam) * smoothstep(0.0, 0.4, deep) * smoothstep(0.0, 0.6, height) * smoothstep(-68.0, -45.0, before);
}
