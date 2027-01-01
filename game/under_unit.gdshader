shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, unshaded, shadows_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"

// What everybody does to the place where he is, one flat piece for each. On land a soft dark ground: a machine keeps the light of the sky from it. On the sea
// the opposite: a hull beats air into the water, and around it the sea is pale. So a hull stands out of ground and sea of its own colour, and nothing has an edge.
// UnderUnits.cs puts it there, docs/clear-two.md says why.
// INSTANCE_CUSTOM: half the width and half the length of the body, how far it reaches beyond it, in m, and how strong it is.
uniform bool sea;
uniform sampler2D sea_foam : filter_linear_mipmap, repeat_enable; // only on the sea
varying vec2 at;
varying vec2 on_map;
varying flat vec4 body;
varying flat vec4 side; // of a hull under the sea: the colour of its side, and how far it is under

void vertex() {
	body = INSTANCE_CUSTOM;
	side = COLOR;
	at = VERTEX.xz * vec2(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[2].xyz));
	on_map = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
	body.w *= smoothstep(0.35, 0.8, fog_of(MODEL_MATRIX[3].xyz).y) * (1.0 - mist_worn(MODEL_MATRIX[3].xyz)) * (sea ? 1.0 : 1.0 - night.x);
	// The ground is not flat: the piece comes a little nearer to the camera, so that no bump looks out of it. That also darkens the feet of the hull.
	vec3 seen = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	POSITION = PROJECTION_MATRIX * vec4(seen * (1.0 - (sea ? 0.0 : min(0.9 / length(seen), 0.5))), 1.0);
}

void fragment() {
	float near = clamp(1.0 - length(max(abs(at) - body.xy, 0.0)) / body.z, 0.0, 1.0), soft = near * near * (3.0 - 2.0 * near);
	if (sea) {
		// Pale like the shallows, with a few flecks of foam. Of a hull that is under one sees the roof through the water, in the colour of its side.
		vec2 off = smoothstep(body.xy * 1.20, body.xy * 0.45, abs(at) + 0.5 * (texture(sea_foam, on_map.yx / 14.0 - TIME * vec2(0.006, 0.011)).r - 0.4));
		float foam = texture(sea_foam, on_map / 9.0 + TIME * vec2(0.010, 0.007)).r, white = 0.40 * smoothstep(0.62, 1.0, foam + 0.10 * soft), roof = side.a * off.x * off.y;
		ALBEDO = dusked(mix(mix(vec3(0.105, 0.345, 0.345), vec3(0.62, 0.72, 0.73), white), side.rgb * clamp(0.20 / max(dot(side.rgb, vec3(0.3, 0.6, 0.1)), 0.01), 0.8, 3.0) * (0.75 + 0.5 * foam) + 0.02, roof * 0.85));
		ALPHA = body.w * max(soft * (0.55 + 0.45 * white) * (1.0 - 0.45 * side.a), 0.72 * roof);
	} else {
		ALBEDO = vec3(0.010, 0.012, 0.018);
		ALPHA = body.w * soft;
	}
}
