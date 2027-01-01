// The side of a ship over the water: dark and shining as high as the waves reach, with runs below it, weed close to the keel and a pale line of salt where it dries.
// It looks into no picture: docs/ships.md. at: on the model, in m. high: up to where it is wet, in m.
vec3 wetted(vec3 skin, vec3 at, vec3 way, float high, float wet, float luck, float far, inout vec2 shine) {
	float down = 1.0 - smoothstep(0.35, 0.8, way.y), along = at.z + at.x * 0.4;
	float licks = 0.16 * sin(along * 0.9 + luck * 30.0 + TIME * 0.9) + 0.09 * sin(along * 2.3 - TIME * 1.3 + luck * 50.0) + 0.05 * sin(along * 6.1 + luck * 9.0); // the waves go up and down along it
	float runs = smoothstep(0.55, 1.0, sin(along * 5.3 + 2.0 * sin(along * 1.7)) * sin(along * 2.1 + luck * 20.0)), edge = at.y - high - licks;
	float damp = wet * down * (1.0 - smoothstep(-0.10, 0.12 + 0.55 * runs * (1.0 - far), edge));
	skin *= 1.0 - 0.52 * damp;
	float weed = down * smoothstep(0.35, 0.0, abs(at.y - high + 0.38)) * (0.55 + 0.45 * sin(along * 3.7 + 1.5 * sin(along * 1.1)));
	skin = mix(skin, vec3(0.022, 0.040, 0.020), 0.42 * weed);
	skin += vec3(0.16, 0.17, 0.165) * down * smoothstep(0.10, 0.02, abs(edge - 0.24 - 0.08 * sin(along * 1.9))) * (0.5 + 0.5 * sin(along * 7.3 + luck)) * (1.0 - 0.6 * far) * 0.7;
	shine = vec2(0.0, damp);
	return skin;
}
