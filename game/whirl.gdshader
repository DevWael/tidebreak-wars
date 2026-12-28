shader_type spatial;
render_mode world_vertex_coords, unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
#include "res://night.gdshaderinc"

// A whirlwind over the sea: a hose of water and cloud that turns, sways and is open at the top. Points: x where on the circle,
// y how high, both from 0 to 1, z 0 for the core and 1 for the veil around it.
uniform sampler2D lumps_map : filter_linear_mipmap, repeat_enable;
uniform vec3 foot;
uniform vec2 lean;          // m that its top is behind or before its foot
uniform float high;         // m
uniform float grown;        // 0: nothing of it, 1: all of it
uniform float now;
varying vec3 at;            // the same three
varying float edge;

vec3 where(float round_, float up, float veil) {
	float wide = mix(3.4, 6.5, veil) + mix(25.0, 40.0, veil) * pow(up, 1.75) + 9.0 * exp(-up * 26.0) * (1.0 + veil);
	wide *= mix(0.25, 1.0, grown);
	wide *= 1.0 + 0.10 * sin(up * 17.0 - now * 3.1) + 0.06 * sin(round_ * 12.566 + up * 23.0 - now * 6.0);
	float a = round_ * 6.2831853;
	vec2 sway = lean * up * up + vec2(sin(now * 0.9 + up * 4.2), cos(now * 0.7 + up * 3.4)) * 7.0 * up * (1.0 - 0.4 * up);
	return foot + vec3(cos(a) * wide + sway.x, up * high * grown, sin(a) * wide + sway.y);
}

void vertex() {
	at = VERTEX;
	vec3 p = where(at.x, at.y, at.z), n = normalize(cross(where(at.x, at.y + 0.01, at.z) - p, where(at.x + 0.01, at.y, at.z) - p));
	VERTEX = p;
	edge = abs(dot(n, normalize(CAMERA_POSITION_WORLD - p)));
	NORMAL = n;
}

void fragment() {
	float turn = now * mix(0.75, 0.45, at.z); // the same at every height, or it would be wound up more and more
	// Long ropes of water wind up around it, and lumps of cloud lie between them.
	float big = texture(lumps_map, vec2(at.x * 1.0 - turn * 0.5 + at.y * 0.5, at.y * 1.1 - now * 0.17)).r, small = texture(lumps_map, vec2(at.x * 3.0 - turn * 1.5 + at.y, at.y * 2.6 - now * 0.35)).r;
	float ropes = 0.5 + 0.5 * sin(6.2831853 * (at.x * 5.0 + at.y * 3.4 - turn * 3.0) + 5.0 * (big - 0.5) + 2.0 * (small - 0.5));
	float fine_ropes = 0.5 + 0.5 * sin(6.2831853 * (at.x * 14.0 + at.y * 7.0 - turn * 8.0) + 9.0 * (big - 0.5) + 5.0 * (small - 0.5));
	float body = 0.24 * ropes + 0.12 * fine_ropes + 0.40 * big + 0.24 * small;
	float rim = smoothstep(0.05, 0.75, edge);
	float cover = mix(smoothstep(0.36, 0.60, body) * 0.94, smoothstep(0.50, 0.74, body) * 0.50, at.z);
	cover *= mix(0.55, 1.0, rim) * smoothstep(1.0, 0.45, at.y) * smoothstep(0.0, 0.25, grown);
	float sun = 0.5 + 0.5 * dot(normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz), normalize(vec3(-0.5, 0.4, -0.55)));
	vec3 colour = mix(vec3(0.050, 0.070, 0.080), vec3(0.66, 0.73, 0.75), clamp(-0.10 + 1.9 * smoothstep(0.36, 0.72, body) * (0.25 + 0.75 * sun) * 0.75 + 0.35 * smoothstep(0.25, 0.0, at.y), 0.0, 1.0));
	if (night.x + night.y > 0.0) colour = dusked(colour);
	ALBEDO = colour * cover;
	ALPHA = cover;
}
