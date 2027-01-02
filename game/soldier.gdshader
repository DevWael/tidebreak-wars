shader_type spatial;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://cloud_shade.gdshaderinc"
#include "res://light_around.gdshaderinc"
#include "res://paint.gdshaderinc"
#include "res://unit_skin.gdshaderinc"

// Soldiers. Every point follows two bones, whose turns and places stand in a picture: one row for each moment of each movement
// (tools/soldiers/moves.py). UV2.x: the first bone + 32 x the second. UV2.y: what the face is made of (0 as painted, 1 the side,
// 2 the coat of the country, 3 skin) + 8 x which man of a squad has it + 0.9 x how much the second bone counts.
// INSTANCE_CUSTOM: x how far the body turns to its target (beyond 1.28 it does not turn: then it is 1.6 + 0.4 x how far only his head turns while he rests), + 4 x who he is (0 to 15), + 64 when his tube is empty; y the row of what he does; z the row of what he
// did before; w how far he has changed from that to this, + 2 when he is burnt, + 4 x which man of the squad he is.
// How much deeper than broad he is, in 1/10,000: 0 to 7 how high the water stood at him + 8 x what he is dirty of (1 mud, 2 sand, 3 snow) + 32 x how much
// of it, 0 to 7. UnitModels.Rest.cs, Build.
uniform sampler2D colour_map : source_color, filter_linear_mipmap_anisotropic; // A: glow
uniform sampler2D detail_map : filter_linear_mipmap_anisotropic;               // normal, normal, roughness, metal
uniform sampler2D moves : filter_linear, repeat_disable;
uniform vec3 plain : source_color = vec3(0.56, 0.60, 0.65); // his cloth when he stands for no country
uniform vec4 sign_ = vec4(0.30, 0.42, 0.0, 0.0); // how much larger is seen from afar: his head, what he holds, what stands on his back. The last: 1, what turns belongs to what he holds; 2, all that he carries on his back grows and not only what stands above it
uniform float leaves = 99.0; // what lies ahead of this in his hands is the rocket itself, in m: what he holds was made around z = 3
uniform float dark_below; // from the usual height the coat of the Soviet Union is one broad dark block below the belt, and legs of NATO stay pale
uniform float own_head; // 1: from the usual height his head keeps its own colour, because it tells what he is: a white helmet, a yellow one, a tall black hat. A judge found the others easier to know in the colour of the side
uniform float sides; // what would look the same on both sides from the usual height: 1, the tube in his hands gets a broad band of his side; 2, his shoulders and his back get its colour though their own is strong, as that of fired clay; -1, what he holds is dark there, or a white gun is lost before a white man
uniform float warm; // how much of that is left under the coat of a country

varying flat vec3 team;
varying flat float enemy;
varying flat float country; // whose coat he wears; 10 is nobody
varying flat float burnt;
varying flat float far;
varying flat float stuff;
varying flat float who;    // + 16 x what he is wet and dirty of
varying flat float sight;
varying flat float mist;
varying flat vec2 two; // two numbers in one, because a shader has room for 32
#define under_cloud two.x
#define open_sky two.y // how much of the sky his place sees: light_around.gdshaderinc
varying vec3 body;   // the place on the model, before anything moves
varying vec3 facing; // and the direction it faces
varying flat float head; // 1 on a head that keeps its own colour: own_head
varying flat float close; // 1 so near that one sees of what his cloth is woven

vec3 rotated(vec3 v, vec4 q) { return v + 2.0 * cross(q.xyz, cross(q.xyz, v) + q.w * v); }

// How much of the turn to a target each bone takes part in: belly, chest, head, arms and what is in the hands.
float turns_with(float bone) {
	if (bone < 0.5 || (bone > 9.5 && bone < 15.5) || (bone > 18.5 && bone < 20.5) || bone > 23.5) return 0.0;
	return bone < 1.5 ? 0.5 : 1.0;
}

