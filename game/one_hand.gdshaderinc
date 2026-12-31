// What makes one picture out of many parts: docs/battle-look.md. Only sums, no looks into pictures.

// Low swells of the land that no triangle has: the sun lies on one side of them. high is in m and changes slowly from point to point.
vec3 rolled(vec3 normal, vec3 vertex, float high, float strong) {
	vec3 along = dFdx(vertex), down = dFdy(vertex), first = cross(down, normal), second = cross(normal, along);
	float whole = dot(along, first);
	return normalize(abs(whole) * normal - strong * sign(whole) * (dFdx(high) * first + dFdy(high) * second));
}

#include "res://one_hand_colour.gdshaderinc"
