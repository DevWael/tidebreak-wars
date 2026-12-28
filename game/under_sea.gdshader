shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, fog_disabled;
#include "res://fog.gdshaderinc"
#include "res://trails.gdshaderinc"
#include "res://lens.gdshaderinc"

// The lower side of the sea: a bright round window through which one sees the sky, broken by the waves, and around it a mirror of the deep.
// It is only there while a camera is under water: DiveView.cs.
uniform sampler2D shape_map : filter_linear, repeat_disable;
uniform sampler2D foam_map : filter_linear_mipmap, repeat_enable;
uniform sampler2DArray waves : filter_linear_mipmap, repeat_enable;
uniform vec4 world;
uniform vec2 map_size;
uniform vec3 sky_top;
uniform vec3 sky_far;
uniform vec3 sun_way;    // to the sun, in the air
uniform vec3 sun_light;
uniform vec3 deep_light; // the colour of the water that the mirror shows
uniform float flow;
varying vec3 place;

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float still = smoothstep(150.0, 60.0, length(VERTEX.xz));
	place.y = lens_level + (lens_wave(place.xz, flow) + 0.16 * sin(place.x * 0.11 + place.z * 0.07 + flow * 0.7) * 0.6) * still;
	VERTEX = place - MODEL_MATRIX[3].xyz;
}

vec2 wave(vec2 uv, float speed) {
	float frame = flow * speed;
	return mix(texture(waves, vec3(uv, mod(floor(frame), 16.0))), texture(waves, vec3(uv, mod(floor(frame) + 1.0, 16.0))), fract(frame)).rg - 0.5;
}

void fragment() {
	vec3 eye = CAMERA_POSITION_WORLD, way = normalize(place - eye);
	if (lens_deep(eye, way, -INV_VIEW_MATRIX[2].xyz, flow) < 0.0) discard;
	float depth = lens_level - textureLod(shape_map, (place.xz - world.xy) / world.zw, 0.0).r;
	if (depth < -0.05) discard;
	float far = distance(place, eye);
	vec2 lean = wave(place.xz / 31.0, 2.0) * 0.85 + wave(vec2(-place.z, place.x) / 9.0, 2.6) * 0.75 * smoothstep(90.0, 10.0, far) + wave(place.xz / 3.1 + 0.4, 3.1) * 0.35 * smoothstep(22.0, 3.0, far);
	vec3 up = normalize(vec3(lean.x, 1.0, lean.y));
	float along = dot(way, up), bent = 1.33 * sqrt(max(0.0, 1.0 - along * along)); // the sine of the way on, in the air
	float open = smoothstep(1.015, 0.93, bent) * (1.0 - pow(clamp(bent, 0.0, 1.0), 9.0) * 0.75);
	vec3 out_ = normalize(way * 1.33 + up * (sqrt(max(0.0, 1.0 - min(bent, 1.0) * min(bent, 1.0))) - 1.33 * along));
	vec3 sky = mix(sky_far, sky_top, sqrt(clamp(out_.y, 0.0, 1.0))) * 1.25;
	float sun = max(dot(out_, sun_way), 0.0);
	sky += sun_light * (0.45 * pow(sun, 12.0) + 1.3 * pow(sun, 90.0) + 7.0 * pow(sun, 900.0));
	// The mirror: the deep, a little lighter where a wave turns towards the light, and the ground where it is shallow.
	vec3 mirror = deep_light * (0.75 + 0.9 * smoothstep(-0.25, 0.35, lean.x + lean.y) + 0.5 * smoothstep(7.0, 1.0, depth));
	vec3 colour = mix(mirror, sky, open);
	// Foam from below is a cloud of bubbles: it takes the sky away and shines a little itself.
	vec2 on_map = clamp(place.xz, vec2(0.0), map_size - 0.01);
	float bubbles = texture(foam_map, place.xz / 6.5 + 0.02 * vec2(sin(flow * 0.5), cos(flow * 0.4))).r;
	float foam = smoothstep(0.10, 0.70, trail_at(on_map).g * (0.35 + 1.2 * bubbles)) + 0.5 * smoothstep(0.9, 0.2, depth) * smoothstep(0.35, 0.8, bubbles);
	colour = mix(colour, (sky_far * 0.42 + sun_light * 0.10) * (0.6 + 0.6 * bubbles), clamp(foam, 0.0, 0.85));
	ALBEDO = min(colour, vec3(8.0));
}
