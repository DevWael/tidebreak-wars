#include "res://fog.gdshaderinc"
#include "res://clouds.gdshaderinc"
#include "res://trails.gdshaderinc"
#include "res://sea.gdshaderinc"
#include "res://one_hand.gdshaderinc"
#include "res://light_around.gdshaderinc"
#include "res://wind.gdshaderinc"
global uniform float snow_cover; // above nothing where it is always winter

// The map says which colour every metre of ground has, as from an aeroplane, and which materials lie there. The
// materials add what the eye sees from near: grains, blades, bumps. The water level makes the ground dark and shiny.
#ifndef PAGES
uniform sampler2D land_colour : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D share_0 : filter_linear, repeat_disable;    // how much of the materials 0 to 3 of this map
uniform sampler2D share_1 : filter_linear, repeat_disable;    // and of 4 to 7
uniform int palette[8];                                       // which of the sixteen materials they are, or -1
uniform sampler2DArray colour_layers : filter_linear_mipmap, repeat_enable; // brightness (0.5: as around it), height
uniform sampler2DArray detail_layers : filter_linear_mipmap, repeat_enable; // normal, normal, roughness, shade
#endif
uniform sampler2D form_map : filter_linear, repeat_disable;   // height, lean to the east and south, shade: dark in hollows
uniform sampler2D foam_map : filter_linear_mipmap, repeat_enable;
uniform vec4 world;      // corner and size of the painted world
uniform vec2 map_size;
uniform float level;     // height of the water in m
uniform float swept;     // how high above the sea its last great wave has run up the shore, in m, and how fresh that is, 0 to 1
uniform float fresh;
uniform float run_up;    // and how high its foam stands there now
uniform float wet_line;  // the sand is still wet up to here
uniform float damp_line; // up to here it is not dry yet, and in rills and pools there is still water
uniform float high_water = 3.0; // where the last high water left its line of weed and shells
uniform float preview;   // 1 while the player looks at the tide preview
uniform float warning;   // 0 to 1, breathes before the flats flood
uniform bool full = true; // the Water setting: light on the seabed
uniform bool dived;       // a camera is under water: see DiveView.cs
varying vec3 place;

void vertex() { place = VERTEX; }

#ifdef PAGES
#include "res://pages.gdshaderinc"
#else
#define PALETTE(n) palette[n]
#include "res://ground_paint.gdshaderinc"
#endif

