// The water between the eye and what it sees, as two sheets before the camera: one takes light away (dive_dim), the other adds what the water itself shines
// (dive_light). So everything that is drawn before them is under water, whatever paint it wears. See DiveView.cs.
#include "res://fog.gdshaderinc"
#include "res://lens.gdshaderinc"
uniform sampler2D depth_texture : hint_depth_texture, filter_nearest, repeat_disable;
uniform vec3 takes;        // how much of red, green and blue one metre of this water takes
uniform float flow;
uniform vec3 sun_way;      // to the sun, as it comes through the water
uniform vec3 sun_light;    // none at night and under a grey sky

void vertex() { POSITION = vec4(VERTEX.xy, 1.0, 1.0); }
