// What a machine is made of, seen from near, and the signs that its crew painted: docs/vehicle-skins.md. Two pictures for all of them, tools/blender/skins.py.
uniform sampler2D skin_map : filter_linear_mipmap_anisotropic, repeat_enable;  // four squares: paint, bare metal, cloth, wood. How it slopes, where it wears off, light and dark
uniform sampler2D signs_map : source_color, filter_linear_mipmap_anisotropic, repeat_disable;

// UV2.y tells what a face is made of, in steps of 1/32, plus 0.5 on the paint of the side: 1 paint, 2 metal, 3 cloth, 4 wood, 5 rubber, 6 gold, 7 glass,
// 13 a sign, 14 one that each machine picks out of eight, 15 the habit of its country. 0 and 16: a model from before, which is guessed. tools/blender/kit.py
int made_of(float told) { return int((told > 0.49 ? told - 0.5 : told) * 32.0 + 0.5); }

const float SKIN_WIDE = 2.4; // m

// A place in the picture, and which way that is on the model. It is laid on from the side that faces it.
vec4 skin_of(vec3 at, vec3 way, int kind_of, float luck, out vec3 across, out vec3 along) {
	vec3 to = abs(way);
	across = to.x > max(to.y, to.z) ? vec3(0.0, 0.0, 1.0) : vec3(1.0, 0.0, 0.0);
	along = to.y > max(to.x, to.z) ? vec3(0.0, 0.0, 1.0) : vec3(0.0, 1.0, 0.0);
	vec2 spot = vec2(dot(at, across), dot(at, along)) / SKIN_WIDE + vec2(luck, luck * 3.7) + (to.x > max(to.y, to.z) ? 0.37 : 0.0);
	if (kind_of == 4 && to.y <= max(to.x, to.z)) spot = spot.yx; // planks lie along
	vec2 fine_x = dFdx(spot) * 0.5, fine_y = dFdy(spot) * 0.5;
	// Half a point of air at the edge of each square, or it would show a line of its neighbour.
	vec2 here = clamp(fract(spot), 0.004, 0.996) * 0.5 + (kind_of == 2 || kind_of == 5 || kind_of == 6 ? vec2(0.5, 0.0) : kind_of == 3 ? vec2(0.0, 0.5) : kind_of == 4 ? vec2(0.5) : vec2(0.0));
	float level = clamp(log2(max(length(fine_x), length(fine_y)) * 2048.0) - 0.4, 0.0, 7.0);
	return textureLod(skin_map, here, level);
}

// The slope of the picture on the skin as it stands in front of the camera: from how the place on the model and the place in view change from point to point.
vec3 bumped(vec3 normal, vec3 at, vec3 seen_at, vec3 slope) {
	vec3 px = dFdx(seen_at), py = dFdy(seen_at);
	float hx = dot(slope, dFdx(at)), hy = dot(slope, dFdy(at));
	vec3 rx = cross(py, normal), ry = cross(normal, px);
	float all = dot(px, rx);
	return normalize(abs(all) * normal - sign(all) * (hx * rx + hy * ry));
}

// Behind lit glass there is a room: how bright it is where one looks in. The look goes on behind the pane, as long as the room is deep, to a wall with
// cupboards and pipes, so that all of it shifts when the camera moves. Only from how the place on the model and that in view change from point to point.
float room_behind(vec3 at, vec3 way, vec3 seen_at, vec3 normal) {
	vec3 px = dFdx(seen_at), py = dFdy(seen_at), look = normalize(seen_at);
	float inwards = -dot(look, normal);
	vec3 aside = look + inwards * normal;
	float a = dot(px, px), b = dot(px, py), c = dot(py, py), p = dot(aside, px), q = dot(aside, py), all = max(a * c - b * b, 1e-12);
	vec3 there = (dFdx(at) * (p * c - q * b) + dFdy(at) * (q * a - p * b)) / all / max(inwards, 0.25); // how far the look has moved aside when it is 1 m behind the pane
	vec3 wall = at + there * 0.75, middle_ = at + there * 0.34;
	float across = abs(way.x) > abs(way.z) ? wall.z : wall.x, post_ = abs(way.x) > abs(way.z) ? middle_.z : middle_.x;
	float cell = floor(across / 0.42), luck = fract(sin(cell * 12.99) * 437.5), edge = abs(fract(across / 0.42) - 0.5) * 2.0;
	float light = mix(0.20, 0.80, luck * luck) * mix(1.0, 0.45, smoothstep(0.80, 0.92, edge)); // cupboards, with gaps between them
	light *= 1.0 - 0.5 * smoothstep(0.32, 0.38, fract(wall.y / 0.31 + luck)) * step(luck, 0.6); // shelves
	light *= 1.0 - 0.65 * smoothstep(0.93, 0.97, abs(fract(post_ / 0.66 + 0.2) - 0.5) * 2.0); // posts half way in
	return light * 0.6; // or it is brighter than the screen can show, and flat
}
