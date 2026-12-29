// What shines of itself shines more on a screen that can go above white, and only its hottest part, so that fire stays orange. Without HDR over_white is 0 and nothing changes: see Hdr.cs.
global uniform float over_white;

vec3 shining(vec3 light) { return light * (1.0 + over_white * smoothstep(0.9, 2.4, max(light.r, max(light.g, light.b)))); }
