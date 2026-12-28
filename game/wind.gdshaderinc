// The wind that all plants share. It runs over the land in waves, so a wood moves like water and not like a row of pendulums.
// How far a gust has come over a place, about 0 to 1. at: in m.
const vec2 WIND = vec2(0.84, 0.54);

float gust_at(vec2 at, vec2 way, float storm) {
	vec2 run = at - way * TIME * mix(9.0, 21.0, storm);
	float wide = textureLod(paper_map, run / 310.0, 0.0).r, small = textureLod(paper_map, run.yx / 124.0 + 0.4, 0.0).r;
	return smoothstep(0.30, 0.78, 0.62 * wide + 0.38 * small);
}

vec2 wind_way() { return weather.w > 0.0 ? normalize(mix(WIND, mist_front.xy, min(1.0, weather.w * 3.0)) + 0.0001) : WIND; }

global uniform mat4 rotors; // the four helicopters that matter most: x, z, how strong, how far. See Battle.Nature.cs

// The wind under helicopters: which way it pushes and how hard, and in z how much it shakes.
vec3 rotor_wash(vec2 at) {
	vec3 wash = vec3(0.0);
	for (int n = 0; n < 4; n++) {
		vec4 rotor = rotors[n];
		if (rotor.z <= 0.0) continue;
		vec2 off = at - rotor.xy;
		float far = length(off), near = rotor.z * smoothstep(rotor.w, rotor.w * 0.25, far);
		wash += vec3(off / max(far, 1.5) * near * (0.8 + 0.3 * sin(TIME * 9.0 - far * 0.9)), near);
	}
	return wash;
}
