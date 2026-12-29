#[compute]
#version 450
// With HDR: what the sun lights ends at the white of the panels, and only what gives light itself, or mirrors the sun, goes on above it. See PaperWhite.cs.
layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;
layout(rgba16f, set = 0, binding = 0) uniform restrict image2D picture;
layout(push_constant, std430) uniform Given {
	float exposure; // of the battle, so that it is the same light on every map
	float limit;    // where paint and sand end
	float shines;   // no paint gets so far, and fire and lamps do: in the sun it is more than at night
	float unused;
} given;

const float KNEE = 0.3;  // up to here nothing changes

void main() {
	ivec2 at = ivec2(gl_GlobalInvocationID.xy);
	if (any(greaterThanEqual(at, imageSize(picture)))) return;
	vec4 light = imageLoad(picture, at);
	float most = max(light.r, max(light.g, light.b)) * given.exposure;
	if (most <= KNEE) return;
	float room = given.limit - KNEE, over = max(most - given.shines, 0.0);
	float now = KNEE + room * (1.0 - exp((KNEE - most) / room)) + 1.4 * over * over / (over + 0.3);
	imageStore(picture, at, vec4(light.rgb * (now / most), light.a));
}
