#[compute]
#version 450
// Draws what the player knows of the map once more with round borders, one point for each 2 m: see FogSmooth.cs. The same four looks as fog_at in fog.gdshaderinc,
// but only when something has changed, and not for each point of the screen.
layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;
layout(set = 0, binding = 0) uniform sampler2D known;
layout(rgba8, set = 0, binding = 1) uniform restrict writeonly image2D smooth_known;

void main() {
	ivec2 point = ivec2(gl_GlobalInvocationID.xy);
	if (any(greaterThanEqual(point, imageSize(smooth_known)))) return;
	vec2 size = vec2(textureSize(known, 0)), p = (vec2(point) + 0.5) * 0.5 - 0.5, cell = floor(p), f = p - cell;
	vec2 w0 = (1.0 - f) * (1.0 - f) * (1.0 - f), w1 = 4.0 - 6.0 * f * f + 3.0 * f * f * f, w3 = f * f * f, w2 = 6.0 - w0 - w1 - w3;
	vec2 left = w0 + w1, right = w2 + w3, a = (cell - 0.5 + w1 / left) / size, b = (cell + 1.5 + w3 / right) / size;
	vec2 fog = textureLod(known, a, 0.0).rg * left.x * left.y + textureLod(known, vec2(b.x, a.y), 0.0).rg * right.x * left.y
		+ textureLod(known, vec2(a.x, b.y), 0.0).rg * left.x * right.y + textureLod(known, b, 0.0).rg * right.x * right.y;
	imageStore(smooth_known, point, vec4(fog / 36.0, 0.0, 1.0));
}
