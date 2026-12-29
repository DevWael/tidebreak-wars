shader_type canvas_item;
#include "res://flat_light.gdshaderinc"

// The coast from high above while a whole match runs by: the sea at its height of that moment, and the armies as bodies of light that flow
// together. Up to four sides are in one picture of the armies, the others in a second one. See StoryMap.cs.
uniform sampler2D ground : filter_linear, repeat_disable;  // the colours of the land
uniform sampler2D height : filter_linear, repeat_disable;  // m
uniform sampler2D armies : filter_linear, repeat_disable;  // how much of each side stands around a point: 1 is the edge of a body
uniform sampler2D others : filter_linear, repeat_disable;
uniform bool many = false;
uniform vec3 colours[8];
uniform float level = 0.0;
uniform float clock = 0.0;
uniform float wide = 640.0;                                // of the map in m
uniform float far_shown = 0.0;                             // the armies come in at the start, from 0 to 1

void add(float value, vec3 colour, inout float first, inout float second, inout vec3 best) {
	if (value > first) { second = first; first = value; best = colour; }
	else second = max(second, value);
}

void fragment() {
	vec3 land = texture(ground, UV).rgb;
	float depth = level - texture(height, UV).r, point = max(fwidth(depth), 0.001);
	float grey = dot(land, vec3(0.30, 0.59, 0.11));
	land = mix(vec3(grey), land, 0.72) * vec3(0.62, 0.60, 0.55);

	// A chart: pale where one can wade, ink where it is deep, with a line for every few metres.
	vec3 sea = mix(vec3(0.140, 0.285, 0.310), vec3(0.052, 0.140, 0.185), smoothstep(0.0, 2.4, depth));
	sea = mix(sea, vec3(0.020, 0.062, 0.100), smoothstep(2.0, 11.0, depth));
	vec2 at = UV * wide;
	float swell = sin(at.x * 0.060 + at.y * 0.105 + clock * 1.1 + 1.7 * sin(at.y * 0.021 + clock * 0.23)) * sin(at.y * 0.083 - at.x * 0.034 - clock * 0.7);
	sea += vec3(0.010, 0.022, 0.028) * swell * smoothstep(0.4, 4.0, depth);
	float lines = abs(fract(depth / 2.5 + 0.5) - 0.5) * 2.5;
	sea += vec3(0.030, 0.060, 0.070) * (1.0 - smoothstep(0.4 * point, 1.6 * point, lines)) * step(1.0, depth) * smoothstep(0.9, 0.2, point);
	float shore = smoothstep(-point, point, depth);
	vec3 colour = mix(land * (1.0 - 0.30 * smoothstep(-1.6, 0.0, depth)), sea, shore); // wet sand is darker
	colour = mix(colour, vec3(0.62, 0.78, 0.80), 0.60 * shore * (1.0 - smoothstep(0.0, 0.22 + 0.10 * swell + 2.0 * point, depth)));

	float first = 0.0, second = 0.0;
	vec3 best = vec3(0.0);
	vec4 near = texture(armies, UV) * far_shown;
	add(near.r, colours[0], first, second, best);
	add(near.g, colours[1], first, second, best);
	add(near.b, colours[2], first, second, best);
	add(near.a, colours[3], first, second, best);
	if (many) {
		vec4 more = texture(others, UV) * far_shown;
		add(more.r, colours[4], first, second, best);
		add(more.g, colours[5], first, second, best);
		add(more.b, colours[6], first, second, best);
		add(more.a, colours[7], first, second, best);
	}
	// A shadow under the body, its glass, its bright edge, and light where many stand.
	float step_of = max(fwidth(first), 0.01), body = smoothstep(1.0 - step_of, 1.0 + step_of, first), much = clamp((first - 1.0) / 5.0, 0.0, 1.0);
	colour *= 1.0 - 0.42 * smoothstep(0.25, 1.0, first);
	colour += best * 0.16 * smoothstep(0.15, 1.0, first) * (1.0 - body);
	vec3 glass = mix(best * 0.80, best * 1.10 + 0.12, much);
	colour = mix(colour, glass, body * mix(0.70, 0.94, much));
	float edge = body * (1.0 - smoothstep(1.0, 1.0 + 5.0 * step_of, first));
	colour = mix(colour, mix(best, vec3(1.0), 0.32), 0.75 * edge);
	// Where two sides press on each other it glows.
	float meet = smoothstep(0.55, 1.3, second) * smoothstep(0.55, 0.92, second / max(first, 0.01));
	colour = mix(colour, vec3(1.0, 0.80, 0.42), meet * (0.80 + 0.20 * sin(clock * 9.0 + at.x * 0.3 + at.y * 0.2)));

	// The edge of the sheet is darker.
	vec2 rim = min(UV, 1.0 - UV);
	colour *= 0.62 + 0.38 * smoothstep(0.0, 0.10, min(rim.x, rim.y));
	COLOR = as_shown(vec4(colour, 1.0));
}
