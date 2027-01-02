shader_type spatial;
#include "res://light_around.gdshaderinc"
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://cloud_shade.gdshaderinc"
#include "res://paint.gdshaderinc"
#include "res://hit_marks.gdshaderinc"
#include "res://building_skin.gdshaderinc"
#include "res://building_life.gdshaderinc"

// Buildings. UV2.x: 0 what stands still, 1 the turret, door or gantry, 2 the barrel, 3 the dish. UV2.y: from 0.5 on team paint, and what it is made of: building_skin.gdshaderinc.
uniform int house; // whose paint the model comes with: 0 blue, 1 red
uniform sampler2D colour_map : source_color, filter_linear_mipmap_anisotropic; // A: glow
uniform sampler2D detail_map : filter_linear_mipmap_anisotropic;               // normal, normal, roughness, metal
uniform int moves; // what part 1 does: 0 turns (turret), 1 goes up (door), 2 slides along (gantry), 3 two halves slide apart (silo), 4 turns and rises out of the ground
uniform float fine; // 1: a model of tools/blender: see unit.gdshader
uniform vec3 ring;
uniform vec3 axle;
uniform float recoil;
uniform vec4 lifts; // where its barrel or its head tilts: y and z of the joint, from which part on, and 1 when it has one. How far is hidden in MODEL_MATRIX: BuildingModels.Gunnery.cs
uniform vec4 sags; // how it hangs without power: y and z of the axle, how far, and which part: 2 the barrel, 1 the whole head
global uniform float snow_cover;
global uniform float dust_cover;
uniform int mill; // 1: what spins turns around an axle that lies level, like the sails of a windmill

varying flat vec3 team;
varying flat float country; // whose paint it wears; 10 is nobody
varying vec3 body;           // the place on the model, before anything turns
varying vec3 facing;
varying flat float burnt;
varying flat float hurt; // how much of its health is gone, above a quarter
varying flat float asleep; // 1: the sea or a lack of power has stopped it, 2: a defence without power
varying flat float unlit; // no light in its windows at night
varying flat vec2 two; // there is room for few of these, so some share one
#define enemy mod(two.x, 2.0)
#define busy floor(two.x * 0.5) // it makes something
#define power mod(two.y, 8.0) // how strong its own light is: a great weapon charges, is ready, or strikes
#define loaded floor(two.y * 0.125) * 0.015625 // how far a great weapon is loaded
varying flat vec4 lies;
#define under_cloud lies.x
#define sight lies.y
#define mist lies.z
#define marks_row lies.w
varying vec4 around;
varying float paint;
#ifdef RISES
#define KICK 0.0
varying vec3 rising; // how high this point is now, how hot its plate still is from being put on, 1 on the frame of steel
#else
#define KICK INSTANCE_CUSTOM.y
#endif

vec2 turned(vec2 v, float angle) {
	float s = sin(angle), c = cos(angle);
	return vec2(c * v.x + s * v.y, c * v.y - s * v.x);
}

