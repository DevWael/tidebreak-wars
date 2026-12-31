shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
#include "res://fog.gdshaderinc"
// The close dark shade under a machine: where hull, belts and wheels keep the light of the sky away. Alive.cs puts one under each.
// COLOR: half its width, half its length, how far the belts are from the middle (below 0: none), how wide a belt is, all in m. INSTANCE_CUSTOM.x: how dark, .y how soft the edge is, .z half the length of a belt, .w where its middle is, in m.
varying vec2 at;
varying flat vec4 shape;
varying flat vec4 how;

void vertex() {
	shape = COLOR;
	how = INSTANCE_CUSTOM;
	how.x *= fog_of(MODEL_MATRIX[3].xyz).y;
	at = VERTEX.xz * (shape.xy + how.y);
	vec3 seen = (MODELVIEW_MATRIX * vec4(at.x, 0.0, at.y, 1.0)).xyz;
	// A little nearer to the eye along the way it looks: so the ground hardly ever covers it, and it stays where it is in the picture. With more of it the shade lies over the tracks.
	seen *= 1.0 - min(0.5, 0.09 / length(seen) + 0.0012);
	POSITION = PROJECTION_MATRIX * vec4(seen, 1.0);
}

void fragment() {
	vec2 off = abs(at) - shape.xy + how.y * 0.9;
	float edge = length(max(off, vec2(0.0))) + min(max(off.x, off.y), 0.0), hull = 1.0 - smoothstep(-0.35, 1.7 * how.y, edge);
	float shade = 0.62 * hull;
	if (shape.z > 0.0) {
		float belt = abs(abs(at.x) - shape.z) - shape.w, ends = abs(at.y - how.w) - how.z + 0.35;
		shade = max(shade, 0.92 * smoothstep(0.42, -0.10, max(belt, ends)));
	}
	ALBEDO = vec3(0.012, 0.013, 0.016);
	ALPHA = clamp(shade * how.x, 0.0, 1.0);
}
