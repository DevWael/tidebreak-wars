// The clouds that lie over everything nobody has seen yet. Ground and sea both draw them, on one flat sheet in the air, so
// that no hill, cliff or shore shows through. They drift, and they never show anything real.
#include "res://cloud_shade.gdshaderinc"

#include "res://weather.gdshaderinc"

const float CLOUD_HEIGHT = 14.0; // in m. The sheet slides over the ground when the camera moves, as real clouds would
const vec3 CLOUD_DEEP = vec3(0.165, 0.185, 0.205), CLOUD_SHADE = vec3(0.205, 0.232, 0.260), CLOUD_LIT = vec3(0.440, 0.470, 0.495); // grey, not blue: a gap must not look like the sea

// Where the look through a point of the ground meets the sheet.
vec2 on_sheet(vec3 place, vec3 eye) { return place.xz + (eye.xz - place.xz) * (CLOUD_HEIGHT - place.y) / (eye.y - place.y); }

// The colour of the clouds at a place of the sheet, and how high they stand there.
vec4 clouds(vec2 at) {
	// A large bank below and a smaller one over it. The second has its directions exchanged: the light comes along the
	// diagonal, so it still fits, and nobody sees that both are the same picture.
	vec2 wind = weather_drift - TIME * vec2(1.3, 0.5); // they go where the smoke goes
	vec2 low = texture(cloud_map, (at + wind) / 330.0).rg, high = texture(cloud_map, (at.yx + wind.yx * 1.9 + vec2(71.0, 13.0)) / 215.0).rg;
	float mist = texture(cloud_map, (at + wind * 0.5) / 900.0 + 0.37).r; // some parts are thicker than others
	// Under the banks lies an even sheet, so that a gap shows only deeper cloud.
	vec3 colour = mix(CLOUD_DEEP, CLOUD_SHADE, 0.35 + 0.45 * mist);
	float body = smoothstep(0.02, 0.28, low.y), over = smoothstep(0.05, 0.40, high.y) * (0.35 + 0.65 * mist);
	colour = mix(colour, mix(CLOUD_SHADE, CLOUD_LIT, low.y * low.y) * (0.72 + 0.28 * low.x), body * 0.85);
	colour *= 1.0 - 0.30 * over; // the upper bank throws a shadow
	colour = mix(colour, mix(CLOUD_SHADE, CLOUD_LIT, high.y * high.y) * (0.80 + 0.35 * high.x), over * 0.90);
	if (night.x + night.y > 0.0) colour = dusked(colour);
	return vec4(colour * vec3(0.78, 0.80, 0.83) * (1.0 - 0.45 * weather_falls.z), max(low.y * 0.8, high.y * over));
}

// What the wind drives over the ground: curtains of rain, ribbons of sand or snow, long along the wind and narrow across it, with clear gaps
// between them. Like clouds(): its colour, and in the last how thick it is here. Two looks and not three, for rain only one.
vec4 driven(vec2 at) {
	vec2 way = mist_front.xy, run = at + weather_drift, on = vec2(dot(run, way), dot(run, vec2(-way.y, way.x)));
	bool rain = weather_falls.y < 2.5;
	vec2 wide = texture(paper_map, rain ? on / vec2(230.0, 700.0) : on / vec2(900.0, 300.0)).rg;
	float gust = wide.r; // rain comes in walls across the wind, sand and snow in lanes along it
	on.y += 5.0 * sin(on.x * 0.011 + 3.0 * gust); // no ribbon is straight
	vec2 thread = wide.gr; // the curtains of rain are so thin that one look is enough
	if (!rain) thread = texture(paper_map, on / (weather_falls.y > 3.5 ? vec2(430.0, 58.0) : vec2(520.0, 74.0)) + 0.37).rg;
	// A lane is a low bank of dust, and its ribbons are only thicker parts of it: lines of their own would look like scratches from high up.
	float thick = rain ? smoothstep(0.42, 0.70, 0.7 * gust + 0.3 * thread.r) : smoothstep(0.32, 0.76, gust) * (0.30 + 0.70 * smoothstep(0.15, 0.95, thread.r)) * (0.55 + 0.75 * thread.g);
	return vec4(vec3(0.66 + 0.36 * thread.r + 0.24 * thread.g), clamp(thick, 0.0, 1.0));
}

// In thick fog the known land lies in white, too. There the clouds of the unknown are much darker, so that one look tells them apart.
vec3 unknown(vec3 sheet, vec2 place) { return mist_colour.a > 0.35 && weather_falls.y < 1.5 ? sheet * (1.0 - 0.50 * smoothstep(0.35, 0.60, mist_colour.a) * weather_here(place, 0.0)) : sheet; }

// How much of the clouds covers a place that is known this much: they pull back in round heads. All of it where nothing is known.
float cloud_cover(float found, float high) { return smoothstep(0.0, 0.34, (1.0 - found / 0.98) * 1.9 - 0.50 * (1.0 - smoothstep(0.12, 0.62, high))); }

// Ground beside the clouds lies in their mist.
vec3 under_clouds(vec3 colour, float found) { return mix(colour * 0.45 + CLOUD_SHADE * 0.55, colour, smoothstep(0.40, 0.90, found)); }