#ifdef RISES
// Where a part of a new building is while it is put together: see RiseModel.cs. t: how far the building is, from 0 to 1.
void put_together(float t, vec4 joint, vec4 way, inout vec3 at, inout vec3 normal, inout vec3 tangent, inout vec3 binormal, out float hot) {
	float kind = floor(way.x), part = clamp((t - joint.w) / max(way.w, 0.001), 0.0, 1.0), soft = 1.0 - pow(1.0 - part, 3.0);
	vec3 outward = vec3(sin(way.y), 0.0, cos(way.y));
	hot = 0.0;
	if (kind == 0.0 || kind == 5.0) at.y -= way.z * (1.0 - soft); // out of the ground, or out of the roof
	else if (kind == 3.0) at = joint.xyz + (at - joint.xyz) * (part <= 0.0 ? 0.0 : 1.0 + 2.7 * pow(part - 1.0, 3.0) + 1.7 * pow(part - 1.0, 2.0)); // it pops up and is a little too large for a moment
	else if (kind == 4.0) at = joint.xyz + (at - joint.xyz) * vec3(mix(0.10, 1.0, soft), mix(0.6, 1.0, soft), mix(0.10, 1.0, soft));
	else if (kind == 1.0) {
		// It turns around its joint, and comes to rest with a small swing.
		float open = way.z * (1.0 - smoothstep(0.0, 0.86, part)) - 0.05 * sin(clamp((part - 0.80) / 0.20, 0.0, 1.0) * PI), s = sin(open), c = cos(open);
		mat3 lean = mat3(outward, vec3(0.0, 1.0, 0.0), cross(outward, vec3(0.0, 1.0, 0.0)));
		mat3 turn = lean * mat3(vec3(c, -s, 0.0), vec3(s, c, 0.0), vec3(0.0, 0.0, 1.0)) * transpose(lean);
		at = joint.xyz + turn * (at - joint.xyz) * smoothstep(0.0, 0.10, part);
		normal = turn * normal; tangent = turn * tangent; binormal = turn * binormal;
		hot = part >= 1.0 ? exp(-(t - joint.w - way.w) * 26.0) : 0.0;
	} else {
		// It is lifted from the ground beside the house, and slammed on. It stays close to where it belongs, or a house that is half done is a cloud of plates.
		float up = smoothstep(0.0, 0.50, part), slam = pow(clamp((part - 0.52) / 0.48, 0.0, 1.0), 2.4), luck = fract(way.x);
		float s = sin((1.0 - slam) * (0.9 * luck - 0.45)), c = cos((1.0 - slam) * (0.9 * luck - 0.45));
		vec3 from = at - joint.xyz;
		from.xz = vec2(c * from.x + s * from.z, c * from.z - s * from.x);
		normal.xz = vec2(c * normal.x + s * normal.z, c * normal.z - s * normal.x);
		tangent.xz = vec2(c * tangent.x + s * tangent.z, c * tangent.z - s * tangent.x);
		at = joint.xyz + from * smoothstep(0.0, 0.12, part) + outward * (0.6 + 0.7 * luck) * (1.0 - slam) + vec3(0.0, 0.55 * (1.0 - slam) * up - (way.z + 0.4) * (1.0 - up), 0.0);
		hot = part >= 1.0 ? exp(-(t - joint.w - way.w) * 22.0) : 0.0;
	}
}
#endif

#define BUMP 1.0

