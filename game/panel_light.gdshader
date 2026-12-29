shader_type canvas_item;
// Every panel, word and face that has no paint of its own, only with HDR.
#include "res://flat_light.gdshaderinc"

void fragment() { COLOR.a = share_in_light(COLOR.rgb, COLOR.a); }
