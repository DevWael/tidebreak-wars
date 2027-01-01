shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
#include "res://night.gdshaderinc"

// Embers and flakes of ash that fall out of the cloud of a great blast. All of it moves in here: the place of each one
// follows from four numbers of its own and the age of the blast.
uniform float age;
uniform float high;      // m above the ground where they begin
uniform float reach;     // m around the blast
uniform float ends;      // seconds after which none begins any more
varying flat vec4 paint;

void vertex() {
	vec4 own = INSTANCE_CUSTOM;
	float speed = 5.0 + 6.0 * own.w, falls = high * (0.75 + 0.35 * own.z) / speed, since = age - 2.5 - own.y * 6.0;
	float round_ = floor(max(since, 0.0) / falls), gone = since - round_ * falls;   // it falls again and again
	float alive = step(0.0, since) * step(2.5 + own.y * 6.0 + round_ * falls, ends);
	float turn = own.x * TAU + round_ * 2.4, far = reach * sqrt(fract(own.z * 7.31 + round_ * 0.37));
	vec3 at = vec3(cos(turn) * far, falls * speed - gone * speed, sin(turn) * far);
	at.xz += vec2(1.5, 0.55) * gone + vec2(sin(gone * 1.7 + own.x * 40.0), cos(gone * 1.3 + own.y * 40.0)) * 1.6;
	float ember = step(0.62, own.w) * exp(-gone * 0.16) * exp(-max(age - 9.0, 0.0) * 0.10);
	vec3 middle = (VIEW_MATRIX * MODEL_MATRIX * vec4(at, 1.0)).xyz;
	// abs: the picture is drawn standing on its head, so that number is below 0, and without abs no least width works
	float point = -middle.z * 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y), size = max(ember > 0.05 ? 0.17 : 0.15 + 0.12 * own.z, point * 0.8), spin = gone * (2.0 + 3.0 * own.z) + own.x * 20.0;
	middle.xy += mat2(vec2(cos(spin), sin(spin)), vec2(-sin(spin), cos(spin))) * (VERTEX.xy * vec2(1.0, 0.45 + 0.4 * sin(gone * 4.0 + own.y * 30.0))) * size * alive;
	float seen = alive * smoothstep(0.0, 1.0, gone) * smoothstep(0.0, 1.2, falls - gone);
	paint = mix(vec4(dusked(vec3(0.17, 0.16, 0.155)) * 0.75, 0.75), vec4(2.6, 0.85, 0.16, 0.6), clamp(ember, 0.0, 1.0)) * seen;
	POSITION = PROJECTION_MATRIX * vec4(middle, 1.0);
}

void fragment() { ALBEDO = paint.rgb; ALPHA = paint.a; }
