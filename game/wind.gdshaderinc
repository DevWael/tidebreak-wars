// The wind that grass, corn, reeds and woods share, and the ground below them. It comes in gusts: each has a front that one sees run over the land, strong right behind it and
// slowly gone after it. Between two gusts nearly nothing moves. Nothing is looked up for it, so the ground can ask for each point. See docs/wind-and-leaves.md.
const vec2 WIND = vec2(0.938, 0.346); // smoke goes the same way: Effects.Wind

// How hard it blows at all: it comes and goes, in fog it sleeps, and in a storm it never rests.
float breeze(float storm) {
	float idle = 0.80 + 0.20 * sin(TIME * 0.083 + 1.0);
	return mix(idle, 1.0, smoothstep(0.3, 0.7, storm)) * mix(1.0, 0.22, smoothstep(0.03, 0.10, storm) * smoothstep(0.34, 0.16, storm));
}

// One family of gusts, long_: m from one front to the next. Each is a tongue of wind: ahead in its middle, later and weaker at its sides, and no two are alike.
float gusts(float run, float across, float long_, float luck) {
	across = across / long_ + 0.16 * sin(run / long_ * 3.1 + luck) + 0.07 * sin(run / long_ * 7.9 + 2.0 * luck);
	float back = -run / long_ - 0.17 * sin(across * 2.3 + luck) - 0.06 * sin(across * 7.1 + 2.0 * luck) - 0.025 * sin(across * 17.0 + luck), many = floor(back);
	float here = smoothstep(-0.5, 1.25, sin(across * 3.4 + many * 2.4 + luck) + 0.5 * sin(across * 7.7 - many * 4.1)), since = back - many - 0.30 * (1.0 - here);
	float left = clamp(1.0 - since, 0.0, 1.0);
	return smoothstep(0.0, 0.12, since) * left * left * here;
}

// How far a gust has come over a place, 0 to 1. at: in m.
float gust_at(vec2 at, vec2 way, float storm) {
	float run = dot(at, way) - 13.0 * TIME, across = dot(at, vec2(-way.y, way.x));
	float one = gusts(run, across, 172.0, 0.0), two = gusts(run - 2.5 * TIME, across, 71.0, 1.9);
	return clamp((1.3 * one + 0.65 * two) * breeze(storm) + 0.18 * storm, 0.0, 1.0);
}

// The small waves that run through corn and grass inside of a gust, -1 to 1: short crests a few m apart, as on water.
float waves_at(vec2 at, vec2 way) {
	float run = dot(at, way), across = dot(at, vec2(-way.y, way.x));
	return 0.55 * sin((run + 0.24 * across - 5.2 * TIME) * 0.92 + 1.3 * sin(across * 0.09 + run * 0.03)) + 0.5 * sin((run - 0.31 * across - 4.3 * TIME) * 1.17 + 1.1 * sin(across * 0.13 - run * 0.05) + 2.0);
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
