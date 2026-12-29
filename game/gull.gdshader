shader_type spatial;
render_mode cull_disabled, specular_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"

// A gull of a few triangles. UV2.x: 0 the body, 1 at the first joint of a wing, 2 at its tip. INSTANCE_CUSTOM: how hard it beats, where it is in the beat, 1: it stands with its wings folded.
varying vec3 skin;

void vertex() {
	float wing = UV2.x, side = sign(VERTEX.x), beat = sin(INSTANCE_CUSTOM.y), late = sin(INSTANCE_CUSTOM.y - 0.9), hard = INSTANCE_CUSTOM.x, folded = INSTANCE_CUSTOM.z;
	skin = COLOR.rgb;
	if (wing > 0.5) {
		VERTEX.y += wing > 1.5 ? 0.10 * beat * hard * 3.2 + late * hard * 0.38 + 0.02 : 0.32 * beat * hard + 0.10;
		vec3 shut = vec3(side * 0.13, 0.10, wing > 1.5 ? -0.55 : 0.02 + VERTEX.z * 0.5);
		VERTEX = mix(VERTEX, shut, folded);
	}
	if (fog_of(MODEL_MATRIX[3].xyz).y < 0.5) VERTEX = vec3(0.0);
}

void fragment() {
	// One that is far away is thinner than a point, and what lies between its corners may come out as a huge number: the glow makes a white disc of that.
	vec3 paint = clamp(skin, 0.0, 1.0);
	ALBEDO = paint;
	ROUGHNESS = 0.9;
	EMISSION = paint * 0.10 * (1.0 - 0.9 * night.x);
}