void vertex() {
	two = vec2(0.0);
	lies = vec4(mix(1.0, cloud_shadow(MODEL_MATRIX[3].xz), 0.6), fog_of(MODEL_MATRIX[3].xyz).y, mist_worn(MODEL_MATRIX[3].xyz), floor(COLOR.a / 1024.0 + 0.0001)); // the last one: see HitMarks.cs
	float part = floor(UV2.x + 0.5);
	paint = UV2.y;
	team = COLOR.rgb;
	vec4 coat = COLOR;
	two.x = enemy_of(mod(coat.a, 32.0)) + 2.0 * float(floor(INSTANCE_CUSTOM.a) == 7.0 || floor(INSTANCE_CUSTOM.a) == 5.0);
	country = country_of(mod(coat.a, 32.0));
	body = VERTEX;
	facing = NORMAL;
	float state = floor(INSTANCE_CUSTOM.a); // 1 asleep, 2 it works, but its lamps are out, 3 a great weapon that charges, 4 ready, 5 at work, 6 a defence without power, 7 it makes something
	asleep = state == 1.0 ? 1.0 : state == 6.0 ? 2.0 : 0.0;
	unlit = asleep > 0.5 || state == 2.0 ? 1.0 : 0.0;
	float load = floor(INSTANCE_CUSTOM.z / TAU) * 0.015625; // it lies above the angle of what turns: BuildingLife.Told
	float strong = state < 2.5 || state > 5.5 ? 1.0 : state < 3.5 ? 0.40 + 0.60 * load : state < 4.5 ? 1.15 : 1.75 + 0.55 * sin(TIME * 11.0);
	hurt = fract(INSTANCE_CUSTOM.a);
	burnt = max(0.0, hurt - 0.3) / 1.4; // before it burns it cracks
#ifdef RISES
	// What kicks back in a whole building says here how far a new one is.
	rising = vec3(0.0, 0.0, step(5.0, CUSTOM1.x));
	put_together(INSTANCE_CUSTOM.y, CUSTOM0, CUSTOM1, VERTEX, NORMAL, TANGENT, BINORMAL, rising.y);
	rising.x = mod(floor(CUSTOM1.x), 5.0) == 0.0 ? VERTEX.y : 1.0;
	// Its lamps go on one after the other, each with a flicker.
	float lit = (INSTANCE_CUSTOM.y - 0.80 - 0.17 * fract(CUSTOM1.x)) * 40.0;
	strong *= lit < 0.0 ? 0.0 : lit < 1.2 ? step(0.5, fract(lit * 2.6)) : 1.0 + 1.2 * exp(-lit);
#endif
	two.y = min(strong, 7.9) + 8.0 * floor(load * 64.0 + 0.5);
	if (lives > 0) live(transpose(mat3(MODEL_MATRIX)), part, mod(INSTANCE_CUSTOM.z, TAU), load, VERTEX, NORMAL, TANGENT, BINORMAL);
	if (part == 3.0 && lives != 5) {
		VERTEX -= axle;
		if (mill == 1) {
			VERTEX.xy = turned(VERTEX.xy, INSTANCE_CUSTOM.z);
			NORMAL.xy = turned(NORMAL.xy, INSTANCE_CUSTOM.z);
		} else {
			VERTEX.xz = turned(VERTEX.xz, INSTANCE_CUSTOM.z);
			NORMAL.xz = turned(NORMAL.xz, INSTANCE_CUSTOM.z);
		}
		VERTEX += axle;
	} else if (part > 0.5) {
		vec3 told = lifts.w > 0.5 ? (vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz)) - 1.0) * 1000.0 : vec3(0.0); // heat, how far up, and which of two barrels kicks
		if (moves == 1) VERTEX.y += INSTANCE_CUSTOM.x;
		else if (moves == 2) VERTEX.x += INSTANCE_CUSTOM.x;
		else if (moves == 3) VERTEX.x += sign(VERTEX.x) * INSTANCE_CUSTOM.x;
		else {
			if (moves == 4) VERTEX.y -= 3.4 * (1.0 - KICK);
			else if (KICK < 0.0) {
				if (sags.w > 0.5 && part >= sags.w) {
					float down = -KICK * sags.z;
					VERTEX.zy = turned(VERTEX.zy - sags.yx, down) + sags.yx;
					NORMAL.zy = turned(NORMAL.zy, down);
					TANGENT.zy = turned(TANGENT.zy, down);
					BINORMAL.zy = turned(BINORMAL.zy, down);
				}
			} else if (part == 2.0 && recoil > 9.0) VERTEX = KICK > 0.98 ? ring : VERTEX - vec3(0.0, 0.0, 2.6 * KICK); // what it shoots is gone, until the next one is pushed in from behind
			else if (part == 2.0) VERTEX.z -= recoil * KICK * (abs(told.z) < 0.5 || told.z * VERTEX.x > 0.0 ? 1.0 : 0.0);
			if (lifts.w > 0.5 && part >= lifts.z && abs(told.y) > 0.0005) {
				VERTEX.zy = turned(VERTEX.zy - lifts.yx, -told.y) + lifts.yx;
				NORMAL.zy = turned(NORMAL.zy, -told.y);
				TANGENT.zy = turned(TANGENT.zy, -told.y);
				BINORMAL.zy = turned(BINORMAL.zy, -told.y);
			}
			if (part == 2.0 && told.x > 0.05) facing *= 1.0 + 0.3 * clamp(told.x * 1.3 - 0.45, 0.0, 0.8) * smoothstep(lifts.y + 0.6, lifts.y + 3.0, body.z); // a hot barrel: fragment() reads it out of this
			VERTEX -= ring;
			VERTEX.xz = turned(VERTEX.xz, INSTANCE_CUSTOM.x);
			VERTEX += ring;
			NORMAL.xz = turned(NORMAL.xz, INSTANCE_CUSTOM.x);
			TANGENT.xz = turned(TANGENT.xz, INSTANCE_CUSTOM.x);
			BINORMAL.xz = turned(BINORMAL.xz, INSTANCE_CUSTOM.x);
		}
	}
	around = light_at_wall((MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz, normalize(mat3(MODEL_MATRIX) * NORMAL), VERTEX.y);
}

