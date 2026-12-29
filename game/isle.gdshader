shader_type spatial;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://cloud_shade.gdshaderinc"

// The walking island. It is too large for a baked texture, so every corner brings its shade and what it is made of (tools/blender/isle.py), and the rest is painted
// here: rock in layers with grass where it is flat, cast concrete, steel plates, windows, fire. UV: shade, material. UV2: glow, a number of its own.
uniform sampler2DArray colour_layers : filter_linear_mipmap, repeat_enable;
uniform sampler2DArray detail_layers : filter_linear_mipmap, repeat_enable;
uniform sampler2D deck_map : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform bool has_deck;          // the picture of the deck belongs to this piece
uniform vec3 team = vec3(0.7, 0.12, 0.06);
uniform float lamps_on = 1.0;   // the windows and lamps
uniform float burns = 1.0;      // how bright its fire is
uniform float cracks = 0.0;     // how much of it shows through the rock
uniform float broken = 0.0;     // 1: shot to pieces
uniform float wet = 0.0;        // just out of the sea
uniform float hurt = 0.0;       // it was hit a moment ago
uniform bool eye = false;       // this lens is one of its two eyes
uniform float stares = 0.0;     // it is about to move or to burn
global uniform vec2 sea_line;

varying flat int what;
varying flat float own;
varying float shade;
varying float glow;
varying vec3 at;        // on the piece
varying vec3 facing;
varying vec3 there;     // in the world
varying flat float under_cloud;

void vertex() {
	shade = UV.x;
	what = int(UV.y + 0.5);
	glow = UV2.x;
	own = UV2.y;
	// What was shot lies in itself: lower and crooked.
	if (broken > 0.0 && what != 0) {
		float luck = fract(sin(dot(floor(VERTEX.xz / 3.0), vec2(12.99, 78.23))) * 4375.85);
		VERTEX.y *= mix(1.0, 0.32 + 0.45 * luck, broken);
		VERTEX.xz += broken * 1.3 * (vec2(luck, fract(luck * 7.0)) - 0.5) * smoothstep(1.0, 6.0, VERTEX.y);
	}
	at = VERTEX;
	facing = NORMAL;
	there = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	under_cloud = cloud_shadow(MODEL_MATRIX[3].xz);
}

float lines(float v, float every, float wide) { return smoothstep(wide, wide * 0.4, abs(fract(v / every + 0.5) - 0.5) * every); }

