shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, depth_test_disabled, cull_disabled, shadows_disabled, fog_disabled;

// The front of an explosion in the water: nothing that one sees itself, it only bends the picture for a moment. It is drawn before the two sheets of
// DiveView.cs, so the water lies over it as over everything else.
uniform sampler2D screen_texture : hint_screen_texture, filter_linear, repeat_disable;
global uniform sampler2D paper_map : filter_linear_mipmap, repeat_enable;
uniform float part;   // 0 it begins, 1 it is gone
uniform float reach;  // in m

void vertex() {
	vec3 at = MODEL_MATRIX[3].xyz, to = CAMERA_POSITION_WORLD - at;
	float size = reach * sqrt(max(part, 0.0));
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(at + (INV_VIEW_MATRIX[0].xyz * VERTEX.x + INV_VIEW_MATRIX[1].xyz * VERTEX.y) * size, 1.0);
}

void fragment() {
	vec2 on = UV * 2.0 - 1.0, way = on / max(length(on), 0.001);
	float torn = texture(paper_map, way * 0.13 + 0.4).r - 0.5, far = length(on) * (1.0 + 0.10 * torn);
	float band = smoothstep(0.70, 0.88, far) * smoothstep(1.0, 0.90, far), now = (1.0 - part) * (1.0 - part);
	vec2 rim = min(SCREEN_UV, 1.0 - SCREEN_UV);
	band *= smoothstep(0.0, 0.06, min(rim.x, rim.y)); // beyond the edge of the picture there is nothing to fetch
	vec2 bent = SCREEN_UV + vec2(way.x, way.y) * band * now * 0.045;
	ALBEDO = textureLod(screen_texture, clamp(bent, vec2(0.001), vec2(0.999)), 0.0).rgb * (1.0 + 0.55 * band * now);
	ALPHA = smoothstep(0.0, 0.25, band) * smoothstep(0.0, 0.2, now);
}
