shader_type spatial;
render_mode cull_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://unit_skin.gdshaderinc"

// What goes with the units of a country: robot dogs, falcons of bronze, dragons of paper, balloons, heaps of snow. Shapes from LifeShape.cs, painted corner by corner,
// and over that the picture of worn paint, bare metal and cloth that all machines share.
//   CUSTOM0: its paint, and how much of it takes the colour of the one. UV: its part and what it is made of: 0 worn paint, 2 a lamp, 5 bare metal, 6 rubber, 7 cloth, 8 snow. UV2: the pivot of the part
//   COLOR: the colour of the one. INSTANCE_CUSTOM: where it is in its step (radians), how far it steps (below 0: on the ground, so there is mud on it), how far the neck or the wings are lifted, and how far they work (radians)
varying vec3 paint;
varying vec3 body;
varying vec3 facing;
varying flat float made;
varying flat float low; // it walks on the ground
varying flat float sight;
varying float mist;
varying flat float near;

void turn(inout vec3 at, inout vec3 lean, vec2 pivot, float angle) { // around X: ahead and up
	mat2 way = mat2(vec2(cos(angle), sin(angle)), vec2(-sin(angle), cos(angle)));
	at.yz = way * (at.yz - pivot) + pivot;
	lean.yz = way * lean.yz;
}

void vertex() {
	paint = CUSTOM0.rgb * mix(vec3(1.0), COLOR.rgb, CUSTOM0.a);
	paint = paint * (paint * (paint * 0.305306 + 0.682171) + 0.012523); // from the colours of a screen to light
	int part = int(UV.x + 0.5);
	made = UV.y;
	low = INSTANCE_CUSTOM.y < 0.0 ? 1.0 : 0.0;
	body = VERTEX;
	facing = NORMAL;
	float phase = INSTANCE_CUSTOM.x, stride = max(0.0, abs(INSTANCE_CUSTOM.y) - 0.01 * low), lift = INSTANCE_CUSTOM.z, work = INSTANCE_CUSTOM.w, swing = sin(phase);
	vec3 at = VERTEX, lean = NORMAL;
	float sinks = stride * 0.030 * cos(phase * 2.0); // the body goes down twice in each double step
	if (part == 4 || part == 5) {
		// A leg of a machine: the hip swings, the knee behind it folds while the foot is in the air, and the shin comes ahead again before it lands.
		float side = part == 4 ? 1.0 : -1.0, air = max(0.0, side * cos(phase));
		vec2 knee = vec2(0.33, UV2.y - 0.15);
		float fold = stride * 1.25 * air;
		if (at.y < knee.x + 0.045 && at.z > knee.y - 0.07) turn(at, lean, knee, fold - 0.25 * stride * side * swing);
		turn(at, lean, UV2, -side * stride * 0.62 * swing - 0.55 * fold);
		at.y -= sinks * smoothstep(0.0, 0.55, VERTEX.y);
	} else {
		if (part == 9) turn(at, lean, UV2, lift + work * swing - 0.10 * stride * sin(phase * 2.0 - 0.9)); // the head stays behind a little
		else if (part == 10 || part == 11) {
			float side = part == 10 ? 1.0 : -1.0, angle = side * (lift + work * swing);
			mat2 way = mat2(vec2(cos(angle), sin(angle)), vec2(-sin(angle), cos(angle)));
			at.xy = way * (at.xy - UV2) + UV2;
			lean.xy = way * lean.xy;
		}
		at.y -= sinks;
		turn(at, lean, vec2(0.6, 0.0), 0.035 * stride * sin(phase * 2.0));
	}
	vec2 fog = fog_of(MODEL_MATRIX[3].xyz);
	sight = fog.y;
	at *= min(uncovered(fog.x), smoothstep(0.35, 0.75, fog.y));
	near = smoothstep(95.0, 45.0, distance(CAMERA_POSITION_WORLD, MODEL_MATRIX[3].xyz));
	VERTEX = at;
	NORMAL = lean;
	mist = mist_colour.a > 0.0 ? mist_over(MODEL_MATRIX[3].xz, MODEL_MATRIX[3].y, 0.42) * 0.8 : 0.0;
}

void fragment() {
	vec3 skin = paint;
	float up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y, rough = 0.82, metal = 0.0;
	bool muddy = low > 0.5;
	bool lamp = made > 1.5 && made < 2.5, bare = made > 4.5 && made < 5.5, rubber = made > 5.5 && made < 6.5, cloth = made > 6.5 && made < 7.5;
	if (bare) { rough = 0.46; metal = 0.65; }
	if (rubber) rough = 0.95;
	if (near > 0.0 && !lamp && made < 7.5) {
		vec3 across, along;
		vec4 grain = skin_of(body * (cloth ? 1.0 : 1.9), facing, cloth ? 3 : bare || rubber ? 2 : 1, 0.31, across, along);
		skin *= mix(1.0, 0.45 + 1.10 * grain.a, near * (cloth ? 0.6 : 0.85));
		if (made < 0.5) { // paint that is worn down to the metal, and mud that the paws threw up
			float worn = smoothstep(0.40, 0.68, grain.b) * near * 0.85;
			if (muddy) skin = mix(skin, vec3(0.115, 0.082, 0.052), smoothstep(0.80, 0.42, body.y + 0.35 * (grain.a - 0.5)) * 0.62 * near);
			skin = mix(skin, vec3(0.20, 0.20, 0.21), worn);
			metal = 0.6 * worn;
			rough -= 0.25 * worn;
		}
		NORMAL = bumped(NORMAL, body * 1.9, VERTEX, (across * (grain.r - 0.5) + along * (grain.g - 0.5)) * -0.9 * near);
	}
	if (weather.x + weather.y + weather.z > 0.0) skin = powdered(skin * (1.0 - 0.22 * weather.x), up, 0.7);
	// What lies between the corners of one that is thinner than a point may be a huge number, and the glow makes a disc of it: see gull.gdshader.
	ALBEDO = clamp(remembered(skin, sight) * (1.0 - mist), 0.0, 1.0);
	ROUGHNESS = rough * (1.0 - 0.35 * weather.x);
	METALLIC = metal;
	SPECULAR = cloth ? 0.2 : 0.4;
	EMISSION = mist_colour.rgb * mist;
	if (lamp) EMISSION += skin * mix(0.7, 2.4, night.x) * (1.0 - mist);
	if (night.x > 0.0) {
		vec3 at = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
		EMISSION += skin * (lamps(at.xz) * mix(0.12, 0.85, sight) + night.x * 0.10);
	}
}
