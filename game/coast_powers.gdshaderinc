// Whose region is whose on the coast of the conquest. Land and sea both draw it. CoastView.cs fills it.
uniform sampler2D region_map : filter_nearest, repeat_disable;    // the number of the region, 0 to 1 for 0 to 255
uniform sampler2D marks_map : filter_linear, repeat_disable;      // lamps, ice, distance to the border of the region (0 to 25 m)
uniform vec3 before[18] : source_color;   // the colour of the one who had it
uniform vec3 now[18] : source_color;      // of the one who has it
uniform vec3 town[18];                    // where its town lies, and how far the new colour has come from there, in m
uniform float lit[18];                    // it can be attacked, is chosen or under the mouse: 0 to 2
uniform float dim;                        // everything else steps back while one is chosen, 0 to 1
uniform vec2 coast_size;

// The colour of a region at a place, and in w how bright the front of a new owner burns there.
vec4 power_at(vec2 at, int region) {
	float far = distance(at, town[region].xy) + 5.0 * sin(at.x * 0.23) * cos(at.y * 0.19), front = town[region].z;
	return vec4(mix(now[region], before[region], smoothstep(front - 3.0, front + 1.0, far)), exp(-abs(far - front) / 4.0) * step(0.5, front) * smoothstep(135.0, 90.0, front));
}
