shader_type spatial;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://cloud_shade.gdshaderinc"
#include "res://paint.gdshaderinc"

// One material for each model. UV2.x: 0 hull, 1 turret, 2 barrel, 3 fan or radar, 4 to 7 the legs of a soldier (left
// thigh and shin, right thigh and shin), 8 and more rotors that turn around their own mast. With a soldier 8 and 10 are
// wheels that roll, and 9 and 11 are discs that turn all the time. UV2.y: 1 on team paint.
uniform sampler2D colour_map : source_color, filter_linear_mipmap_anisotropic; // A: glow
uniform sampler2D detail_map : filter_linear_mipmap_anisotropic;               // normal, normal, roughness, metal
uniform int kind; // 0 tank, 1 hovercraft, 2 ship: these wear painted stripes. 3 anything else: only its own paint is team colour
uniform int house; // the paint that the model comes with and that becomes the team colour: 0 blue, 1 red, 2 teal
uniform vec3 joints[8]; // the hip and knee of each leg and the middles of wheels and discs, or the masts of the rotors
uniform float fine; // 1: a model of tools/blender. Its shade is baked in, so paint may be darker than on the others and is still paint
uniform vec3 ring;
uniform vec3 axle; // with a soldier: the direction around which his discs turn
uniform float recoil;
uniform float spin_forward; // 1: spins around the length of the unit, 0: around the mast
uniform float strides; // 1: a machine on four legs, parts 4 to 7, each with a hip in joints. INSTANCE_CUSTOM.z is where it is in its stride, plus 10 for each eighth of its speed
uniform float lifts; // how far the second part rises when it opens, in m: INSTANCE_CUSTOM.y says how far it has
uniform float flaps; // how far the wings of a bird beat. Its parts 4 and 5 are the right wing and its tip, 6 and 7 the left one
uniform float walks; // 1: soldiers. INSTANCE_CUSTOM.z is where they are in their stride, below 0 they stand, or their wheels have turned so far below -1

varying flat vec3 team;
varying flat float enemy;
varying flat float country; // whose paint it wears; 10 is nobody
varying flat float burnt;
varying flat float far;
varying float paint;
varying vec3 body;   // the place on the model, before anything turns
varying vec3 facing; // and the direction it faces
varying flat float sight;
varying flat float mist;

vec2 turned(vec2 v, float angle) {
	float s = sin(angle), c = cos(angle);
	return vec2(c * v.x + s * v.y, c * v.y - s * v.x);
}

vec3 bent(vec3 v, vec3 joint, float angle) {
	v -= joint;
	v.yz = turned(v.yz, angle);
	return v + joint;
}

vec3 around(vec3 v, vec3 axis, float angle) {
	return mix(axis * dot(axis, v), v, cos(angle)) + cross(axis, v) * sin(angle);
}

varying flat float under_cloud;

