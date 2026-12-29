// What stands at the water lies in it: ships, giants, forts, trees. Only the sea of the highest step has this, see Terrain.Mirror.cs. From above the look that
// the water throws back goes up and away from the camera, so what it meets shows the side that is on the screen already: it is taken from there.
uniform sampler2D mirror_seen : hint_screen_texture, filter_linear, repeat_disable;
uniform sampler2D mirror_far : hint_depth_texture, filter_nearest, repeat_disable;
const int MIRROR_STEPS = 10;
const float MIRROR_REACH = 46.0; // m along the look

// Colour of what lies in the water at this point, and how much there is of it. from: the point as the camera has it. back: the look that is thrown back. grain: 0 to 1, another one for each point.
vec4 mirrored(vec3 from, vec3 back, float grain, mat4 eye, mat4 uneye) {
	float before = 0.0;
	for (int n = 0; n < MIRROR_STEPS; n++) {
		float part = (float(n) + 0.35 + 0.65 * grain) / float(MIRROR_STEPS), far = MIRROR_REACH * part * part; // close together near the water
		vec3 at = from + back * far;
		vec4 shown = eye * vec4(at, 1.0);
		vec2 where = shown.xy / shown.w * 0.5 + 0.5;
		if (where.x < 0.0 || where.x > 1.0 || where.y < 0.0 || where.y > 1.0) return vec4(0.0);
		vec4 there = uneye * vec4(shown.xy / shown.w, textureLod(mirror_far, where, 0.0).r, 1.0);
		float behind = there.z / there.w - at.z; // more than 0: something is before it
		if (behind > 0.05 && behind < 3.0 + 1.6 * (far - before)) {
			// Once more between the last step and this one.
			vec3 half_at = from + back * mix(before, far, 0.5);
			vec4 half_shown = eye * vec4(half_at, 1.0);
			vec2 half_where = half_shown.xy / half_shown.w * 0.5 + 0.5;
			vec4 half_there = uneye * vec4(half_shown.xy / half_shown.w, textureLod(mirror_far, half_where, 0.0).r, 1.0);
			if (half_there.z / half_there.w > half_at.z + 0.05) where = half_where;
			float rim = smoothstep(0.0, 0.04, min(min(where.x, where.y), min(1.0 - where.x, 1.0 - where.y)));
			return vec4(min(textureLod(mirror_seen, where, 0.0).rgb, vec3(6.0)), rim * (1.0 - 0.75 * part));
		}
		before = far;
	}
	return vec4(0.0);
}
