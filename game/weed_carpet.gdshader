shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://cloud_shade.gdshaderinc"
#include "res://one_hand.gdshaderinc"

// Weed and mussels as one sees them from above: no leaves, but a soft uneven carpet, dense in the middle and in shreds at its edge. Carpets that lie
// beside each other run into one, because their pattern belongs to the ground. See SeaFloorView.cs.
global uniform vec2 sea_line;
uniform vec3 tone = vec3(1.0); // of this coast: on black lava weed is nearly black too
varying vec3 place;
varying vec2 on;
varying vec3 paint;
varying flat float luck;
varying flat vec2 fog;
varying flat float sun;

void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz;
	fog = fog_of(root);
	luck = INSTANCE_CUSTOM.x;
	on = UV * 2.0 - 1.0;
	paint = land_tone(COLOR.rgb);
	sun = cloud_shadow(root.xz);
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	// A little towards the eye, so that no rise of the ground cuts through it.
	vec3 eye = CAMERA_POSITION_WORLD, at = place + normalize(eye - place) * 0.9;
	VERTEX = (inverse(MODEL_MATRIX) * vec4(at, 1.0)).xyz;
}

void fragment() {
	// Under more than 3.3 m the sea lets nothing through, as over the ground. A camera in the water looks from below.
	if (sea_line.x - place.y > 3.3 && CAMERA_POSITION_WORLD.y > sea_line.x + 2.0) discard;
	float lumps = texture(paper_map, place.xz / 13.0).r, shreds = texture(paper_map, place.zx / 17.0 + 0.37).g, fine = texture(paper_map, place.xz / 7.3).r;
	float body = 1.0 - length(on) + 0.9 * (lumps - 0.5) + 0.7 * (shreds - 0.5) + 0.35 * (fine - 0.5);
	float cover = smoothstep(0.16, 0.86, body);
	if (cover * fog.x < 0.004) discard; // the corners, and what lies between the shreds
	float under = smoothstep(0.0, 0.25, sea_line.x - place.y), wet = smoothstep(sea_line.y + 0.35, sea_line.y - 0.05, place.y);
	vec3 skin = tone * paint * (0.55 + 0.75 * fine + 0.55 * shreds) * mix(vec3(1.15, 1.08, 0.88), vec3(0.72, 0.92, 0.78), smoothstep(0.35, 0.65, shreds)) * (0.85 + 0.3 * luck);
	skin = mix(skin * vec3(1.0, 0.92, 0.80), skin * vec3(0.85, 1.12, 0.95), under);
	if (weather.y > 0.0) skin = mix(skin, SNOW, weather.y * 0.7 * (1.0 - wet) * (1.0 - under));
	ALBEDO = remembered(skin, fog.y) * sun;
	ALPHA = cover * 0.66 * uncovered(fog.x);
	// Wet weed shines, but it is no mirror: in the low sun whole carpets of it were white.
	float shine = wet * (1.0 - under);
	ROUGHNESS = mix(0.9, mix(0.42, 0.75, night.y), shine);
	SPECULAR = mix(0.15, 0.45, shine) * (1.0 - 0.9 * night.y);
	if (night.x > 0.0) EMISSION = skin * lamps(place.xz) * mix(0.12, 0.85, fog.y);
}