void vertex() {
	under_cloud = mix(1.0, cloud_shadow(MODEL_MATRIX[3].xz), 0.6);
	float part = floor(UV2.x + 0.5);
	paint = UV2.y;
	body = VERTEX;
	facing = NORMAL;
	team = COLOR.rgb;
	enemy = enemy_of(COLOR.a);
	country = country_of(COLOR.a);
	burnt = INSTANCE_CUSTOM.a;
	sight = fog_of(MODEL_MATRIX[3].xyz).y;
	mist = mist_worn(MODEL_MATRIX[3].xyz);
	far = smoothstep(110.0, 330.0, distance(CAMERA_POSITION_WORLD, MODEL_MATRIX[3].xyz));
	if (walks > 0.5) {
		// The legs swing against each other, the knee bends while its leg comes forward, and the body turns to the target.
		float stride = INSTANCE_CUSTOM.z, go = step(0.0, stride);
		if (part >= 4.0 && part < 8.0) {
			float leg = part < 6.0 ? 0.0 : PI;
			vec3 hip = part < 6.0 ? joints[0] : joints[2], knee = part < 6.0 ? joints[1] : joints[3];
			float swing = go * 0.62 * sin(stride + leg), bend = go * 0.85 * max(0.0, cos(stride + leg));
			if (part == 5.0 || part == 7.0) { VERTEX = bent(VERTEX, knee, bend); NORMAL.yz = turned(NORMAL.yz, bend); }
			VERTEX = bent(VERTEX, hip, -swing);
			NORMAL.yz = turned(NORMAL.yz, -swing);
		} else if (part == 8.0 || part == 10.0) {
			VERTEX = bent(VERTEX, joints[int(part) - 4], stride + 1.0);
			NORMAL.yz = turned(NORMAL.yz, stride + 1.0);
		} else {
			if (part > 8.0) {
				vec3 middle = joints[int(part) - 4], axis = normalize(axle);
				VERTEX = around(VERTEX - middle, axis, 1.7 * TIME) + middle;
				NORMAL = around(NORMAL, axis, 1.7 * TIME);
			}
			float aim = clamp(INSTANCE_CUSTOM.x, -1.2, 1.2);
			VERTEX.xz = turned(VERTEX.xz, aim);
			NORMAL.xz = turned(NORMAL.xz, aim);
			VERTEX.z -= recoil * INSTANCE_CUSTOM.y * smoothstep(0.9, 1.5, VERTEX.y);
		}
		VERTEX.y += go * 0.045 * abs(sin(stride));
	} else if (strides > 0.5 && part >= 4.0 && part < 8.0) {
		// Two legs across from each other swing forward while the other two carry.
		float going = floor(INSTANCE_CUSTOM.z / 10.0) / 8.0, step_at = mod(INSTANCE_CUSTOM.z, 10.0) + (part == 4.0 || part == 7.0 ? 0.0 : PI);
		float swing = going * 0.30 * sin(step_at);
		VERTEX = bent(VERTEX, joints[int(part) - 4], -swing);
		VERTEX.y += going * 0.9 * max(0.0, cos(step_at));
		NORMAL.yz = turned(NORMAL.yz, -swing);
	} else if (part >= 8.0) {
		vec3 mast = joints[int(part) - 8];
		float spun = INSTANCE_CUSTOM.z * (mod(part, 2.0) < 0.5 ? 1.0 : -1.0);
		if (spin_forward > 0.5) VERTEX.xy = turned(VERTEX.xy - mast.xy, spun) + mast.xy; // engines on a wing
		else VERTEX.xz = turned(VERTEX.xz - mast.xz, spun) + mast.xz;
	} else if (part >= 4.0) {
		// Wings: each beats around its hinge, and the tip comes a little later.
		float side = part < 6.0 ? 1.0 : -1.0, beat = INSTANCE_CUSTOM.z, tip = side * flaps * 1.15 * sin(beat - 0.95), root = side * flaps * sin(beat);
		vec3 hinge = joints[4] * vec3(side, 1.0, 1.0), wrist = joints[5] * vec3(side, 1.0, 1.0);
		if (part == 5.0 || part == 7.0) { VERTEX.xy = turned(VERTEX.xy - wrist.xy, -tip) + wrist.xy; NORMAL.xy = turned(NORMAL.xy, -tip); }
		VERTEX.xy = turned(VERTEX.xy - hinge.xy, -root) + hinge.xy;
		NORMAL.xy = turned(NORMAL.xy, -root);
	} else if (part == 1.0 || part == 2.0) {
		if (part == 2.0) VERTEX.z -= recoil * INSTANCE_CUSTOM.y;
		if (part == 2.0) VERTEX.y += lifts * INSTANCE_CUSTOM.y;
		VERTEX -= ring;
		VERTEX.xz = turned(VERTEX.xz, INSTANCE_CUSTOM.x);
		VERTEX += ring;
		NORMAL.xz = turned(NORMAL.xz, INSTANCE_CUSTOM.x);
		TANGENT.xz = turned(TANGENT.xz, INSTANCE_CUSTOM.x);
		BINORMAL.xz = turned(BINORMAL.xz, INSTANCE_CUSTOM.x);
	} else if (part == 3.0) {
		vec3 v = VERTEX - axle;
		if (spin_forward > 0.5) {
			v.xy = turned(v.xy, INSTANCE_CUSTOM.z);
			NORMAL.xy = turned(NORMAL.xy, INSTANCE_CUSTOM.z);
		} else {
			v.xz = turned(v.xz, INSTANCE_CUSTOM.z);
			NORMAL.xz = turned(NORMAL.xz, INSTANCE_CUSTOM.z);
		}
		VERTEX = v + axle;
	}
	if (strides > 0.5 && (part < 4.0 || part > 7.0)) VERTEX.y += floor(INSTANCE_CUSTOM.z / 10.0) / 8.0 * 0.12 * abs(sin(INSTANCE_CUSTOM.z));
}

float within(float value, float from, float to) { return step(from, value) * step(value, to); }

// The models carry little team paint, too little to see from the normal height. This adds broad stripes where
// the crew would paint them. It goes by the place on the model, so all levels of detail wear the same stripes.
float stripes(vec3 at, vec3 way) {
	float wide = abs(at.x), up = step(0.35, way.y);
	if (kind == 0) {
		float fenders = up * within(at.y, 1.2, 1.9) * step(1.72, wide);
		float skirts = step(0.6, abs(way.x)) * step(2.2, wide) * within(at.y, 0.95, 1.45);
		float turret = step(1.9, at.y) * step(at.z, -0.9);
		return max(max(fenders, skirts), turret);
	}
	if (kind == 1) {
		float pods = step(1.35, at.y) * within(wide, 0.62, 1.3) * step(-1.6, at.z);
		float stern = step(at.z, -1.9);
		return max(pods, stern);
	}
	if (kind == 3) return 0.0;
	float roofs = up * step(4.6, at.y);
	float sheer = step(0.5, abs(way.x)) * within(at.y, 2.3, 3.5) * step(1.6, wide);
	return max(roofs, sheer);
}

