// What makes one picture out of many parts: docs/battle-look.md. Only sums, no looks into pictures.

// Low swells of the land that no triangle has: the sun lies on one side of them. high is in m and changes slowly from point to point.
vec3 rolled(vec3 normal, vec3 vertex, float high, float strong) {
	vec3 along = dFdx(vertex), down = dFdy(vertex), first = cross(down, normal), second = cross(normal, along);
	float whole = dot(along, first);
	return normalize(abs(whole) * normal - strong * sign(whole) * (dFdx(high) * first + dFdy(high) * second));
}

// The land lies back so that the colours of the sides stand out of it. What is colourful is calmed the most and goes to straw and olive, never to
// grey or pink: red earth becomes ochre, for red belongs to a side. What grows keeps its green. Snow, stone and pale sand stay as they are.
vec3 land_tone(vec3 colour) {
	float light = dot(colour, vec3(0.30, 0.59, 0.11));
	colour.g += 0.42 * max(colour.r - 1.45 * colour.g, 0.0);
	vec3 off = colour - light;
	float strong = min(length(off) / (light + 0.004), 2.0);
	return max(light * mix(vec3(1.0), vec3(1.08, 1.0, 0.74), min(strong, 1.0)) + off * 0.94 / (1.0 + mix(0.90, 0.74, smoothstep(0.90, 1.20, colour.g / (colour.r + 0.001))) * strong), 0.0);
}
