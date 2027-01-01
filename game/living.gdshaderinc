// Where living units stand that the player sees: Clearings.cs paints them into one small picture of the ground in view. Smoke in front of one is thin, so
// that one sees who shoots at whom. Where something died nobody lives, and there it stays thick.
global uniform vec4 living_area; // the corner of the picture on the ground in m, 1 / its size, and 1 while there is one
global uniform sampler2D living_map : filter_linear, repeat_disable;

// How much a living unit is behind a place in the air, 0 to 1. Bottom: how high the ground lies there.
float living_at(vec3 eye, vec3 place, float bottom) {
	vec3 ray = place - eye;
	float far = ray.y < -0.5 ? max(1.0, (bottom + 1.0 - eye.y) / ray.y) : 1.0;
	return textureLod(living_map, (eye.xz + ray.xz * far - living_area.xy) * living_area.z, 0.0).r;
}

// The same, but it comes and goes slowly: for what stands in front of somebody, and may not flicker when he moves.
float living_slow_at(vec3 eye, vec3 place, float bottom) {
	vec3 ray = place - eye;
	float far = ray.y < -0.5 ? max(1.0, (bottom + 1.0 - eye.y) / ray.y) : 1.0;
	return textureLod(living_map, (eye.xz + ray.xz * far - living_area.xy) * living_area.z, 0.0).g;
}

// What is left of smoke at one corner of a puff. Asked half way to the corner, and in the middle: what lies between comes by itself.
float clear_of(vec3 eye, vec3 middle, vec3 corner, float bottom) {
	if (living_area.w < 0.5) return 1.0;
	return 1.0 - 0.74 * max(living_at(eye, mix(middle, corner, 0.5), bottom), 0.7 * living_at(eye, middle, bottom));
}
