shader_type spatial;
render_mode cull_disabled, specular_schlick_ggx;
#include "res://light_around.gdshaderinc"
#include "res://fog.gdshaderinc"
#include "res://weather.gdshaderinc"
#include "res://shock.gdshaderinc"
#include "res://wind.gdshaderinc"
#include "res://living.gdshaderinc"

// Trees, bushes, reeds and grass: see Scenery.Plants.cs and tools/blender/nature. All of them share one stack of pictures and
// this shader, so a wood is a few drawings. Only opaque triangles: leaves with holes in a picture cost far more.
uniform sampler2DArray leaves : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec2 turns = vec2(1e6, 1e6); // from which distance on this level turns into the next one, and where that is done, in m
uniform float piece = 128.0;  // m, a piece of the world: the engine measures the distance from its middle, and all of a piece change together
uniform float middle_high = 10.0;
uniform float from;        // nearer than this, in m, it only throws the shadow of the finer level, which is not worth a shadow of its own
uniform float calm;        // how much softer the picture of the leaves is than it could be: from far away they are no noise
global uniform vec2 sea_line; // the height of the sea, and up to where things are still wet from it
global uniform float snow_cover;
global uniform mat4 treads; // the last four steps of a giant: x, z, how strong, how wide
varying float wet;         // from the sea
varying vec3 tone;         // what the leaf is multiplied with
varying flat vec2 state;   // in sight, burnt
varying vec4 thing;         // 1 leaf 0 wood, mist, how much light comes through, how much snow it holds

varying float open_sky;
const float BROWN = 0.5; // so far burnt it is only dry

