// Flat paints while the picture is made for a bright screen: Hdr.cs. Without HDR the engine mixes the numbers of the screen, with it light, and then in_light is 1.
global uniform float in_light;

vec3 to_light(vec3 shown) { return mix(shown / 12.92, pow((max(shown, 0.0) + 0.055) / 1.055, vec3(2.4)), step(0.04045, shown)); }
vec3 to_screen(vec3 light) { return mix(light * 12.92, 1.055 * pow(max(light, 0.0), vec3(1.0 / 2.4)) - 0.055, step(0.0031308, light)); }

// How much a point covers, so that it looks as before: dark glass would let more through than it should, and fine white letters would get fat.
// Nobody knows here what lies behind, so it takes what usually does: a battle behind dark glass, dark glass behind a light sign.
float share_in_light(vec3 light, float share) {
	if (share < 0.002 || share > 0.998) return share;
	vec3 shown = to_screen(light), behind = vec3(mix(0.42, 0.10, smoothstep(0.08, 0.42, max(shown.r, max(shown.g, shown.b))))), under = to_light(behind);
	vec3 wanted = to_light(mix(behind, shown, share)) - under, whole = light - under;
	return clamp(dot(wanted, whole) / max(dot(whole, whole), 0.00001), 0.0, 1.0);
}

// For a paint that works out its colours as numbers of the screen: its last line.
vec4 as_shown(vec4 shown) {
	if (in_light < 0.5) return shown;
	vec3 light = to_light(shown.rgb);
	return vec4(light, share_in_light(light, shown.a));
}
