// The shadows of clouds that go slowly over land and sea. Terrain.Sea.cs moves them. Ground and sea look for every point, trees and units once for each corner.
global uniform sampler2D cloud_map : filter_linear_mipmap, repeat_enable; // how high, how much light: tools/make_clouds.py
global uniform vec4 cloud_shade; // how far the clouds have moved, x and z in m; how dark their shadows are; 1 / how many m one picture covers

// The part of the sun that clouds leave, 1 in the open.
float cloud_shadow(vec2 at) {
	if (cloud_shade.z <= 0.0) return 1.0;
	return 1.0 - cloud_shade.z * smoothstep(0.30, 0.78, textureLod(cloud_map, (at + cloud_shade.xy) * cloud_shade.w, 2.0).g);
}
