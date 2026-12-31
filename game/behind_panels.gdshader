shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
#include "res://night.gdshaderinc"

// Lies right before the camera where a panel of the battle screen is, so that nothing behind it is worked out. See BehindPanels.cs.
// VERTEX: a corner of the picture, from -1 to 1.
// Whether up is up depends on the renderer, and the camera knows it.
void vertex() { POSITION = vec4(VERTEX.x, VERTEX.y * sign(PROJECTION_MATRIX[1][1]), 1.0, 1.0); }

// The glass of a panel lets three parts of a hundred through: the light of grass and sand, in the middle.
void fragment() { ALBEDO = vec3(0.105, 0.110, 0.060) * (1.0 - 0.85 * night.x); }
