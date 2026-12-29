// What stands at the water lies in it: ships, giants, forts, trees. Only the sea of the highest step has this, see Terrain.Mirror.cs. From above the look that
// the water throws back goes up and away from the camera, so what it meets shows the side that is on the screen already: it is taken from there.
uniform sampler2D mirror_seen : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform sampler2D mirror_far : hint_depth_texture, filter_nearest, repeat_disable;
const int MIRROR_STEPS = 12, MIRROR_CLOSER = 3;
const float MIRROR_REACH = 34.0; // m along the look

// How far a place lies behind what is on the screen there, in m, and in xy where that is.
vec3 mirror_behind(vec3 at, mat4 eye, mat4 uneye) {
	vec4 shown = eye * vec4(at, 1.0);
	vec2 flat_ = shown.xy / shown.w, where = flat_ * 0.5 + 0.5;
	vec4 there = uneye * vec4(flat_, textureLod(mirror_far, where, 0.0).r, 1.0);
	return vec3(where, there.z / there.w - at.z);
}

// Colour of what lies in the water at this point, and how much there is of it. from: the point as the camera has it. back: the look that is thrown back.
vec4 mirrored(vec3 from, vec3 back, mat4 eye, mat4 uneye) {
	float before = 0.3;
	for (int n = 1; n <= MIRROR_STEPS; n++) {
		float part = float(n) / float(MIRROR_STEPS), far = 0.3 + MIRROR_REACH * part * (0.35 + 0.65 * part); // close together near the water
		vec3 seen = mirror_behind(from + back * far, eye, uneye);
		if (seen.x < 0.0 || seen.x > 1.0 || seen.y < 0.0 || seen.y > 1.0) return vec4(0.0);
		if (seen.z > 0.0 && seen.z < 2.5 + 1.5 * (far - before)) {
			float near = before;
			for (int m = 0; m < MIRROR_CLOSER; m++) {
				float half_ = 0.5 * (near + far);
				vec3 closer = mirror_behind(from + back * half_, eye, uneye);
				if (closer.z > 0.0) { far = half_; seen = closer; } else near = half_;
			}
			float rim = smoothstep(0.0, 0.05, min(min(seen.x, seen.y), min(1.0 - seen.x, 1.0 - seen.y)));
			return vec4(min(textureLod(mirror_seen, seen.xy, 1.0).rgb, vec3(4.0)), rim * smoothstep(1.0, 0.25, part));
		}
		before = far;
	}
	return vec4(0.0);
}
