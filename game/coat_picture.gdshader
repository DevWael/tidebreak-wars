shader_type canvas_item;
// A picture of an army in blue, in the colour that the player has: what is as blue as that paint takes another hue, and its light and wear stay. CoatPictures.cs does the same for small ones.
uniform vec3 coat = vec3(0.11, 0.34, 0.71);

void fragment() {
	vec3 seen = COLOR.rgb;
	float most = max(coat.r, max(coat.g, coat.b)), high = max(seen.b, 0.001);
	float part = smoothstep(0.20, 0.38, (high - seen.g) / high) * step(seen.r, seen.g * 1.30);
	float paint = min(1.0, (high - seen.r) / high / 0.80);
	COLOR.rgb = mix(seen, seen.b * (0.62 + 0.38 * most) * mix(vec3(1.0), coat / most, paint), part);
}
