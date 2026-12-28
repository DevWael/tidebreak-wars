shader_type spatial;
// The moon over a photo at night, with its light in the haze around it. It goes along with the camera and is a little larger than the real one, as in every film.
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
uniform float bright = 1.0;
uniform vec3 way = vec3(0.0, 1.0, 0.0);
varying vec2 at;

void vertex() {
	vec3 side = normalize(cross(vec3(0.0, 1.0, 0.0), way)), up = cross(way, side);
	at = VERTEX.xy;
	POSITION = PROJECTION_MATRIX * (VIEW_MATRIX * vec4(CAMERA_POSITION_WORLD + 1400.0 * normalize(way + (side * VERTEX.x + up * VERTEX.y) * 0.022), 1.0));
}

float luck(vec2 p) { return fract(sin(dot(p, vec2(41.3, 289.1))) * 9371.7); }
float cloud(vec2 p) {
	vec2 a = floor(p), b = fract(p);
	b *= b * (3.0 - 2.0 * b);
	return mix(mix(luck(a), luck(a + vec2(1.0, 0.0)), b.x), mix(luck(a + vec2(0.0, 1.0)), luck(a + 1.0), b.x), b.y);
}

void fragment() {
	float far = length(at), thin = fwidth(far);
	float disc = smoothstep(1.0 + thin, 1.0 - thin, far);
	float seas = smoothstep(0.42, 0.68, 0.6 * cloud(at * 2.1 + 3.7) + 0.4 * cloud(at * 5.0 + 9.0)), dust = cloud(at * 13.0);
	vec3 stone = vec3(1.0, 0.97, 0.88) * (1.12 - 0.34 * seas - 0.10 * dust) * (1.0 - 0.18 * far * far);
	float haze = exp(-0.75 * max(far - 1.0, 0.0)) * 0.24 + 0.10 * pow(max(0.0, 1.0 - far / 9.0), 2.0);
	ALBEDO = (stone * disc + vec3(0.55, 0.68, 0.95) * haze * (1.0 - disc) * smoothstep(9.0, 6.0, far)) * bright;
	ALPHA = disc * bright;
}
