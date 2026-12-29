#[compute]
#version 450
// With HDR: what the sun lights ends at the white of the panels, and only what gives light itself, or mirrors the sun, goes on above it. See PaperWhite.cs.
layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;
layout(rgba16f, set = 0, binding = 0) uniform restrict image2D picture;
layout(push_constant, std430) uniform Given {
	ivec2 size;
	float exposure; // of the battle, so that it is the same light on every map
	float limit;    // where paint and sand end
} given;

const float KNEE = 0.3;  // up to here nothing changes
const float SHINES = 3.2; // white and mint paint in the full sun gets so far; fire, whose heart gets more light with HDR, has 5 and more

void main() {
	ivec2 at = ivec2(gl_GlobalInvocationID.xy);
	if (at.x >= given.size.x || at.y >= given.size.y) return;
	vec4 light = imageLoad(picture, at);
	float most = max(light.r, max(light.g, light.b)) * given.exposure;
	if (most <= KNEE) return;
	float room = given.limit - KNEE, over = max(most - SHINES, 0.0);
	float now = KNEE + room * (1.0 - exp((KNEE - most) / room)) + 1.4 * over * over / (over + 0.3);
	imageStore(picture, at, vec4(light.rgb * (now / most), light.a));
}
