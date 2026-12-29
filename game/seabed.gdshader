shader_type spatial;
render_mode cull_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://cloud_shade.gdshaderinc"

// What grows and lies on the floor of the sea: see SeaFloorView.cs and SeaShapes.cs. Under water weed stands up and sways in the swell, and
// everything has its colours. When the sea has gone it lies flat, dark and wet, and dries slowly.
global uniform vec2 sea_line;  // the height of the sea, and up to where things are still wet from it
uniform vec4 blast;            // where something went off in the water, and how strong it was
uniform float blast_age = -1.0; // s since then
varying vec3 paint;
varying flat vec2 fog;
varying float stuff;           // 0 stone and wood, 1 weed, 2 coral
varying float high;            // of this point, in m
varying float mist;
varying flat float sun;
varying vec3 body;

void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz;
	fog = fog_of(root);
	float grown = smoothstep(0.30, 0.65, fog.x), luck = INSTANCE_CUSTOM.x, size = INSTANCE_CUSTOM.y;
	mat3 turn = mat3(MODEL_MATRIX);
	vec3 rel = turn * VERTEX;
	stuff = UV.y;
	// Each piece has its pattern turned and scaled in its own way, or one pattern would run over all of them.
	float a = luck * 57.0, c = luck * 91.0;
	body = VERTEX * size * (0.8 + 0.5 * fract(luck * 13.7));
	body.xy = mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * body.xy;
	body.yz = mat2(vec2(cos(c), sin(c)), vec2(-sin(c), cos(c))) * body.yz;
	body += root.x + luck * 17.0;
	float bends = UV.x * size, water = max(sea_line.x - root.y, 0.0);
	if (bends > 0.0) {
		// The swell carries all weed to and fro together, and each plant is a little late.
		float beat = TIME * 0.9 - dot(root.xz, vec2(0.055, 0.041)) + luck * 1.3, deep = smoothstep(0.1, 0.8, water);
		vec2 way = vec2(0.80, 0.60);
		float push = (sin(beat) + 0.35 * sin(beat * 2.3 + luck * 5.0)) * 0.20 + 0.10;
		rel.xz += deep * bends * bends / (0.6 + bends) * (way * push + vec2(-way.y, way.x) * 0.10 * sin(TIME * 1.7 + luck * 6.28 + bends * 2.0));
		if (blast_age >= 0.0 && blast_age < 4.0) {
			// The front presses it down on its way out, and then it swings back and forth.
			vec2 off = root.xz - blast.xz;
			float far = length(off), late = blast_age - far / 32.0;
			if (late > 0.0) {
				float press = blast.w * 1.5 * exp(-far / 14.0) * exp(-1.3 * late) * cos(4.2 * late) * smoothstep(0.0, 0.06, late) * deep;
				rel.xz += off / max(far, 0.3) * press * bends;
				rel.y *= 1.0 - min(0.55, 0.45 * abs(press));
			}
		}
		// It cannot be higher than the water: what is left lies on the surface, or on the ground when there is none.
		float room = max(water * 0.93, 0.05 + 0.10 * luck), over = max(rel.y - room, 0.0);
		vec2 falls = normalize(way * 1.2 + vec2(sin(luck * 6.28), cos(luck * 6.28)) + rel.xz * 0.8);
		rel.y = min(rel.y, room + 0.05 * sin(bends * 5.0 + luck * 9.0) * step(0.001, over));
		rel.xz += falls * over * 0.85;
	}
	vec3 at = root + rel * grown;
	VERTEX = (inverse(MODEL_MATRIX) * vec4(at, 1.0)).xyz;
	high = at.y;
	vec3 tone = mix(vec3(1.0), vec3(1.0 + 0.35 * sin(luck * 40.0), 1.0 + 0.18 * sin(luck * 63.0), 1.0 + 0.35 * cos(luck * 51.0)), stuff > 1.5 ? 0.8 : 0.35);
	paint = COLOR.rgb * tone * (0.82 + 0.36 * luck);
	sun = cloud_shadow(root.xz);
	mist = mist_colour.a > 0.0 ? mist_over(root.xz, root.y, 0.42) * 0.85 : 0.0;
}

void fragment() {
	// From near a grain of its own: pores, cracks, slime.
	float grain = texture(paper_map, body.xz * 0.21 + body.y * vec2(0.13, 0.17)).g, spots = texture(paper_map, body.zx * 0.53 - body.y * vec2(0.31, 0.23)).r;
	vec3 skin = paint * (0.62 + 0.55 * grain + 0.35 * spots);
	if (stuff > 1.5) {
		// Coral: thousands of cups, pale where it grows, with folds between them. From some metres away they melt together.
		float near = smoothstep(16.0, 3.0, -VERTEX.z), cups = texture(paper_map, body.xz * 1.7 + body.y * vec2(1.1, 1.4)).r, folds = texture(paper_map, body.zx * 0.9 + body.y * vec2(-0.8, 0.7)).g;
		skin = pow(max(paint, 0.0), vec3(1.22)) * (0.60 + 0.75 * mix(0.5, smoothstep(0.30, 0.68, cups), near) + 0.45 * smoothstep(0.35, 0.62, folds)) * (0.8 + 0.4 * spots);
	}
	// Under water it lives. In the air its colours are gone within minutes: weed is brown and black, coral is dull.
	float lives = smoothstep(-0.12, 0.25, sea_line.x - high), wet = smoothstep(sea_line.y + 0.35, sea_line.y - 0.05, high);
	float light = dot(skin, vec3(0.3, 0.55, 0.15));
	vec3 dry = stuff > 1.5 ? mix(vec3(light), skin, 0.45) * vec3(1.02, 0.96, 0.84) * 0.72 : stuff > 0.5 ? mix(vec3(light), skin, 0.55) * vec3(0.95, 0.90, 0.70) * 0.62 : skin * 0.86;
	skin = mix(dry, skin, lives) * mix(1.0, 0.68, wet * (1.0 - lives));
	if (weather.y > 0.0 && lives < 1.0) skin = mix(skin, SNOW, weather.y * 0.7 * (1.0 - wet) * (1.0 - lives));
	vec3 lean = FRONT_FACING ? NORMAL : -NORMAL;
	NORMAL = normalize(lean + 0.45 * (vec3(grain, spots, 0.5) - 0.5));
	ALBEDO = remembered(min(skin, vec3(0.9)), fog.y) * sun * (1.0 - mist);
	if (stuff > 0.5 && stuff < 1.5) BACKLIGHT = skin * vec3(0.9, 0.8, 0.3) * lives * sun * mix(0.3, 1.0, fog.y);
	ROUGHNESS = mix(mix(0.92, 0.38, wet), 0.8, lives);
	SPECULAR = mix(0.2, 0.5, wet * (1.0 - lives));
	EMISSION = mist_colour.rgb * mist * mix(0.62, 1.0, fog.y);
	if (night.x > 0.0) EMISSION += skin * lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz) * mix(0.12, 0.85, fog.y);
}
