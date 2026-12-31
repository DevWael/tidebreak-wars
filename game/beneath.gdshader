shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_always, cull_back, shadows_disabled, fog_disabled;

// Who stands below a great aircraft shines through it: its form in the colour of its side, only where that aircraft covers it. UnitModels.Beneath.cs, docs/apart.md.
// It is drawn just before the eye, so that its own parts cover each other rightly, and each point of it looks whether something lies between it and the eye.
global uniform vec4 night;
uniform sampler2D colour_map : source_color, filter_linear_mipmap;
uniform sampler2D depth_texture : hint_depth_texture, filter_nearest, repeat_disable;
uniform sampler2D screen_texture : hint_screen_texture, filter_nearest, repeat_disable;
uniform vec3 ring;
uniform float turns; // 0: a soldier, who has no turret
varying flat vec3 team;
varying flat float shade; // 1: the bright edge around it, which is the same form a little larger
varying float away; // from the eye, in m

void vertex() {
	float part = UV2.x, spun = INSTANCE_CUSTOM.x - 8.0 * floor((INSTANCE_CUSTOM.x + 4.0) / 8.0), s = sin(spun), c = cos(spun);
	if (turns > 0.5 && (abs(part - 1.5) < 0.7 || part > 79.5 && part < 109.5 || part > 119.5)) {
		vec2 at = VERTEX.xz - ring.xz;
		VERTEX.xz = vec2(c * at.x + s * at.y, c * at.y - s * at.x) + ring.xz;
		NORMAL.xz = vec2(c * NORMAL.x + s * NORMAL.z, c * NORMAL.z - s * NORMAL.x);
	}
	shade = step(50.0, INSTANCE_CUSTOM.y);
	VERTEX.xz += normalize(VERTEX.xz + 0.0001) * mix(0.20, 0.50, turns) * shade; // outwards, not along its faces: they would come apart
	team = COLOR.rgb - 2.0 * floor(COLOR.rgb * 0.5 + 0.00001);
	vec4 at = MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
	away = -at.z;
	at.xyz *= mix(0.30, 0.32, shade); // the same point of the screen, before everything
	POSITION = PROJECTION_MATRIX * at;
}

void fragment() {
	vec4 before = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, textureLod(depth_texture, SCREEN_UV, 0.0).r, 1.0);
	if (-before.z / before.w > away - 5.0) discard;
	vec3 up = normalize((VIEW_MATRIX * vec4(0.35, 0.85, 0.40, 0.0)).xyz), own = texture(colour_map, UV).rgb;
	float lit = 0.45 + 0.75 * max(dot(normalize(NORMAL), up), 0.0), grey = dot(own, vec3(0.3, 0.6, 0.1));
	// Its form is dark and calm, and the edge around it nearly white: on an aircraft of its own side one would not see it otherwise.
	float edge = smoothstep(0.62, 0.30, abs(normalize(NORMAL).z));
	vec3 form = (team * 1.05 + 0.02 + 0.22 * edge) * lit * mix(0.62, 1.05, smoothstep(0.02, 0.35, grey)) * mix(1.0, 0.50, night.x);
	ALBEDO = mix(textureLod(screen_texture, SCREEN_UV, 0.0).rgb, form, 0.78);
	if (shade > 0.5) ALBEDO = mix(team / max(max(team.r, max(team.g, team.b)), 0.05), vec3(1.0), 0.72) * mix(1.0, 0.75, night.x);
}
