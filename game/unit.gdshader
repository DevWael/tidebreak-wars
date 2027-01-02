shader_type spatial;
#include "res://light_around.gdshaderinc"
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://cloud_shade.gdshaderinc"
#include "res://paint.gdshaderinc"
#include "res://unit_dirt.gdshaderinc"
#include "res://hull_wet.gdshaderinc"
#include "res://unit_skin.gdshaderinc"

// One material for each model. UV2.x: 0 hull, 1 turret, 2 barrel, 3 fan or radar, 4 to 7 the legs of a machine or the
// wings of a bird, 8 and more rotors that turn around their own mast. UV2.y: from 0.5 on team paint, and what it is made of: unit_skin.gdshaderinc. Soldiers have soldier.gdshader.
// 20 to 43 wheels, 50 the belts of tracks, from 64 on aerials on the hull and from 80 on the turret, from 100 on what hangs from the turret: the rest of
// these numbers is how far a corner is from its foot, in m. tools/blender/rolls.py writes them, game/UnitModels.Weight.cs tells what they do: twice a
// whole number over COLOR.r and .g (how far each side has rolled), .b (how an aerial bends), INSTANCE_CUSTOM.y and .a (how the body leans over its
// wheels), and 32 times one over COLOR.a (how high it stands on its springs, and how the front wheels steer).
// 110 to 117 what moves by itself on the hull, and from 120 on the same on the turret: hatches, drums, tools. tools/blender/limbs.py writes them.
// 130 and more what hangs under the wings of a jet and leaves with its shots, the first one first: tools/blender/stores.py. How many are gone lies twice over COLOR.b.
// Which one of all units it is lies in 16 steps over that and 8 times over INSTANCE_CUSTOM.x: what it remembers is in the picture "tells", docs/alive.md.
uniform sampler2D colour_map : source_color, filter_linear_mipmap_anisotropic; // A: glow
uniform sampler2D detail_map : filter_linear_mipmap_anisotropic;               // normal, normal, roughness, metal
uniform int kind; // 0 tank, 1 hovercraft, 2 ship: these wear painted stripes. 3 anything else: only its own paint is team colour
uniform int house; // the paint that the model comes with and that becomes the team colour: 0 blue, 1 red, 2 teal
uniform vec3 joints[8]; // the hips of a machine on legs, the hinges of wings, or the masts of the rotors
uniform float fine; // 1: a model of tools/blender. Its shade is baked in, so paint may be darker than on the others and is still paint
uniform vec3 ring;
uniform vec3 axle;
uniform float recoil;
uniform float spin_forward; // 1: spins around the length of the unit, 0: around the mast
uniform float strides; // 1: a machine on four legs, parts 4 to 7, each with a hip in joints. INSTANCE_CUSTOM.z tells its stride: game/UnitModels.Walks.cs
uniform vec3 knee; // of such a machine: where the knee and the ankle of its left front leg are. The others have them mirrored
uniform vec3 ankle;
uniform float steps_wide; // and how far a foot goes ahead and back, in m of the file
uniform float lifts; // how far the second part rises when it opens, in m: INSTANCE_CUSTOM.y says how far it has
uniform float size = 1.0; // how much larger than its file it is drawn
uniform float pivot; // the height of the line around which the body leans, in m
uniform vec4 wheels[24]; // where each one is, and how often it turns in one round of the way
uniform float steers[24];
uniform float round_way = 32.0; // m
uniform vec4 burns_at = vec4(0.0, 2.0, 0.0, 0.3); // where its flames stand, in m, and one over how far their heat reaches
uniform float half_way = 1.0; // how far the last wheel is from the middle
uniform vec4 limb_at[8]; // the hinge, and what moves it: 0 the hatch, 1 it turns round, 2 the tool, 3 a head: 0 is ahead, and above a half it looks to the other side
uniform vec4 limb_way[8]; // around what, and how far, in radians
uniform vec4 swing; // of an aircraft: where its wing begins beside the hull, where the tip is, how far the tip bends up, and how far one goes up when the other goes down. 0: it has none
// COLOR.r, .g and INSTANCE_CUSTOM.y then tell how it is steered, in pairs of six bits: docs/sky-alive.md
uniform vec3 folding; // where its leg hangs, y and z, and how far it folds back in flight, in radians: with the claws on it
uniform float flaps; // how far the wings of a bird beat. Its parts 4 and 5 are the right wing and its tip, 6 and 7 the left one

varying flat vec3 team;
varying flat vec3 rim; // the thin edge of light, and at night half the light of its lamps. One value for both: a shader has room for 32
// A shader has room for 32 of these, however much each holds. So four numbers share one.
varying flat vec4 whose;
#define enemy whose.x
#define country whose.y // whose paint it wears; 10 is nobody
#define burnt whose.z
#define far whose.w
varying vec4 skin_at;
#define body skin_at.xyz // the place on the model, before anything turns
#define paint skin_at.w
varying vec3 facing; // and the direction it faces
varying flat vec4 seen;
#define sight seen.x
#define mist seen.y
#define under_cloud seen.z
#define ran seen.w // on the belt of a track: how far it has run, in m. Below 0 on everything else
varying flat vec4 harm;
#define hurt harm.xy // of one that lives: how badly, 0 to 1, and which of four ways its marks lie
#define soaked harm.z // how wet it still is, up to the height in dirt.w
#define one_of harm.w // another number for each unit
varying flat vec4 dirt; // mud, dust, snow, and how high the water stood, in m

