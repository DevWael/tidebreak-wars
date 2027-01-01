shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

// All shots, hits, fire, smoke and spray. Each instance is written once, when it is born, and the graphics card moves it: see
// Effects.Engine.cs. Its place is where it was born; the first axis is how it moves (or from where to where a streak goes), the
// second one its size, how much it grows and how long it lives, the third one when it was born, its kind and how long a tracer flies.
// INSTANCE_CUSTOM: seed, how low it may sink, how much it brakes, one more number of its kind.
#include "res://night.gdshaderinc"
#include "res://living.gdshaderinc"
#include "res://blaze.gdshaderinc"
uniform sampler2D lumps_map : filter_linear_mipmap, repeat_enable; // round lumps, fine noise
uniform float clock;

// These are the numbers of Effects.Kind.
const float FIRE = 1.0, SMOKE = 2.0, SPRAY = 3.0, FLASH = 4.0, SPARK = 5.0, TRACER = 6.0, BOLT = 7.0, BEAM = 8.0, RING = 9.0, STAR = 10.0, RIBBON = 11.0, CHIP = 12.0, SLASH = 13.0, BLAST = 14.0, FLAME = 15.0, GLOW = 16.0;

varying flat vec4 puff;      // kind, age 0 to 1, seed, turn
varying flat vec4 paint;
varying flat vec3 lit_by;    // at night: the light of fires and lamps on smoke
varying flat vec2 light_way; // where the sun is, seen in the turned picture
varying flat vec3 sky_way;   // where the sky is in it, and how high the puff is
varying flat vec2 more;      // the last number of the instance, and its length in m

varying float clear;           // what is left of smoke in front of the living; of light: how high over the ground this point is, so that it ends softly there; of a tracer: its half width in m

// A colour without its white: what is left of a light at its edge, so that one sees whose it is.
vec3 deep(vec3 colour) { return colour * colour / max(max(colour.r, max(colour.g, colour.b)), 0.01); }

bool is(float kind) { return abs(puff.x - kind) < 0.5; }

