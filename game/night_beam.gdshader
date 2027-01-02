shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

// A beam of a searchlight or a lighthouse in the air. The place of an instance is the lamp, its third axis reaches to the end of
// the beam, and the lengths of the first two are how wide it is at both. It turns its flat side to the camera.
uniform float soft = 0.02; // the part of its length in which it begins: a lamp is a point, a ray that stands on the ground has no edge
varying float along;
varying float across;
varying flat vec4 light;

void vertex() {
	along = 0.5 - VERTEX.y;
	across = VERTEX.x * 2.0;
	light = COLOR * mix(0.40, 1.0, smoothstep(70.0, 200.0, distance(CAMERA_POSITION_WORLD, MODEL_MATRIX[3].xyz))); // from near a wide beam would be a grey wall
	vec3 lamp = MODEL_MATRIX[3].xyz, way = MODEL_MATRIX[2].xyz, at = lamp + way * along;
	vec3 side = normalize(cross(way, CAMERA_POSITION_WORLD - at) + vec3(0.0001));
	at += side * across * mix(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), along);
	POSITION = PROJECTION_MATRIX * (VIEW_MATRIX * vec4(at, 1.0));
}

void fragment() {
	float middle = max(0.0, 1.0 - across * across), left = clamp(1.0 - along, 0.0, 1.0); // with smooth edges a point can lie a little outside
	ALBEDO = light.rgb * middle * middle * left * left * smoothstep(0.0, soft, along);
}
