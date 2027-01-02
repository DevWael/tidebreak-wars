shader_type spatial;
render_mode blend_mix, depth_draw_always, cull_back, specular_disabled, shadows_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"

// The body of a submarine under the surface, drawn over the sea once more: dark, with the light of the sky on its back, and the deeper the fainter. What stands out of
// the water is drawn by unit.gdshader. See Sailing.Below.cs.
// COLOR: its side. INSTANCE_CUSTOM: how high the sea stands, in m; a number of its own; where its bow ends, in m.
uniform sampler2D sea_foam : filter_linear_mipmap, repeat_enable;
varying vec3 body;
varying float under;
varying float up;
varying flat vec3 side;
varying flat float spine;
varying flat float sight;
varying flat float mist;
varying flat float far; // 1 from the usual height of a player: there its owner has to find it at once

void vertex() {
	body = VERTEX;
	side = COLOR.rgb;
	spine = INSTANCE_CUSTOM.z;
	if (spine > 90.0) side *= clamp(0.34 / max(dot(side, vec3(0.25, 0.65, 0.10)), 0.02), 1.0, 2.2); // a tank that drowns: dark sides would be lost in the sea
	vec3 at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	under = INSTANCE_CUSTOM.x - at.y;
	up = normalize(mat3(MODEL_MATRIX) * NORMAL).y;
	// The water bends what lies in it, the deeper the more.
	float deep = clamp(under, 0.0, 3.0), now = TIME * 1.3 + INSTANCE_CUSTOM.y * 40.0;
	at.xz += deep * 0.10 * vec2(sin(now + at.z * 0.9), cos(now * 0.8 + at.x * 1.1));
	sight = fog_of(MODEL_MATRIX[3].xyz).y;
	mist = mist_worn(MODEL_MATRIX[3].xyz);
	far = smoothstep(60.0, 170.0, length((VIEW_MATRIX * MODEL_MATRIX[3]).xyz));
	vec3 seen = (VIEW_MATRIX * vec4(at, 1.0)).xyz;
	seen *= 1.0 - 0.9 / max(length(seen), 1.0); // in front of the hull that lies there already under the sea
	POSITION = PROJECTION_MATRIX * vec4(seen, 1.0);
}

void fragment() {
	if (under < 0.0) discard; // that part stands in the air
	float back = smoothstep(0.25, 0.95, up), crown = smoothstep(0.9, 0.15, abs(body.x)) * back;
	vec3 hull = mix(vec3(0.001, 0.006, 0.011), vec3(0.003, 0.020, 0.028), back);
	hull += (1.0 - far) * mix(vec3(0.006, 0.020, 0.024), vec3(0.020, 0.050, 0.056), back);
	// Its back in the colour of its side as the water lets it through: a line from near, from high up the whole back, with a pale edge.
	vec3 through = side * mix(vec3(0.16), vec3(0.40, 0.46, 0.54), far) + mix(vec3(0.0, 0.01, 0.015), vec3(0.0, 0.03, 0.045), far);
	hull = mix(hull, through, mix(0.5 * crown, smoothstep(1.9, 1.2, abs(body.x)) * smoothstep(0.1, 0.7, up), far));
	float rim = smoothstep(0.60, 0.15, up) * smoothstep(-0.5, 0.0, up), tip = spine - body.z; // behind the bow
	hull = mix(hull, vec3(0.16, 0.34, 0.38), mix(0.22, 0.55, far) * rim);
	// A pale arrow on the bow, so that one sees at once which way it goes.
	float arrow = smoothstep(0.55, 0.25, abs(tip - 1.9 - 1.5 * abs(body.x))) * step(0.0, up);
	hull = mix(hull, side * 0.3 + vec3(0.30, 0.36, 0.38), arrow * mix(0.07, 0.75, far));
	// Close to the surface light runs over it.
	float runs = sin(body.z * 2.3 + TIME * 1.1) * sin(body.x * 3.1 - TIME * 0.8 + body.z * 0.7);
	hull *= 1.0 + 0.35 * back * exp(-under * 1.2) * runs;
	// From near one sees what it is made of: seams between its plates, a row of holes where the water runs in and out, and light of the waves that runs over all of it.
	float near = 1.0 - far, seam = 1.0 - smoothstep(0.03, 0.08, min(abs(fract(body.z / 2.3 + 0.5) - 0.5) * 2.3, abs(fract(body.y / 0.95 + 0.25) - 0.5) * 0.95));
	float holes = smoothstep(0.16, 0.10, length(vec2(fract(body.z / 0.62) * 0.62 - 0.31, (body.y + 0.15) * 1.6))) * (1.0 - back);
	float net = pow(abs(sin(body.z * 1.7 + 1.4 * sin(body.x * 1.9 + body.y * 2.1 + TIME * 0.9) + TIME * 0.5) * sin(body.y * 2.3 - body.x * 1.3 + 1.2 * sin(body.z * 1.1 - TIME * 0.7))), 6.0);
	hull = mix(hull, hull * 0.25, near * max(0.8 * seam, holes) * exp(-under * 0.5));
	hull += near * vec3(0.05, 0.13, 0.14) * net * exp(-under * 0.7) * (0.35 + 0.65 * back) * (1.0 - 0.9 * night.x);
	// Where it comes out of the sea the water breaks over it.
	float foams = texture(sea_foam, (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz / 2.4 + vec2(0.04 * sin(TIME * 0.7 + spine), 0.03 * TIME)).r;
	float froth = smoothstep(0.55 + 0.25 * sin(TIME * 1.1 + body.z * 0.5), 0.0, under) * smoothstep(0.30, 0.62, foams);
	hull = mix(hull, vec3(0.60, 0.69, 0.71) * (1.0 - 0.8 * night.x), 0.9 * froth);
	ALBEDO = hull * (1.0 - mist);
	ALPHA = 0.93 * exp(-mix(0.38, 0.20, far) * max(under - 0.2, 0.0)) * smoothstep(-0.02, 0.10, under) * smoothstep(0.35, 0.8, sight) * (1.0 - 0.6 * mist);
	ROUGHNESS = 0.9;
	EMISSION = mist_colour.rgb * mist;
	if (night.x > 0.0) EMISSION += hull * lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz) + (side * mix(0.10 * crown, 0.17 * smoothstep(1.9, 1.2, abs(body.x)), far) + vec3(0.03, 0.09, 0.11) * max(rim * mix(0.22, 1.0, far), mix(0.1, 1.6, far) * arrow)) * night.x;
}