void fragment() {
	vec3 n = normalize(facing), w = pow(abs(n), vec3(4.0));
	w /= w.x + w.y + w.z;
	vec2 wall = abs(n.x) > abs(n.z) ? at.zy : at.xy;
	if (abs(n.y) > 0.75) wall = at.xz;
	float lumps = texture(paper_map, (at.xz + at.y * 0.7) / 61.0).r, fine = texture(paper_map, wall / 9.0).r, run = texture(paper_map, vec2(wall.x / 7.0, wall.y / 90.0)).r;
	vec3 colour = vec3(0.4), light = vec3(0.0);
	float rough = 0.9, metal = 0.0;
	vec3 bump = vec3(0.5, 0.5, 1.0);
	// Rock and deck look into the pictures of the ground here, once each and not in their branches: docs/speed.md.
	vec4 near = vec4(0.5), wide = vec4(0.5), plan = vec4(0.0);
	bool flat_top = n.y > 0.6;
	float soft = 0.0;
	if (what < 2) {
		if (what == 1 && has_deck) {
			plan = texture(deck_map, vec2((at.x + 116.0) / 232.0, (at.z + 76.0) / 152.0));
			soft = smoothstep(0.0, 0.06, plan.g - max(plan.r, plan.b));
		}
		vec3 place = what == 0 ? vec3(wall / 9.0, 2.0) : vec3(at.xz / 6.5, soft > 0.5 ? 7.0 : 11.0);
		near = texture(colour_layers, place);
		bump = texture(detail_layers, place).rgb;
		wide = texture(colour_layers, flat_top ? vec3(at.xz / 7.0, 7.0) : vec3(wall / 31.0 + 0.3, 2.0));
	}
	if (what == 0) {
		vec4 stone = near, rocks = flat_top ? near : wide;
		float layer = fract(at.y * 0.21 + 1.4 * lumps + 0.05 * sin(at.x * 0.11));
		colour = mix(vec3(0.255, 0.215, 0.170), vec3(0.42, 0.375, 0.30), smoothstep(0.35, 0.75, layer)) * (0.35 + 0.75 * stone.r + 0.6 * rocks.r);
		colour = mix(colour, vec3(0.20, 0.185, 0.165) * (0.5 + stone.r), smoothstep(0.62, 0.8, run) * (1.0 - w.y) * 0.6);
		// Grass where it is flat, and moss that hangs over the edge.
		float green = smoothstep(0.66, 0.84, n.y + 0.22 * (fine - 0.5) + 0.12 * (stone.r - 0.5)) * smoothstep(9.0, 15.0, at.y + 5.0 * lumps);
		vec4 blades = wide;
		vec3 lawn = mix(vec3(0.135, 0.175, 0.045), vec3(0.265, 0.250, 0.085), smoothstep(0.4, 0.75, lumps)) * (0.3 + 1.4 * blades.r);
		colour = mix(colour, lawn, green);
		rough = mix(0.86, 0.96, green);
		// Fire behind the rock.
		float vein = glow * (0.55 + 0.45 * sin(at.y * 1.7 + TIME * 1.3 + 9.0 * lumps));
		light += mix(vec3(1.9, 0.42, 0.05), vec3(3.2, 1.7, 0.5), glow * glow) * vein * cracks * burns;
		colour *= 1.0 - 0.6 * min(glow, 1.0) * cracks;
	} else if (what == 1) {
		if (has_deck) {
			colour = plan.rgb * (0.45 + 1.1 * near.r);
		} else colour = vec3(0.27, 0.27, 0.265) * (0.6 + 0.7 * fine) * (1.0 - 0.4 * lines(at.z, 3.0, 0.1)) + vec3(0.5, 0.46, 0.33) * lines(at.x, 100.0, 0.35) * step(0.5, fract(at.z / 6.0)) * step(at.y, 1.0);
	} else if (what == 2) {
		float joint = max(lines(wall.x, 4.2, 0.10), lines(wall.y, 2.8, 0.10));
		colour = vec3(0.43, 0.415, 0.375) * (0.72 + 0.4 * fine + 0.12 * own) * (1.0 - 0.35 * joint);
		colour *= mix(vec3(1.0), vec3(0.62, 0.56, 0.48), smoothstep(0.48, 0.75, run) * (1.0 - w.y) * 0.75);
		rough = 0.88;
	} else if (what == 3 || what == 4) {
		float plate = max(lines(wall.x, 2.6, 0.07), lines(wall.y, 1.9, 0.07)), rust = smoothstep(what == 4 ? 0.30 : 0.56, what == 4 ? 0.62 : 0.80, 0.6 * run + 0.5 * fine);
		vec2 cell = abs(fract(wall / vec2(0.65, 1.9)) - 0.5);
		colour = mix(vec3(0.215, 0.23, 0.24), vec3(0.30, 0.305, 0.30), own) * (0.75 + 0.5 * fine) * (1.0 - 0.5 * plate);
		colour = mix(colour, vec3(0.235, 0.115, 0.055) * (0.6 + 0.8 * fine), rust * 0.85);
		rough = mix(0.52, 0.85, rust);
		metal = 0.30 * (1.0 - rust);
	} else if (what == 5) { colour = vec3(0.86, 0.82, 0.74) * (0.80 + 0.22 * fine) * mix(1.0, 0.72, smoothstep(0.5, 0.8, run) * (1.0 - w.y)); }
	else if (what == 6) { colour = mix(vec3(0.42, 0.115, 0.055), vec3(0.50, 0.21, 0.09), own) * (0.7 + 0.5 * fine) * (1.0 - 0.3 * lines(at.x + at.z, 0.9, 0.25)); }
	else if (what == 7) { colour = vec3(0.20, 0.135, 0.080) * (0.6 + 0.8 * run) * (1.0 - 0.45 * lines(wall.y, 0.5, 0.06)); }
	else if (what == 8 || what == 9) {
		colour = what == 8 ? mix(vec3(0.028, 0.062, 0.022), vec3(0.060, 0.100, 0.030), own) : mix(vec3(0.075, 0.115, 0.030), vec3(0.175, 0.165, 0.045), own);
		colour *= (0.55 + 0.9 * fine) * (0.75 + 0.5 * smoothstep(-0.2, 0.9, n.y));
	} else if (what == 10) {
		colour = team * (0.30 + 0.25 * fine) * mix(1.0, 0.6, smoothstep(0.55, 0.8, run));
		rough = 0.6;
	} else if (what == 11) {
		float lit = glow * lamps_on * (1.0 - broken), flat_ = 0.72 + 0.28 * sin(own * 40.0);
		colour = mix(vec3(0.03, 0.045, 0.055), vec3(0.45, 0.30, 0.13), lit);
		light += mix(vec3(1.9, 1.05, 0.38), vec3(1.7, 1.35, 0.8), own) * lit * flat_ * 1.25;
		rough = 0.25;
	} else if (what == 12) {
		float a = fine, b = texture(paper_map, at.xy / 9.0 - vec2(0.02, 0.05) * TIME).r, crust_ = smoothstep(0.42, 0.62, 0.5 * a + 0.5 * b);
		float heat = burns * glow * (1.0 - broken);
		colour = vec3(0.05, 0.03, 0.025);
		light += mix(vec3(1.3, 0.22, 0.02), vec3(4.6, 2.5, 0.8), crust_) * heat;
	} else if (what == 13) {
		float lit = glow * lamps_on * (1.0 - broken);
		if (eye) {
			// A warm lamp in a bowl of brass, 3 m behind thick glass with rings: one can look into it. Only at night, and before it moves, it is bright.
			vec3 sees = transpose(mat3(MODEL_MATRIX)) * mat3(INV_VIEW_MATRIX) * VIEW;
			vec2 deep = at.xy - sees.xy / max(sees.z, 0.35) * 2.6;
			float r = length(deep), rings = 0.5 + 0.5 * cos(length(at.xy) * 8.5), bowl = smoothstep(5.2, 0.6, r);
			float bright = lit * mix(0.30, 1.0, max(night.x, stares));
			colour = mix(vec3(0.018, 0.014, 0.012), vec3(0.20, 0.115, 0.040), bowl * (0.6 + 0.4 * rings));
			light += (vec3(1.05, 0.42, 0.09) * bowl * bowl * (0.65 + 0.5 * rings) + vec3(3.4, 2.0, 0.85) * smoothstep(1.35, 0.5, r) + vec3(0.9, 0.45, 0.13) * exp(-r * 0.75)) * bright;
		} else {
			colour = vec3(0.35, 0.42, 0.45);
			light += vec3(2.6, 2.7, 2.3) * lit;
		}
		rough = 0.15;
	} else if (what == 14) { colour = vec3(0.025, 0.026, 0.028); rough = 0.7; }
	else if (what == 15) { colour = vec3(0.50, 0.33, 0.12) * (0.6 + 0.6 * fine); rough = 0.35; metal = 0.7; }
	// Weed and mud as far as the sea reaches, and water that still runs down.
	float low = smoothstep(sea_line.x + 5.0, sea_line.x - 1.0, there.y + 5.0 * (run - 0.5) + 2.0 * (fine - 0.5));
	if (what < 5) colour = mix(colour, mix(vec3(0.075, 0.085, 0.035), vec3(0.14, 0.12, 0.08), fine) * (0.5 + fine), low * 0.75 * (1.0 - 0.7 * step(0.7, n.y) * step(12.0, at.y)));
	float drips = clamp(max(low * 0.7, wet * (0.55 + 0.45 * run)), 0.0, 1.0) * step(float(what), 7.5);
	colour *= 1.0 - 0.38 * drips;
	rough *= 1.0 - 0.62 * drips;
	colour = mix(colour, vec3(0.022, 0.019, 0.017) + 0.14 * colour, broken * 0.85);
	if (weather.y + weather.z > 0.0) colour = powdered(colour, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y, 0.5);
	float sky = mix(0.42, 1.0, shade);
	float sight = mix(0.62, 1.0, fog_of(there).y);
	ALBEDO = colour * sky * under_cloud * sight;
	AO = shade;
	AO_LIGHT_AFFECT = 0.35;
	ROUGHNESS = clamp(rough, 0.12, 1.0);
	METALLIC = metal;
	SPECULAR = 0.4;
	if (what < 2) NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4((bump.x - 0.5) * (abs(n.y) > 0.6 ? vec3(1.0, 0.0, 0.0) : vec3(n.z, 0.0, -n.x)) + (bump.y - 0.5) * (abs(n.y) > 0.6 ? vec3(0.0, 0.0, 1.0) : vec3(0.0, 1.0, 0.0)), 0.0)).xyz * 1.5);
	EMISSION = light * mix(0.75, 1.0, sight) + vec3(1.0, 0.75, 0.5) * hurt * 0.10 * colour;
	if (night.x > 0.0) EMISSION += colour * sky * (lamps(there.xz) * smoothstep(60.0, 0.0, there.y) + night.x * vec3(0.12, 0.135, 0.17));
}
