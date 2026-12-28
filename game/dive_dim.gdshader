shader_type spatial;
render_mode unshaded, blend_mul, depth_test_disabled, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
#include "res://dive.gdshaderinc"

// Light that the waves gather dances over everything: worked out, not looked up.
float caustic(vec2 at, float time) {
	vec2 p = mod(at * 0.62, 6.2832) - 250.0, i = p;
	float c = 1.0;
	for (int n = 0; n < 4; n++) {
		float t = time * (1.0 - 3.5 / float(n + 1));
		i = p + vec2(cos(t - i.x) + sin(t + i.y), sin(t - i.y) + cos(t + i.x));
		c += 1.0 / length(vec2(p.x / (sin(i.x + t) / 0.0055), p.y / (cos(i.y + t) / 0.0055)));
	}
	c = 1.17 - pow(c / 4.0, 1.4);
	return pow(abs(c), 7.0);
}

void fragment() {
	vec3 eye = CAMERA_POSITION_WORLD, ahead = -INV_VIEW_MATRIX[2].xyz;
	vec4 seen = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, textureLod(depth_texture, SCREEN_UV, 0.0).r, 1.0);
	vec3 there = (INV_VIEW_MATRIX * vec4(seen.xyz / max(seen.w, 1e-6), 1.0)).xyz, way = normalize(there - eye);
	float far = min(distance(there, eye), 400.0), deep = lens_deep(eye, way, ahead, flow);
	if (deep < -0.012) discard;
	float below = lens_level - there.y;
	vec3 left = exp(-takes * (far + max(below, 0.0) * 0.4));
	left *= smoothstep(160.0, 80.0, far);
	if (below > 0.0 && far < 90.0 && sun_light.g > 0.01) {
		vec3 lean = normalize(cross(dFdx(there), dFdy(there)));
		lean *= sign(dot(lean, eye - there));
		left *= 1.0 + 1.3 * smoothstep(0.15, -0.8, lean.y) * smoothstep(0.45, 0.9, below); // the bright sand below lights what hangs over it
		vec2 at = there.xz + sun_way.xz / max(sun_way.y, 0.3) * below;
		float dance = caustic(at, flow * 0.55 + 20.0), up = smoothstep(-0.05, 0.75, dot(lean, sun_way));
		left *= 1.0 + (2.3 * dance - 0.20) * up * min(1.0, sun_light.g) * exp(-0.09 * below) * smoothstep(0.45, 0.9, below) * smoothstep(90.0, 20.0, far);
	}
	// What nobody has seen yet lies in black water.
	left *= smoothstep(0.15, 0.75, fog_of(there).x);
	ALBEDO = mix(left, vec3(0.42, 0.62, 0.66), smoothstep(0.012, 0.0, abs(deep))); // the line of the water on the lens
}
