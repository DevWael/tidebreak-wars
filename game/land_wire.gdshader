shader_type spatial;
render_mode cull_disabled, unshaded, shadows_disabled;
#include "res://fog.gdshaderinc"

// Wires between poles: see LandView.cs. A band that is never thinner than about a point of the screen; what is thinner in truth is fainter instead.
varying float faint;
varying float sight;

void vertex() {
	vec3 at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz, to_eye = CAMERA_POSITION_WORLD - at;
	// abs: the picture is drawn standing on its head, so that number is below 0, and without abs no least width works
	float far = length(to_eye), point = far * 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y), wide = max(0.022, point * 0.55);
	faint = 0.75 * min(1.0, 0.030 / wide + 0.10);
	at += normalize(cross(NORMAL, to_eye)) * UV.x * wide;
	vec2 fog = fog_of(at);
	faint *= uncovered(fog.x);
	sight = fog.y;
	VERTEX = (inverse(MODEL_MATRIX) * vec4(at, 1.0)).xyz;
}

void fragment() {
	ALBEDO = vec3(0.035, 0.034, 0.032);
	ALPHA = faint * mix(0.5, 1.0, sight);
}
