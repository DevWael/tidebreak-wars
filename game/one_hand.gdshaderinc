// What makes one picture out of many parts: docs/battle-look.md. Only sums, no looks into pictures.

// The land lies back so that the colours of the sides stand out of it. What is colourful is calmed the most, what is quiet stays as it is.
vec3 land_tone(vec3 colour) {
	float light = dot(colour, vec3(0.30, 0.59, 0.11));
	vec3 off = colour - light;
	return max(light + off * 1.06 / (1.0 + 0.62 * length(off) / (light + 0.004)), 0.0);
}