// glances: how far his head alone is turned, in radians.
void follow(float bone, float row, float twist, float glances, vec2 cell, vec3 p, vec3 n, vec3 t, out vec3 at, out vec3 normal, out vec3 along) {
	vec4 q = normalize(textureLod(moves, vec2((bone * 2.0 + 0.5) * cell.x, (row + 0.5) * cell.y), 0.0));
	vec3 moved = textureLod(moves, vec2((bone * 2.0 + 1.5) * cell.x, (row + 0.5) * cell.y), 0.0).xyz;
	at = rotated(p, q) + moved;
	normal = rotated(n, q);
	along = rotated(t, q);
	float a = twist * turns_with(bone), s = sin(a), c = cos(a);
	mat2 around = mat2(vec2(c, -s), vec2(s, c));
	at.xz = around * at.xz;
	normal.xz = around * normal.xz;
	along.xz = around * along.xz;
	if (bone > 2.5 && bone < 3.5 && glances != 0.0) {
		vec3 neck = rotated(vec3(0.0, 1.5, 0.0), q) + moved;
		s = sin(glances); c = cos(glances);
		around = mat2(vec2(c, -s), vec2(s, c));
		at.xz = around * (at.xz - neck.xz) + neck.xz;
		normal.xz = around * normal.xz;
		along.xz = around * along.xz;
	}
}

