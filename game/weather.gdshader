shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://cloud_shade.gdshaderinc"
#include "res://weather.gdshaderinc"

// What is in the air: rain, snow or sand, all in one drawing. Each piece has a place in a box that repeats, so the box can
// stay around the view while the pieces keep their places over the ground. The place of a piece is where its instance stands, from 0 to 1.
uniform vec3 middle;      // of the box, in m
uniform vec3 box = vec3(200.0, 90.0, 200.0);
uniform vec3 moved;       // how far all pieces have come since the weather began, in m
uniform vec3 way;         // the direction in which a streak lies
uniform float wide = 0.05;
uniform float tall = 3.0;
uniform float points = 0.7; // the size of one, and how many points of the screen it has at least
uniform float uneven;     // how much their directions differ
uniform float flutter;    // m: flakes dance
uniform float apart;      // how much their lengths differ
uniform vec4 colour : source_color = vec4(0.8, 0.86, 0.92, 0.4);
varying flat float faint;
varying flat vec3 lit;

void vertex() {
	vec3 seed = MODEL_MATRIX[3].xyz;
	float own = fract(seed.x * 57.3 + seed.z * 31.7);
	vec3 at = seed * box + moved * (0.8 + 0.4 * own);
	at += flutter * vec3(sin(TIME * (0.9 + own) + own * 40.0), 0.0, cos(TIME * (0.7 + own) + own * 60.0));
	at = middle + mod(at - middle, box) - vec3(0.5, 0.0, 0.5) * box;
	vec3 eye = CAMERA_POSITION_WORLD - at;
	float other = fract(own * 13.7);
	vec3 lie = normalize(way + uneven * (vec3(own, other, fract(own * 5.3)) - 0.5)), side = normalize(cross(lie, eye)); // no two lie quite the same
	float point = -(VIEW_MATRIX * vec4(at, 1.0)).z * 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y); // the picture stands on its head here, so that number is below 0
	float broad = max(wide * (0.6 + 0.8 * own), points * point), high = max(tall * mix(0.5 + other, 0.15 + 2.4 * other * other * other, apart), points * point);
	// They come in gusts: here many, there few.
	float gust = textureLod(cloud_map, (at.xz + weather_drift) / 240.0, 3.0).g;
	faint = weather_here(at.xz, 0.0) * mix(0.25, 1.35, smoothstep(0.12, 0.62, gust)) * smoothstep(0.0, 0.12, (at.y - middle.y) / box.y) * smoothstep(1.0, 0.8, (at.y - middle.y) / box.y) * smoothstep(12.0, 40.0, length(eye)) * mix(0.2, 1.0, other);
	// Beside a lamp each drop, flake and grain has its light, and in the dark between them one hardly sees it.
	lit = colour.rgb;
	if (night.x > 0.0) {
		vec3 lamp = lamps(at.xz) * smoothstep(26.0, 3.0, at.y - middle.y);
		lit = colour.rgb * mix(1.0, 0.55, night.x) + 2.6 * lamp;
		lit /= max(1.0, max(lit.r, max(lit.g, lit.b))); // bright, but never above white: that is for the lamp itself
		faint *= mix(1.0, 0.75, night.x) + 1.6 * min(max(lamp.r, max(lamp.g, lamp.b)), 0.8);
	}
	if (faint * colour.a < 0.04) broad = 0.0; // nobody would see it, so it is not painted
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(at + side * VERTEX.x * broad + lie * VERTEX.y * high, 1.0);
}

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	ALBEDO = lit;
	// With smooth edges a piece thinner than a point is asked for places outside of itself, where this would be below 0 and paint black dashes.
	p = clamp(p, -1.0, 1.0);
	ALPHA = colour.a * faint * (tall > wide * 3.0 ? (1.0 - abs(p.x)) * (1.0 - p.y * p.y) : smoothstep(1.0, 0.25, length(p)));
}