void fragment() {
#ifdef RISES
	if (rising.x < -0.03) discard; // still in the ground
#endif
	int made = made_of(paint);
	bool known = made > 0 && made < 16, sign_here = known && made > 12;
	vec4 colour, detail;
	if (sign_here) {
		// A sign is a plate that hangs there: its place is one in the picture of all signs.
		vec2 at_ = UV, own_ = abs(fract(UV * 8.0) - 0.5);
		if (made == 14) at_.x += floor(fract(MODEL_MATRIX[3].x * 0.137 + MODEL_MATRIX[3].z * 0.071 + 0.37 * floor(UV.y * 8.0)) * 8.0) / 8.0;
		if (made == 15) at_ += vec2(mod(floor(min(country, 9.0) + 0.5), 8.0), floor(floor(min(country, 9.0) + 0.5) / 8.0)) / 8.0;
		vec4 sign_ = texture(signs_map, at_);
		colour = vec4(mix((made == 14 ? vec3(0.035, 0.050, 0.065) : house == 1 ? vec3(0.175, 0.170, 0.150) : vec3(0.47, 0.49, 0.50)) * (0.55 + 0.45 * smoothstep(0.485, 0.47, max(own_.x, own_.y))), sign_.rgb * 0.8, sign_.a), 0.0);
		detail = vec4(0.5, 0.5, 0.55, 0.0);
	} else {
		colour = texture(colour_map, UV);
		detail = texture(detail_map, UV);
	}
	if (lives == 1) tower(body, facing, colour, detail);
	float flows = lives > 4 ? flow(body, facing, loaded, colour) : 0.0;
	float glow = colour.a * power, hot = max(0.0, length(facing) - 1.003) * 3.3;
	// Fires breathe and flicker, each at its own pace, and higher while something is made. What is blue in the works of NATO beats slowly.
	if (glow > 0.02) {
		float own = floor(body.x * 0.45) * 1.7 + floor(body.z * 0.45) * 2.9 + MODEL_MATRIX[3].x;
		if (colour.r > 2.2 * colour.g) glow *= mix(0.72, 1.30, busy) + 0.20 * sin(TIME * 6.1 + own) * sin(TIME * 2.7 + own * 1.9) + 0.14 * sin(TIME * 1.1 + own);
		else if (colour.b > 1.4 * colour.r) glow *= 0.95 + 0.22 * sin(TIME * 1.6 + MODEL_MATRIX[3].x);
	}
	float bright = dot(colour.rgb, vec3(0.3, 0.6, 0.1));
	float pale = smoothstep(mix(0.16, 0.045, fine), mix(0.34, 0.075, fine), min(min(colour.r, colour.g), colour.b)); // paint and concrete, not rubber, glass or steel
	if (known && made != 1 && made != 10 && made != 8 && made != 11) pale = 0.0; // nobody paints brick, stone, glass and steel
	if (lives == 1 && body.y < 11.3 && body.y > 0.9 && abs(facing.y) < 0.4) pale *= smoothstep(0.30, 0.45, min(min(colour.r, colour.g), colour.b)); // the steel and the warning on its legs are not painted over: tower()
	float trim = step(0.5, paint);
	if (house == 1) {
		// The red paint of the Soviet Union takes the colour of the side: in full on roofs and domes, which are seen from above.
		// The walls keep the grey and brown of brick with a wash of it, so that windows, doors and pipes stand out. On fine models fire keeps its own red.
		float red_paint = smoothstep(-0.005, 0.03, colour.r - 1.75 * max(colour.g, colour.b)) * (1.0 - fine * step(0.08, colour.a)), keep = mix(0.10, 1.0, smoothstep(0.30, 0.55, facing.y));
		if (known) red_paint = 0.0; // brick and rust keep their red: what is painted says so
		colour.rgb = mix(colour.rgb, vec3(2.70, 2.36, 1.92) * bright + vec3(0.030, 0.026, 0.020), red_paint * (1.0 - keep));
		trim = max(trim, red_paint * keep);
	}
	float worn = mix(0.34 + 1.25 * min(bright * bright, 0.55), 0.06 + 1.16 * min(bright, 1.0), fine);
	vec3 blue = mix(colour.rgb * vec3(0.72, 0.75, 0.80), team * worn + 0.02, trim);
	// The enemy has the same buildings, so he paints the walls as well.
	vec3 red = mix(mix(colour.rgb * vec3(0.60, 0.48, 0.43), team * worn * 0.85 + 0.012, pale * 0.55), team * worn + 0.02, trim);
	vec3 painted = mix(blue, red, enemy);
	// From near: bricks, boards, sheets and the grain of paint, which no picture of a whole building has room for. From the usual height nothing of it is left, so nothing crawls.
	float wide_ = 1.41 * sqrt(length(cross(dFdx(body), dFdy(body)))), near_ = known && made != 7 && colour.a < 0.1 ? (made == 9 || made == 12 ? 1.0 - smoothstep(0.075, 0.135, wide_) : 1.0 - smoothstep(0.03, 0.10, wide_)) * (1.0 - burnt) : 0.0, wear = known && (made == 1 || made > 7) ? detail.a : 0.0;
	vec4 fine_skin = vec4(0.5, 0.5, 0.0, 0.5);
	vec3 second = vec3(0.0);
	float shows = 0.0, chipped = 0.0;
	if (near_ > 0.0) {
		vec3 across, along;
		bool up;
		if (made == 10 && house == 1 && wear > 0.5) made = 9; // where plaster has come off lies brick
		bool wall_ = made > 7 && !sign_here;
		fine_skin = wall_skin(body, facing, sign_here ? 1 : made, across, along, up);
		if (wall_) {
			second = SECOND[made - 8 + (up ? 5 : 0)];
			shows = fine_skin.b * near_;
		}
		NORMAL = bumped(NORMAL, body, VERTEX, (across * (fine_skin.r - 0.5) + along * (fine_skin.g - 0.5)) * BUMP * near_ * (wall_ ? 1.5 : 1.0));
	}
	if (country < 9.5) {
		// Walls are only washed with the colours of the country, so that they still look like walls.
		vec3 coat = coat_of(country, body, facing, 2.4, 0.3) * mix(0.25 + 1.25 * min(bright, 0.8), 0.06 + 1.38 * min(bright, 1.0), fine);
		vec3 wall = mix(colour.rgb * vec3(0.66, 0.67, 0.68), coat, max(pale * mix(0.12, 0.62, smoothstep(0.4, 0.7, facing.y)), 0.42 * step(0.6, facing.y) * smoothstep(0.02, 0.06, bright)) * mix(0.25, 1.0, smoothstep(1.2, 2.6, body.y)));
		painted = mix(wall, side_mark(team, enemy, body, 2.2, 0.0) * worn + 0.02, trim);
	}
	if (known) {
		if (sign_here) painted = colour.rgb;
		painted *= 1.0 + (fine_skin.a - 0.5) * near_ * (made > 7 && !sign_here ? 1.7 : 1.5);
		if (made == 9 && abs(facing.y) < 0.62) painted *= 1.0 + (fine_skin.a - 0.5) * near_ * vec3(0.45, 0.0, -0.45); // a pale brick is warmer than one that was burnt longer
		if (made > 7 && !sign_here) painted = mix(painted, second * mix(0.6, 1.5, clamp(bright * 1.6, 0.0, 1.0)), 0.85 * shows * (1.0 - 0.4 * trim));
		else if (made == 1) {
			// Edges lose their paint first: down to the primer, then to the steel.
			float from = mix(0.80, 0.26, wear), soft = 0.02 + 0.10 * (1.0 - near_);
			chipped = mix(wear * wear * 0.35, smoothstep(from - soft, from + soft, fine_skin.b), near_);
			painted = mix(painted, vec3(0.120, 0.046, 0.028), 0.75 * smoothstep(from - 0.10, from - 0.06, fine_skin.b) * near_ * smoothstep(0.05, 0.3, wear));
			painted = mix(painted, vec3(0.250, 0.240, 0.225), chipped);
		}
	}
	float inside = 0.0;
	bool harmed = hurt > 0.01 && hurt < 0.9;
	// One look for many things: soot and the marks of shots lie where the paper is light, snow, dust and puddles where it is dark.
	vec2 wall_at = facing.y > 0.15 ? body.xz : vec2(body.x + body.z, body.y * 0.55);
	float blot = harmed || marks_row > 0.5 || max(max(weather.x, max(weather.y, weather.z)), max(snow_cover, dust_cover)) > 0.0 ? textureLod(paper_map, wall_at.yx * 0.036 + floor(MODEL_MATRIX[3].zx) * 0.17, 0.0).r : 0.5;
	if (harmed) {
		// Soot in broad patches with streaks that run up the walls, cracks, and at last windows behind which it burns. The paint between stays as it is.
		float vein = textureLod(paper_map, wall_at * 0.031 + floor(MODEL_MATRIX[3].xz) * 0.13, 1.0).r;
		float harm = sqrt(min(hurt / 0.62, 1.0)), near = smoothstep(0.70 - 0.30 * harm, 0.77 - 0.27 * harm, blot + 0.12 * (vein - 0.5));
		float crack = smoothstep(0.022, 0.006, abs(vein - 0.5)) * near;
		painted *= 1.0 - 0.90 * near;
		painted = mix(painted, vec3(0.010, 0.009, 0.008), crack * 0.85);
		inside = smoothstep(0.20, 0.36, hurt) * step(0.35, fract(sin(dot(floor(body / 3.1), vec3(12.9, 78.2, 37.7)) + MODEL_MATRIX[3].x) * 4375.5)) * (0.75 + 0.25 * sin(TIME * 7.0 + floor(body.x / 3.1) * 2.0 + body.y));
		glow *= 1.0 - 0.8 * smoothstep(0.05, 0.3, hurt) * (1.0 - inside);
	}
	vec3 fresh = marks_row > 0.5 ? marked(painted, int(marks_row + 0.5), body, facing, blot) : vec3(0.0);
	painted = mix(painted, vec3(0.012, 0.010, 0.009) + vec3(0.055, 0.036, 0.026) * colour.rgb, burnt);
	if (ash_fall.w > 0.0) painted = mix(painted, ASH, 0.8 * ash_at((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz) * smoothstep(0.35, 0.85, facing.y) * (1.0 - 0.6 * trim) * (1.0 - burnt));
	// Snow, dust and rain lie on roofs and ledges: what the land always has, and what the weather brings and takes away again. The colour of the player is swept: it says whose base that is.
	float snow = max(weather.y, min(1.0, snow_cover * 1.6)), dust = max(weather.z, dust_cover), roof = smoothstep(0.18, 0.58, facing.y) * (1.0 - burnt) * (1.0 - flows);
	float drift = 1.0 - blot;
	if (snow + dust > 0.0) {
		float warm = 1.0 - min(glow * 4.0, 1.0);
		painted = mix(painted, vec3(0.60, 0.655, 0.72), warm * roof * smoothstep(0.72 - 0.52 * snow, 0.80 - 0.50 * snow, drift) * snow * (1.0 - 0.85 * trim));
		painted = mix(painted, DUST, roof * smoothstep(0.35, 0.62, drift + 0.25 * dust) * dust * (0.62 - 0.30 * trim));
		painted = mix(painted, DUST, dust * 0.45 * smoothstep(2.2, 0.0, body.y) * (1.0 - trim)); // and against the foot of its walls
	}
	painted *= 1.0 - 0.30 * weather.x * roof;
	float off = max(asleep - 1.0, 0.0);
	painted = mix(painted, vec3(dot(painted, vec3(0.3, 0.6, 0.1))), 0.30 * off) * (1.0 - 0.42 * off); // seen from far too
	ALBEDO = under_cloud * remembered(painted, max(sight, 0.25)) * (1.0 - mist);
	NORMAL_MAP = vec3(detail.rg, 1.0);
	ROUGHNESS = mix(clamp(detail.b, 0.25, 1.0), 0.95, burnt);
	SPECULAR = 0.5 - 0.4 * burnt;
	METALLIC = (wear > 0.0 || known && (made == 1 || made > 7) ? 0.0 : detail.a * 0.8) * (1.0 - burnt);
	if (known && burnt < 0.5) {
		float tone = (fine_skin.a - 0.5) * near_;
		if (made > 7 && made < 13 && !sign_here) { // wet slate, dull brick, whitewash, sheets of iron
			vec3 shine = SHINE[made - 8 + (abs(facing.y) > 0.62 ? 5 : 0)];
			ROUGHNESS = mix(shine.x, shine.y, shows);
			METALLIC = shine.z * (1.0 - shows);
		} else if (made == 1) ROUGHNESS = mix(0.36, 0.75, wear); // enamel, dull where it is worn
		else if (made == 3 || made == 5) ROUGHNESS = 0.95;
		ROUGHNESS = clamp(ROUGHNESS + 0.8 * tone, 0.25, 1.0);
		if (made == 1) { ROUGHNESS = mix(ROUGHNESS, 0.42, chipped); METALLIC = 0.7 * chipped; }
		else if (made == 2) { METALLIC = 0.70; ROUGHNESS = clamp(min(ROUGHNESS, 0.52) - 0.9 * (fine_skin.b - 0.42) * near_, 0.25, 1.0); }
		else if (made == 6) { METALLIC = 0.9; ROUGHNESS = clamp(0.32 - 0.8 * tone, 0.15, 0.7); }
		else if (made == 7) { METALLIC = 0.0; ROUGHNESS = 0.08; SPECULAR = 0.8; }
	}
	AO = around.a;
	// The sky lights the walls too: without it every wall that faces the player is black.
	float wall_light = 0.42 * around.a * (1.0 - smoothstep(0.35, 0.65, facing.y)) * smoothstep(-0.6, -0.1, facing.y);
	EMISSION = remembered(painted, max(sight, 0.25)) * wall_light * (1.0 - burnt) + shining(mix(colour.rgb, vec3(1.0, 0.30, 0.03) * (0.4 + bright), inside) * glow * 2.2) * (1.0 - burnt) * (1.0 - min(0.94 * asleep, 1.0)) * sight + mist_colour.rgb * mist * mix(0.62, 1.0, sight);
	if (made == 7 && known && burnt < 0.5) { // glass mirrors the sky above and the land below, each pane a little differently
		vec3 pane = floor(body / vec3(0.9, 1.2, 0.9)), away = (INV_VIEW_MATRIX * vec4(reflect(-VIEW, NORMAL), 0.0)).xyz;
		float high = away.y + 0.22 * (night_luck(pane.xz + pane.y * 3.7) - 0.5), front = clamp(dot(NORMAL, VIEW), 0.0, 1.0);
		vec3 mirrored = mix(vec3(0.045, 0.050, 0.028), mix(vec3(0.62, 0.70, 0.78), vec3(0.13, 0.27, 0.52), clamp(high * 1.4, 0.0, 1.0)), smoothstep(-0.03, 0.03, high));
		EMISSION = mix(EMISSION, mirrored * under_cloud, (0.10 + 0.65 * pow(1.0 - front, 3.0)) * (1.0 - night.x) * (1.0 - mist) * sight * mix(0.35, 1.0, 1.0 - smoothstep(0.10, 0.25, wide_)));
	}
	EMISSION += vec3(1.50, 0.24, 0.02) * hot * hot * sight * (1.0 - burnt);
	EMISSION += fresh * sight + painted * around.rgb * under_cloud * max(sight, 0.25) * (1.0 - mist);
	ROUGHNESS *= 1.0 - weather.x * mix(0.40, 0.80, roof * smoothstep(0.42, 0.56, drift));
	if (weather.x > 0.0) { // what is nearly black would sink into dark ground in the rain: there it mirrors the grey sky a little
		float edge_on = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
		EMISSION += vec3(0.17, 0.20, 0.23) * (0.16 * roof + 0.30 * edge_on * edge_on * edge_on) * smoothstep(0.060, 0.020, dot(painted, vec3(0.3, 0.6, 0.1))) * weather.x * around.a * (1.0 - burnt) * (1.0 - 0.8 * night.x) * sight * (1.0 - mist);
	}
	vec3 lamp_light = vec3(0.0);
	if (night.x > 0.0) {
		vec3 at = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
		float works = (1.0 - unlit) * (1.0 - step(0.3, burnt)) * sight, side = 1.0 - smoothstep(0.30, 0.50, abs(facing.y));
		// The light of the sky on the walls goes with the day, and lamps take its place.
		EMISSION -= remembered(painted, max(sight, 0.25)) * wall_light * (1.0 - burnt) * 0.62 * night.x;
		lamp_light = lamps(at.xz);
		EMISSION += painted * (lamp_light * mix(1.05, 0.22, smoothstep(0.0, 9.0, body.y)) + night.x * mix(vec3(0.05, 0.06, 0.08), vec3(0.30), trim)) * mix(0.15, 1.0, sight);
		EMISSION += colour.rgb * glow * 2.6 * night.x * works;
		// Warm windows in rows, some of them dark. Fine models have windows of their own, which glow.
		vec2 wall = vec2(dot(body.xz, normalize(vec2(-facing.z, facing.x) + 0.0001)), body.y), cell = floor(wall / vec2(1.7, 2.3)), pane = abs(fract(wall / vec2(1.7, 2.3)) - 0.5);
		float window = smoothstep(0.32, 0.27, pane.x) * smoothstep(0.22, 0.17, pane.y) * step(0.34, night_luck(cell + floor(MODEL_MATRIX[3].xz))) * step(1.0, body.y) * pale * (1.0 - trim) * (1.0 - fine);
		EMISSION += vec3(1.0, 0.50, 0.15) * window * side * night.x * works * (0.75 + 0.9 * night_luck(cell.yx)) * (1.0 + 1.7 * over_white); // enough to pass what holds paint back: PaperWhite.cs
	}
#ifdef RISES
	if (rising.z > 0.5 || !FRONT_FACING) {
		// Beams of steel with red lead, and the raw side of plates.
		vec3 raw = rising.z > 0.5 ? mix(vec3(0.30, 0.070, 0.030), vec3(0.16, 0.075, 0.045), UV.y) * UV.x : painted * 0.55 + vec3(0.045, 0.043, 0.042);
		ALBEDO = under_cloud * remembered(raw, max(sight, 0.25)) * (1.0 - mist);
		NORMAL_MAP = vec3(0.5, 0.5, 1.0);
		METALLIC = 0.2;
		ROUGHNESS = 0.7;
		EMISSION = raw * (0.25 + around.rgb) * max(sight, 0.25) * (1.0 - mist) + mist_colour.rgb * mist;
		EMISSION += raw * lamp_light * 0.5;
	}
	// Where a plate was put on, it is hot at first: orange for the welders of the Soviet Union, a cool shine where locks of NATO close.
	float seam = 0.5 + 0.25 * sin(body.x * 1.3 + body.y * 0.7 + 1.6 * sin(body.z * 1.1 - body.y * 1.7) + 0.7 * sin(body.x * 4.3 + body.z * 3.1));
	EMISSION += (house == 1 ? vec3(1.7, 0.42, 0.06) * smoothstep(0.035, 0.0, abs(seam - 0.5)) + vec3(0.10, 0.028, 0.006) : vec3(0.05, 0.11, 0.17)) * rising.y * sight;
#endif
}
