shader_type spatial;
render_mode cull_disabled;
#include "res://fog.gdshaderinc"
#include "res://night.gdshaderinc"

// One fish of a shoal: see Shoals.cs. It keeps its place among the others and still never stands still. The scale of the shoal says how afraid it is.
uniform vec3 back;
uniform vec3 side;
uniform vec3 stripe;
varying vec2 on;
varying float luck;
varying flat vec2 fog;

void vertex() {
	mat4 shoal = MODEL_MATRIX;
	luck = INSTANCE_CUSTOM.x;
	on = UV;
	float other = INSTANCE_CUSTOM.y, fear = clamp((length(shoal[1].xyz) / max(length(shoal[0].xyz), 0.01) - 1.0) * 1000.0, 0.0, 1.0), quick = TIME * mix(1.0, 1.0 + luck, 0.3);
	// The body bends from side to side, most at the tail.
	float swing = sin(quick * mix(7.0, 19.0, fear) + luck * 40.0 + VERTEX.z * 9.0) * (0.16 - 0.6 * VERTEX.z) * mix(0.22, 0.42, fear);
	VERTEX.x += swing * 0.30;
	VERTEX.xz += vec2(sin(quick * 0.9 + other * 30.0), 0.6 * cos(quick * 0.7 + luck * 25.0)) * mix(0.28, 0.75, fear);
	VERTEX.y += 0.16 * sin(quick * 0.8 + other * 47.0);
	fog = fog_of(shoal[3].xyz);
	VERTEX *= smoothstep(0.5, 0.9, fog.y) * 1.0;
}

void fragment() {
	float up = on.y;
	vec3 skin = mix(side, back, smoothstep(0.05, 0.7, up));
	skin = mix(skin, stripe, smoothstep(0.030, 0.012, abs(on.x - 0.045)) + smoothstep(-0.135, -0.16, on.x));
	skin = mix(skin, side * 1.15, smoothstep(-0.2, -0.8, up));
	skin *= 0.90 + 0.18 * sin(on.x * 420.0) * sin(up * 26.0); // scales
	float eye = length(vec2(on.x - 0.148, (up - 0.22) * 0.040));
	skin = mix(skin, vec3(0.75, 0.70, 0.45), smoothstep(0.0125, 0.0105, eye));
	skin = mix(skin, vec3(0.004), smoothstep(0.0085, 0.0065, eye));
	ALBEDO = skin * (0.75 + 0.5 * luck);
	ROUGHNESS = 0.28;
	SPECULAR = 0.7;
	if (night.x > 0.0) EMISSION = skin * lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz) * 0.7;
}
