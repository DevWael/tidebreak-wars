shader_type spatial;
render_mode cull_disabled; // cloth is seen from both sides
#include "res://light_around.gdshaderinc"
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"

// Cranes, fans, laundry and lamps on buildings: BuildingWork.cs. UV2.x: 0 stands, 1 turns with the crane, 2 hangs on its hook, 3 the rope, 4 cloth, 5 a fan, 6 a lamp that blinks, 7 ore on a belt (UV2.y: how far it is at first).
// UV.x: what it is made of. INSTANCE_CUSTOM: the angle of the crane, how deep its load hangs, the angle of the fan, 1 when it has power. Of a belt: how far it has run, how long it is.
const vec3 STUFF[8] = { vec3(0.17, 0.18, 0.19), vec3(0.0), vec3(0.33, 0.21, 0.10), vec3(0.62, 0.62, 0.58), vec3(0.42, 0.37, 0.24), vec3(0.035), vec3(0.155, 0.085, 0.045), vec3(0.95, 0.24, 0.04) };
varying flat vec3 skin;
varying flat vec2 state; // how well the player sees it, how bright its lamp is
varying float up;
varying vec3 body;

void vertex() {
	body = VERTEX;
	int part = int(UV2.x + 0.5), stuff = int(UV.x + 0.5);
	state = vec2(fog_of(MODEL_MATRIX[3].xyz).y, 0.0);
	skin = stuff == 1 ? COLOR.rgb : STUFF[min(stuff, 7)];
	if (part == 6) skin = vec3(0.22, 0.015, 0.010);
	float angle = part == 5 ? INSTANCE_CUSTOM.z : INSTANCE_CUSTOM.x;
	if (part == 2) VERTEX.y -= INSTANCE_CUSTOM.y;
	else if (part == 3) VERTEX.y -= UV2.y * INSTANCE_CUSTOM.y;
	else if (part == 4) {
		float hangs = UV2.y, own = MODEL_MATRIX[3].x + VERTEX.x * 1.3;
		VERTEX.z += hangs * (0.30 + 0.22 * sin(TIME * 3.1 + own) + 0.10 * sin(TIME * 7.3 + own * 2.0));
		VERTEX.y += hangs * hangs * 0.10 * sin(TIME * 3.1 + own + 1.0);
	} else if (part == 6) state.y = INSTANCE_CUSTOM.w * smoothstep(0.80, 0.90, fract(TIME * 0.55 + MODEL_MATRIX[3].z * 0.13)) * smoothstep(1.0, 0.94, fract(TIME * 0.55 + MODEL_MATRIX[3].z * 0.13));
	if (part == 1 || part == 2 || part == 3 || part == 5) {
		float s = sin(angle), c = cos(angle);
		VERTEX.xz = vec2(c * VERTEX.x + s * VERTEX.z, c * VERTEX.z - s * VERTEX.x);
		NORMAL.xz = vec2(c * NORMAL.x + s * NORMAL.z, c * NORMAL.z - s * NORMAL.x);
	}
	else if (part == 7) {
		float far = fract(UV2.y + INSTANCE_CUSTOM.x);
		VERTEX = VERTEX * smoothstep(0.0, 0.04, far) * smoothstep(1.0, 0.97, far) + vec3(0.0, 0.0, far * INSTANCE_CUSTOM.y);
		if (stuff == 7) state.y = 0.16 * INSTANCE_CUSTOM.w; // one that is hot already
	}
	up = normalize(mat3(MODEL_MATRIX) * NORMAL).y;
}

void fragment() {
	// Paint wears off in spots, and what is below it rusts.
	float worn = sin(body.x * 5.3 + body.y * 3.1 + MODEL_MATRIX[3].x) * sin(body.y * 4.7 - body.z * 3.9) + 0.5 * sin(body.z * 11.0 + body.x * 7.0 + body.y * 9.0);
	vec3 painted = mix(skin * (0.86 + 0.14 * worn), vec3(0.16, 0.075, 0.035), 0.75 * smoothstep(0.55, 0.95, worn) * step(skin.r + skin.g + skin.b, 1.7));
	if (weather.y + weather.z > 0.0) painted = powdered(painted, up, 0.5);
	ALBEDO = remembered(painted, max(state.x, 0.25));
	ROUGHNESS = 0.75 - 0.3 * weather.x;
	METALLIC = 0.1;
	EMISSION = painted * 0.12 * max(state.x, 0.25) + vec3(2.6, 0.16, 0.08) * state.y * state.x;
	if (night.x > 0.0) EMISSION += painted * (lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz) * 0.7 + night.x * 0.05) * state.x;
}
