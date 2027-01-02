// Dusk and night. NightView.cs says how dark it is and paints all lamps, shots and fires into one small picture of the ground in
// view, so that any number of lights costs every shader one look. By day night.x and night.y are 0 and nothing of it is worked out.
#include "res://bright.gdshaderinc"
global uniform vec4 night;       // how dark it is, 0 to 1; how much of the sunset is there; how bright moon or sun glitter on the sea; what the lamps give
global uniform vec4 night_area;  // the corner of the picture on the ground in m, and 1 / its size
global uniform vec4 night_moon;  // where moon or evening sun would have to stand to glitter in the middle of the view
global uniform vec4 hour_road;  // the colour of moon or evening sun on the water of this coast: Palettes.cs
global uniform vec4 hour_sea;   // and of its water in the dark
global uniform vec4 hour_surf;  // what its foam gives of its own in the dark
global uniform sampler2D night_map : filter_linear, repeat_disable; // light on the ground

const vec3 MOON = vec3(0.62, 0.76, 1.0), EVENING = vec3(1.0, 0.56, 0.27), LAMP = vec3(1.0, 0.66, 0.30);

// The light of lamps and fires at a place.
vec3 lamps(vec2 at) {
	vec2 uv = (at - night_area.xy) * night_area.z, rim = abs(uv - 0.5);
	vec3 light = textureLod(night_map, uv, 0.0).rgb * night.w * smoothstep(0.5, 0.45, max(rim.x, rim.y));
	// Many fires in one place never burn the ground white: from a point on the light grows slowly, and it keeps its colour.
	float most = max(light.r, max(light.g, light.b)), over = max(most - 0.6, 0.0);
	return light * (min(most, 0.6) + 0.75 * over / (0.75 + over)) / max(most, 0.001);
}

// Clouds, smoke and mist have a light of their own by day. In the dark little of it is left.
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
const vec3 LEFT = vec3(0.72, 0.84, 1.05); // the simple renderer shows them much darker
#else
const vec3 LEFT = vec3(0.26, 0.33, 0.47);
#endif
// The lamps on a hull in the colour of its side: all sides equally bright, the dark ones lifted and the pale ones held back.
vec3 lamp_of(vec3 side) {
	float pale = dot(side, vec3(0.3, 0.6, 0.1));
	return side * clamp(0.22 / max(pale, 0.01), 0.1, 2.4) * mix(1.0, 0.45, smoothstep(0.22, 0.55, pale)); // pale paint shines enough by itself
}

vec3 dusked(vec3 colour) { return colour * mix(vec3(1.0), LEFT, night.x) * mix(vec3(1.0), vec3(1.10, 0.84, 0.76), night.y); }

float night_luck(vec2 p) { return fract(sin(dot(p, vec2(12.99, 78.23))) * 43758.55); }