vec2 turned(vec2 v, float angle) {
	float s = sin(angle), c = cos(angle);
	return vec2(c * v.x + s * v.y, c * v.y - s * v.x);
}

vec3 bent(vec3 v, vec3 joint, float angle) {
	v -= joint;
	v.yz = turned(v.yz, angle);
	return v + joint;
}

float whole(float value) { return floor(value * 0.5 + 0.00001); } // what lies over a number: UnitModels.Told
float minus(float value, float room) { return value < room * 0.5 ? value : value - room; }

varying vec4 around;

void vertex() {
	vec4 told = INSTANCE_CUSTOM;
	vec3 over = vec3(whole(COLOR.r), whole(COLOR.g), whole(COLOR.b));
	float more = floor(COLOR.a / 32.0), leans = whole(told.w), rolls = whole(told.y), belongs = UV2.x;
	float rack = floor(over.z / 8192.0); // which open rocket is gone, from 1: game/UnitModels.Racks.cs
	over.z -= 8192.0 * rack;
	if (belongs > 139.5) {
		if (abs(mod(belongs + 0.5, 10.0) + 0.5 - rack) < 0.6) VERTEX = vec3(0.0);
		belongs = belongs < 149.5 ? 1.0 : 0.0;
	} else if (belongs > 129.5) {
		if (belongs - 129.5 < over.z) VERTEX = vec3(0.0); // it was fired
		belongs = 0.0;
	}
	told.y -= 2.0 * rolls;
	told.w -= 2.0 * leans;
	float above = floor(more / 32768.0), slot = floor((told.x + 4.0) / 8.0);
	more -= 32768.0 * above;
	told.x -= 8.0 * slot;
	slot = slot * 16.0 + above;
	vec4 tale = vec4(0.0);
	dirt = vec4(0.0);
	soaked = 0.0;
	one_of = fract(slot * 0.618);
	if (slot > 0.5) {
		ivec2 at = ivec2(int(mod(slot, 64.0)) * 2, int(slot / 64.0));
		dirt = texelFetch(tells, at, 0) * vec4(1.0, 1.0, 1.0, 4.0);
		tale = texelFetch(tells, at + ivec2(1, 0), 0);
		soaked = tale.x;
	}
	float belt = 0.0;
	ran = 0.0;
	under_cloud = mix(1.0, cloud_shadow(MODEL_MATRIX[3].xz), 0.6);
	float part = belongs < 19.5 ? floor(belongs + 0.5) : belongs < 79.5 || abs(belongs - 114.5) < 5.0 ? 0.0 : 1.0;
	paint = UV2.y;
	body = VERTEX;
	facing = NORMAL;
	team = COLOR.rgb - 2.0 * vec3(over.xy, over.z + 8192.0 * rack);
	rim = mix(0.10 + 0.55 * team, night.x > 0.0 ? 0.48 * lamp_of(team) : vec3(0.0), night.x) * mix(1.30, 0.62, night.x) * (1.0 + 0.7 * night.x);
	enemy = enemy_of(mod(COLOR.a, 32.0));
	country = country_of(mod(COLOR.a, 32.0));
	burnt = told.a > 1.005 ? 0.0 : told.a;
	hurt = vec2(0.0);
	if (told.a > 1.005) { float marks = floor((told.a - 1.0) * 32.0); hurt = vec2(floor(marks / 4.0) / 7.0, mod(marks, 4.0)); }
	sight = fog_of(MODEL_MATRIX[3].xyz).y;
	mist = mist_worn(MODEL_MATRIX[3].xyz);
	far = smoothstep(110.0, 330.0, distance(CAMERA_POSITION_WORLD, MODEL_MATRIX[3].xyz));
	if (belongs > 109.5) {
		// It turns around its own hinge first, and then with what it sits on.
		int n = int(mod(belongs + 0.5, 10.0));
		vec4 hinge = limb_at[n], way = limb_way[n];
		float angle = way.w * (hinge.w > 3.5 ? (hinge.w < 4.5 ? minus(mod(over.x, 64.0), 64.0) : hinge.w < 5.5 ? minus(floor(over.x / 64.0), 64.0) : hinge.w < 6.5 ? max(0.0, minus(mod(over.y, 64.0), 64.0)) : hinge.w > 7.5 ? 0.0 : minus(mod(rolls, 64.0), 64.0)) / 31.0 : hinge.w < 0.5 ? tale.y : hinge.w < 1.5 ? tale.z : hinge.w < 2.5 ? tale.w : (tale.w > 0.5 ? tale.w - 1.0 : tale.w) * 2.0), s = sin(angle), c = cos(angle);
		mat3 round_it;
		round_it[0] = vec3(c + way.x * way.x * (1.0 - c), way.y * way.x * (1.0 - c) + way.z * s, way.z * way.x * (1.0 - c) - way.y * s);
		round_it[1] = vec3(way.x * way.y * (1.0 - c) - way.z * s, c + way.y * way.y * (1.0 - c), way.z * way.y * (1.0 - c) + way.x * s);
		round_it[2] = vec3(way.x * way.z * (1.0 - c) + way.y * s, way.y * way.z * (1.0 - c) - way.x * s, c + way.z * way.z * (1.0 - c));
		VERTEX = round_it * (VERTEX - hinge.xyz) + hinge.xyz;
		NORMAL = round_it * NORMAL; TANGENT = round_it * TANGENT; BINORMAL = round_it * BINORMAL;
		if (folding.z > 0.0 && (hinge.w > 7.5 || abs(hinge.w - 6.0) < 0.5)) {
			float folds = max(0.0, -minus(mod(over.y, 64.0), 64.0)) / 31.0 * folding.z;
			VERTEX.yz = turned(VERTEX.yz - folding.xy, -folds) + folding.xy; NORMAL.yz = turned(NORMAL.yz, -folds);
		}
	}
	if (strides > 0.5 && part >= 4.0 && part < 8.0) {
		// Each foot holds the ground while the body goes over it, and then swings ahead. Hip, knee and ankle follow from where it stands, also when the body leans.
		float gait = floor(told.z / 10.0), phase = mod(told.z, 10.0) / TAU, goes = mod(gait, 9.0) / 8.0, turns = floor(gait / 9.0);
		if (turns > 2.5) turns -= 5.0;
		vec3 hip = joints[int(part) - 4], side = vec3(sign(hip.x), 1.0, sign(hip.z)), k = knee * side, a = ankle * side, t = a;
		float much = min(1.0, goes + 0.5 * abs(turns));
		if (much > 0.0) {
			float at_ = fract(phase + (part == 4.0 || part == 7.0 ? 0.0 : 0.5)), back = at_ < 0.6 ? 1.0 - at_ / 0.3 : -cos((at_ - 0.6) / 0.4 * PI);
			vec2 way = vec2(0.0, goes) + 0.5 * turns * vec2(a.z, -a.x) / length(a.xz);
			t.xz += way / max(1.0, length(way)) * steps_wide * back;
			t.y += much * steps_wide * 0.55 * max(0.0, sin((at_ - 0.6) / 0.4 * PI)) * step(0.6, at_);
			t.y -= goes * 0.12 * abs(sin(told.z));
		} else {
			// It stands: now and then one of the four is put down anew.
			float own = phase * 4.0 - (part - 4.0);
			if (own > 0.0 && own < 1.0) t += vec3(0.16 * side.x * sin(own * TAU), 0.42 * sin(own * PI), 0.0) * steps_wide;
		}
		vec2 lean = vec2(minus(mod(leans, 1024.0), 1024.0), minus(rolls, 1024.0)) * 0.0004;
		t.y -= (pivot + minus(mod(more, 256.0), 256.0) * 0.001) / size;
		t.yz = turned(t.yz, lean.x);
		t.xy = turned(t.xy, lean.y);
		t.y += pivot / size;
		vec2 out_ = a.xz - hip.xz, goes_out = t.xz - hip.xz;
		float far_ = length(out_), far_now = max(length(goes_out), 0.01);
		out_ /= far_; goes_out /= far_now;
		// In the plane of the leg: how far out, and how high over the hip.
		vec2 k_ = vec2(dot(k.xz - hip.xz, out_), k.y - hip.y), a_ = vec2(far_, a.y - hip.y), t_ = vec2(far_now, t.y - hip.y);
		float thigh = length(k_), shin = length(a_ - k_), d = min(length(t_), (thigh + shin) * 0.999);
		t_ = normalize(t_);
		float along = (thigh * thigh - shin * shin + d * d) / (2.0 * d);
		vec2 bends = t_ * along + vec2(-t_.y, t_.x) * sqrt(max(0.0, thigh * thigh - along * along)), ends = t_ * d;
		vec3 rel = VERTEX - hip;
		vec2 v = vec2(dot(rel.xz, out_), rel.y), n = vec2(dot(NORMAL.xz, out_), NORMAL.y);
		float beside = dot(rel.xz, vec2(-out_.y, out_.x)), n_beside = dot(NORMAL.xz, vec2(-out_.y, out_.x));
		bool below = dot(v - k_, normalize(normalize(k_) + normalize(a_ - k_))) > 0.0;
		vec2 from = normalize(below ? a_ - k_ : k_), to = normalize(below ? ends - bends : bends);
		vec2 by = vec2(dot(from, to), from.x * to.y - from.y * to.x);
		vec2 moved = below ? v - k_ : v;
		moved = vec2(by.x * moved.x - by.y * moved.y, by.y * moved.x + by.x * moved.y) + (below ? bends : vec2(0.0));
		n = vec2(by.x * n.x - by.y * n.y, by.y * n.x + by.x * n.y);
		vec3 leg = hip + vec3(goes_out.x * moved.x - goes_out.y * beside, moved.y, goes_out.y * moved.x + goes_out.x * beside);
		// What is below the ankle stands flat.
		float sole = below ? smoothstep(a.y + 0.25, a.y - 0.05, VERTEX.y) : 0.0;
		VERTEX = mix(leg, VERTEX - a + t, sole);
		NORMAL = normalize(mix(vec3(goes_out.x * n.x - goes_out.y * n_beside, n.y, goes_out.y * n.x + goes_out.x * n_beside), NORMAL, sole));
		VERTEX.y += goes * 0.12 * abs(sin(told.z));
	} else if (part >= 8.0) {
		vec3 mast = joints[int(part) - 8];
		float spun = told.z * (mod(part, 2.0) < 0.5 ? 1.0 : -1.0);
		if (spin_forward > 0.5) VERTEX.xy = turned(VERTEX.xy - mast.xy, spun) + mast.xy; // engines on a wing
		else VERTEX.xz = turned(VERTEX.xz - mast.xz, spun) + mast.xz;
	} else if (part >= 4.0) {
		// Wings: each beats around its hinge, and the tip comes a little later.
		float side = part < 6.0 ? 1.0 : -1.0, beat = told.z, tip = side * flaps * 1.15 * sin(beat - 0.95), root = side * flaps * sin(beat);
		vec3 hinge = joints[4] * vec3(side, 1.0, 1.0), wrist = joints[5] * vec3(side, 1.0, 1.0);
		if (part == 5.0 || part == 7.0) { VERTEX.xy = turned(VERTEX.xy - wrist.xy, -tip) + wrist.xy; NORMAL.xy = turned(NORMAL.xy, -tip); }
		VERTEX.xy = turned(VERTEX.xy - hinge.xy, -root) + hinge.xy;
		NORMAL.xy = turned(NORMAL.xy, -root);
	} else if (part == 1.0 || part == 2.0) {
		if (part == 2.0) VERTEX.z -= recoil * told.y;
		if (part == 2.0) VERTEX.y += lifts * told.y;
		VERTEX -= ring;
		VERTEX.xz = turned(VERTEX.xz, told.x);
		VERTEX += ring;
		NORMAL.xz = turned(NORMAL.xz, told.x);
		TANGENT.xz = turned(TANGENT.xz, told.x);
		BINORMAL.xz = turned(BINORMAL.xz, told.x);
	} else if (part == 3.0) {
		vec3 v = VERTEX - axle;
		if (spin_forward > 0.5) {
			v.xy = turned(v.xy, told.z);
			NORMAL.xy = turned(NORMAL.xy, told.z);
		} else {
			v.xz = turned(v.xz, told.z);
			NORMAL.xz = turned(NORMAL.xz, told.z);
		}
		VERTEX = v + axle;
	}
	if (swing.y > 0.0) {
		float at_x = part >= 8.0 ? joints[int(part) - 8].x : VERTEX.x, out_ = clamp((abs(at_x) - swing.x) / (swing.y - swing.x), 0.0, 1.3), bends = (minus(floor(over.y / 64.0), 64.0) * swing.z + minus(floor(rolls / 64.0), 64.0) * swing.w * sign(at_x)) / 31.0;
		VERTEX.y += bends * out_ * out_;
		NORMAL.x -= NORMAL.y * sign(at_x) * 2.0 * bends * out_ / (swing.y - swing.x);
	}
	if (strides > 0.5 && (part < 4.0 || part > 7.0)) VERTEX.y += mod(floor(told.z / 10.0), 9.0) / 8.0 * 0.12 * abs(sin(told.z));
	if (belongs > 63.5 && belongs < 109.5) {
		// It stays behind at its end. The turret has turned already.
		float high = belongs >= 99.5 ? belongs - 100.0 : belongs >= 79.5 ? belongs - 80.0 : belongs - 64.0;
		vec2 bends = vec2(minus(mod(over.z, 64.0), 64.0) * 0.0156, minus(floor(over.z / 64.0), 128.0) * 0.0078);
		VERTEX.xz += bends * (belongs >= 99.5 ? high * 0.45 : high * high * 0.32);
	} else if (belongs > 19.5 && belongs < 63.5) {
		float at_z = belongs < 49.5 ? wheels[int(belongs - 19.5)].z : VERTEX.z;
		ran = (VERTEX.x > 0.0 ? over.x : over.y) * round_way / 4096.0;
		if (belongs < 49.5) {
			int n = int(belongs - 19.5);
			vec4 wheel = wheels[n];
			float turns = -ran / round_way * wheel.w * TAU, aside = minus(floor(more / 256.0), 128.0) * 0.0125 * steers[n];
			vec3 middle = vec3(VERTEX.x > 0.0 ? wheel.x : -wheel.x, wheel.yz);
			VERTEX -= middle;
			VERTEX.yz = turned(VERTEX.yz, turns); NORMAL.yz = turned(NORMAL.yz, turns); TANGENT.yz = turned(TANGENT.yz, turns); BINORMAL.yz = turned(BINORMAL.yz, turns);
			VERTEX.xz = turned(VERTEX.xz, aside); NORMAL.xz = turned(NORMAL.xz, aside); TANGENT.xz = turned(TANGENT.xz, aside); BINORMAL.xz = turned(BINORMAL.xz, aside);
			VERTEX += middle;
		} else belt = over.x + over.y > 0.0 ? 1.0 : 0.0;
		// The whole unit leans with its body. What runs on the ground is put back.
		vec2 lean = vec2(minus(mod(leans, 1024.0), 1024.0), minus(rolls, 1024.0)) * 0.0004;
		VERTEX.y -= (pivot + minus(mod(more, 256.0), 256.0) * 0.001) / size;
		VERTEX.yz = turned(VERTEX.yz, lean.x); NORMAL.yz = turned(NORMAL.yz, lean.x);
		VERTEX.xy = turned(VERTEX.xy, lean.y); NORMAL.xy = turned(NORMAL.xy, lean.y);
		VERTEX.y += pivot / size;
		// Each wheel gives way to what it rolls over: the ground is the same when it stands, and a round of the way ends as it began.
		float rolls_on = (ran + at_z * size) / round_way * TAU;
		if (belongs < 49.5 && abs(at_z) < half_way * 0.9) VERTEX.y += (0.013 * sin(10.0 * rolls_on) + 0.010 * sin(17.0 * rolls_on + 1.0) + 0.007 * sin(29.0 * rolls_on + 2.0)) / size;
		// The row of wheels follows the ground between front and back.
		float out_there = clamp(at_z / half_way, -1.15, 1.15);
		VERTEX.y += minus(floor(leans / 1024.0), 32.0) * 0.03 * out_there * out_there / size;
	}
	if (belt < 0.5) ran = -1.0;
	// What the place does to the light. Low parts have more of it, and what flies over the houses none.
	around = mix(light_around(MODEL_MATRIX[3].xz), vec4(0.0, 0.0, 0.0, 1.0), max(0.55 * smoothstep(0.5, 5.0, body.y), smoothstep(16.0, 26.0, MODEL_MATRIX[3].y)));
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
#ifdef SIGNS
	// A sign lies on the paint and has no piece of the two pictures: its place is one in the picture of all signs.
	int made = made_of(paint);
	const bool known = true, sign_here = true;
	if (made == 15 && country > 9.5) discard;
	vec2 at_ = UV;
	if (made == 14) at_.x += floor(fract(one_of + 0.37 * floor(UV.y * 8.0)) * 8.0) / 8.0;
	if (made == 15) at_ += vec2(mod(floor(country + 0.5), 8.0), floor(floor(country + 0.5) / 8.0)) / 8.0;
	vec4 sign_ = texture(signs_map, at_), colour = vec4(0.66, 0.67, 0.68, 0.0), detail = vec4(0.5, 0.5, 0.62, 0.0);
#else
	vec4 colour = texture(colour_map, UV);
	vec4 detail = texture(detail_map, UV);
	int made = made_of(paint);
	bool known = made > 0 && made < 16;
	const bool sign_here = false;
	const vec4 sign_ = vec4(0.0);
#endif
	if (!known) made = detail.a > 0.22 ? 2 : min(min(colour.r, colour.g), colour.b) > 0.08 ? 1 : 5;
	bool paint_here = made == 1 || sign_here;
	// From near: relief, grain and chips, which no picture of a whole machine has room for.
	float wide_ = length(fwidth(body)) * size, near_ = (1.0 - smoothstep(0.02, 0.07, wide_)) * (1.0 - burnt), wear = known && paint_here ? detail.a : 0.0;
	vec4 fine_skin = vec4(0.5, 0.5, 0.42, 0.5);
	vec3 normal_ = NORMAL;
	if (near_ > 0.0 && made != 7 && colour.a < 0.1) {
		vec3 across, along;
		fine_skin = skin_of(body * size, facing, made, one_of, across, along);
		NORMAL = normal_ = bumped(NORMAL, body * size, VERTEX, (across * (fine_skin.r - 0.5) + along * (fine_skin.g - 0.5)) * -1.25 * near_ * (made == 1 || sign_here ? 0.8 : made == 5 ? 0.6 : 1.0));
	}
#ifdef SIGNS
	// Only the paint of a sign is there. Soot and oil thin out in grains as large as those of the skin.
	if (sign_.a < 0.5 + 1.7 * (fine_skin.b - 0.42)) discard;
#endif
	if (near_ > 0.0 && made == 7 && known && colour.a > 0.2 && colour.r > 1.25 * colour.b) colour.rgb *= mix(1.0, room_behind(body * size, facing, VERTEX, normalize(NORMAL)) * min(0.30 / (colour.a * colour.a), 1.0), near_); // lit windows have a room
	float links = 1.0;
	if (ran > -0.5) {
		// The links run around: where one is on its way follows from the direction in which the belt looks there.
		float along = (body.z * facing.y - body.y * facing.z) * size - ran, link = abs(fract(along * 6.0) - 0.5) * 2.0;
		float sharp = 1.0 - smoothstep(0.25, 0.9, fwidth(along) * 6.0);
		links = mix(1.0, mix(0.4, 2.2, smoothstep(0.30, 0.55, link)), sharp * (1.0 - smoothstep(0.5, 0.8, abs(facing.x))));
	}
	if (known) colour.rgb *= 1.05 + 0.27 * smoothstep(0.04, 0.38, far); // what runs down and flakes off makes it darker, and from afar the coat of its side has to be as clear as before
	float bright = dot(colour.rgb, vec3(0.3, 0.6, 0.1));
	float pale = smoothstep(mix(0.16, 0.045, fine), mix(0.34, 0.075, fine), min(min(colour.r, colour.g), colour.b)); // paint, not rubber, glass or steel
	pale *= 1.0 - fine * smoothstep(0.45, 0.66, (colour.r - colour.b) / max(colour.r, 0.01)); // skin, wood and dust are no paint
	// Paint in the colour of the army that the model was made for.
	float own = house == 0 ? colour.b - 1.35 * max(colour.r, colour.g * 0.8) : house == 1 ? colour.r - 1.7 * max(colour.g, colour.b) : (colour.g - 1.25 * colour.r) * 2.0;
	if (house == 1) own -= fine * step(0.1, colour.a); // embers and lamps are no paint
	float trim = max(max(step(0.5, paint), pale * stripes(body, facing)), kind == 3 && !known ? smoothstep(0.015, 0.06, own) : 0.0);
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
	vec3 painted = mix(mix(white, blue, trim), dark, enemy);
	if (country < 9.5) {
		// The hull wears the coat of its country, both sides alike. The marks say whose side it is on.
		float coarse = kind == 2 ? 2.6 : 1.0;
		vec3 coat = coat_of(country, body, facing, coarse, far) * mix(0.30 + 1.25 * min(bright, 0.75), 0.06 + 1.34 * min(bright, 1.0), fine);
		coat = mix(colour.rgb * vec3(0.62, 0.62, 0.60), coat, pale);
		coat = mix(coat, (0.10 + 1.7 * dot(coat, vec3(0.3, 0.6, 0.1))) * mix(vec3(dot(team, vec3(0.3, 0.6, 0.1))), team, 0.85) + 0.02, mix(0.54, 0.22, smoothstep(0.25, 0.60, dot(team, vec3(0.3, 0.6, 0.1)))) * far * pale) + 0.030 * far * pale; // from the usual height the whole hull has a breath of its side
		if (kind == 2) coat *= mix(1.5, 1.0, pale);
		vec3 mark = side_mark(team, enemy, body, coarse, far) * mix(0.46 + 1.25 * min(bright * bright, 0.55), 0.06 + 1.10 * min(bright, 1.0), fine) + 0.02;
		painted = mix(coat, mark, trim) * mix(1.15, (1.42 + 0.16 * trim) * mix(1.40, 1.0, smoothstep(0.05, 0.22, dot(team, vec3(0.3, 0.6, 0.1)))), far); // dark paint is lifted from afar, or it sinks into burnt ground
	}
	painted *= links * mix(1.0, mix(0.70, 1.14, smoothstep(-0.1, 0.8, facing.y)) * mix(0.42, 1.0, smoothstep(0.1, 1.7, body.y)), far); // light on what the sky sees and shade on the sides: so one hull ends where the next begins
	// The sky lies on the roofs: dark paint is lifted there, and a hull in the colour of the ground stands out of its own shade. UnderUnits.cs has the other half of it.
	// From the usual height a roof is told by its side more than by its coat: dark green on a meadow, and mint on the white of Russia in the snow. What is white gets a little darker for it, or it could have no colour.
	float gloomy = dot(painted, vec3(0.3, 0.6, 0.1)), roof = smoothstep(0.35, 0.9, facing.y) * smoothstep(0.7, 2.0, body.y * size) * (1.0 - burnt), high_up = smoothstep(0.10, 0.50, far);
	float deep = dot(team, vec3(0.3, 0.6, 0.1));
	vec3 hue = team / max(deep, 0.02) * mix(0.28, 1.0, smoothstep(0.02, 0.16, deep)); // purple stays deep, or it is taken for pink
	painted = mix(painted, min(gloomy, 0.36) * min(hue, vec3(3.2)), (country < 9.5 ? 0.62 : 0.30) * roof * high_up * pale * (1.0 - trim)) * (1.0 + 2.1 * far * roof * smoothstep(0.24, 0.03, gloomy));
	// From near rubber is black, and bare iron cool and a little lighter than the brown of the dirt, so that tyre, rim, deck and gun part from each other.
	if (known && !sign_here && made == 5) painted = mix(painted, vec3(0.80, 0.86, 0.94) * dot(painted, vec3(0.3, 0.6, 0.1)), 1.0 - far);
	if (known && !sign_here && made == 2) painted = mix(painted, mix(painted, vec3(0.94, 1.0, 1.10) * dot(painted, vec3(0.3, 0.6, 0.1)), 0.5) * 1.22 + vec3(0.010, 0.011, 0.013), 1.0 - far);
	float glows = 0.0, chipped = 0.0;
	if (near_ > 0.0 || wear > 0.0 || sign_here) {
		float tone = (fine_skin.a - 0.5) * near_;
		painted *= 1.0 + tone * (made == 1 || sign_here ? 1.5 : made == 6 ? 0.7 : 2.0);
		// The crew's paint is thinner than that of the works, and goes with it.
		if (sign_here) painted = sign_.rgb * 0.80 * (1.0 + 1.5 * tone);
		// Edges, steps and where hands go lose their paint, and the middle of a plate hardly any: first down to the primer, then to the steel.
		float from = mix(0.84, 0.20, smoothstep(0.08, 0.85, wear)), soft = 0.02 + 0.10 * (1.0 - near_);
		chipped = paint_here ? mix(wear * wear * 0.40 * (1.0 - 0.9 * smoothstep(0.04, 0.38, far)), smoothstep(from - soft, from + soft, fine_skin.b), near_) : 0.0;
		float primer = paint_here ? smoothstep(from - 0.10, from - 0.06, fine_skin.b) * near_ * smoothstep(0.05, 0.3, wear + trim * 0.0) : 0.0;
		painted = mix(painted, vec3(0.082, 0.042, 0.029), 0.75 * primer);
		painted = mix(painted, vec3(0.270, 0.258, 0.240) * (1.0 + 2.0 * tone), chipped);
	}
	if (known && made == 6) painted = vec3(1.0, 0.60, 0.17) * (0.10 + 1.25 * bright) * (1.0 + 0.7 * (fine_skin.a - 0.5) * near_); // gold and brass: their colour is that of what they mirror
	// The marks of an old wound and of a fire come from the same two looks.
	vec2 lumps = vec2(0.5), lumps_fine = vec2(0.5);
	if (hurt.x > 0.0 || burnt > 0.0) {
		bool dead_ = burnt > 0.0;
		float up_ = abs(facing.y) > 0.6 ? 1.0 : 0.0;
		vec2 spot = mix(vec2(body.x + body.z, body.y * (dead_ ? 1.4 : 1.6)), body.xz, up_) * size;
		if (!dead_) spot = spot / (kind == 2 ? 2.2 : 1.0) * mix(1.0, 0.62, far) + hurt.y * vec2(3.7, 8.1);
		lumps = textureLod(paper_map, spot * (dead_ ? 0.09 : 0.043), dead_ ? 0.0 : 1.0).rg;
		lumps_fine = textureLod(paper_map, spot * (dead_ ? 0.31 : 0.16) + (dead_ ? 0.4 : 0.37), 0.0).rg;
	}
	if (hurt.x > 0.0) {
		// Soot spreads from where it was hit, plates are torn, and below lies what glows. The marks of its side stay readable.
		float large = lumps.r, fine_ = lumps_fine.r, there = 0.72 * large + 0.28 * fine_;
		float edge_ = mix(0.60, 0.465, hurt.x) - 0.055 * far * (1.0 - hurt.x), soot = smoothstep(edge_ - 0.05, edge_ + 0.04, there), torn = smoothstep(edge_ + 0.10, edge_ + 0.12, there) * smoothstep(0.25, 0.5, hurt.x);
		float bare = smoothstep(edge_ - 0.05, edge_ - 0.03, there) * (1.0 - soot) * smoothstep(0.60, 0.50, fine_) * (1.0 - far);
		painted *= 1.0 - 0.22 * hurt.x;
		painted = mix(painted, vec3(0.30, 0.29, 0.27), 0.5 * bare);
		painted = mix(painted, vec3(0.016, 0.014, 0.013), soot * mix(0.90, 0.62, trim));
		painted = mix(painted, vec3(0.004), torn);
		// What glows is the torn edge itself, in broken lines: bright beside the flames, dark red and then out further away.
		vec3 apart = (body * size - burns_at.xyz) * burns_at.w;
		float beside = exp(-dot(apart, apart)), into = there - edge_ - 0.10, line = 0.030 + 0.06 * min(wide_, 0.5);
		glows = smoothstep(0.0, 0.012, into) * smoothstep(line * 1.7, line * 0.5, into) * smoothstep(0.40, 0.60, lumps_fine.g) * (0.10 + 0.90 * beside) * smoothstep(0.45, 0.95, hurt.x);
	}
	if (burnt > 0.0) {
		// Burnt out: soot, grey ash on what looks up, and bare steel that rusts in the heat.
		float large = lumps.r, fine_ = lumps_fine.r;
		float up = smoothstep(0.35, 0.85, facing.y), grain_ = 0.8 + 0.4 * fine_;
		vec3 dead = (vec3(0.026, 0.022, 0.019) + 0.10 * bright) * grain_;
		dead = mix(dead, vec3(0.165, 0.066, 0.026) * grain_, 0.75 * smoothstep(0.50, 0.62, large));
		dead = mix(dead, vec3(0.200, 0.190, 0.175) * grain_ * (0.75 + 0.9 * bright), up * smoothstep(0.62, 0.42, large) * 0.85);
		dead = mix(dead, team * 0.30 + 0.03, trim * mix(0.42, 0.12, far) * smoothstep(0.36, 0.52, fine_)); // one still sees whose it was
		painted = mix(painted, dead * mix(1.0, 1.05, far), burnt);
	}
	vec2 coated = vec2(0.0); // how much the dirt takes the shine away, and how much the water gives
	if (burnt < 0.99 && dirt.w > 0.0 && dirt.x + dirt.y + dirt.z <= 0.0) painted = wetted(painted, body * size, facing, dirt.w, soaked, one_of, far, coated);
	else if (burnt < 0.99 && dot(dirt, vec4(1.0)) > 0.0) painted = dirtied(painted, body * size, facing, dirt * vec4(vec3(known && made == 5 ? 1.0 - 0.92 * smoothstep(0.55, 0.9, abs(facing.x)) * (1.0 - far) : 1.0), 1.0), soaked, one_of, max(trim, min(4.0 * colour.a, 1.0)), far, body.z / max(half_way, 1.0), ran > -0.5, 1.0 - burnt, coated); // the wall of a tyre wipes clean, its tread does not
	if (weather.y + weather.z > 0.0) painted = powdered(painted, facing.y, (1.0 - 0.75 * trim) * (1.0 - burnt) * 0.24);
	ALBEDO = under_cloud * remembered(painted, max(sight, 0.25)) * (1.0 - mist);
	NORMAL_MAP = vec3(detail.rg, 1.0);
	ROUGHNESS = mix(clamp(detail.b, 0.25, 1.0), 0.95, burnt);
	SPECULAR = 0.5 - 0.4 * burnt;
	METALLIC = (known && paint_here ? 0.0 : detail.a * 0.8) * (1.0 - burnt);
	if (burnt < 0.5) {
		float tone = (fine_skin.a - 0.5) * near_, worn_ = (fine_skin.b - 0.42) * near_;
		if (paint_here) {
			ROUGHNESS = mix(clamp(ROUGHNESS + 1.3 * tone, 0.3, 1.0), 0.40, chipped);
			METALLIC = max(METALLIC, 0.72 * chipped);
		} else if (known) {
			if (made == 2) { METALLIC = 0.62; ROUGHNESS = clamp(ROUGHNESS - 0.9 * worn_ - 0.5 * tone, 0.22, 1.0); }
			else if (made == 6) { METALLIC = 0.9; ROUGHNESS = clamp(mix(0.27, 0.5, far) - 0.8 * worn_ - 0.8 * tone, 0.12, 0.7); }
			else if (made == 7) { METALLIC = 0.0; ROUGHNESS = 0.07; SPECULAR = 0.85; }
			else METALLIC = 0.0;
		}
	}
	AO = around.a;
	ROUGHNESS = mix(ROUGHNESS, 0.93, coated.x);
	METALLIC *= 1.0 - coated.x;
	ROUGHNESS *= (1.0 - 0.45 * weather.x) * (1.0 - 0.62 * coated.y);
	EMISSION = shining(colour.rgb * colour.a * (2.2 + 2.0 * fine * night.x)) * (1.0 - burnt) * (1.0 - 0.6 * hurt.x) + mist_colour.rgb * mist + vec3(0.50 + 1.3 * glows, 0.050 + 0.62 * glows, 0.003 + 0.09 * glows) * glows * max(sight, 0.25);
	EMISSION += painted * around.rgb * under_cloud * max(sight, 0.25) * (1.0 - mist);
	// A thin edge of light in the colour of the side, where the hull turns away: in a crowd one sees where each ends.
	float edge = 1.0 - clamp(dot(normalize(NORMAL), VIEW), 0.0, 1.0);
	EMISSION += rim * edge * edge * far * (1.0 - burnt) * (1.0 - mist) * max(sight, 0.25) * under_cloud;
	if (night.x > 0.0) {
		// In the dark a unit keeps a little light of its own, and its marks more, so that nobody has to look for it.
		vec3 lit = lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz);
		EMISSION += painted * (lit + night.x * mix(vec3(0.13, 0.145, 0.17), vec3(0.42), trim) + night.y * mix(vec3(0.03, 0.05, 0.08), vec3(0.40), trim) /* the low sun paints hull and ground alike: the colour of the side stays what it is */) * (1.0 - 0.7 * burnt);
		// Its marks are lamps: they shine in the colour of the side, on top more than on the sides, and the roofs have a breath of it. So one counts hulls, not a dark knot.
		EMISSION += 2.0 * rim * night.x * (0.50 * trim * mix(0.30, 1.0, smoothstep(0.1, 0.9, facing.y)) + 0.07 * smoothstep(0.2, 0.9, facing.y)) * (1.0 - burnt) * (1.0 - mist) * max(sight, 0.25);
	}
}
