shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://fog.gdshaderinc"
#include "res://clouds.gdshaderinc"
#include "res://sea.gdshaderinc"

// Water that a crest throws up where it hits a cliff, a wall or a rock. The pieces stand still all over the steep shore (SeaLife.cs puts them there
// once); each one asks the swell when its crest comes, and bursts at that moment. So the spray fits the waves, and nobody has to reckon it in every picture.
// COLOR: how squarely the swell hits this shore, a number of its own, the way from the land to the sea (x and z, 0.5 is none).
uniform sampler2D sea_foam : filter_linear_mipmap, repeat_enable;
uniform vec4 world;
uniform float level;
uniform vec3 light = vec3(1.0);
uniform float rush;         // how hard the sea comes in, 0 to 1
uniform float breaks = -1.0; // seconds since its last great wave broke on every shore
varying flat float strong;
varying flat float luck;
varying flat float age;
varying flat float tall; // of the sheet now, in m
varying flat float wide;

void vertex() {
	vec2 away = COLOR.ba * 2.0 - 1.0;
	vec3 root = MODEL_MATRIX[3].xyz + vec3(away.x, 0.0, away.y) * 2.2; // a little before the rock, or it looks stuck to it
	luck = COLOR.g;
	float uneven = textureLod(paper_map, root.xz / 190.0, 5.0).r * 2.0 - 1.0;
	vec2 swell = swell_at((root.xz + away * 5.0 - world.xy) / world.zw, uneven);
	age = fract(swell.x) * SURGE - 0.5 * luck;
	float other = fract(luck * 13.7 + floor(swell.x) * 0.37);
	strong = COLOR.r * smoothstep(0.03, 0.42, swell.y * (1.0 + 0.8 * weather.w + 0.9 * rush)) * smoothstep(1.0, 0.4, abs(level - root.y)) * step(0.22 - 0.2 * weather.w, other);
	if (breaks >= 0.0 && breaks < 4.0) {
		// In that moment all of them burst, higher than ever, one stretch of the shore a little after the other.
		float own = breaks - 0.9 * textureLod(paper_map, root.xz / 90.0, 0.0).r - 0.35 * luck;
		if (own > 0.0 && own < 1.9) { age = own * 0.9; strong = (0.7 + 0.8 * other) * smoothstep(1.4, 0.5, abs(level - root.y)); }
	}
	vec2 fog = fog_of(root);
	strong *= smoothstep(0.4, 0.9, fog.y);
	if (strong < 0.05 || age < 0.0 || age > 1.7) POSITION = vec4(2.0, 2.0, 2.0, 1.0);
	else {
		// A sheet of water that stands on the shore: it shoots up, tears into drops, leans with the wind and falls back.
		float up = (3.4 + 4.6 * strong) * (0.60 + 0.65 * other);
		tall = max(0.35, up * age - 4.6 * age * age + 0.5 * smoothstep(0.0, 0.3, age));
		wide = (1.7 + 2.2 * strong) * (0.8 + 0.5 * age) * (0.8 + 0.5 * other);
		vec3 along = normalize(vec3(-away.y, 0.0, away.x) + 0.7 * vec3(INV_VIEW_MATRIX[0].x, 0.0, INV_VIEW_MATRIX[0].z) * (dot(vec2(-away.y, away.x), INV_VIEW_MATRIX[0].xz) < 0.0 ? -1.0 : 1.0));
		float h = VERTEX.y * 0.5 + 0.5; // 0 at the water, 1 at the top
		vec3 at = vec3(root.x, level + 0.05, root.z) + vec3(away.x, 0.0, away.y) * (0.5 + h * (0.5 + 1.3 * age)) + vec3(0.0, h * tall, 0.0) + along * VERTEX.x * 0.5 * wide * (0.65 + 0.7 * h);
		at.xz += mist_front.xy * (0.5 + 3.5 * weather.w) * age * h;
		POSITION = PROJECTION_MATRIX * (VIEW_MATRIX * vec4(at, 1.0));
	}
}

void fragment() {
	float h = 1.0 - UV.y, side = abs(UV.x * 2.0 - 1.0), gone = age / 1.7;
	vec2 on_sheet = vec2(UV.x * wide, h * tall);
	vec3 drops = texture(sea_foam, vec2(on_sheet.x, on_sheet.y - 1.4 * tall) / 9.0 + luck * vec2(7.0, 3.0)).rgb;
	float jets = texture(sea_foam, vec2(on_sheet.y * 0.35 - tall * 0.5, on_sheet.x) / 7.0 + luck * vec2(5.0, 9.0)).g; // drawn out upwards
	float grain = mix(jets, drops.r, 0.35 + 0.4 * gone);
	// Thick at the foot, single jets at the top, and later only drops.
	float much = (1.12 - 0.62 * h) * (1.0 - pow(side, 2.2)) * smoothstep(1.0, 0.75, h) * mix(1.0, 0.30, smoothstep(0.25, 1.0, gone));
	float white = smoothstep(0.96 - much, 1.46 - much, grain); // soft: it is made of drops
	ALBEDO = mix(vec3(0.56, 0.66, 0.69), vec3(0.90, 0.94, 0.95), smoothstep(0.0, 0.45, grain - 1.0 + much)) * light * mix(vec3(1.0), vec3(0.80, 0.90, 1.0), weather_falls.z);
	ALPHA = min(strong * 1.6, 1.0) * white * smoothstep(0.0, 0.08, age) * (1.0 - gone * gone) * mix(0.92, 0.55, h);
}
