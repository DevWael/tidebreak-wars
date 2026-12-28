// The line where the sea stands on the lens of a camera that is half in the water: what is drawn above it is in the air, what is below it is under water.
// The sheet of the sea, its lower side and the water itself share it, so that they meet in one line. DiveView.cs switches it on.
uniform float lens_level = -1000.0; // the height of the sea in m, or far below when no camera is near the water
const float LENS = 0.55;            // m before the eye

// Small waves of the surface, near the camera.
float lens_wave(vec2 at, float time) {
	return 0.055 * sin(at.x * 0.9 + time * 1.3) + 0.045 * sin(at.y * 1.3 - time * 1.7 + 1.0) + 0.030 * sin((at.x + at.y) * 2.1 + time * 2.3) + 0.07 * sin(at.x * 0.23 - at.y * 0.31 + time * 0.8);
}

// How far below the surface the look through a point begins, in m. way: from the eye to it. ahead: where the camera looks.
float lens_deep(vec3 eye, vec3 way, vec3 ahead, float time) {
	vec3 from = eye + way * (LENS / max(dot(way, ahead), 0.2));
	return lens_level + lens_wave(from.xz, time) - from.y;
}
