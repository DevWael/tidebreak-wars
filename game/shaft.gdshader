shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_back, shadows_disabled, fog_disabled;
#include "res://bright.gdshaderinc"

// A straight shaft of light between two places: the trail of something that falls from space, a pointer, a burning beam.
// It is a cylinder of the engine whose top is where the light comes from.
uniform vec3 colour : source_color;
uniform float strength;
uniform float tail;     // 0: equally bright all along, 1: bright only at the lower end
uniform float ripple;   // how much it flickers along its length
varying float down;     // 0 at the top, 1 at the bottom

void vertex() { down = 0.5 - VERTEX.y; }

void fragment() {
	float middle = pow(clamp(abs(dot(NORMAL, VIEW)) / max(0.08, length(cross(VIEW, normalize((VIEW_MATRIX * MODEL_MATRIX[1]).xyz)))), 0.0, 1.0), 2.4);
	float light = strength * middle * mix(1.0, pow(down, 3.0), tail) * smoothstep(0.0, 0.12, down);
	light *= 1.0 - ripple * (0.5 + 0.5 * sin(down * 160.0 - TIME * 46.0));
	ALBEDO = mix(colour, vec3(1.0), 0.75 * pow(middle, 5.0)) * light * (1.0 + over_white);
}
