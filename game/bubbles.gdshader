shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

// Air, foam and fire under water: see Bubbles.cs. Each piece knows when it was born and how fast it left; everything else is worked out here.
// INSTANCE_CUSTOM: when it was born, how long it lives, its size in m, its kind and a number of its own. The first column of its place is its speed.
uniform float level;
uniform float flow;
uniform vec3 takes;
uniform float thick;
uniform vec3 light;      // what the water around it shines
uniform vec3 sun_light;
global uniform sampler2D paper_map : filter_linear_mipmap, repeat_enable;
uniform sampler2D depth_texture : hint_depth_texture, filter_nearest, repeat_disable;
varying float ahead;     // of the eye, in m
varying float part;
varying flat float kind;
varying flat float luck;
varying float far;
varying float fade;
varying float below;   // the surface, in m

void vertex() {
	float age = flow - INSTANCE_CUSTOM.x;
	part = age / INSTANCE_CUSTOM.y;
	kind = floor(INSTANCE_CUSTOM.w);
	luck = fract(INSTANCE_CUSTOM.w);
	float size = INSTANCE_CUSTOM.z;
	vec3 speed = MODEL_MATRIX[0].xyz, at = MODEL_MATRIX[3].xyz;
	// The water stops everything soon. Then air goes up, the larger the faster, and never in a straight line.
	at += speed * (1.0 - exp(-2.6 * age)) / 2.6;
	fade = 1.0;
	if (kind < 0.5) {
		at.y += age * (0.7 + 3.5 * size) + 0.25 * age * age * size;
		at.xz += vec2(sin(age * 5.0 + luck * 60.0), cos(age * 4.3 + luck * 90.0)) * min(age, 1.0) * 0.12;
		size *= 1.0 + 0.10 * age;
		fade = smoothstep(0.0, 0.04, part) * smoothstep(1.0, 0.8, part) * step(at.y, level - 0.02);
	} else if (kind < 1.5 || kind > 3.5) {
		at.y += age * 0.9 + 0.12 * age * age;
		size *= 0.5 + 1.3 * sqrt(max(part, 0.0));
		at.y = min(at.y, level - 0.25 * size); // it spreads under the surface
		fade = smoothstep(0.0, 0.05, part) * pow(max(0.0, 1.0 - part), 1.4);
	} else if (kind < 2.5) {
		size *= 0.55 + 0.75 * sqrt(max(part, 0.0));
		fade = pow(max(0.0, 1.0 - part), 2.0);
	} else {
		size *= sqrt(max(part, 0.0));
		fade = 1.0 - part;
	}
	if (part < 0.0 || part >= 1.0 || fade <= 0.0) size = 0.0;
	far = distance(at, CAMERA_POSITION_WORLD);
	float turn = kind > 0.5 && (kind < 2.5 || kind > 3.5) ? luck * 6.28 + 0.4 * part : 0.0;
	vec2 corner = mat2(vec2(cos(turn), sin(turn)), vec2(-sin(turn), cos(turn))) * VERTEX.xy * size;
	fade *= smoothstep(0.3, 1.2, far);
	at += INV_VIEW_MATRIX[0].xyz * corner.x + INV_VIEW_MATRIX[1].xyz * corner.y;
	below = level - at.y;
	ahead = -(VIEW_MATRIX * vec4(at, 1.0)).z;
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(at, 1.0);
}

void fragment() {
	vec2 on = UV * 2.0 - 1.0;
	float out_ = length(on), shows = exp(-thick * far) * fade * (kind < 0.5 ? 1.0 : smoothstep(0.0, 0.7, below));
	vec3 left = exp(-takes * far);
	if (out_ >= 1.0) discard;
	if (kind > 0.5) {
		// Clouds end softly where the ground or a hull stands in them.
		vec4 behind = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, textureLod(depth_texture, SCREEN_UV, 0.0).r, 1.0);
		shows *= smoothstep(0.0, 1.1, -behind.z / behind.w - ahead);
	}
	if (kind < 0.5) {
		// A bubble is dark in the middle and bright at its rim, with the sky as a spot on it.
		float rim = smoothstep(0.45, 0.92, out_) * smoothstep(1.0, 0.90, out_), spot = smoothstep(0.32, 0.05, length(on - vec2(-0.25, -0.40)));
		ALBEDO = (light * (0.25 + 2.2 * rim) + (light * 1.6 + sun_light * 0.7) * spot) * left * shows;
		ALPHA = (0.10 + 0.5 * rim + 0.6 * spot) * shows;
	} else if (kind < 1.5 || kind > 3.5) {
		float grain = texture(paper_map, on * 0.11 + luck * 7.0).r * 0.6 + texture(paper_map, on * 0.33 + luck * 3.0 + part * 0.05).r * 0.55;
		float dense = smoothstep(1.0, 0.15, out_ + (0.55 - grain) * 0.9) * smoothstep(0.34, 0.70, grain) * (kind > 3.5 ? 0.42 : 1.0);
		ALBEDO = (light * 2.1 + sun_light * 0.22) * (0.65 + 0.5 * smoothstep(0.6, -0.7, on.y)) * (0.6 + 0.6 * grain) * left * dense * shows;
		ALPHA = dense * 0.92 * shows;
	} else if (kind < 2.5) {
		float grain = texture(paper_map, on * 0.17 + luck * 5.0).r, core = smoothstep(1.0, 0.0, out_ + (0.5 - grain) * 0.7);
		ALBEDO = (mix(vec3(0.5, 1.2, 1.5), vec3(9.0, 6.6, 3.6), core * core) * core) * mix(left, vec3(1.0), 0.25) * shows;
		ALPHA = core * 0.5 * shows;
	} else {
		float line = smoothstep(0.80, 0.965, out_) * smoothstep(1.0, 0.97, out_);
		ALBEDO = light * 1.5 * line * left * shows;
		ALPHA = 0.0;
	}
}