void vertex() {
	two = vec2(0.0);
	float first = mod(floor(UV2.x + 0.5), 32.0), second = floor(floor(UV2.x + 0.5) / 32.0);
	float code = floor(UV2.y + 0.02), weight = clamp((UV2.y - code) / 0.9, 0.0, 1.0);
	float has = floor(code / 8.0);
	stuff = code - 8.0 * has;
	head = first > 2.5 && first < 3.5 ? own_head : 0.0;
	body = VERTEX;
	facing = NORMAL;
	team = COLOR.rgb;
	enemy = enemy_of(COLOR.a);
	country = country_of(COLOR.a);
	who = floor(INSTANCE_CUSTOM.x / 4.0 + 0.5);
	float twist = INSTANCE_CUSTOM.x - 4.0 * who;
	float glances = abs(twist) > 1.28 ? (abs(twist) - 1.6) * 2.5 * sign(twist) : 0.0;
	if (abs(twist) > 1.28) twist = 0.0;
	float empty = step(15.5, who); // what he fired has left his tube, until he has loaded again
	who -= 16.0 * empty;
	who += 16.0 * floor(clamp(length(MODEL_MATRIX[2].xyz) / length(MODEL_MATRIX[0].xyz) - 1.0, 0.0, 0.0255) * 1e4 + 0.5);
	float man = floor(INSTANCE_CUSTOM.w / 4.0), rest = INSTANCE_CUSTOM.w - 4.0 * man;
	burnt = step(2.0, rest);
	float changed = rest - 2.0 * burnt;
	sight = fog_of(MODEL_MATRIX[3].xyz).y;
	mist = mist_worn(MODEL_MATRIX[3].xyz);
	under_cloud = mix(1.0, cloud_shadow(MODEL_MATRIX[3].xz), 0.6);
	open_sky = light_around(MODEL_MATRIX[3].xz).a;
	far = smoothstep(110.0, 330.0, distance(CAMERA_POSITION_WORLD, MODEL_MATRIX[3].xyz));
	close = smoothstep(30.0, 18.0, distance(CAMERA_POSITION_WORLD, MODEL_MATRIX[3].xyz));
	vec2 cell = 1.0 / vec2(textureSize(moves, 0));
	float hand = dot(cross(NORMAL, TANGENT), BINORMAL) < 0.0 ? -1.0 : 1.0;
	vec3 at, normal, along, at2, normal2, along2;
	// From the usual height (high is 1 there) his head and what he holds grow, so that one knows him by them. They were made around these places (tools/soldiers/rig.py).
	float high = smoothstep(0.0, 0.30, far);
	if (first > 2.5 && first < 3.5) VERTEX = vec3(0.0, 1.50, 0.0) + (VERTEX - vec3(0.0, 1.50, 0.0)) * (1.0 + sign_.x * high);
	else if (first > 17.5 && first < 18.5 && sign_.z > 0.0) { // 1.5: what is on his back grows from its middle; 2.5: and takes the colour of his side
		vec3 middle = vec3(0.0, sign_.w > 1.5 ? 1.25 : 1.45, sign_.w > 1.5 ? -0.18 : -0.27);
		if (sign_.w > 1.5 || VERTEX.y > 1.45) VERTEX = middle + (VERTEX - middle) * (1.0 + sign_.z * high);
		if (stuff < 0.5 && sign_.w < 2.5) stuff = -1.0; // it is what one knows him by, so it keeps its colour
	}
	else if (first > 20.5 && first < 21.5 && sign_.w > 0.5 && sign_.w < 1.5) VERTEX = vec3(0.0, 1.2, 3.0) + (VERTEX - vec3(0.0, 1.2, 3.0)) * (1.0 + sign_.y * high);
	else if (first > 15.5 && first < 17.5) VERTEX = vec3(0.0, 1.2, first < 16.5 ? 3.0 : -3.0) + (VERTEX - vec3(0.0, 1.2, first < 16.5 ? 3.0 : -3.0)) * (1.0 + sign_.y * high) + NORMAL * 0.025 * high;
	if (stuff < 0.5 && first > 15.5 && first < 17.5) stuff = -1.0; // held
	// The skirts of a coat follow the leg down to the knee. What is below hangs, and lies on the ground when he sits: then it is no board.
	float hem = 0.0;
	if ((first > 18.5 && first < 19.5) || first > 23.5) {
		hem = max(0.62 - VERTEX.y, 0.0);
		VERTEX.xz *= 1.0 - 0.19 * smoothstep(0.90, 0.35, VERTEX.y); // cut slimmer than it was made, or he runs in a bell
		VERTEX.y += hem;
	}
	follow(first, INSTANCE_CUSTOM.y, twist, glances, cell, VERTEX, NORMAL, TANGENT, at, normal, along);
	if (weight > 0.01) {
		follow(second, INSTANCE_CUSTOM.y, twist, glances, cell, VERTEX, NORMAL, TANGENT, at2, normal2, along2);
		at = mix(at, at2, weight);
		normal = mix(normal, normal2, weight);
	}
	if (changed < 0.99) {
		vec3 was, normal_was;
		follow(first, INSTANCE_CUSTOM.z, twist, glances, cell, VERTEX, NORMAL, TANGENT, was, normal_was, along2);
		if (weight > 0.01) {
			follow(second, INSTANCE_CUSTOM.z, twist, glances, cell, VERTEX, NORMAL, TANGENT, at2, normal2, along2);
			was = mix(was, at2, weight);
			normal_was = mix(normal_was, normal2, weight);
		}
		at = min(was.y, at.y) < -20.0 ? (changed < 0.5 ? was : at) : mix(was, at, changed); // what is hidden below the sea is in his hand at once, and does not rise through the ground
		normal = mix(normal_was, normal, changed);
	}
	// He is drawn leaning when he starts, stops and turns (UnitModels.Strides.cs). Cloth stays behind: it flies out to the other side.
	vec2 tilt = vec2(dot(MODEL_MATRIX[1].xyz, MODEL_MATRIX[0].xyz), dot(MODEL_MATRIX[1].xyz, MODEL_MATRIX[2].xyz)) / dot(MODEL_MATRIX[0].xyz, MODEL_MATRIX[0].xyz);
	// His legs lean most. Above the belt he bends back to where he looks, or he would tip over like a board.
	at.xz -= tilt * vec2(0.80, 0.30) * max(at.y - 0.90, 0.0);
	if (first > 22.5 && first < 23.5) {
		// A cape hangs from his shoulders in folds, and the wind runs down through it: each man has his own gusts.
		float hangs = max(1.40 - body.y, 0.0), gust = 0.55 + 0.45 * sin(TIME * 0.83 + who * 2.3), runs = TIME * 3.4 + who * 1.9 - hangs * 5.5;
		float folds = body.x * 19.0 + 1.3 * sin(runs * 0.5);
		vec3 back = normalize(facing * sign(-facing.z + 0.001) * vec3(1.0, 0.0, 1.0) + vec3(0.0, 0.0, -0.4));
		at.xz -= tilt * 1.2 * hangs;
		at += back * hangs * (0.10 * gust * (1.0 + sin(runs)) + 0.050 * sin(folds)) + vec3(0.06 * hangs * gust * sin(runs * 0.7 + 1.0), 0.05 * hangs * gust, 0.0);
		normal = normalize(normal - vec3(0.85 * cos(folds), 0.0, 0.0) * min(hangs * 1.6, 1.0) + vec3(0.0, 0.45 * gust * cos(runs), 0.0) * hangs * sign(normal.z));
	}
	if (hem > 0.0) {
		// The edge swings a little, each man in his own time.
		float swings = 0.11 * sin(INSTANCE_CUSTOM.y * 0.9 + who + body.x * 5.0 - hem * 4.0) + 0.13 * (0.5 + 0.5 * sin(TIME * 0.71 + who * 1.7)) * sin(TIME * 2.6 + who * 2.1 + body.x * 4.0 - hem * 5.0); // his steps, and the wind
		// Where a leg pushes it out it falls in again below the knee, but not over the knees of one who sits.
		float pushed = at.z - VERTEX.z, back = clamp(pushed * 1.7, -0.48, 0.52) * (1.0 - smoothstep(0.26, 0.40, pushed));
		vec3 falls = normalize(vec3(normal.x * 0.05 - 1.1 * tilt.x, -1.0, swings - back - 1.3 * tilt.y));
		at += falls * hem;
		at.y = max(at.y, 0.015 + 0.02 * abs(facing.z));
		normal = normalize(mix(normal, facing, clamp(hem * 3.0, 0.0, 0.7)));
	}
	// What another man of the squad has shrinks to nothing: 4 is for all but the first, 5 for all but the second, 6 for the first and the fourth, 7 for the fourth.
	// 8 to 17: the second man, when he is of country 0 to 9; 18: when he is of none of NATO; 19: when he is of none of the four others of the Soviet Union. tools/soldiers/caps.py
	if (has > 7.5) { if (abs(man - 2.0) > 0.5 || !(has < 17.5 ? abs(country - (has - 8.0)) < 0.5 : has < 18.5 ? country > 4.5 : country < 5.5 || country > 9.5)) at = vec3(0.0, -4.0, 0.0); }
	else if (has > 0.5 && !(has < 3.5 ? abs(has - man) < 0.5 : has < 4.5 ? man > 1.5 : has < 5.5 ? abs(man - 2.0) > 0.5 : has < 6.5 ? man < 1.5 || man > 3.5 : man > 3.5)) at = vec3(0.0, -4.0, 0.0);
	if (empty > 0.5 && body.z > leaves) at = vec3(0.0, -4.0, 0.0);
	NORMAL = normalize(normal);
	VERTEX = at * (1.0 + 0.36 * high + 0.20 * far) + NORMAL * (0.026 * high + 0.050 * far); // from the normal height he is taller and stouter, or he would be a thin line. UnitModels.Soldiers.cs, DrawSquad, moves them apart by as much
	if (IN_SHADOW_PASS) VERTEX -= NORMAL * 0.030; // what throws his shade is slimmer than he is, or it would lie in dots on his face
	TANGENT = normalize(along);
	BINORMAL = normalize(cross(NORMAL, TANGENT)) * hand;
}

