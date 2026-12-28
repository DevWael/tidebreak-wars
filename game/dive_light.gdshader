shader_type spatial;
render_mode unshaded, blend_add, depth_test_disabled, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
#include "res://dive.gdshaderinc"
uniform vec3 deep_light;   // what the water shines when one looks down into it, and up to the surface
uniform vec3 high_light;
uniform float thick = 0.04; // how soon it hides what is behind it

void fragment() {
	vec3 eye = CAMERA_POSITION_WORLD, ahead = -INV_VIEW_MATRIX[2].xyz;
	vec4 seen = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, textureLod(depth_texture, SCREEN_UV, 0.0).r, 1.0);
	vec3 there = (INV_VIEW_MATRIX * vec4(seen.xyz / max(seen.w, 1e-6), 1.0)).xyz, way = normalize(there - eye);
	float far = min(distance(there, eye), 400.0), deep = lens_deep(eye, way, ahead, flow);
	if (deep < 0.0) discard;
	float hides = max(1.0 - exp(-thick * far), smoothstep(80.0, 160.0, far)), toward = max(dot(way, sun_way), 0.0);
	vec3 shines = mix(deep_light, high_light, smoothstep(-0.55, 0.85, way.y + 0.25 * exp(-max(lens_level - eye.y, 0.0) * 0.25)));
	shines += sun_light * high_light * (0.55 * pow(toward, 5.0) + 0.9 * pow(toward, 28.0));
	// Shafts of light: some places between here and there, and for each how much light its piece of the surface lets in.
	float shafts = 0.0;
	if (sun_light.g > 0.01) {
		float reach = min(far, 44.0), grain = fract(sin(dot(FRAGCOORD.xy, vec2(12.9898, 78.233))) * 43758.5453);
		for (int n = 0; n < 14; n++) {
			float at = reach * (float(n) + 0.25 + 0.5 * grain) / 14.0;
			vec3 here = eye + way * at;
			float below = lens_level - here.y;
			vec2 from = here.xz + sun_way.xz / max(sun_way.y, 0.3) * below;
			float lets = textureLod(paper_map, from / 17.0 + vec2(flow * 0.0065, -flow * 0.004), 0.0).r;
			shafts += 0.5714 * smoothstep(0.52, 0.66, lets) * exp(-0.13 * max(below, 0.0) - 0.035 * at) * step(0.0, below);
		}
		shafts *= reach / 44.0 * 0.62 * (0.40 + 1.6 * pow(toward, 3.0));
	}
	vec3 colour = shines * hides + sun_light * high_light * shafts;
	colour *= mix(0.25, 1.0, smoothstep(0.15, 0.75, fog_of(eye + way * min(far, 30.0)).x));
	ALBEDO = colour * smoothstep(0.0, 0.02, deep);
	ALPHA = 1.0;
}
