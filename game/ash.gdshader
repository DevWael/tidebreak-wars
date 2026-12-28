shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

// The tower of ash of a volcano, and the steam where lava meets the sea: heavy clouds with a hard edge that roll as they rise. Each
// puff is a ball with lumps on it. The sun lights it from one side, the fire from below. INSTANCE_CUSTOM: seed, turn, fire on its
// underside, how solid it is.
#include "res://night.gdshaderinc"
uniform sampler2D lumps_map : filter_linear_mipmap, repeat_enable; // round lumps, fine noise
varying flat vec4 puff;
varying flat vec4 paint;
varying flat vec2 light_way;
varying flat vec2 down_way;

void vertex() {
	puff = INSTANCE_CUSTOM;
	paint = COLOR;
	if (night.x + night.y > 0.0) paint.rgb = dusked(paint.rgb) + lamps(MODEL_MATRIX[3].xz) * 0.03;
	vec3 middle = (VIEW_MATRIX * MODEL_MATRIX[3]).xyz;
	float size = length(MODEL_MATRIX[0].xyz), s = sin(puff.y), c = cos(puff.y);
	middle.xy += vec2(c * VERTEX.x - s * VERTEX.y, s * VERTEX.x + c * VERTEX.y) * size;
	middle.z += size * 0.4;
	vec2 sun = (VIEW_MATRIX * vec4(0.45, 0.74, 0.50, 0.0)).xy, down = (VIEW_MATRIX * vec4(0.0, -1.0, 0.0, 0.0)).xy;
	light_way = vec2(c * sun.x + s * sun.y, c * sun.y - s * sun.x);
	down_way = vec2(c * down.x + s * down.y, c * down.y - s * down.x);
	POSITION = PROJECTION_MATRIX * vec4(middle, 1.0);
}

void fragment() {
	vec2 p = vec2(UV.x, 1.0 - UV.y) * 2.0 - 1.0, at = p * 0.17 + vec2(puff.x * 3.7, puff.x * 7.3);
	vec2 big = texture(lumps_map, at).rg, small = texture(lumps_map, at * 2.7 + 0.3).rg;
	float lump = 0.68 * big.r + 0.32 * small.r, far = length(p), body = 1.0 - far + 0.95 * (lump - 0.52);
	float cover = smoothstep(mix(0.02, 0.26, puff.w), mix(0.75, 0.38, puff.w), body) * paint.a;
	if (cover < 0.004) discard;
	// A step to the side tells how a lump leans.
	const float e = 0.022;
	vec2 lean = vec2(texture(lumps_map, at + vec2(e, 0.0)).r - big.r, texture(lumps_map, at + vec2(0.0, e)).r - big.r) * 0.68
		+ vec2(texture(lumps_map, at * 2.7 + 0.3 + vec2(e * 1.6, 0.0)).r - small.r, texture(lumps_map, at * 2.7 + 0.3 + vec2(0.0, e * 1.6)).r - small.r) * 0.40;
	vec3 n = normalize(vec3(p * 0.85 - lean * 8.5, sqrt(max(0.0, 1.0 - min(far * far, 1.0))) + 0.25));
	float lit = 0.24 + 1.05 * max(0.0, dot(n.xy, light_way) * 1.05 + n.z * 0.30), deep = smoothstep(0.25, 0.70, lump);
	vec3 colour = paint.rgb * lit * mix(0.22, 1.25, deep);
	float under = clamp(0.35 + 0.9 * dot(n.xy, down_way) + 0.5 * (1.0 - deep), 0.0, 1.4);
	colour += vec3(1.55, 0.30, 0.035) * puff.z * under * under;
	ALBEDO = colour * cover;
	ALPHA = cover;
}
