// What a building is made of, seen from near: docs/building-skins.md. The grain of paint, steel, cloth, wood and gold and the signs are those of the machines
// (unit_skin.gdshaderinc). Walls, roofs and yards have a picture of their own: tools/blender/walls.py.
uniform sampler2D walls_map : filter_linear_mipmap_anisotropic, repeat_enable; // 4 x 2 squares. How it slopes, how much of its second colour is there, light and dark

// UV2.y goes on from 7: 8 concrete between boards, 9 brick (tiles on what looks up), 10 smooth cast walls, 11 corrugated iron (felt on what looks up), 12 rough stone (slabs on what looks up)
const float WALLS_WIDE = 4.8; // m
const vec3 SECOND[10] = { // what lies between, or below. The first five on walls, the others on what looks up. In linear light
	vec3(0.150, 0.062, 0.022), vec3(0.175, 0.160, 0.135), vec3(0.130, 0.120, 0.105), vec3(0.165, 0.062, 0.020), vec3(0.120, 0.110, 0.080),
	vec3(0.150, 0.062, 0.022), vec3(0.070, 0.082, 0.026), vec3(0.130, 0.120, 0.105), vec3(0.075, 0.070, 0.045), vec3(0.052, 0.070, 0.022)
};

// The point in the picture, and which way that is on the model. A wall may look into eight directions without being drawn out.
vec4 wall_skin(vec3 at, vec3 way, int made, out vec3 across, out vec3 along, out bool up) {
	up = abs(way.y) > 0.62;
	float turn = floor(atan(way.x, way.z) / 0.7853982 + 0.5) * 0.7853982;
	across = up ? vec3(1.0, 0.0, 0.0) : vec3(cos(turn), 0.0, -sin(turn));
	along = up ? vec3(0.0, 0.0, -1.0) : vec3(0.0, 1.0, 0.0);
	vec2 spot = vec2(dot(at, across), -dot(at, along)) / WALLS_WIDE + (up ? 0.0 : turn * 0.37);
	vec2 cell = made == 9 ? (up ? vec2(3.0, 0.0) : vec2(1.0, 0.0)) : made == 10 ? vec2(2.0, 0.0) : made == 11 ? (up ? vec2(2.0, 1.0) : vec2(3.0, 1.0)) : made == 12 ? (up ? vec2(1.0, 1.0) : vec2(0.0, 1.0)) : vec2(0.0);
	float level = clamp(log2(max(length(dFdx(spot)), length(dFdy(spot))) * 1024.0) - 0.4, 0.0, 6.0), air = exp2(level) * 0.0006;
	return textureLod(walls_map, (clamp(fract(spot), air, 1.0 - air) + cell) * vec2(0.25, 0.5), level);
}
