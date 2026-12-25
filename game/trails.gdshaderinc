// What units leave behind: tracks in red, foam in green. Trails.cs paints it, in squares of 160 m with a border of one point.
uniform sampler2DArray trails : filter_linear, repeat_disable;
uniform float trails_across; // squares from west to east

// Only for places on the map.
vec2 trail_at(vec2 at) {
	vec2 square = floor(at / 160.0);
	return textureLod(trails, vec3(((at - square * 160.0) * 2.0 + 1.0) / 322.0, square.y * trails_across + square.x), 0.0).rg;
}