void fragment() {
	// An enemy who leaves sight dissolves, grain by grain. Own units are always in sight.
	float grain = fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715))));
	if (enemy > 0.5 && sight < 0.55 && grain > sight * 1.8) discard;
	vec4 colour = texture(colour_map, UV);
	vec4 detail = texture(detail_map, UV);
	float bright = dot(colour.rgb, vec3(0.3, 0.6, 0.1));
	float pale = smoothstep(mix(0.16, 0.045, fine), mix(0.34, 0.075, fine), min(min(colour.r, colour.g), colour.b)); // paint, not rubber, glass or steel
	pale *= 1.0 - fine * smoothstep(0.45, 0.66, (colour.r - colour.b) / max(colour.r, 0.01)); // skin, wood and dust are no paint
	// Paint in the colour of the army that the model was made for.
	float own = house == 0 ? colour.b - 1.35 * max(colour.r, colour.g * 0.8) : house == 1 ? colour.r - 1.7 * max(colour.g, colour.b) : (colour.g - 1.25 * colour.r) * 2.0;
	if (walks > 0.5 && house == 1) own *= step(1.71, body.y); // the helmet, not the face
	if (house == 1) own -= fine * step(0.1, colour.a); // embers and lamps are no paint
	float trim = max(max(step(0.5, paint), pale * stripes(body, facing)), kind == 3 ? smoothstep(0.015, 0.06, own) : 0.0);
	// Both sides use the same models. Blue keeps a white hull; red paints the whole hull, so nobody mixes them up.
	vec3 white = colour.rgb * mix(vec3(0.68, 0.71, 0.76), vec3(0.48, 0.59, 0.82), kind == 2 ? 0.3 * far : far);
	// The square brings out panel lines and wear, which plain colour would hide.
	float worn = 0.16 + 1.15 * min(bright * bright, 0.55);
	vec3 blue = team * worn + 0.02;
	vec3 red = mix(colour.rgb * vec3(0.55, 0.40, 0.36), team * worn * 0.95 + 0.012, pale);
	vec3 dark = mix(red, kind == 2 ? team * 0.95 : vec3(0.035, 0.030, 0.030), step(0.5, paint));
	if (kind == 2) { // a lighter deck, which stands out from dark water
		white *= mix(1.5, 1.0, pale);
		dark *= mix(1.7, 1.0, max(pale, step(0.5, paint)));
	}
	if (kind == 3) {
		if (house == 0) dark = mix(red, team * worn + 0.02, trim);
		else {
			// These hulls have dark, strong colours of their own. Only the paint of the army changes.
			white = colour.rgb;
			blue = team * (0.30 + 1.6 * min(bright, 0.5));
			dark = mix(colour.rgb, team * (0.30 + 1.9 * min(bright, 0.5)), trim);
		}
	}
	if (walks > 0.5) { white *= 1.8; blue = mix(blue, team, 0.45) * 2.0; dark *= 1.7; } // small figures need stronger colours
	vec3 painted = mix(mix(white, blue, trim), dark, enemy);
	if (country < 9.5) {
		// The hull wears the coat of its country, both sides alike. The marks say whose side it is on.
		float coarse = kind == 2 ? 2.6 : 1.0;
		vec3 coat = coat_of(country, body, facing, coarse, far) * mix(0.30 + 1.25 * min(bright, 0.75), 0.06 + 1.38 * min(bright, 0.85), fine);
		coat = mix(colour.rgb * (walks > 0.5 ? vec3(1.25) : vec3(0.62, 0.62, 0.60)), coat, pale);
		if (kind == 2) coat *= mix(1.5, 1.0, pale);
		vec3 mark = side_mark(team, enemy, body, coarse, far) * mix(0.46 + 1.25 * min(bright * bright, 0.55), 0.13 + 1.18 * min(bright, 0.75), fine) + 0.02;
		painted = mix(coat, mark, trim) * (walks > 0.5 ? 2.3 : 1.15);
	}
	painted = mix(painted, vec3(0.012, 0.010, 0.009) + vec3(0.055, 0.036, 0.026) * colour.rgb, burnt);
	if (weather.y + weather.z > 0.0) painted = powdered(painted, facing.y, (1.0 - 0.75 * trim) * (1.0 - burnt) * (walks > 0.5 ? 0.15 : 0.42));
	ALBEDO = under_cloud * remembered(painted, max(sight, 0.25)) * (1.0 - mist);
	NORMAL_MAP = vec3(detail.rg, 1.0);
	ROUGHNESS = mix(clamp(detail.b, 0.25, 1.0), 0.95, burnt);
	SPECULAR = 0.5 - 0.4 * burnt;
	METALLIC = detail.a * 0.8 * (1.0 - burnt);
	ROUGHNESS *= 1.0 - 0.45 * weather.x;
	EMISSION = colour.rgb * colour.a * (2.2 + 2.0 * fine * night.x) * (1.0 - burnt) + mist_colour.rgb * mist;
	if (night.x > 0.0) {
		// In the dark a unit keeps a little light of its own, and its marks more, so that nobody has to look for it.
		vec3 lit = lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz);
		EMISSION += painted * (lit + night.x * mix(vec3(0.13, 0.145, 0.17), vec3(0.42), trim)) * (1.0 - 0.7 * burnt);
	}
}
