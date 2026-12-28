shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
#include "res://spot.gdshaderinc"

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	ground = ground_at(place.xz);
	VERTEX.y = lies_at(place.xz, ground);
}
void fragment() { vec4 c = look(); ALBEDO = c.rgb; ALPHA = c.a; }