void vertex() {
	vec3 way = MODEL_MATRIX[0].xyz, size_of = MODEL_MATRIX[1].xyz, middle = MODEL_MATRIX[3].xyz;
	float life = max(size_of.z, 0.001), age = clock - MODEL_MATRIX[2].x, seed = INSTANCE_CUSTOM.x, brake = max(INSTANCE_CUSTOM.z, 0.05);
	float slow = (1.0 - exp(-brake * age)) / brake, size = max(0.0, size_of.x + size_of.y * slow), fly = MODEL_MATRIX[2].z;
	puff = vec4(MODEL_MATRIX[2].y, age / life, seed, seed * 6.28 + age * (seed - 0.5));
	paint = COLOR;
	if (is(SMOKE)) paint.a *= mix(1.0, 0.55, smoothstep(3.5, 10.0, size)); // a great cloud is thin, or it would hide who fights
	more = vec2(INSTANCE_CUSTOM.w, fly); // of a glare: how it is turned, and its form
	lit_by = vec3(0.0);
	light_way = vec2(0.0);
	sky_way = vec3(0.0, 1.0, middle.y);
	clear = 1.0;
	if (night.x + night.y > 0.0 && (is(SMOKE) || is(SPRAY) || is(RIBBON) || is(CHIP))) {
		paint.rgb = dusked(paint.rgb);
		lit_by = min(lamps(middle.xz), vec3(1.6)) * vec3(0.10, 0.095, 0.09);
	}
	vec3 along = vec3(0.0), at;
	if (age < 0.0 || age > life) POSITION = vec4(0.0, 0.0, -2.0, 1.0);
	else if (is(RING) || is(SLASH) || is(GLOW)) {
		// Flat on the ground, a little towards the eye, so that no bump hides it.
		vec2 turned = VERTEX.xy * size;
		if (is(SLASH)) { vec2 to = normalize(way.xz + vec2(0.0001, 0.0)); turned = vec2(to.x * turned.y + to.y * turned.x, to.y * turned.y - to.x * turned.x); }
		at = (VIEW_MATRIX * vec4(middle + vec3(turned.x, 0.0, turned.y), 1.0)).xyz;
		at.z += 1.2;
		POSITION = PROJECTION_MATRIX * vec4(at, 1.0);
	} else if (puff.x > 3.5 && puff.x < 13.5 && !is(STAR)) {
		if (is(SPARK) || is(CHIP)) {
			// The streak shows the way it flew in the last moment.
			float fall = is(CHIP) ? 9.8 : 14.0;
			vec3 speed = way * exp(-brake * age) + vec3(0.0, -fall * age, 0.0);
			middle += way * slow + vec3(0.0, -0.5 * fall * age * age, 0.0);
			if (is(CHIP)) {
				// A small thing that tumbles, falls and lies.
				bool lies = middle.y < INSTANCE_CUSTOM.y;
				middle.y = max(middle.y, INSTANCE_CUSTOM.y);
				float turn = seed * 40.0 + (lies ? 0.0 : age * (9.0 + 16.0 * fract(seed * 7.0)));
				along = vec3(cos(turn) * cos(seed * 50.0), lies ? 0.0 : sin(turn), cos(turn) * sin(seed * 50.0)) * size * more.x;
				if (lies) along = vec3(cos(seed * 50.0), 0.0, sin(seed * 50.0)) * size * more.x;
			} else along = speed * 0.035;
		} else if (is(TRACER)) {
			// Its head is at the target when the rules say so; the tail comes after it.
			float whole = length(way), gone = age / max(fly, 0.01) * whole, head = min(gone, whole), tail = clamp(gone - more.x, 0.0, head - 0.05);
			along = way / whole * (head - tail) * 0.5;
			middle += way / whole * (head + tail) * 0.5;
		} else {
			along = way * 0.5;
			middle += along;
			if (is(BOLT) || is(BEAM)) size *= 1.0 - puff.y * 0.6;
			if (is(RIBBON)) middle += vec3(1.9, 0.9, 0.7) * age * 0.7; // it hangs in the wind
		}
		more.y = length(along) * 2.0;
		at = (VIEW_MATRIX * vec4(middle, 1.0)).xyz;
		along = (VIEW_MATRIX * vec4(along, 0.0)).xyz;
		vec2 across = normalize(vec2(-along.y, along.x) + vec2(0.0001, 0.0));
		// abs: the picture is drawn standing on its head, so that number is below 0, and without abs no least width works
		float point = -at.z * 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y);
		size = max(size, (is(RIBBON) ? 1.0 : 1.5) * point);
		if (is(RIBBON)) {
			along += normalize(along + vec3(0.0001, 0.0, 0.0)) * size * 0.8; // the pieces overlap
			vec2 sun = (VIEW_MATRIX * vec4(0.45, 0.74, 0.50, 0.0)).xy;
			light_way = vec2(dot(across, sun), 0.0);
		}
		at += along * VERTEX.y + vec3(across * VERTEX.x * size, 0.0);
		if (is(TRACER)) clear = size;
		if (is(FLASH)) {
			at *= 1.0 - min(size, 0.3 * length(at)) / length(at);
			clear = ((INV_VIEW_MATRIX * vec4(at, 1.0)).y - INSTANCE_CUSTOM.y) / (0.6 * size);
		}
		POSITION = PROJECTION_MATRIX * vec4(at, 1.0);
	} else {
		bool fire = is(FIRE);
		if (puff.x > 0.5) middle += way * slow;
		else middle += way * slow;
		if (is(SPRAY)) middle.y -= 7.0 * age * age;
		if (is(SMOKE)) middle += vec3(1.9, 2.1 * fly, 0.7) * age; // it drifts with the wind and rises
		bool light = puff.x < 0.5 || is(STAR);
		if (!light) middle.y = max(middle.y, INSTANCE_CUSTOM.y + size * 0.3);
		float turn = fire ? 0.5 * sin(puff.w * 3.0) : puff.w, s = sin(turn), c = cos(turn); // flames lick upwards
		if (is(STAR)) { s = sin(more.x); c = cos(more.x); }
		if (is(BLAST)) { s = 0.35 * sin(seed * 91.0); c = sqrt(1.0 - s * s); middle += vec3(1.9, 1.2 * fly, 0.7) * age * 0.6; }
		if (is(FLAME)) {
			// It stands on its foot, leans with the wind, and comes and goes with its size.
			s = -0.10 - 0.08 * sin(clock * 1.7 + seed * 40.0); c = sqrt(1.0 - s * s);
			size *= smoothstep(0.0, 0.10, puff.y) * mix(0.55, 1.0, smoothstep(1.0, 0.55, puff.y));
		}
		at = (VIEW_MATRIX * vec4(middle, 1.0)).xyz;
		vec2 corner = VERTEX.xy + vec2(0.0, is(FLAME) ? 0.86 : is(BLAST) ? 0.30 : 0.0);
		at.xy += vec2(c * corner.x - s * corner.y, s * corner.x + c * corner.y) * size * (is(SMOKE) ? mix(vec2(1.0), vec2(1.45, 0.85), dusty(paint.rgb)) : vec2(1.0)); // dust lies wide and flat
		// Nearer to the eye by its own size, at the same point of the screen, or the ground would cut it in half.
		at *= 1.0 - min(size * 1.05, 0.6 * length(at)) / length(at);
		vec2 sun = (VIEW_MATRIX * vec4(0.45, 0.74, 0.50, 0.0)).xy; // the same sun as in Terrain
		light_way = vec2(c * sun.x + s * sun.y, c * sun.y - s * sun.x);
		sky_way.xy = vec2(s, c);
		if (light) clear = ((INV_VIEW_MATRIX * vec4(at, 1.0)).y - INSTANCE_CUSTOM.y) / (0.4 * size);
		if (is(SMOKE)) clear = clear_of(CAMERA_POSITION_WORLD, middle, (INV_VIEW_MATRIX * vec4(at, 1.0)).xyz, max(INSTANCE_CUSTOM.y, MODEL_MATRIX[3].y - 2.0));
		POSITION = PROJECTION_MATRIX * vec4(at, 1.0);
	}
}

