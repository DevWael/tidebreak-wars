// Fog, rain, snow and sand. WeatherView.cs says how much of it there is; every shader of the battlefield draws its part of it.
// Everything is 0 in clear weather, so then it costs nothing but a few questions.
#include "res://night.gdshaderinc"

global uniform vec4 weather;       // how wet the ground is, how much snow and how much sand lie on it, how hard the wind blows
global uniform vec4 weather_falls; // rain that falls now; what the mist is: up to 1 fog, from 0 an even haze to 1 banks with holes, 2 curtains of rain, 3 ribbons of sand, 4 ribbons of snow; how much darker the day is; how much of the mist units wear
global uniform vec4 mist_colour;   // the light of fog, dust or driving snow, and how thick it is
global uniform vec4 mist_front;    // the way it moves over the map, and between which two lines along that way it is now, in m
global uniform vec2 weather_drift; // how far the wind has carried clouds and mist, in m

global uniform vec4 ash_fall;       // of a volcano: the middle of it, how far it falls, how much lies there

// How much ash lies at a place, 0 to 1. Its edge is soft.
float ash_at(vec2 at) { return ash_fall.w > 0.0 ? ash_fall.w * smoothstep(ash_fall.z, ash_fall.z * 0.25, distance(at, ash_fall.xy)) : 0.0; }

const vec3 ASH = vec3(0.150, 0.145, 0.142);
const vec3 SNOW = vec3(0.46, 0.515, 0.575), DUST = vec3(0.42, 0.27, 0.13);

// How far the weather has reached a place, 0 to 1: it comes over the map as a wall with an uneven face, and leaves in the same way.
float weather_here(vec2 at, float bulge) {
	float along = dot(at, mist_front.xy) + 90.0 * bulge;
	return smoothstep(mist_front.z, mist_front.z - 130.0, along) * smoothstep(mist_front.w - 130.0, mist_front.w, along);
}

// The face of bad weather is a roll of cloud, dark and thick, 60 m deep, with holes: so one sees it come.
float face_at(vec2 at, float bulge) {
	float behind = mist_front.z - dot(at, mist_front.xy) - 70.0 * bulge;
	return smoothstep(-8.0, 16.0, behind) * smoothstep(105.0, 30.0, behind) * min(weather_falls.y, 1.0);
}

// How much of the mist lies over the ground: thick over the sea and low ground, thin on the hills. bank: how high its clouds stand here.
float mist_over(vec2 at, float height, float bank) {
	float body = weather_falls.y > 1.5 ? smoothstep(0.12, 0.88, bank) : mix(1.0, 0.34 + 0.84 * smoothstep(0.0, 0.95, bank), weather_falls.y);
	return clamp((mist_colour.a * body * weather_here(at, bank - 0.4) + 0.62 * smoothstep(0.05, 0.75, bank + 0.15) * face_at(at, bank - 0.4)) * mix(1.0, 0.62, smoothstep(3.0, 16.0, height)), 0.0, 0.92);
}

// Its colour, brighter where a bank stands high.
vec3 mist_light(vec3 bank) { return mist_colour.rgb * mix(1.0, 0.78 + 0.62 * dot(bank, vec3(0.45, 0.45, 0.45)), min(weather_falls.y, 1.0)); }

// For units and buildings: a breath of it, so that they stand in the weather and are never lost in it.
float mist_worn(vec3 root) { return mist_colour.a > 0.0 ? mist_colour.a * weather_falls.w * weather_here(root.xz, 0.0) : 0.0; }

// Snow and dust lie on what looks up. up: 0 a wall, 1 a roof.
vec3 powdered(vec3 skin, float up, float share) {
	float lies = share * smoothstep(0.35, 0.85, up);
	skin = mix(skin, SNOW, weather.y * lies);
	return mix(skin, DUST, weather.z * lies * 0.5);
}

// Rings where drops fall, on puddles and on the sea. Worked out and not looked up: each cell of 1.3 m has one drop at a time.
float drop_rings(vec2 at) {
	vec2 cell = floor(at / 1.3), p = fract(at / 1.3) - 0.5;
	float luck = fract(sin(dot(cell, vec2(12.99, 78.23))) * 43758.55), age = fract(TIME * 1.7 + luck * 17.0);
	p += 0.24 * vec2(sin(luck * 40.0), cos(luck * 57.0));
	return smoothstep(0.07, 0.0, abs(length(p) - 0.42 * age)) * (1.0 - age) * step(0.6, fract(luck * 7.7 + floor(TIME * 1.7 + luck * 17.0) * 0.37));
}
