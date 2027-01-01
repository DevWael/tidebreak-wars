shader_type spatial;
render_mode cull_disabled; // leaves are seen from both sides
#include "res://weather.gdshaderinc"
#include "res://cloud_shade.gdshaderinc"

// What upgrades put on units: UpgradeModels.cs. All parts share one picture, from tools/blender/models/upgrade_parts.py.
// UV2.y: 1 on what takes the colour of the part (a light, the tip of a shell, a leaf). COLOR.a: how bright its lights are, 0 to 1.
uniform sampler2D colour_map : source_color, filter_linear_mipmap_anisotropic; // A: glow
uniform sampler2D detail_map : filter_linear_mipmap_anisotropic;               // normal, normal, roughness, metal

varying flat vec3 tint;
varying flat float bright;
varying flat float under_cloud;
varying float up;
varying float takes;

void vertex() {
	tint = mix(COLOR.rgb / 12.92, pow((COLOR.rgb + 0.055) / 1.055, vec3(2.4)), step(0.04045, COLOR.rgb));
	bright = COLOR.a;
	takes = step(0.5, UV2.y);
	up = normalize(MODEL_NORMAL_MATRIX * NORMAL).y;
	under_cloud = mix(1.0, cloud_shadow(MODEL_MATRIX[3].xz), 0.6);
}

void fragment() {
	vec4 colour = texture(colour_map, UV), detail = texture(detail_map, UV);
	vec3 painted = colour.rgb * mix(vec3(1.0), tint, takes);
	if (weather.y + weather.z > 0.0) painted = powdered(painted, up, 0.24 * (1.0 - takes));
	float shines = step(0.04, colour.a) * takes;
	// Light behind glass: whiter in the middle.
	float middle = clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	ALBEDO = under_cloud * painted * mix(1.0, 0.35 + 0.35 * bright, shines);
	NORMAL_MAP = vec3(detail.rg, 1.0);
	ROUGHNESS = clamp(detail.b, 0.18, 1.0) * (1.0 - 0.45 * weather.x);
	METALLIC = detail.a * 0.8;
	EMISSION = colour.rgb * colour.a * 2.2 * mix(vec3(1.0), (tint * (0.75 + 0.9 * middle) + vec3(0.30) * pow(middle, 5.0)) * bright, takes);
	if (night.x > 0.0) EMISSION += painted * (lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz) + night.x * vec3(0.15, 0.165, 0.19));
}