void fragment() {
	vec2 p = vec2(UV.x, 1.0 - UV.y) * 2.0 - 1.0;
	float far = length(p), age = puff.y;
	// All that is made of gas looks into its film here, once for all kinds: each is mirrored by its own luck.
	float side = fract(puff.z * (is(FIRE) ? 9.0 : 7.0)) < 0.5 ? 1.0 : -1.0;
	vec4 gas = vec4(0.0);
	if (is(FIRE) || is(SMOKE) || is(BLAST) || is(FLAME)) {
		float film = puff.z < 0.5 ? BALL : BURST, n = 5.0 + 32.0 * age;
		vec2 at = vec2(p.x * side, p.y);
		if (is(FIRE)) at = vec2(at.x, at.y + 0.10) * 0.80;
		else if (is(SMOKE)) { film = FUMES; at *= mix(0.56, 0.84, age); n = 14.0 + 49.0 * age; }
		else if (is(BLAST)) { at *= 0.84; n = 2.0 + 61.0 * pow(age, 0.78); }
		else { film = FLAMES; n = mod(clock * 22.0 + puff.z * 640.0, 64.0); }
		gas = film_at(film, at, n);
	}
	if (puff.x < 0.5) {
		ALBEDO = paint.rgb * pow(max(0.0, 1.0 - far), 2.2) * paint.a * (1.0 - age * age);
		ALPHA = 0.0;
	} else if (is(FIRE)) {
		// One lump of a fire ball: white hot, then orange with dark folds, and it ends as soot.
		float cover = inside(p) * smoothstep(0.02, 0.5, gas.g) * smoothstep(1.0, 0.72, age);
		ALBEDO = (burning(heat_of(gas) * (1.0 - 0.25 * age)) + vec3(0.030, 0.026, 0.024) * lit_from(gas, light_way)) * cover * paint.rgb;
		ALPHA = cover * mix(0.72, 0.95, age);
	} else if (is(SMOKE)) {
		float dust = dusty(paint.rgb);
		float cover = inside(p) * mix(smoothstep(0.0, 0.8, gas.g), 0.85 * gas.g * gas.g, dust) * paint.a * clear * smoothstep(1.0, 0.50, age) * smoothstep(0.0, 0.14, age);
		float lit = mix(lit_from(gas, light_way * vec2(side, 1.0)), 0.95, 0.55 * dust);
		ALBEDO = (thinned(paint.rgb, age, dust) * lit * mix(1.0, 0.5, night.x * (1.0 - dust)) + lit_by * lamp_from(gas, sky_way.xy * vec2(side, 1.0), sky_way.z)) * cover;
		ALPHA = cover;
	} else if (is(SPRAY)) {
		vec2 at = p * 0.21 + vec2(puff.z, puff.z * 7.3);
		vec2 lumps = texture(lumps_map, at + vec2(0.0, -age * 0.03)).rg;
		float body = 1.0 - far + 0.85 * (lumps.r - 0.55) + 0.25 * (lumps.g - 0.5);
		// Drops: fine grains that fly apart.
		float grain = texture(lumps_map, at * 4.0).g;
		float cover = smoothstep(-0.05, 0.85, body) * smoothstep(0.10 + 0.45 * age, 0.60 + 0.45 * age, grain + 0.35 * body) * paint.a * smoothstep(1.0, 0.4, age);
		float lit = clamp(0.55 + 0.65 * dot(p, light_way) + 1.6 * (lumps.r - 0.5), 0.0, 1.0); // the colour of the sea in its own shade
		ALBEDO = (paint.rgb * mix(vec3(0.34, 0.54, 0.62), vec3(1.04), lit) + lit_by * 2.0) * cover;
		ALPHA = cover;
	} else if (is(BLAST)) {
		// A whole blast in one picture: it throws itself apart, folds, and goes out as black smoke. More: how much of that smoke is left.
		float cover = inside(p) * smoothstep(0.0, 0.7, gas.g) * smoothstep(1.0, 0.42, age), soot = mix(1.0, more.x, smoothstep(0.35, 0.10, gas.r));
		float lit = lit_from(gas, light_way * vec2(side, 1.0));
		ALBEDO = (burning(heat_of(gas)) + (paint.rgb * lit + lit_by * lamp_from(gas, sky_way.xy * vec2(side, 1.0), sky_way.z)) * soot) * cover;
		ALPHA = cover * soot;
	} else if (is(FLAME)) {
		float cover = smoothstep(0.02, 0.75, gas.g) * paint.a;
		ALBEDO = (burning(gas.r * mix(1.30, 0.95, smoothstep(-0.7, 0.8, p.y))) * paint.rgb + vec3(0.02)) * cover;
		ALPHA = cover * 0.80;
	} else if (is(GLOW)) {
		// What a fire throws on the ground around it.
		float near = max(0.0, 1.0 - far);
		ALBEDO = paint.rgb * near * near * (1.0 - age) * (1.0 - age);
		ALPHA = 0.0;
	} else if (is(FLASH)) {
		// A tongue of fire out of the barrel, widest near the muzzle.
		float along = 0.5 + 0.5 * p.y;
		if (more.x > 1.5) {
			// Out of the engine of a jet: dark at the nozzle, then blue, then orange, and it trembles. More: 2 with little power, 3 with all of it.
			float power = more.x - 2.0, shiver = texture(lumps_map, vec2(puff.z * 5.0 + p.x * 0.10, along * 0.35 - clock * 5.0)).r - 0.5, across = abs(p.x);
			float wide = mix(0.62, 0.10, along) + 0.10 * sin(clamp(along * 3.5, 0.0, 3.14)), end = 0.80 + 0.35 * shiver;
			float body = smoothstep(wide, wide * 0.35, across + 0.12 * abs(shiver)) * smoothstep(end, end * 0.35, along) * smoothstep(0.0, 0.03, along);
			float dark = smoothstep(0.20, 0.02, along) * smoothstep(0.50, 0.10, across);
			vec3 colour = mix(vec3(0.10, 0.28, 1.05), vec3(1.25, 0.40, 0.06), smoothstep(0.16, 0.52, along + 0.25 * across));
			colour += vec3(0.30, 0.32, 0.45) * smoothstep(0.25, 0.0, across) * smoothstep(0.10, 0.26, along) * smoothstep(0.60, 0.30, along) * (0.5 + power); // the hot middle
			colour = mix(colour, vec3(0.02, 0.03, 0.07), dark);
			ALBEDO = colour * body * mix(0.70, 1.15, power);
			ALPHA = body * mix(0.55, 0.75, power);
		} else if (more.x > 0.5) {
			// Of a weapon in a hand: a torn tongue with some points beside it, white at the barrel, orange outside, and no two alike.
			vec2 rough_ = texture(lumps_map, vec2(puff.z * 7.0 + p.x * 0.22, puff.z * 3.0 + along * 0.30)).rg;
			float side_ = p.x + 0.35 * (rough_.r - 0.5) * along, points = abs(fract(puff.z * 5.0 + side_ * 2.4 + 0.3 * along) - 0.5) * 2.0;
			float reach = (0.58 + 0.42 * points * fract(puff.z * 31.0 + floor(side_ * 2.4 + puff.z * 5.0) * 0.37 + 0.5)) * (1.0 - 0.55 * abs(side_));
			float body = smoothstep(reach, reach * 0.55, along + 0.25 * (rough_.g - 0.5)) * smoothstep(0.05 + 0.80 * sqrt(along), 0.02 + 0.42 * sqrt(along), abs(side_));
			float heat = clamp(1.0 - along / max(reach, 0.05) - 0.5 * abs(side_), 0.0, 1.0);
			ALBEDO = mix(vec3(1.7, 0.50, 0.10), mix(paint.rgb, vec3(2.6, 2.4, 2.0), 0.7), smoothstep(0.10, 0.62, heat)) * body * (1.0 - 0.5 * age);
			ALPHA = body * (0.35 + 0.55 * heat) * (1.0 - 0.6 * age);
		} else {
		// Of a gun: a torn ball of fire that leaves the barrel. White only close to it, then the colour of who shoots, and holes where it goes out.
		vec2 rough_ = texture(lumps_map, vec2(puff.z * 7.0 + p.x * 0.20, puff.z * 3.0 + along * 0.34 - age * 0.16)).rg;
		float aside = abs(p.x + 0.5 * (rough_.g - 0.5) * along), wide = (0.12 + 1.15 * sqrt(along) * (1.0 - along * along)) * (0.62 + 0.8 * rough_.r);
		float body = smoothstep(wide, wide * 0.45, aside) * smoothstep(0.0, 0.03, along) * smoothstep(1.0, 0.70, along + 0.7 * (rough_.r - 0.5)) * smoothstep(1.3 * age - 0.75, 1.3 * age - 0.25, along);
		float heat = clamp(1.12 - 1.05 * along - 0.75 * aside + 0.5 * (rough_.g - 0.5) - 0.45 * age, 0.0, 1.0);
		ALBEDO = mix(mix(deep(paint.rgb) * 0.55, paint.rgb * 1.15, smoothstep(0.05, 0.45, heat)), vec3(2.5, 2.3, 1.9), smoothstep(0.52, 0.88, heat)) * body;
		ALPHA = body * (0.30 + 0.5 * heat) * (1.0 - 0.7 * age);
		}
	} else if (is(BOLT)) {
		float wide = abs(p.x), end = smoothstep(1.0, 0.94, abs(p.y));
		float glow = pow(max(0.0, 1.0 - wide), 2.5), core = smoothstep(0.26, 0.10, wide), now = 1.0 - age * age;
		ALBEDO = (paint.rgb * glow + vec3(2.4, 2.5, 3.2) * core * end) * now;
		ALPHA = 0.55 * core * end * now;
	} else if (is(BEAM)) {
		// White inside, its colour around it, and light that runs along it.
		float wide = abs(p.x), run = texture(lumps_map, vec2(p.x * 0.08 + puff.z, (p.y * more.y * 0.5 - age * 26.0) * 0.045)).r;
		float glow = pow(max(0.0, 1.0 - wide), 2.2), core = smoothstep(0.26, 0.08, wide) * step(0.5, paint.a), end = smoothstep(1.0, 0.97, abs(p.y)), now = 1.0 - age * age; // a clear one is only a soft ray
		ALBEDO = (paint.rgb * glow * (0.55 + 1.1 * run) + mix(paint.rgb, vec3(2.6), 0.75) * core) * end * now;
		ALPHA = (0.35 * glow + 0.6 * core) * end * now * paint.a;
	} else if (is(RING)) {
		// A front that runs outwards. More: how thick it is, 0 to 1.
		float grain = texture(lumps_map, p * 0.35 + puff.z).r;
		far += 0.5 * clamp(grain - 0.45, -0.1, 0.4) * min(more.x * 1.6, 1.0); // a broad one has a torn edge
		float front = smoothstep(1.0, 0.86, far) * smoothstep(1.0 - more.x, 0.95, far) * (0.3 + 1.4 * grain), now = (1.0 - age) * (1.0 - age);
		ALBEDO = paint.rgb * front * now;
		ALPHA = clamp(front * now * paint.a, 0.0, 0.9);
	} else if (is(STAR)) {
		// The light of the first moment. Each family has its own form: see Effects.Glare.
		float form = more.y, rays = 9.0, jitter = 0.8, thin = 0.7, bend = 0.0; // petals of fire, no two of one length
		if (form < 0.5) { rays = 7.0; jitter = 0.5; thin = 1.3; }                             // a ball that breaks open
		else if (form < 1.5) { rays = 15.0; jitter = 0.85; thin = 0.55; }                     // splinters
		else if (form < 2.5) { rays = 4.0; jitter = 0.0; thin = 0.26; }                       // a cross of light
		else if (form < 3.5) { rays = 9.0; jitter = 0.7; thin = 0.40; bend = 0.55; }          // crooked, of lightning
		else if (form < 4.5) { rays = 6.0; jitter = 0.0; thin = 0.22; }                       // a crystal of ice
		float around = atan(p.y, p.x) + PI + bend * sin(far * 15.0 + puff.z * 9.0), at = around * rays / TAU;
		float luck = fract(sin(mod(floor(at), rays) * 12.99 + puff.z * 78.2) * 437.5), reach = 1.0 - jitter * luck;
		float wide = max(0.5 * thin * (1.0 - far / reach), 0.001), now = 1.0 - age;
		if (form > 5.5) {
			// What a shot has burnt: white, then orange, then red, with a torn edge. It lies where it is and only cools.
			float heat = clamp(1.35 - 1.5 * far - 2.0 * abs(texture(lumps_map, p * 0.26 + puff.z * 3.0).r - 0.5) - 1.15 * age, 0.0, 1.0);
			ALBEDO = burning(heat) * 0.8 * smoothstep(0.04, 0.20, heat);
			ALPHA = 0.6 * smoothstep(0.04, 0.30, heat);
		} else {
			float ends = clamp(1.0 - far / reach, 0.0, 1.0), ray = smoothstep(wide, wide * 0.25, abs(fract(at) - 0.5)) * sqrt(ends), middle = smoothstep(form < 0.5 ? 0.55 : 0.26, 0.0, far);
			ALBEDO = (mix(deep(paint.rgb) * 0.5, paint.rgb * 1.2, ends) * ray + mix(paint.rgb, vec3(2.4), 0.55) * middle) * now;
			ALPHA = clamp(middle + ray * 0.35 * ends, 0.0, 0.85) * now;
		}
	} else if (is(RIBBON)) {
		// A piece of the smoke behind a rocket. More: how far from the launcher it is, so that the pieces fit together.
		float lumps = texture(lumps_map, vec2(p.x * 0.16 + puff.z, (more.x + p.y * more.y * 0.5) * 0.055)).r;
		float body = 1.0 - abs(p.x) + 0.9 * (lumps - 0.55);
		float cover = smoothstep(0.05 + 0.4 * age, 0.5 + 0.4 * age, body) * smoothstep(1.0, 0.55, abs(p.y)) * paint.a * smoothstep(1.0, 0.3, age);
		float lit = 0.85 + 0.6 * p.x * light_way.x + 1.2 * (lumps - 0.5);
		ALBEDO = (paint.rgb * clamp(lit, 0.3, 1.8) + lit_by) * cover;
		ALPHA = cover;
	} else if (is(CHIP)) {
		// A torn lump, each one its own: a square would show that it is a picture.
		float round_ = atan(p.y, p.x) + puff.z * 40.0, rim = 0.78 + 0.14 * sin(round_ * 3.0) + 0.08 * sin(round_ * 5.0 + puff.z * 9.0);
		float there = smoothstep(rim, rim - 0.16, length(p)) * smoothstep(1.0, 0.85, age);
		ALBEDO = (paint.rgb * (0.7 + 0.8 * p.x * p.x) + lit_by) * there;
		ALPHA = there * paint.a;
	} else if (is(SLASH)) {
		// The sweep of a blade: a sickle of light.
		float edge = smoothstep(1.0, 0.94, far) * smoothstep(0.45 + 0.35 * age, 0.97, far) * smoothstep(-0.1, 0.7, p.y + 0.55 * (age * 3.0 - 1.0) * p.x), now = 1.0 - age * age;
		ALBEDO = (paint.rgb * edge + vec3(2.2) * edge * edge * edge) * now;
		ALPHA = edge * 0.6 * now;
	} else if (is(TRACER) && paint.a < 0.9) {
		// What is no bullet has a form of its own: Effects.Form says which. Behind is how far back from its head a point is, in half widths.
		float behind = (1.0 - p.y) * more.y * 0.5 / max(clear, 0.01), all = max(more.y / max(clear, 0.01), 1.0), x = abs(p.x), now = smoothstep(1.0, 0.8, age);
		if (paint.a > 0.65) {
			// A shell: a glowing slug, and behind it a tail that gets thin and deep in colour.
			float slug = smoothstep(1.0, 0.35, length(vec2(x * 1.25, (behind - 1.7) / 1.7))), part = clamp(behind / all, 0.0, 1.0), wide = mix(0.62, 0.10, sqrt(part));
			float tail = smoothstep(wide, wide * 0.2, x) * smoothstep(1.0, 1.9, behind) * (1.0 - part) * (1.0 - part);
			ALBEDO = (mix(paint.rgb * 1.2, vec3(2.7, 2.5, 2.1), smoothstep(0.35, 0.9, slug)) * slug + mix(deep(paint.rgb), paint.rgb, 1.0 - part) * tail) * now;
			ALPHA = max(slug * 0.9, tail * 0.45) * now;
		} else if (paint.a > 0.4) {
			// Light: a spindle with beads that run through it, pointed at both ends.
			float point_ = max(sqrt(clamp((1.0 - p.y * p.y) * 1.6, 0.0, 1.0)), 0.05), beads = 0.5 + 0.5 * sin(behind * 2.4 + clock * 60.0);
			float glow = pow(max(0.0, 1.0 - x / point_), 1.6), core = smoothstep(0.34 * point_, 0.08 * point_, x) * (0.45 + 0.55 * beads);
			ALBEDO = (deep(paint.rgb) * glow * 1.1 + mix(paint.rgb, vec3(2.6), 0.6) * core) * now;
			ALPHA = (0.25 * glow + 0.6 * core) * now;
		} else {
			// Ice: a splinter with cut faces, one side in the light and one in the shade, and no glow.
			float wide = clamp(min(behind * 0.32, (all - behind) * 0.16), 0.01, 1.0), body = smoothstep(wide, wide * 0.8, x), face = step(0.0, p.x + 0.25 * sin(behind * 1.9));
			ALBEDO = mix(vec3(0.20, 0.50, 0.80), vec3(1.25, 1.55, 1.7), face) * (0.8 + 0.4 * fract(behind * 0.37)) * body * now;
			ALPHA = body * 0.92 * now;
		}
	} else {
		// A spark or a bullet: white hot only at the tip, so that its colour is seen.
		bool flies = is(TRACER);
		float wide = flies ? max(min(sqrt(max(0.0, 1.0 - p.y) * 4.0), 1.0) * mix(0.25, 1.0, smoothstep(-1.0, 0.5, p.y)), 0.05) : 1.0; // round in front, thin behind, or it would look like a strip of paper
		float line = smoothstep(wide, wide * 0.1, abs(p.x)) * smoothstep(-1.0, 0.7, p.y) * smoothstep(1.0, 0.9, p.y);
		float now = flies ? smoothstep(1.0, 0.8, age) : 1.0 - age * age, core = smoothstep(0.42, 0.12, abs(p.x)) * (flies ? smoothstep(0.35, 0.9, p.y) : smoothstep(-0.2, 0.8, p.y));
		ALBEDO = mix(flies ? mix(deep(paint.rgb) * 0.8, paint.rgb * 1.15, smoothstep(-0.6, 0.7, p.y)) : paint.rgb * 1.15, vec3(2.4), core * 0.75) * line * now;
		ALPHA = line * (flies ? 0.7 * now : 0.85 * (1.0 - age));
	}
	if (puff.x < 0.5 || is(FLASH) || is(STAR)) {
		float soft = smoothstep(0.0, 1.0, clear); // the ground does not cut it in a straight line
		ALBEDO *= soft;
		ALPHA *= soft;
	}
	ALBEDO = shining(ALBEDO);
}
