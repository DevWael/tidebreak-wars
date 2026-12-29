shader_type canvas_item;

// For everything flat while the picture is made for a bright screen: Hdr.cs. There the engine mixes light, and before it mixed the numbers of the screen: dark glass lets
// more through than it should, and fine white letters get fat. So the share of each point is another one, by what usually lies behind it: a battle behind dark glass, dark glass behind a light sign.
vec3 to_light(vec3 shown) { return mix(shown / 12.92, pow((shown + 0.055) / 1.055, vec3(2.4)), step(0.04045, shown)); }
vec3 to_screen(vec3 light) { return mix(light * 12.92, 1.055 * pow(max(light, 0.0), vec3(1.0 / 2.4)) - 0.055, step(0.0031308, light)); }

void fragment() {
	float share = COLOR.a;
	if (share > 0.002 && share < 0.998) {
		vec3 shown = to_screen(COLOR.rgb);
		vec3 behind = vec3(mix(0.42, 0.10, smoothstep(0.08, 0.42, max(shown.r, max(shown.g, shown.b))))), under = to_light(behind);
		vec3 wanted = to_light(mix(behind, shown, share)) - under, whole = COLOR.rgb - under;
		COLOR.a = clamp(dot(wanted, whole) / max(dot(whole, whole), 0.00001), 0.0, 1.0);
	}
}
