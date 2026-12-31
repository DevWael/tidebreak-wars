// What a building is made of, seen from near: docs/building-skins.md. One picture for all of it, tools/blender/walls.py, so a point needs one look.
uniform sampler2D walls_map : filter_linear_mipmap_anisotropic, repeat_enable; // 4 x 3 squares. How it slopes, how much of its second colour is there, light and dark
uniform sampler2D signs_map : source_color, filter_linear_mipmap_anisotropic, repeat_disable; // the signs of the machines: unit_skin.gdshaderinc tells what lies where

// UV2.y tells what a face is made of, in steps of 1/32, plus 0.5 on the paint of the side: 1 to 7 and 13 to 15 as for machines, 8 concrete between boards, 9 brick (tiles on what looks up), 10 smooth cast walls, 11 corrugated iron (felt on what looks up), 12 rough stone (slabs on what looks up)
int made_of(float told) { return int((told > 0.49 ? told - 0.5 : told) * 32.0 + 0.5); }

const float WALLS_WIDE = 4.8; // m
const vec3 SECOND[10] = { // what lies between, or below. The first five on walls, the others on what looks up. In linear light
	vec3(0.150, 0.062, 0.022), vec3(0.400, 0.365, 0.300), vec3(0.130, 0.120, 0.105), vec3(0.165, 0.062, 0.020), vec3(0.120, 0.110, 0.080),
	vec3(0.150, 0.062, 0.022), vec3(0.070, 0.082, 0.026), vec3(0.130, 0.120, 0.105), vec3(0.075, 0.070, 0.045), vec3(0.052, 0.070, 0.022)
};

// How they shine: how rough what is painted is, how rough what lies between, and how much of it is metal. In the same order.
const vec3 SHINE[10] = {
	vec3(0.92, 0.97, 0.0), vec3(0.98, 0.88, 0.0), vec3(0.58, 0.90, 0.0), vec3(0.40, 0.95, 0.55), vec3(0.86, 0.97, 0.0),
	vec3(0.88, 0.97, 0.0), vec3(0.36, 0.95, 0.0), vec3(0.62, 0.90, 0.0), vec3(0.98, 0.98, 0.0), vec3(0.60, 0.97, 0.0)
};

// The point in the picture, and which way that is on the model. A wall may look into eight directions without being drawn out.
vec4 wall_skin(vec3 at, vec3 way, int made, out vec3 across, out vec3 along, out bool up) {
	up = abs(way.y) > 0.62;
	float turn = floor(atan(way.x, way.z) / 0.7853982 + 0.5) * 0.7853982;
	across = up ? vec3(1.0, 0.0, 0.0) : vec3(cos(turn), 0.0, -sin(turn));
	along = up ? vec3(0.0, 0.0, -1.0) : vec3(0.0, 1.0, 0.0);
	vec2 spot = vec2(dot(at, across), -dot(at, along)) / WALLS_WIDE;
	if (made == 4 && !up) spot = spot.yx; // planks lie along
	vec2 cell = made < 8 ? vec2(made == 2 || made > 4 ? 1.0 : made == 3 ? 2.0 : made == 4 ? 3.0 : 0.0, 2.0) : made == 9 ? (up ? vec2(3.0, 0.0) : vec2(1.0, 0.0)) : made == 10 ? vec2(2.0, 0.0) : made == 11 ? (up ? vec2(2.0, 1.0) : vec2(3.0, 1.0)) : made == 12 ? (up ? vec2(1.0, 1.0) : vec2(0.0, 1.0)) : vec2(0.0);
	// Each direction gets the blur it needs. With one blur for both, a wall seen from the side lost its thin courses first, and stripes were left of the bricks.
	vec3 px = dFdx(at), py = dFdy(at);
	vec2 gx = vec2(dot(px, across), -dot(px, along)) / WALLS_WIDE, gy = vec2(dot(py, across), -dot(py, along)) / WALLS_WIDE;
	if (made == 4 && !up) { gx = gx.yx; gy = gy.yx; }
	gx *= 0.65; gy *= 0.65; // a little sharper than exact, so that mortar can be seen from 25 m
	float air = clamp(0.5 * max(length(gx), length(gy)), 0.0008, 0.06);
	return textureGrad(walls_map, (clamp(fract(spot), air, 1.0 - air) + cell) * vec2(0.25, 1.0 / 3.0), gx * vec2(0.25, 1.0 / 3.0), gy * vec2(0.25, 1.0 / 3.0));
}

// The slope of the picture on the wall as it stands in front of the camera: from how the place on the model and the place in view change from point to point.
vec3 bumped(vec3 normal, vec3 at, vec3 seen_at, vec3 slope) {
	vec3 px = dFdx(seen_at), py = dFdy(seen_at);
	float hx = dot(slope, dFdx(at)), hy = dot(slope, dFdy(at));
	vec3 rx = cross(py, normal), ry = cross(normal, px);
	float all = dot(px, rx);
	return normalize(abs(all) * normal - sign(all) * (hx * rx + hy * ry));
}
