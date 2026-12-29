shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

// Where the walking island is about to hit: a red ring that fills, or a red strip along which its two lights will burn. The mesh is one wide,
// and lies on the ground or on the water. It is seen by everybody, so that everybody can leave in time.
uniform sampler2D shape_map : filter_linear, repeat_disable; // height of the ground, see Terrain
uniform vec4 world;
uniform float level;
uniform vec2 size;      // half of it, in m
uniform float part;     // 0: it has just been shown, 1: now
uniform float beat;
uniform bool strip;
varying vec2 at;

void vertex() {
	at = VERTEX.xz * size;
	vec3 place = (MODEL_MATRIX * vec4(at.x, 0.0, at.y, 1.0)).xyz;
	VERTEX = vec3(at.x, max(textureLod(shape_map, (place.xz - world.xy) / world.zw, 0.0).r, level) - MODEL_MATRIX[3].y + 0.45, at.y);
}

void fragment() {
	float far = strip ? length(vec2(at.x, max(0.0, abs(at.y) - size.y + size.x))) / size.x : length(at) / size.x, edge = fwidth(far) * 1.2;
	if (far > 1.0) discard;
	float rim = smoothstep(1.0 - 0.10 - edge, 1.0 - 0.10, far), fill = strip ? smoothstep(part * 2.0 - 1.0 + 0.02, part * 2.0 - 1.0, at.y / size.y) : smoothstep(part + edge, part, far);
	float bands = strip ? 0.5 + 0.5 * step(0.5, fract((at.y - abs(at.x)) / 9.0 - TIME * 0.9)) : 1.0;
	float inner = smoothstep(part - 0.16, part, far) * fill * (strip ? 0.0 : 1.0);
	ALBEDO = mix(vec3(0.95, 0.07, 0.03), vec3(1.0, 0.50, 0.16), max(rim, inner) * (0.4 + 0.6 * beat));
	ALPHA = max(rim * 0.92, 0.16 + 0.26 * fill * bands + 0.35 * inner);
}
