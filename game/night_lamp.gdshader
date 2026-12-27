shader_type canvas_item;
render_mode blend_add, unshaded, fog_disabled;

// One light in the picture of all lights: see NightView.cs. INSTANCE_CUSTOM.x: 0 a round glow, 1 a cone that begins at the lower edge.
varying flat vec4 kind;
varying flat vec4 light;

void vertex() {
	kind = INSTANCE_CUSTOM;
	light = COLOR;
}

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float bright;
	if (kind.x < 0.5) {
		float far = max(0.0, 1.0 - dot(p, p));
		bright = far * far;
	} else {
		float along = 0.5 - 0.5 * p.y, wide = mix(0.10, 1.0, along);
		bright = smoothstep(1.0, 0.25, abs(p.x) / wide) * smoothstep(0.0, 0.10, along) * (1.0 - along) * (1.0 - along * 0.55) * 1.5;
	}
	COLOR = vec4(light.rgb * bright, 1.0);
}
