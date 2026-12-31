// The light that comes from around, worked out in Blender: tools/blender/light.py. How much of the sky a place sees, and what sunlight comes back
// from cliffs, rocks and walls. GroundLight.cs puts it together, in squares of 160 m with a border of one point, and takes it apart when a house falls.
global uniform sampler2DArray around_map : filter_linear, repeat_disable; // the root of twice the light that comes back, and the sky
global uniform vec4 around_back; // the light of the sun now, as flat ground gets it. w: squares from west to east, 0 when there is no such map
global uniform vec2 around_size; // of the map in m

const float STRONGER = 2.6; // than in truth: from above one would hardly see it

// rgb: light that comes back. a: how much of the sky is there, 1 in the open.
vec4 light_around(vec2 at) {
	if (around_back.w <= 0.0) return vec4(0.0, 0.0, 0.0, 1.0);
	at = clamp(at, vec2(0.01), around_size - 0.01);
	vec2 square = floor(at / 160.0);
	vec4 told = textureLod(around_map, vec3((at - square * 160.0 + 1.0) / 162.0, square.y * around_back.w + square.x), 0.0);
	return vec4(told.rgb * told.rgb * 0.5 * STRONGER * around_back.rgb, told.a);
}

// For a wall: what is there a step in front of it, less the higher one looks. high: m over the ground.
vec4 light_at_wall(vec3 at, vec3 facing, float high) {
	vec4 there = light_around(at.xz + facing.xz * 2.2);
	return mix(there, vec4(0.0, 0.0, 0.0, 1.0), smoothstep(0.5, 9.0, high));
}