void fragment() {
	bool wet_lens = dived && place.y < level; // what lies over the sea keeps its clouds: nobody may see it earlier for that

	vec2 at = (place.xz - world.xy) / world.zw;
	vec4 form = texture(form_map, at);
	if (level - form.x > 3.3 && !wet_lens) {
		// The sea lies over it and lets nothing through. Half of what the camera sees at high water is this, so nothing is worked out for it.
		ALBEDO = vec3(0.004, 0.026, 0.055);
		ROUGHNESS = 1.0;
		SPECULAR = 0.0;
	} else {
	// Nobody has been here yet: it lies under clouds, and nothing else of it is worked out.
	vec2 fog = fog_at(place.xz);
	bool blows = weather_falls.y > 1.5;
	vec4 sheet = (fog.x < 0.97 || mist_colour.a > 0.0 && !blows) && !wet_lens ? clouds(on_sheet(place, CAMERA_POSITION_WORLD)) : vec4(0.0);
	float covered = fog.x < 0.97 && !wet_lens ? cloud_cover(fog.x, sheet.a) : 0.0;
	if (covered >= 1.0) {
		ALBEDO = vec3(0.0);
		EMISSION = unknown(sheet.rgb, place.xz);
		ROUGHNESS = 1.0;
		SPECULAR = 0.0;
	} else {
	float height = form.x, shade = form.w, uneven = texture(paper_map, place.xz / 190.0).r - 0.5;
	// Under more than 1.9 m of water the sea lets 4 parts of 100 through: its colour is enough there, the grains cost up to 18 looks.
	bool hidden = level - height > 1.9 && !wet_lens;
#ifdef WITHOUT_MATERIALS // for the speed test: see SpeedTest.cs
	hidden = true;
#endif
	// The triangles are coarse: see GroundShape. How the ground leans comes from the picture.
	vec3 up = vec3(form.y, sqrt(max(0.04, 1.0 - form.y * form.y - form.z * form.z)), form.z), along = normalize(vec3(up.y, -up.x, 0.0));
	NORMAL = normalize((VIEW_MATRIX * vec4(up, 0.0)).xyz);
	float lump = texture(paper_map, place.xz / 31.0).r;
	NORMAL = rolled(NORMAL, VERTEX, 1.6 * uneven + 0.10 * lump, smoothstep(wet_line - 0.1, wet_line + 0.7, form.x) * smoothstep(60.0, 170.0, -VERTEX.z) * smoothstep(0.80, 0.95, up.y));
	TANGENT = (VIEW_MATRIX * vec4(along, 0.0)).xyz;
	BINORMAL = cross(NORMAL, TANGENT);

	// How fine the pictures must be. The camera looks down, so a point covers nearly as much ground one way as the other, and
	// one look at the fitting size is enough: filtering at an angle would need two and more.
	float lod = 0.5 * log2(length(dFdx(place)) * length(dFdy(place))) + log2(LAYER_SIZE);
	if (wet_lens) lod = log2(min(length(dFdx(place)), length(dFdy(place))) * 1.6) + log2(LAYER_SIZE); // down there one looks along the ground, not onto it

	float close = smoothstep(330.0, 60.0, -VERTEX.z); // from far away the pattern would show as blotches
#ifdef PAGES
	Paint p = page_at(place.xz, log2(-VERTEX.z / sqrt(clamp((CAMERA_POSITION_WORLD.y - place.y) / length(CAMERA_POSITION_WORLD - place), 0.1, 1.0))) + page_lod);
#else
	Paint p = painted(vec3(place.x, height, place.z), at, 1.0 / world.zw, up, shade, exp2(lod) / LAYER_SIZE, close, hidden, smoothstep(190.0, 60.0, -VERTEX.z), lump);
#endif
	float specks = p.specks, bumps = p.bumps;
	vec3 colour = p.colour, bright = p.bright;
	vec4 detail = p.detail;
	vec2 on_map = clamp(place.xz, vec2(0.0), map_size - 0.01);
	float inside = step(0.0, min(min(place.x, place.z), min(map_size.x - place.x, map_size.y - place.z)));
	float track = trail_at(on_map).r * inside, yard = smoothstep(0.78, 1.02, track + 0.42 * specks); // Pressed in Trails.cs
	track = min(track * 1.31, 1.0) * (1.0 - 0.75 * yard);
	// What grows here thickly enough for the wind to run over it: corn, and the grass of a meadow.
	float corn = smoothstep(0.050, 0.072, p.high) * smoothstep(0.03, 0.08, max(colour.r, colour.g) - colour.b), meadow = smoothstep(0.012, 0.050, min(colour.r, colour.g) - colour.b) * smoothstep(0.94, 1.06, colour.g / max(colour.r, 0.001));
	float soft = max(corn, 0.62 * meadow) * (1.0 - p.paved) * step(level, height) * (1.0 - max(weather.y, 0.8 * snow_cover));
	// Where something drove the corn lies flat: paler, for it shows its stalks, and the wind finds nothing there.
	float laid = corn * smoothstep(0.10, 0.34, track);
	if (soft > 0.02) {
		vec2 way = wind_way();
		float gust = gust_at(place.xz, way, weather.w) * (1.0 - laid);
		colour *= 1.0 + soft * (0.40 * gust * (1.0 + 0.34 * close * waves_at(place.xz, way)) - 0.05);
	}
	colour = mix(colour, colour * vec3(1.20, 1.15, 1.02) + vec3(0.020, 0.015, 0.004), laid);
	track *= mix(clamp(0.55 + 2.2 * specks + 0.35 * track, 0.25, 1.0), 1.0, close); // pressed into the ground here more, there less
	colour *= 1.0 - mix(0.38, 0.50, close) * track * (1.0 - 0.72 * laid) * (1.0 - 0.12 * smoothstep(0.45, 0.8, close) * step(fract(dot(place.xz, vec2(1.1, 0.9))), 0.4)); // the links are seen from near; from far they would be a hatching
	colour = mix(colour, (0.62 * dot(colour, vec3(0.3, 0.6, 0.1)) + 0.058) * vec3(1.12, 1.0, 0.82), 0.60 * yard);

	// What the sea leaves when it goes: dark sand that shines like a mirror and dries in patches, rills that run after it, pools in the hollows.
	float wet = smoothstep(wet_line + 0.05, wet_line - 0.04, height + 0.12 * uneven + 0.05 * specks), damp = wet, film = 0.0, ripple = 0.0;
	if (height < 3.7 && height > level - 0.4) {
		vec4 stays = full ? texture(low_map, at) : vec4(0.0, 0.0, 0.5, 0.5);
		float gone = height - damp_line, even = smoothstep(0.88, 0.99, up.y);
		damp = max(wet, 0.62 * smoothstep(0.35, -0.35, gone + 0.9 * uneven + 0.7 * specks + 9.0 * p.high - 0.5 * stays.r));
		float rill = smoothstep(0.18, 0.70, stays.r) * smoothstep(1.3, 0.2, gone), pool = smoothstep(0.10, 0.34, stays.g - 0.45 * max(gone, 0.0)) * smoothstep(1.4, 0.6, gone) * even;
		// The last water runs to the sea: small waves go down the channels. The map knows how far each place has to run (SeaField.cs), as a turn.
		vec2 turn = stays.ba * 2.0 - 1.0;
		float hurry = TIME * 2.4 + 6.0 * uneven;
		ripple = dot(turn, vec2(cos(hurry), -sin(hurry))) * rill * (1.0 - pool) * smoothstep(level - 0.02, level + 0.08, height) * close;
		film = max(max(rill * 0.8, pool), wet * even * 0.62 * smoothstep(0.05, -0.17, 1.5 * uneven + 0.45 * specks + 11.0 * p.high + 0.5 * (shade - 1.0) - 0.35 * stays.r)); // large calm sheets with a soft edge: with more specks it looks like camouflage
		film *= 1.0 - smoothstep(0.006, 0.018, p.high); // stones stand out of the water, and it stays in ripples and cracks
		damp = max(damp, max(rill, pool));
		damp *= 1.0 - 0.80 * smoothstep(0.035, 0.065, p.high); // crops stand over the mud: ground_fields.gdshaderinc
		colour *= 1.0 - 0.40 * film; // clear water over dark sand: what is bright in it is the sky
		film *= smoothstep(level - 0.06, level + 0.03, height); // under the sea it is no mirror
		colour = mix(colour, colour * vec3(0.72, 0.90, 0.92), pool); // water stands on it
		// The highest place that the sea reached: weed, wood and shells, in a line that breaks off and begins again.
		float off = (height - max(high_water + 0.07, level + 0.8 * swept * fresh)) / max(0.03, sqrt(1.0 - up.y * up.y)) + 2.4 * uneven + 1.6 * specks;
		float weed = smoothstep(0.75 + 1.3 * fresh, 0.15 + 0.5 * fresh, abs(off)) * smoothstep(-0.16, 0.10, specks + 0.5 * uneven) * even * (p.paved > 0.75 ? 0.0 : 1.0);
		if (weed > 0.0) {
			// Shells and splinters: at most one in each field of 25 cm, longer than wide, turned and moved by chance. From far away they melt together.
			vec2 many = place.xz * 4.0, field = floor(many);
			float luck = night_luck(field), turn = 6.2832 * night_luck(field + 17.0), blur = 4.0 * exp2(lod) / LAYER_SIZE;
			vec2 from = many - field - 0.5 - 0.40 * (vec2(night_luck(field + 41.0), night_luck(field + 73.0)) - 0.5);
			from = vec2(dot(from, vec2(cos(turn), sin(turn))), dot(from, vec2(-sin(turn), cos(turn))) * 2.2);
			float shell = step(0.45, luck) * smoothstep(0.05 + 0.5 * blur, -0.03 - 0.5 * blur, length(from) - 0.12 - 0.22 * fract(luck * 37.0));
			colour = mix(colour, mix(vec3(0.045, 0.036, 0.018), vec3(0.55, 0.50, 0.43), shell * 0.7), weed * 0.72);
		}
	}
	colour *= mix(1.0, 0.60, damp) * mix(1.0, 0.76, smoothstep(level + 0.34, level + 0.10, height + 0.08 * uneven)); // darkest where waves still reach
	if (height > level && height < level + 0.5) {
		// The last waves left lines of foam behind them, which break up and dry.
		float away = (height - level + 0.10 * uneven) / max(0.035, sqrt(1.0 - up.y * up.y)) + 1.6 * specks, line = fract(away / 1.7 + 2.0 * uneven);
		float froth = smoothstep(0.16, 0.05, abs(line - 0.5)) * smoothstep(-0.02, 0.13, specks + 0.35 * uneven) * smoothstep(0.42, 0.06, height - level) * smoothstep(0.86, 0.97, up.y) * smoothstep(0.0008, 0.005, 1.0 - up.y * up.y); // not on a flat: there they looked like the lines of height on a map
		colour = mix(colour, vec3(0.50, 0.55, 0.54), 0.55 * froth * (1.0 - smoothstep(0.004, 0.014, p.high)));
	}
	if (run_up > 0.01 && height > level) {
		// The great wave runs up the shore and back again, in tongues: foam at its edge, and behind it thin water in which threads of foam drift.
		float edge = height + 0.34 * uneven + 0.10 * specks - level - run_up, under = smoothstep(0.03, -0.05, edge) * smoothstep(0.0, 0.25, run_up);
		float rim = smoothstep(-0.16, -0.02, edge), thread = smoothstep(0.10, 0.34, specks + 0.3 * uneven + 0.42 * rim);
		colour = mix(colour, 0.55 * colour + vec3(0.012, 0.045, 0.050), 0.75 * under);
		colour = mix(colour, vec3(0.62, 0.70, 0.71), (0.42 + 0.40 * rim) * thread * under);
	}
	float rough = mix(detail.b, 0.40, damp);

	// Weather: puddles where it is flat, and snow or sand that lies until it melts or blows away. Tracks go through both, and roads are swept.
	float above = smoothstep(wet_line - 0.1, wet_line + 0.5, height + 0.3 * uneven), flat_here = smoothstep(0.90, 0.995, up.y), level_here = smoothstep(0.965, 0.998, up.y);
	float shine = 0.0, puddle = 0.0, rings = 0.0, hollow_here = 0.0;
	if (weather.x > 0.0) {
		// Water fills the hollows as the rain goes on: the edge of a puddle is soft mud, and around it the ground is dark.
		float dry_land = step(level, height), hollow = 1.45 * (lump - 0.5) + 0.75 * uneven - 0.12 * specks - 10.0 * p.high - 0.54 + 0.20 * weather.x - (p.paved > 0.25 ? 0.03 : 0.0);
		puddle = weather.x * level_here * smoothstep(0.0, mix(0.30, 0.13, close), hollow) * dry_land * mix(0.45, 1.0, close);
		hollow_here = hollow;
		float soaked = weather.x * dry_land * (1.0 - wet);
		colour *= mix(1.0, mix(0.62, 0.48, smoothstep(-0.12, 0.0, hollow)), soaked) * mix(1.0, 0.45, puddle);
		rough = mix(mix(rough, 0.58, weather.x), 0.34, puddle);
		shine = soaked * 0.16 * flat_here * smoothstep(-0.25, 0.35, specks); // wet stones and blades catch the sky
		if (weather_falls.x > 0.0 && close > 0.2) rings = drop_rings(place.xz) * weather_falls.x * close * dry_land;
	}
	float lies = max(weather.y, weather.z);
	if (lies > 0.0) {
		lies = smoothstep(0.0, 0.30, lies * 1.12 - 0.50 + 1.1 * uneven + 1.5 * specks - (p.paved > 0.25 ? 0.42 : 0.0)) * smoothstep(0.62, 0.90, up.y) * above * (1.0 - 0.8 * track);
		vec3 cover = weather.y > weather.z ? SNOW * (0.92 + 0.35 * specks) * mix(1.0, shade, 0.5) : DUST * (0.9 + 0.8 * specks + 0.10 * sin((place.x * mist_front.x + place.z * mist_front.y) * 1.7 + 14.0 * uneven) * close);
		colour = mix(colour, cover * mix(vec3(1.0), bright, 0.30), lies * (weather.y > weather.z ? 0.90 : 0.55));
		rough = mix(rough, 0.85, lies);
	}

	if (ash_fall.w > 0.0) {
		// Ash in drifts, thin where it is steep, where somebody drove and where the sea takes it.
		float drift = ash_at(place.xz) * smoothstep(0.55, 0.92, up.y) * above * (1.0 - 0.8 * track);
		drift = smoothstep(0.0, 0.55, drift * 1.35 - 0.62 + 0.75 * uneven + 0.9 * specks);
		colour = mix(colour, ASH * (0.70 + 0.7 * specks), 0.72 * drift);
	}

	float below = level - height;
	if (full && !wet_lens && below > 0.0 && below < 3.0) {
		// Light dances on the ground under shallow water.
		float glint = min(texture(foam_map, place.xz / 13.0 + TIME * vec2(0.013, 0.009)).r, texture(foam_map, place.zx / 11.0 - TIME * vec2(0.011, 0.014)).r);
		// The low sun of the evening does not get down there: pale sand under a hand of water burnt white.
		colour += colour * 2.2 * (1.0 - 0.8 * max(night.x, night.y)) * glint * smoothstep(0.0, 0.3, below) * smoothstep(3.0, 0.4, below);
	}

	if (wet_lens && below > 0.0) {
		// Seen from under water the floor has its own colours again: DiveView.cs takes the light away. The water has laid sand in ribs, a hand high, that fork and end.
		float wander = textureLod(paper_map, place.xz / 61.0, 0.0).r + 0.5 * uneven, at_rib = (place.x * 0.48 + place.z * 0.88 + 5.0 * wander) * 9.5;
		float rib = smoothstep(26.0, 7.0, -VERTEX.z) * smoothstep(0.90, 0.985, up.y) * smoothstep(0.1, 0.6, p.open_sand) * smoothstep(0.30, 0.55, 0.5 + 0.5 * sin(p.patches * 1.7));
		float crest = sin(at_rib + 0.55 * sin(at_rib));
		colour *= mix(1.0, 2.6, smoothstep(0.0, 0.8, below)) * (1.0 + rib * (0.22 * crest - 0.08 * smoothstep(-0.4, -1.0, crest)) * smoothstep(0.05, 0.4, abs(fract(at_rib / 97.0) - 0.5)));
		rough = 0.9;
	}

	// Ground a tank can use now, but not at Flood.
	float stripe = smoothstep(0.55, 0.60, fract((place.x + place.z) / 7.0)) * inside;
	float floods = step(height, 1.8) * step(level - 1.2, height) * stripe;
	colour = mix(colour, vec3(0.01, 0.11, 0.62), floods * preview * 0.88);
	// Before the sea returns, a pale line shows how far it will come, and the ground below it gets a breath of blue.
	float low = step(height, 1.8) * step(level, height) * inside, reaches = abs(height - 1.8) / max(fwidth(height), 0.0001);
	colour = mix(colour, vec3(0.02, 0.20, 0.46), low * warning * 0.20);
	colour = mix(colour, vec3(0.45, 0.86, 1.0), (1.0 - smoothstep(1.0, 2.4, reaches)) * inside * warning * 0.8);
	// Outside the map it is a little darker, so the border is clear.
	float outside = max(max(-place.x, place.x - map_size.x), max(-place.z, place.z - map_size.y));
	colour *= mix(1.0, 0.72, smoothstep(0.0, 6.0, outside));
	float sun = cloud_shadow(place.xz), dusk = max(0.6 * night.x, weather_falls.z);
	colour *= sun;
	if (dusk > 0.0) colour *= 1.0 + 0.9 * dusk * smoothstep(0.15, 0.03, dot(colour, vec3(0.3, 0.5, 0.2))); // black earth keeps its shape in the dark
	if (dawn > 0.0) colour = mix(colour, sky_far * 0.75, 0.7 * dawn * smoothstep(2.6, 0.4, height) * smoothstep(-0.25, 0.35, uneven + specks));
	float mist = 0.0;
	vec4 air = sheet;
	if (mist_colour.a > 0.0) {
		if (blows) {
			air = driven(place.xz);
			air.a *= mix(0.45, 1.0, smoothstep(45.0, 150.0, -VERTEX.z)) * smoothstep(0.55, 0.88, up.y); // from near one sees the flakes themselves, and no ribbon folds down a cliff
		}
		mist = mist_over(place.xz, max(height, level), air.a) * (blows ? mix(0.34, 1.0, smoothstep(0.0, 0.8, height - level)) : 1.0); // as thin at the shore as over the sea
	}
	colour = under_clouds(colour, fog.x);
	colour = remembered(colour, fog.y) * (1.0 - mist);

	vec4 around = light_around(place.xz);
	colour *= mix(1.0, around.a, 0.24); // in truth only the light of the sky is weaker beside a wall. A little less of the sun lets things stand on the ground
	if (night.y > 0.0) colour /= 1.0 + 2.2 * night.y * clamp(12.0 * (colour.r - colour.b), 0.0, 1.0) * max(dot(colour, vec3(0.3, 0.6, 0.1)) - 0.20, 0.0); // pale sand in the low sun keeps its colour and does not burn white. Snow is blue and stays
	// Ditches, pools and rice fields are painted with the blue of a clear sky. Nothing else on the ground is blue where it rains: snow is no matter there.
	// At night there is no blue sky either, and the light of the moon made them the brightest blue of the whole land.
	float painted_blue = 0.0, no_blue_sky = max(weather_falls.x, night.x * (1.0 - smoothstep(0.0, 0.3, snow_cover)) * (1.0 - weather.y)); // snow stays blue
	if (no_blue_sky > 0.0) {
		painted_blue = no_blue_sky * smoothstep(0.0, 0.07, (colour.b - max(colour.r, colour.g * 0.93)) / max(colour.b, 0.01));
		colour = mix(colour, vec3(dot(colour, vec3(0.3, 0.5, 0.2))) * vec3(0.98, 0.86, 0.62), 0.95 * painted_blue); // the light of the rain is blue itself: what shall look grey in it is brown
	}
	ALBEDO = colour * (1.0 - covered);
	EMISSION = (mist_light(air.rgb) * mist * mix(0.62, 1.0, fog.y)) * (1.0 - covered) + unknown(sheet.rgb, place.xz) * covered;
	if (puddle + rings + shine > 0.0) {
		// The sky lies in the puddles, with its clouds, and each drop breaks it.
		vec3 way = normalize(place - CAMERA_POSITION_WORLD);
		float cloud = textureLod(cloud_map, (place.xz + cloud_shade.xy + (place.xz - CAMERA_POSITION_WORLD.xz) * 0.8) / 74.0, 2.0).g;
		// Where the grey sky is brightest, over the far end of the view, all wet ground shines: broad in the puddles, broken by stones and blades elsewhere.
		vec3 tilted = normalize(vec3(up.x + (detail.r - 0.5) * 0.9, up.y, up.z + (detail.g - 0.5) * 0.9)), half_way = normalize(glitter.xyz - way);
		float gleam = pow(max(dot(tilted, half_way), 0.0), 40.0), calm_gleam = pow(max(dot(up, half_way), 0.0), 16.0);
		vec3 above_it = vec3(dot(sky_far, vec3(0.33))) * mix(vec3(0.74, 1.0, 1.26), vec3(0.85, 1.0, 1.15), smoothstep(0.0, 0.4, weather_falls.z)) /* under a grey sky water on land is grey */ * mix(0.05, 0.30, smoothstep(0.15, 0.80, cloud)) * (0.10 + 0.8 * (1.0 + way.y) + 0.22 * calm_gleam);
		EMISSION += (above_it * puddle * (1.0 + 2.4 * rings) + sky_far * vec3(0.90, 1.0, 1.10) * shine * (1.0 - puddle) * (0.03 + 0.26 * gleam) + vec3(0.030, 0.036, 0.042) * rings) * (1.0 - 0.80 * night.x) * (1.0 - mist) * mix(0.35, 1.0, fog.y) * (1.0 - covered);
	}
	if (weather.x > 0.0) {
		// In the rain everything is one dark grey. A wet slope that leans towards the bright end of the sky, over the far end of the view, mirrors it: so each edge of a bank catches light.
		// Only a little of it where the ground is pale: more looked like a line drawn with chalk.
		float black = smoothstep(0.08, 0.02, dot(colour, vec3(0.3, 0.6, 0.1)));
		vec2 far_end = normalize((place - CAMERA_POSITION_WORLD).xz + 0.001);
		float slope_ = smoothstep(0.985, 0.90, up.y) * smoothstep(0.77, 0.88, up.y) /* on a rampart the steps of the map would be stripes */, turned = smoothstep(-0.15, 0.40, dot(up.xz, far_end) + 0.25 * (detail.g - 0.5));
		EMISSION += vec3(dot(sky_far, vec3(0.33))) * vec3(0.92, 1.0, 1.08) * weather.x * (0.055 + 0.055 * black) * slope_ * turned * around.a * (1.0 - 0.85 * night.x) * (1.0 - mist) * mix(0.35, 1.0, fog.y) * (1.0 - covered);
	}
	if (film > 0.0) {
		vec3 way = normalize(place - CAMERA_POSITION_WORLD), lean = normalize(vec3(up.x + (detail.r - 0.5) * 0.10, up.y, up.z + (detail.g - 0.5) * 0.10));
		float flat_look = 1.0 - clamp(dot(lean, -way), 0.0, 1.0), path = max(dot(lean, normalize(glitter.xyz - way)), 0.0);
		vec3 light = mix(sky_in(way, lean) * vec3(0.78, 0.98, 1.20), vec3(dot(sky_in(way, lean), vec3(0.33))) * vec3(0.80, 0.98, 1.13) * 1.15, smoothstep(0.0, 0.4, weather_falls.z)) * (0.20 + 1.60 * flat_look * flat_look * flat_look) * (1.0 - 0.6 * night.x) + vec3(1.0, 0.93, 0.78) * 0.16 * pow(path, 70.0) * glitter.w * sun * (1.0 - night.x);
		light *= 1.0 + 0.38 * ripple * abs(ripple) + 0.10 * ripple; // short bright crests, long calm valleys
		if (night.x > 0.0) light += 0.75 * lamps(place.xz + way.xz / max(length(way.xz), 0.1) * 6.0) + mix(MOON, EVENING, night.y) * night.z * 0.07 * pow(max(dot(lean, normalize(night_moon.xyz - way)), 0.0), 60.0);
		EMISSION += light * film * mix(0.35, 1.0, fog.y) * (1.0 - mist) * (1.0 - covered);
	}
	if (night.x > 0.0) {
		// Lamps and fires light the ground, and the lines about the sea keep their light in the dark.
		vec3 lit = lamps(place.xz);
		EMISSION += (colour * lit + lit * (0.05 * shine + 0.35 * puddle + 0.16 * mist + 0.07 * damp)) * mix(0.12, 1.0, fog.y) * (1.0 - covered);
		EMISSION += colour * night.x * (0.30 * floods * preview + 0.45 * (1.0 - smoothstep(1.0, 2.4, reaches)) * inside * warning) * (1.0 - covered);
	}
	NORMAL_MAP = vec3(mix(detail.rg, vec2(0.5), max(0.5 * damp, film)), 1.0);
	NORMAL_MAP_DEPTH = 1.1 * bumps;
	ROUGHNESS = clamp(rough, 0.3, 1.0);
	SPECULAR = mix(0.2 * (1.0 - 0.85 * night.y), 0.4 * (1.0 - 0.6 * night.y), wet) * (1.0 - covered); // a low sun would burn white spots into dry ground
	AO = mix(1.0, min(shade, 1.0), 0.6) * around.a;
	EMISSION += colour * around.rgb * sun * (1.0 - covered);
	// Only what is wet shines. Dry grass and sand burnt white where the sun stood opposite, at every hour. In the evening the line above is stronger, and then it alone counts.
	float gloss = max(damp, weather.x);
	ROUGHNESS = max(ROUGHNESS, mix(0.82, 0.3, gloss));
	SPECULAR = min(SPECULAR, mix(0.2, 0.4, wet) * mix(0.35, 1.0, gloss)) * (1.0 - 0.8 * painted_blue); // drops break the mirror, which would still show the clear sky
	ROUGHNESS = mix(ROUGHNESS, 0.8, painted_blue);
	}
	}
}
