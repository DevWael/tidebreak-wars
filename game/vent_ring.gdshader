shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;

// The border of the area around a vent that counts. It lies on the ground and floats up with the sea.
// Solid in the colour of a side for as much as that side has taken; broken and pale where nobody has.
uniform vec3 colour : source_color;
uniform vec3 free_colour : source_color = vec3(0.93, 0.89, 0.78);
uniform float taken; // 0 to 1
uniform float level; // height of the water above the vent, in m
uniform float pulse; // 0 to 1, while both sides fight for it

void vertex() { VERTEX.y = max(VERTEX.y, level) + 0.16; }

void fragment() {
	// UV.x runs around, from 0 to 1. UV.y runs from the inside to the outside, over 5 m.
	float edge = (1.0 - UV.y) * 5.0, point = max(fwidth(edge), 0.001);
	float line = smoothstep(0.0, point, edge) * (1.0 - smoothstep(0.45, 0.45 + point, edge));
	float mine = step(UV.x, taken);
	float dash = step(0.38, fract(UV.x * 40.0));
	float shine = pow(clamp(1.0 - edge / 5.0, 0.0, 1.0), 2.0) * step(0.0, edge);
	vec3 paint = mix(free_colour, colour, mine);
	paint = mix(paint, vec3(1.0, 0.72, 0.15), pulse);
	ALBEDO = paint;
	ALPHA = max(line * mix(mix(0.40, 0.75, pulse) * dash, mix(0.50, 1.0, pulse), mine), shine * mix(0.04, 0.11, mine) * (1.0 + 2.0 * pulse)); // loud only while they fight for it
}
