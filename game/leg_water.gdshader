shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"

// The sea around one leg of the walking island. The leg is as thick as a tower: the water piles up before it, runs off to both sides and leaves two long arms and
// white water behind it. Where a foot comes down, a wave runs away from it. A flat piece, z to the front; see LegWater.cs.
uniform sampler2D foam_map : filter_linear_mipmap, repeat_enable;
uniform float go = 0.0;         // how hard the water runs against it, 0 to 1
uniform float thick = 5.0;      // half of the leg at the water, in m
uniform float landed = 99.0;    // seconds since its foot came down
uniform float luck = 0.0;
varying vec2 at;
varying float high;
varying vec2 on_map;
varying flat float sight;

float hump(float x, float wide) { x /= wide; return exp(-x * x); }
// How far a point is outside of the two arms.
float beside(vec2 p) { return abs(p.x) - thick * 0.95 - 0.34 * max(-p.y, 0.0); }
float ring_of(vec2 p) { return length(p) - thick - 17.0 * landed; }

float high_at(vec2 p) {
	float r = length(p), ahead = p.y / max(r, 0.1), behind = max(-p.y, 0.0);
	float pile = (0.86 + 0.14 * sin(TIME * 2.1 + luck)) * hump(max(r - thick - 0.8, 0.0), 5.2) * smoothstep(-0.45, 0.75, ahead);
	float rows = 0.55 + 0.45 * sin(behind * 0.62 + TIME * 2.4 + luck);
	float arm = hump(beside(p), 2.2 + 0.075 * behind) * smoothstep(-thick * 0.6, thick, -p.y) * smoothstep(62.0, 8.0, behind) * rows;
	float wave = hump(ring_of(p), 3.6 + landed) * exp(-0.75 * landed) * smoothstep(58.0, 40.0, r);
	return go * (4.6 * pile + 1.9 * arm) + 4.4 * wave;
}

void vertex() {
	at = VERTEX.xz;
	high = high_at(at);
	NORMAL = normalize(vec3(high - high_at(at + vec2(0.7, 0.0)), 0.7, high - high_at(at + vec2(0.0, 0.7))));
	VERTEX.y += high;
	on_map = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
	sight = fog_of(MODEL_MATRIX[3].xyz).y;
}

void fragment() {
	float r = length(at), behind = max(-at.y, 0.0), out_by = beside(at);
	vec2 along = vec2(at.x / 7.0, at.y / 21.0 + TIME * 0.22 * go);
	float lace = texture(foam_map, on_map / 13.0).r, fine = texture(foam_map, on_map.yx / 5.1 + TIME * 0.03).r, run = texture(foam_map, along + luck).r;
	float bubbles = 0.5 * lace + 0.5 * fine;
	// White: a thick collar, the top of the pile, the arms, and the torn water between them.
	float collar = smoothstep(3.6, 0.2, r - thick) * (0.45 + 0.55 * go);
	float top = smoothstep(1.6, 4.2, high);
	float arms = hump(out_by, 2.2 + 0.085 * behind) * smoothstep(-thick * 0.6, 2.5, -at.y) * smoothstep(66.0, 12.0, behind) * go;
	float torn = smoothstep(1.0, -3.0, out_by) * smoothstep(-1.0, 3.0, -at.y) * smoothstep(58.0, 3.0, behind) * go;
	float wave = hump(ring_of(at) + 2.0, 5.0 + 2.0 * landed) * exp(-0.5 * landed) + smoothstep(4.0, -8.0, ring_of(at)) * exp(-0.38 * landed) * 0.85;
	float near = clamp(max(max(collar, top), max(arms * 0.95, wave * smoothstep(60.0, 42.0, r))), 0.0, 1.0);
	float foam = smoothstep(1.0 - near, 1.45 - near, 0.2 + 0.8 * bubbles) * smoothstep(0.0, 0.2, near);
	foam = max(foam, smoothstep(0.95 - 0.62 * torn, 1.30 - 0.62 * torn, 0.65 * run + 0.45 * fine) * smoothstep(0.0, 0.15, torn));
	vec3 water = mix(vec3(0.010, 0.060, 0.078), vec3(0.030, 0.175, 0.185), clamp(high / 3.6, 0.0, 1.0));
	ALBEDO = dusked(mix(water, vec3(0.82, 0.88, 0.89), foam));
	ALPHA = max(0.88 * smoothstep(0.12, 0.9, high), 0.94 * foam) * smoothstep(0.35, 0.8, sight);
	ROUGHNESS = mix(0.16, 0.85, foam);
	SPECULAR = 0.45;
	if (night.x > 0.0) EMISSION = ALBEDO * lamps(on_map) * 0.5 + foam * vec3(0.02, 0.05, 0.06) * night.x;
}
