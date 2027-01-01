shader_type spatial;
render_mode skip_vertex_transform;
#include "res://fog.gdshaderinc"
#include "res://night.gdshaderinc"

// Small pieces that fly: bricks, splinters, glass, clods. Their whole way is known when they are thrown, so nobody moves them.
// The first axis of an instance is how fast it is thrown, the second one its size on each side, the third one when it was
// thrown, how long it flies and how long it stays. INSTANCE_CUSTOM: seed, how high it lands, how hot it is, how much it shines plus twice the number of its form.
// UV.x: the form that a corner belongs to. The others are not drawn: see Plumes.Form.
uniform float chip_clock;
varying flat vec3 paint;
varying flat float hot;
varying flat float shines;
varying flat float sight;
varying vec3 stuff; // where a point is on its piece, in m, with another start for each piece
varying flat float large; // the longest side of the piece, in m

float speck(vec3 p) { p = fract(p * vec3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return fract((p.x + p.y) * p.z); }
float rough(vec3 p) {
	vec3 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(speck(i), speck(i + vec3(1, 0, 0)), f.x), mix(speck(i + vec3(0, 1, 0)), speck(i + vec3(1, 1, 0)), f.x), f.y),
		mix(mix(speck(i + vec3(0, 0, 1)), speck(i + vec3(1, 0, 1)), f.x), mix(speck(i + vec3(0, 1, 1)), speck(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}

vec3 around(vec3 v, vec3 axis, float angle) { return mix(axis * dot(axis, v), v, cos(angle)) + cross(axis, v) * sin(angle); }

void vertex() {
	vec3 way = MODEL_MATRIX[0].xyz, size = MODEL_MATRIX[1].xyz, when = MODEL_MATRIX[2].xyz, place = MODEL_MATRIX[3].xyz;
	float age = chip_clock - when.x, seed = INSTANCE_CUSTOM.x, flies = min(age, when.y), lies = max(0.0, age - when.y);
	vec3 axis = normalize(vec3(sin(seed * 91.0), cos(seed * 57.0), sin(seed * 23.0) + 0.01));
	float turn = seed * 6.28 + flies * (4.0 + 9.0 * fract(seed * 13.0));
	place += way * flies + vec3(0.0, -4.9 * flies * flies, 0.0);
	// It skips a little further, and at the end it goes into the ground.
	float skip = min(lies, 0.35);
	place.xz += way.xz * skip * (1.0 - skip / 0.7) * 0.5;
	place.y = max(place.y, INSTANCE_CUSTOM.y) + 0.35 * sin(PI * min(1.0, lies / 0.35)) * step(0.001, lies) - max(0.0, lies - when.z) * 0.25;
	turn += skip * 8.0 * (1.0 - skip / 0.7);
	sight = fog_on < 0.5 ? 1.0 : textureLod(fog_map, place.xz / fog_size, 0.0).g;
	float there = step(0.0, age) * step(lies, when.z + 3.0) * step(0.1, sight);
	paint = COLOR.rgb;
	stuff = VERTEX * size + seed * 37.0;
	large = max(size.x, max(size.y, size.z));
	hot = INSTANCE_CUSTOM.z * exp(-age * 0.7);
	float form = floor(INSTANCE_CUSTOM.w * 0.5 + 0.01);
	shines = INSTANCE_CUSTOM.w - 2.0 * form;
	there *= step(abs(UV.x - form), 0.5);
	NORMAL = normalize((VIEW_MATRIX * vec4(around(NORMAL, axis, turn), 0.0)).xyz);
	VERTEX = (VIEW_MATRIX * vec4(place + around(VERTEX * size, axis, turn) * there, 1.0)).xyz;
	POSITION = PROJECTION_MATRIX * vec4(VERTEX, 1.0);
}

void fragment() {
	vec3 own = paint;
	if (large > 0.45) {
		// A larger piece is broken stone or a torn plate and no plain block: stains, pits and soot.
		float broad = rough(stuff * 2.3), fine = rough(stuff * 11.0);
		own *= mix(1.0, (0.50 + 0.75 * broad) * (0.66 + 0.62 * fine), smoothstep(0.45, 0.8, large));
		own = mix(own, vec3(0.035, 0.031, 0.028), 0.75 * smoothstep(0.50, 0.74, rough(stuff * 1.3 + 9.0)) * smoothstep(0.45, 0.8, large) * (1.0 - shines));
	}
	ALBEDO = remembered(own, sight);
	ROUGHNESS = mix(0.95, 0.15, shines);
	SPECULAR = mix(0.2, 0.9, shines);
	EMISSION = vec3(2.6, 0.62, 0.08) * hot * sight + shines * vec3(0.10, 0.13, 0.15) * (1.0 - night.x);
	if (night.x > 0.0) EMISSION += own * lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz);
}
