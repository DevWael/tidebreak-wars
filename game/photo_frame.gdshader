shader_type canvas_item;
#include "res://flat_light.gdshaderinc"
// The dark edges of a photo and the two bars of the cinema. It lies over the picture and under all signs, and it is in the file too.
uniform float edges : hint_range(0.0, 1.0) = 0.0;
uniform float bars : hint_range(0.0, 1.0) = 0.0;
uniform vec2 size = vec2(1920.0, 1080.0);

void fragment() {
	vec2 at = UV * 2.0 - 1.0;
	float wide = size.x / size.y;
	// Between a circle and the shape of the picture, as a lens does it.
	vec2 round_ = at * mix(vec2(1.0), vec2(wide, 1.0) / length(vec2(wide, 1.0)) * 1.41421, 0.5);
	float far = dot(round_, round_) * 0.5;
	float dark = edges * 0.86 * smoothstep(0.18, 1.05, far);
	float free = min(1.0, wide / 2.39);
	float bar = step(mix(1.0001, free, bars), abs(at.y));
	// A little noise, or the soft edge would show steps.
	dark += (fract(sin(dot(FRAGCOORD.xy, vec2(12.9898, 78.233))) * 43758.5453) - 0.5) / 255.0 * step(0.001, edges);
	COLOR = as_shown(vec4(0.0, 0.0, 0.0, max(dark, bar)));
}
