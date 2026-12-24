shader_type spatial;
render_mode diffuse_lambert, specular_disabled;

uniform float level;     // height of the water in m
uniform float preview;   // 1 while the player looks at the tide preview
uniform float warning;   // 0 to 1, pulses before the flats flood
uniform vec3 grass : source_color = vec3(0.50, 0.60, 0.36);
uniform vec3 shore : source_color = vec3(0.79, 0.71, 0.51);
uniform vec3 sand : source_color = vec3(0.85, 0.78, 0.60);
uniform vec3 seabed : source_color = vec3(0.49, 0.48, 0.38);
varying vec3 place;

void vertex() { place = VERTEX; }

void fragment() {
	vec3 colour = mix(mix(mix(seabed, sand, smoothstep(-0.3, 0.1, place.y)), shore, smoothstep(1.2, 1.5, place.y)), grass, smoothstep(3.6, 4.2, place.y));
	float stripe = step(0.6, fract((place.x + place.z) / 7.0));
	// Ground a tank can use now, but not at Flood.
	float floods = step(place.y, 1.8) * step(level - 1.2, place.y);
	colour = mix(colour, vec3(0.10, 0.42, 0.85), floods * stripe * preview * 0.75);
	colour = mix(colour, vec3(0.85, 0.32, 0.10), floods * stripe * warning * 0.55);
	ALBEDO = colour;
}
