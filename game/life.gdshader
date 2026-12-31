shader_type spatial;
render_mode cull_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"

// People, animals, boats and carts of the land: small models without pictures, painted corner by corner (LifeShape.cs). Many of
// them are drawn at once, and each moves its arms, legs, wings and wheels by four numbers of its own.
//   CUSTOM0 of a corner: its paint, and how much of it takes the colour of the one. UV: its part and its glow. UV2: the pivot of the part
//   For skin the glow is 8, and the tone comes from the colour of the one, between the two numbers of skins.
//   COLOR of one: its colour, and how far its back is bent (radians)
//   INSTANCE_CUSTOM: where it is in its step (radians), how far it steps (for what rolls or floats: whether its lamp is lit),
//   how far the arms, the neck or the wings are lifted (radians), and how far they work up and down (radians)
uniform float stays;    // 1: a thing, which is remembered in the fog. 0: a living one, which is only there while somebody sees it
uniform vec2 skins = vec2(0.1, 0.8); // the lightest and the darkest skin of the people here: 0 fair, 1 deep brown
global uniform float snow_cover;
varying vec3 paint;
varying float shine;
varying flat float sight;
varying float mist;

void turn(inout vec3 at, inout vec3 lean, vec2 pivot, float angle) { // around X: ahead and up
	mat2 way = mat2(vec2(cos(angle), sin(angle)), vec2(-sin(angle), cos(angle)));
	at.yz = way * (at.yz - pivot) + pivot;
	lean.yz = way * lean.yz;
}

void vertex() {
	vec3 dye = COLOR.rgb, own = CUSTOM0.rgb;
	paint = own * mix(vec3(1.0), dye, CUSTOM0.a);
	if (UV.y > 7.5) {
		float tone = mix(skins.x, skins.y, fract(dot(dye, vec3(17.3, 31.7, 23.9))));
		paint = own * mix(mix(vec3(0.93, 0.74, 0.60), vec3(0.74, 0.52, 0.37), min(1.0, tone * 2.0)), vec3(0.43, 0.28, 0.20), max(0.0, tone * 2.0 - 1.0));
	}
	paint = paint * (paint * (paint * 0.305306 + 0.682171) + 0.012523); // from the colours of a screen to light
	int part = int(UV.x + 0.5);
	float phase = INSTANCE_CUSTOM.x, stride = INSTANCE_CUSTOM.y, lift = INSTANCE_CUSTOM.z, work = INSTANCE_CUSTOM.w, swing = sin(phase);
	vec3 at = VERTEX, lean = NORMAL;
	if (part == 4 || part == 5) {
		// The leg that comes ahead bends its knee. A glow of 4 marks a stiff one, for who rides a bicycle.
		float side = part == 4 ? 1.0 : -1.0, knee = UV2.x * 0.52;
		if (at.y < knee && UV.y < 3.5) turn(at, lean, vec2(knee, UV2.y), 1.7 * stride * stride * max(0.0, side * cos(phase + 0.7)));
		turn(at, lean, UV2, -side * stride * swing);
	}
	else if (part == 6) turn(at, lean, UV2, phase);
	else if (part == 9) turn(at, lean, UV2, lift + work * swing);
	else if (part == 2 || part == 3 || part == 7 || part == 8) {
		if (part == 7) at = mix(vec3(0.0, UV2), at, step(0.01, work) * step(0.11, COLOR.a)); // only of who bends over his work: a tool held level looks like a weapon
		if (part == 8) at = mix(vec3(0.0, UV2), at, step(0.6, lift) * step(work, 0.01));
		float elbow = UV2.x * 0.83; // the faster one goes, the more the elbows are bent
		if (part < 4 && at.y < elbow) turn(at, lean, vec2(elbow, 0.0), -1.6 * stride * stride * step(lift, 0.6));
		float step_ = part == 2 ? 1.0 : part == 8 ? 0.0 : -1.0;
		turn(at, lean, UV2, -lift - work * (0.5 + 0.5 * swing) + step_ * stride * 0.8 * swing * step(lift, 0.6));
	}
	else if (part == 10 || part == 11) {
		float side = part == 10 ? 1.0 : -1.0, angle = side * (lift + work * swing);
		mat2 way = mat2(vec2(cos(angle), sin(angle)), vec2(-sin(angle), cos(angle)));
		at.xy = way * (at.xy - UV2) + UV2;
		lean.xy = way * lean.xy;
	}
	else if (part == 12) {
		float below = max(0.0, UV2.x - at.y), gust = 1.0 + 1.6 * weather.w;
		at.z += below * gust * (0.16 * sin(TIME * 2.6 + at.x * 1.7 + MODEL_MATRIX[3].x) + 0.10 * sin(TIME * 4.7 + at.x * 3.1 + at.y * 2.0) + 0.12);
	}
	else if (part == 13) at.z *= 1.0 + 3.2 * max(0.0, UV2.x - at.y) * abs(stride * swing);
	// The back bends at the hips, and takes arms and head with it. For animals and carts the same number is 0.
	if (part == 1 || part == 2 || part == 3 || part == 7 || part == 8) turn(at, lean, vec2(0.95, 0.0), COLOR.a);
	vec2 fog = fog_of(MODEL_MATRIX[3].xyz);
	sight = stays > 0.5 ? fog.y : 1.0;
	at *= stays > 0.5 ? uncovered(fog.x) : min(uncovered(fog.x), smoothstep(0.35, 0.75, fog.y));
	VERTEX = at;
	NORMAL = lean;
	mist = mist_colour.a > 0.0 ? mist_over(MODEL_MATRIX[3].xz, MODEL_MATRIX[3].y, 0.42) * 0.8 : 0.0;
	shine = UV.y > 3.5 ? 0.0 : UV.y * stride;
}

void fragment() {
	vec3 lean = NORMAL, skin = paint; // with cull_disabled Godot has turned it to the eye already
	float up = (INV_VIEW_MATRIX * vec4(lean, 0.0)).y;
	if (snow_cover > 0.0 && stays > 0.5) skin = mix(skin, vec3(0.74, 0.79, 0.84), snow_cover * 0.8 * smoothstep(0.35, 0.85, up));
	if (weather.x + weather.y + weather.z > 0.0) skin = powdered(skin * (1.0 - 0.22 * weather.x), up, 0.7);
	// What lies between the corners of one that is thinner than a point may be a huge number, and the glow makes a disc of it: see gull.gdshader.
	ALBEDO = clamp(remembered(skin, sight) * (1.0 - mist), 0.0, 1.0);
	ROUGHNESS = 0.85;
	SPECULAR = 0.3;
	EMISSION = mist_colour.rgb * mist;
	if (night.x > 0.0) {
		vec3 at = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
		EMISSION += skin * lamps(at.xz) * mix(0.12, 0.85, sight) + (shine < 0.0 ? vec3(1.0, 0.07, 0.03) : vec3(1.0, 0.56, 0.20)) * 1.6 * abs(shine) * night.x;
	}
}