// People of all kinds serve everywhere; the first number is what is most common in a country, the second how much they differ.
const vec2 TONES[11] = { vec2(0.42, 0.42), vec2(0.36, 0.38), vec2(0.18, 0.24), vec2(0.52, 0.18), vec2(0.14, 0.12), vec2(0.16, 0.14), vec2(0.28, 0.14), vec2(0.58, 0.20), vec2(0.30, 0.12), vec2(0.38, 0.18), vec2(0.34, 0.34) };

vec3 flesh_of(float land, float man) {
	vec2 tone = TONES[int(land + 0.5)];
	float dark = clamp(tone.x + tone.y * (fract(man * 0.618 + 0.13) * 2.0 - 1.0), 0.0, 1.0);
	return dark < 0.5 ? mix(vec3(0.86, 0.56, 0.42), vec3(0.58, 0.32, 0.19), dark * 2.0) : mix(vec3(0.58, 0.32, 0.19), vec3(0.17, 0.080, 0.045), dark * 2.0 - 1.0);
}

void fragment() {
	// An enemy who leaves sight dissolves, grain by grain. Own units are always in sight.
	float grain = fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715))));
	if (enemy > 0.5 && sight < 0.55 && grain > sight * 1.8) discard;
	float soiled = floor(who / 16.0), me = who - 16.0 * soiled;
	vec4 colour = texture(colour_map, UV);
	vec4 detail = texture(detail_map, UV);
	float bright = dot(colour.rgb, vec3(0.3, 0.6, 0.1));
	vec3 painted = colour.rgb * mix(1.05, 1.55, far); // from near a white plate must not burn out, or nobody sees what is on it
	float mark = 0.0;
	if (stuff > 2.5) {
		// The dark of its folds was painted for cloth: around the eyes and under a cap it made holes. Skin lets light through, so its dark is never black.
		float soft = 0.50 * pow(min(bright * 2.0, 1.0), 0.50);
		painted = flesh_of(country, me) * vec3(1.10, 1.0, 0.90) * soft * 1.25; // brighter, and the sun makes chalk of it
	}
	else if (stuff > 1.5) {
		vec3 coat = country < 9.5 ? mix(coat_of(country, body * mix(5.2, 3.1, far), facing, 1.0, 0.4 + 0.6 * far), plain, warm) : plain;
		// Cloth that is almost white or black is brought nearer to the middle, so that a small man stands out from sand and from mud.
		coat = mix(coat, vec3(dot(coat, vec3(0.3, 0.6, 0.1))), 0.05) * 1.25 + 0.018;
		// The inside of a coat, and his legs under it, were painted in the dark: where it opens there would be a black hole.
		painted = coat * (body.y < 0.97 ? max(bright, 0.10) : bright) * mix(1.36, 2.35, far);
		painted *= 1.0 - 0.80 * dark_below * smoothstep(0.0, 0.30, far) * smoothstep(1.02, 0.94, body.y);
	} else if (stuff > 0.5) {
		mark = 1.0;
		painted = side_mark(mix(mix(vec3(dot(team, vec3(0.3, 0.6, 0.1))), team, 0.80), team, far), enemy, body, 0.34, far) * (0.06 + 1.40 * bright) * mix(1.20, 1.55, far) + team * 0.10 * far; // from near it is dyed cloth and worn paint, and does not glow
	}
	else if (stuff > -0.5 && body.y < 0.97 && body.y > 0.12) painted = max(painted, plain * 0.10 * smoothstep(0.1, 0.5, -dot(facing.xz, normalize(body.xz + vec2(0.0, 0.0001)))));
	// From the usual height one sees his back, his shoulders and his helmet. What is pale or grey there takes the colour of his side, so that one knows at once whose
	// he is. What has a strong colour of its own (brass, lamps, a red cape) keeps it, and so does what he holds.
	float high = smoothstep(0.0, 0.30, far);
	if (sides > 0.5) high = max(high, smoothstep(60.0, 125.0, length(VERTEX))); // sooner than the others: there is nothing else to tell them by
	if (high > 0.0 && stuff > -0.5 && stuff < 2.5 && mark < 0.5) {
		float most = max(max(colour.r, colour.g), colour.b), strong = most > 0.001 ? (most - min(min(colour.r, colour.g), colour.b)) / most : 0.0;
		float seen_ = max(smoothstep(-0.1, 0.4, facing.y), smoothstep(0.1, 0.5, -facing.z)) * smoothstep(0.50, 0.85, body.y);
		float covers = high * seen_ * (0.85 - 0.85 * head) * (stuff > 1.5 || sides > 1.5 ? 1.0 : 1.0 - smoothstep(0.35, 0.60, strong)) * (1.0 - colour.a);
		painted = mix(painted, side_mark(team, enemy, body, 0.34, far) * (0.55 + 0.9 * bright), covers);
		mark = 0.7 * covers;
	}
	if (high > 0.0 && sides > 0.5 && sides < 1.5 && stuff < -0.5 && body.z > 2.0) { // what is in his hands was made around z = 3
		float band = 0.92 * high * smoothstep(-0.44, -0.40, body.z - 3.0) * smoothstep(0.22, 0.18, body.z - 3.0); // its front stays white: that is the missile
		painted = mix(painted, side_mark(team, enemy, body, 0.34, far) * (0.55 + 0.9 * bright), band);
		mark = 0.7 * band;
	}
	if (sides < -0.5 && stuff < -0.5 && body.z > 2.0) painted *= mix(1.0, 0.16, high);
	// And his colours are stronger there: each is only a few points on the screen.
	painted = max(mix(vec3(dot(painted, vec3(0.3, 0.6, 0.1))), painted, 1.0 + 0.35 * far), 0.0) * (1.0 + 0.45 * far) + 0.012 * far;
	if (stuff > -0.5) painted += vec3(0.032, 0.033, 0.037) * (1.0 - far); // black cloth and boots are grey in the light: without it legs in the shade were a hole
	// What cloth is woven of, and the scratches of leather and steel: the picture that all machines share. What is dull is cloth.
	if (close > 0.0 && stuff < 2.5) {
		vec3 across, along;
		bool woven = detail.b > 0.78;
		vec4 grain_ = skin_of(body * (woven ? 2.2 : 1.2), facing, woven ? 3 : 2, me * 0.13, across, along);
		painted *= mix(1.0, 0.55 + 0.9 * grain_.a, close * (woven ? 0.75 : 0.35));
		NORMAL = bumped(NORMAL, body * (woven ? 2.2 : 1.2), VERTEX, (across * (grain_.r - 0.5) + along * (grain_.g - 0.5)) * -1.25 * close * (woven ? 0.7 : 0.4));
	}
	painted = mix(painted, vec3(0.012, 0.010, 0.009) + vec3(0.10, 0.07, 0.05) * colour.rgb, burnt * 0.72);
	float wet = 0.0;
	if (soiled > 0.5) {
		// Where he was: dark and shiny as high as the water stood, and mud, sand or snow on boots and knees. Its edge is torn by the folds.
		float deep = mod(soiled, 8.0) * 0.20, what = mod(floor(soiled / 8.0), 4.0), much = floor(soiled / 32.0) / 7.0;
		float torn = body.y + 0.16 * (bright - 0.3) + 0.05 * sin(body.x * 31.0 + me * 2.0) * sin(body.z * 23.0);
		wet = deep > 0.0 ? smoothstep(deep + 0.05, deep - 0.07, torn) : 0.0;
		painted *= 1.0 - 0.50 * wet;
		if (what > 0.5) {
			float lies = smoothstep(0.16 + 0.52 * much, 0.02 + 0.30 * much, torn) * smoothstep(0.0, 0.3, much);
			painted = mix(painted, (what < 1.5 ? vec3(0.105, 0.072, 0.042) : what < 2.5 ? vec3(0.44, 0.33, 0.20) : SNOW * 1.15) * (0.65 + 0.9 * bright), lies * (what < 1.5 ? 0.88 : 0.72));
		}
	}
	if (weather.y + weather.z > 0.0) painted = powdered(painted, facing.y, (1.0 - 0.75 * mark) * (1.0 - burnt) * 0.22);
	ALBEDO = under_cloud * remembered(painted, max(sight, 0.25)) * (1.0 - mist);
	NORMAL_MAP = vec3(detail.rg, 1.0);
	ROUGHNESS = mix(clamp(detail.b, 0.25, 1.0), 0.95, burnt) * (1.0 - 0.45 * max(weather.x, wet));
	METALLIC = detail.a * 0.7 * (1.0 - burnt);
	SPECULAR = 0.45 - 0.35 * burnt;
	AO = open_sky;
	EMISSION = colour.rgb * colour.a * 2.6 * (1.0 - burnt) + mist_colour.rgb * mist;
	if (stuff > 2.5) EMISSION += painted * vec3(0.16, 0.13, 0.12) * (1.0 - night.x) * (1.0 - burnt) * max(sight, 0.25); // what the ground and his collar throw back into a face in the shade
	else EMISSION += painted * vec3(0.085, 0.09, 0.10) * (1.0 - far) * (1.0 - night.x) * (1.0 - burnt) * max(sight, 0.25); // and into cloth: a worker behind his hall was a black form
	if (night.x > 0.0) {
		// In the dark a man keeps a little light of his own, and his marks more, so that nobody has to look for him.
		vec3 lit = lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz);
		EMISSION += painted * (lit + night.x * mix(vec3(0.13, 0.145, 0.17), vec3(0.42), mark) + night.y * mix(vec3(0.03, 0.05, 0.08), vec3(0.40), mark)) * (1.0 - 0.7 * burnt) + lamp_of(team) * night.x * 0.50 * mark * (1.0 - burnt) * (1.0 - mist) * max(sight, 0.25);
	}
}