void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz;
	float burnt = INSTANCE_CUSTOM.y, luck = COLOR.g, leaf = COLOR.a, big = length(MODEL_MATRIX[1].xyz);
	// The sprays that the next level does not have shrink into their branches, and the others grow to cover for them.
	float away = distance(MAIN_CAM_INV_VIEW_MATRIX[3].xyz, vec3((floor(root.x / piece) + 0.5) * piece, middle_high, (floor(root.z / piece) + 0.5) * piece));
	float size = mix(1.0, CUSTOM0.w, smoothstep(turns.x, turns.y, away));
	// Beside a fire leaves turn brown first and stay. Only in the fire itself they go, and the wood turns black.
	if (burnt > BROWN) size *= leaf > 0.5 ? smoothstep(0.0, 0.25, luck * 0.75 + 0.36 - (burnt - BROWN) / (1.0 - BROWN)) : 1.0;
	if (INSTANCE_CUSTOM.w > 0.0 && leaf > 0.5) size *= smoothstep(0.0, 0.2, luck + 0.15 - INSTANCE_CUSTOM.w); // a blast has torn leaves off
	if (living_area.w > 0.5 && leaf > 0.5 && big > 0.0) {
		// Who stands under it or behind it is seen: three of four sprays draw back into their boughs, each at its own moment, and the wood stays. Clearings.cs.
		float hides = living_slow_at(MAIN_CAM_INV_VIEW_MATRIX[3].xyz, (MODEL_MATRIX * vec4(CUSTOM0.xyz, 1.0)).xyz, root.y);
		size *= smoothstep(0.0, 0.3, 1.18 - 0.95 * hides - 0.85 * (1.0 - luck));
	}
	if (away < from && !IN_SHADOW_PASS) size = 0.0;
	if (size != 1.0) VERTEX = size > 0.0 ? mix(CUSTOM0.xyz, VERTEX, size) : vec3(0.0);
	// It rises out of the clouds when somebody first sees its place, a little too far and back again.
	vec2 fog = fog_of(root);
	float grown = uncovered(fog.x);
	VERTEX *= grown + 0.22 * sin(PI * grown) * grown;
	state = vec2(fog.y, burnt);
	float up = max(VERTEX.y, 0.0) * big, gust = 0.0;
	thing = vec4(leaf, mist_colour.a > 0.0 ? mist_over(root.xz, root.y, 0.42) * mix(0.85, 0.30, smoothstep(0.0, 9.0, up)) : 0.0, 0.0, 0.0);
	float stands = smoothstep(0.3, 0.9, normalize(MODEL_MATRIX[1].xyz).y); // a fallen tree does not sway
	if (stands > 0.0) {
		vec2 way = wind_way();
		gust = gust_at(root.xz, way, weather.w);
		// Nearly still between two gusts, and bent when one goes over it. What is low and soft, like reeds, gives way most.
		float force = mix(0.14 + 2.9 * gust, 3.4 + 5.2 * gust, weather.w), bent = up * up / (up + 5.0);
		// The stem leans and swings, each bough a little later, each leaf for itself.
		float phase = root.x * 0.31 + root.z * 0.23, swing = sin(TIME * 1.25 + phase) + 0.5 * sin(TIME * 2.3 + phase * 1.7 + up * 0.25);
		vec2 lean = way * bent * 0.030 * force * (0.9 + 0.32 * swing) + vec2(-way.y, way.x) * bent * 0.009 * force * sin(TIME * 0.9 + phase * 1.3);
		vec3 shiver = vec3(sin(TIME * 3.1 + luck * 40.0 + phase), sin(TIME * 4.3 + luck * 71.0), cos(TIME * 3.7 + luck * 55.0 + phase)) * COLOR.b * 0.042 * min(force, 5.0) * big;
		vec3 push = vec3(lean.x, -0.35 * length(lean), lean.y) + shiver;
		vec3 wash = rotor_wash(root.xz);
		if (wash.z > 0.0) push += vec3(wash.x, -0.45 * length(wash.xy), wash.y) * up * up / (up + 3.0) * 0.55 + shiver * wash.z * 3.0;
		if (shock_one.w + shock_two.w > 0.0) {
			vec2 blast = pushed(root.xz);
			float far = min(1.0, length(blast)) * up * up / (up + 2.5);
			push += vec3(blast.x, -0.42 * length(blast), blast.y) * far * 1.15;
		}
		for (int n = 0; n < 4; n++) {
			// The ground jumps where a giant sets down its foot: trees lean away and swing back.
			vec2 off = root.xz - treads[n].xy;
			float near = treads[n].z * smoothstep(treads[n].w, 3.0, length(off));
			if (near > 0.001) push += vec3(normalize(off + 0.01), 0.0).xzy * near * smoothstep(0.3, 7.0, up) * 3.0 * cos((1.0 - treads[n].z) * 13.0);
		}
		VERTEX += transpose(mat3(MODEL_MATRIX)) * push * stands / (big * big);
	}
	wet = smoothstep(sea_line.y + 0.25, sea_line.y - 0.25, (MODEL_MATRIX * vec4(VERTEX, 1.0)).y);
	// Each tree has a tone of its own, and each spray too. In a gust leaves show their pale side.
	float warm = (INSTANCE_CUSTOM.z - 0.5) * mix(1.0, 0.7, smoothstep(80.0, 200.0, away)), sky = COLOR.r;
	tone = vec3(1.0 + 0.34 * warm, 1.0 + 0.06 * warm, 1.0 - 0.30 * warm) * INSTANCE_CUSTOM.x;
	// From the usual height a crown is one calm body, darker than the ground, with light only on its upper side: units come first.
	float far_off = smoothstep(80.0, 200.0, away);
	tone *= mix(1.0, mix(0.86 + 0.28 * luck, 0.98 + 0.04 * luck, far_off), leaf);
	tone *= mix(vec3(1.0), mix(vec3(0.60, 0.66, 0.74), vec3(0.88, 0.90, 1.0), smoothstep(0.55, 1.0, sky)), far_off * leaf);
	tone *= mix(vec3(0.26, 0.33, 0.38), vec3(1.0), sky); // the shade between the leaves is cool
	tone *= mix(vec3(1.0), mix(vec3(0.93), vec3(1.15, 1.20, 1.04), gust), leaf * sky * stands);
	tone *= mix(1.0, 0.52, wet);
	thing.z = leaf * (0.25 + 0.75 * sky) * (0.30 + 0.70 * COLOR.b) * (0.7 + 0.5 * luck) * (1.0 - burnt); // thin at its tip, and deep inside of the crown nothing comes through
	thing.w = smoothstep(0.15, 0.72, sky) * mix(0.35, 1.0, smoothstep(0.35, 0.75, luck)) * (1.0 - 0.6 * burnt); // in cushions, on what the sky sees
	open_sky = mix(light_around(root.xz).a, 1.0, smoothstep(0.5, 7.0, up));
}

