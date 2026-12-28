// The wind that all plants share. It runs over the land in waves, so a wood moves like water and not like a row of pendulums.
// How far a gust has come over a place, about 0 to 1. at: in m.
const vec2 WIND = vec2(0.84, 0.54);

float gust_at(vec2 at, vec2 way, float storm) {
	vec2 run = at - way * TIME * mix(9.0, 21.0, storm);
	float wide = textureLod(paper_map, run / 310.0, 0.0).r, small = textureLod(paper_map, run.yx / 124.0 + 0.4, 0.0).r;
	return smoothstep(0.30, 0.78, 0.62 * wide + 0.38 * small);
}

vec2 wind_way() { return weather.w > 0.0 ? normalize(mix(WIND, mist_front.xy, min(1.0, weather.w * 3.0)) + 0.0001) : WIND; }
