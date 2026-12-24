shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;

// A soft puff that always faces the camera. INSTANCE_CUSTOM: kind (0 light, 1 fire, 2 smoke, 3 spray), age 0 to 1, seed, turn.
varying flat vec4 puff;
varying flat vec4 paint;

void vertex() {
	puff = INSTANCE_CUSTOM;
	paint = COLOR;
	float size = length(MODEL_MATRIX[0].xyz), s = sin(puff.w), c = cos(puff.w);
	vec2 corner = vec2(c * VERTEX.x - s * VERTEX.y, s * VERTEX.x + c * VERTEX.y) * size;
	vec3 middle = MODEL_MATRIX[3].xyz;
	vec3 seen = middle + INV_VIEW_MATRIX[0].xyz * corner.x + INV_VIEW_MATRIX[1].xyz * corner.y + INV_VIEW_MATRIX[2].xyz * size * 0.5;
	POSITION = PROJECTION_MATRIX * (VIEW_MATRIX * vec4(seen, 1.0));
}

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float far = length(p), age = puff.y;
	float lumps = noise(p * 2.2 + puff.z * 17.0) * 0.6 + noise(p * 5.0 - puff.z * 31.0) * 0.4;
	float body = smoothstep(1.0, 0.25, far + 0.75 * (lumps - 0.35));
	if (puff.x < 0.5) {
		float light = pow(max(0.0, 1.0 - far), 2.2) * paint.a;
		ALBEDO = paint.rgb * light * 2.5;
		ALPHA = 0.0;
	} else if (puff.x < 1.5) {
		float heat = body * (1.0 - age) * (0.6 + 0.8 * lumps);
		vec3 fire = mix(vec3(0.9, 0.12, 0.01), vec3(1.0, 0.75, 0.30), smoothstep(0.15, 0.6, heat)) * 3.0;
		float cover = body * smoothstep(1.0, 0.55, age);
		ALBEDO = mix(vec3(0.03), fire, smoothstep(0.03, 0.25, heat)) * cover;
		ALPHA = cover * 0.8;
	} else {
		float cover = body * paint.a * smoothstep(1.0, 0.3, age) * smoothstep(0.0, 0.12, age);
		ALBEDO = paint.rgb * (0.65 + 0.7 * lumps) * cover;
		ALPHA = cover;
	}
}