void fragment() {
	float finer = UV.y > 2.0 ? 4.0 : 1.0; // the inside of a crown is one body, and has as many leaves as what stands before it
	vec3 colour = texture(leaves, vec3(fract(UV.x) * finer, UV.y * finer, floor(UV.x)), calm).rgb * tone;
	float leaf = thing.x, burnt = state.y;
	vec3 normal = FRONT_FACING ? NORMAL : -NORMAL; // both sides of a leaf take the light of the crown
	NORMAL = normal;
	float up = (INV_VIEW_MATRIX * vec4(normal, 0.0)).y;
	float seared = smoothstep(0.03, 0.32, burnt) * leaf, black = smoothstep(BROWN - 0.05, 0.92, burnt) * mix(1.0, smoothstep(0.35, 0.8, burnt), leaf);
	if (burnt > 0.0) colour = mix(mix(colour, dot(colour, vec3(0.35, 0.55, 0.10)) * vec3(1.62, 0.92, 0.44), seared), vec3(0.018, 0.015, 0.013) + 0.06 * colour.r, black);
	float snow = min(1.0, snow_cover * (0.8 + 2.0 * snow_cover) * thing.w) * smoothstep(0.25, 0.80, up);
	if (snow > 0.0) colour = mix(colour, vec3(0.74, 0.79, 0.84), snow);
	if (ash_fall.w > 0.0) colour = mix(colour, ASH, 0.62 * ash_at((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz) * smoothstep(0.1, 0.8, up));
	if (weather.x + weather.z > 0.0) colour = mix(colour * (1.0 - 0.28 * weather.x), DUST, 0.45 * weather.z * smoothstep(0.15, 0.75, up));
	// What lies between the corners of one that is thinner than a point may be a huge number, and the glow makes a disc of it: see gull.gdshader.
	ALBEDO = clamp(remembered(colour, state.x) * (1.0 - thing.y), 0.0, 1.0);
	BACKLIGHT = vec3(clamp(thing.z * (1.0 - snow) * mix(0.3, 1.0, state.x) * (1.0 - thing.y), 0.0, 1.0)); // how much goes through: see light()
	ROUGHNESS = mix(mix(0.92, mix(0.68, 0.50, weather.x), leaf), 0.38, wet);
	SPECULAR = 0.35;
	AO = open_sky;
	METALLIC = 0.0;
	EMISSION = mist_colour.rgb * thing.y * mix(0.62, 1.0, state.x);
	if (night.x > 0.0) EMISSION += colour * lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz) * mix(0.12, 0.85, state.x);
}

// A leaf is no wall. What the sun does not find on this side comes through from the other, yellower and deeper, and most of it where one looks towards the sun.
void light() {
	float facing = dot(NORMAL, LIGHT), into = max(dot(-LIGHT, VIEW), 0.0), thin = BACKLIGHT.r;
	vec3 sent = LIGHT_COLOR / PI, through = sent * (1.0 - 0.65 * night.x) * vec3(1.30, 1.18, 0.34);
	DIFFUSE_LIGHT += sent * ATTENUATION * mix(max(facing, 0.0), clamp((facing + 0.25) / 1.25, 0.0, 1.0), thin);
	if (thin > 0.0) DIFFUSE_LIGHT += through * thin * mix(ATTENUATION, 1.0, 0.22) * (0.46 * clamp(0.35 - facing, 0.0, 1.0) + 1.5 * into * into * clamp(0.75 - facing, 0.0, 1.0));
	// Only wet leaves shine, and never as one smooth ball.
	float gloss = max(dot(NORMAL, normalize(LIGHT + VIEW)), 0.0);
	SPECULAR_LIGHT += sent * ATTENUATION * SPECULAR_AMOUNT * 0.10 * smoothstep(0.66, 0.40, ROUGHNESS) * pow(gloss, 24.0) * step(0.0, facing);
}
