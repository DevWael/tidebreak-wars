shader_type spatial;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://cloud_shade.gdshaderinc"
#include "res://paint.gdshaderinc"

// The parts of a giant. Each is a model of its own that hangs at a joint, so nothing turns here. INSTANCE_CUSTOM: how bright its lights
// and fires are, up to which height in the world it is built, how wet it is, and how burnt. docs/giants.md.
uniform sampler2D colour_map : source_color, filter_linear_mipmap_anisotropic; // A: glow
uniform sampler2D detail_map : filter_linear_mipmap_anisotropic;               // normal, normal, roughness, metal
uniform int house;       // the paint that becomes the colour of the player: 0 blue, 1 red
uniform vec3 heat;       // the colour of the edge where it is built

varying flat vec3 team;
varying flat float enemy;
varying flat float sight;
varying flat vec4 state;
varying flat float hurt; // of one that lives: how badly. It comes as a number below 0 in the place of how burnt
varying float paint;
varying vec3 body;
varying vec3 at;

varying flat float under_cloud;

void vertex() {
	under_cloud = mix(1.0, cloud_shadow(MODEL_MATRIX[3].xz), 0.6);
	paint = UV2.y;
	body = VERTEX;
	team = COLOR.rgb;
	enemy = enemy_of(COLOR.a);
	state = INSTANCE_CUSTOM;
	hurt = max(-state.a, 0.0);
	state.a = max(state.a, 0.0);
	at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	sight = fog_of(MODEL_MATRIX[3].xyz).y;
}

void fragment() {
	// It is built from the ground up: above the edge there is nothing yet, and the edge is hot from the welding.
	float edge = state.y - at.y + 0.5 * sin(at.x * 1.7) * sin(at.z * 1.9);
	if (edge < 0.0) discard;
	vec4 colour = texture(colour_map, UV);
	vec4 detail = texture(detail_map, UV);
	float bright = dot(colour.rgb, vec3(0.3, 0.6, 0.1));
	float own = house == 0 ? colour.b - 1.35 * max(colour.r, colour.g * 0.8) : colour.r - 1.7 * max(colour.g, colour.b);
	float trim = max(step(0.5, paint), smoothstep(0.015, 0.06, own)) * step(colour.a, 0.3);
	// It keeps its own coat on both sides, or it would not look like itself. Only the marks say whose it is.
	vec3 hull = house == 0 ? colour.rgb * mix(vec3(0.86, 0.90, 0.95), vec3(0.50, 0.46, 0.46), enemy) : colour.rgb;
	vec3 painted = mix(hull, team * (0.26 + 1.6 * min(bright, 0.5)), trim);
	float wet = state.z * (0.65 + 0.35 * sin(at.x * 3.1 + at.z * 2.3) * sin(at.y * 0.9 + TIME * 5.0));
	painted *= 1.0 - 0.45 * clamp(wet, 0.0, 1.0);
	painted = mix(painted, vec3(0.020, 0.017, 0.015) + 0.16 * colour.rgb, state.a);
	float glows = 0.0;
	if (hurt > 0.0) {
		// Soot around the holes, and what burns inside of them.
		vec2 lumps = textureLod(paper_map, body.xz * 0.019 + body.y * vec2(0.021, 0.013), 0.0).rg, lumps_fine = textureLod(paper_map, body.zy * 0.071 + body.x * 0.05, 0.0).rg;
		float there = 0.68 * lumps.r + 0.32 * lumps_fine.r, edge_ = mix(0.62, 0.47, hurt), into = there - edge_ - 0.10;
		painted = mix(painted * (1.0 - 0.2 * hurt), vec3(0.018, 0.016, 0.015), smoothstep(edge_ - 0.05, edge_ + 0.05, there) * mix(0.90, 0.6, trim));
		// What glows is the torn edge itself, in broken lines, bright in some places and nearly out in others: as on all machines, unit.gdshader.
		float heart = smoothstep(0.46, 0.62, lumps.g);
		glows = smoothstep(0.0, 0.012, into) * smoothstep(0.075, 0.020, into) * smoothstep(0.42, 0.58, lumps_fine.g) * (0.12 + 0.88 * heart) * smoothstep(0.3, 0.8, hurt);
	}
	if (house == 0) painted *= 1.0 - 0.5 * night.x; // at night its own light is the star, not its white coat
	if (weather.y + weather.z > 0.0) painted = powdered(painted, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y, 0.24 * (1.0 - state.a));
	ALBEDO = under_cloud * remembered(painted, max(sight, 0.25));
	NORMAL_MAP = vec3(detail.rg, 1.0);
	ROUGHNESS = mix(clamp(detail.b, 0.25, 1.0), 0.9, state.a) * (1.0 - 0.6 * clamp(wet, 0.0, 1.0)) * (1.0 - 0.45 * weather.x);
	METALLIC = detail.a * 0.75 * (1.0 - 0.6 * state.a);
	SPECULAR = 0.5;
	EMISSION = shining(colour.rgb * colour.a * 2.6) * state.x * max(sight, 0.3) * (1.0 - 0.4 * hurt) + vec3(0.50 + 1.3 * glows, 0.050 + 0.62 * glows, 0.003 + 0.09 * glows) * glows * max(sight, 0.3) + heat * 3.0 * smoothstep(1.3, 0.0, edge) * (1.0 - smoothstep(0.0, 0.6, state.a)); // the edge of one that lies in its broken dock grows cold
	if (night.x > 0.0) {
		vec3 lit = lamps(at.xz);
		EMISSION += painted * (lit * mix(1.0, 0.45, smoothstep(0.0, 45.0, at.y)) + night.x * mix(vec3(0.15, 0.165, 0.20), vec3(0.42), trim)) * (1.0 - 0.6 * state.a);
	}
}
