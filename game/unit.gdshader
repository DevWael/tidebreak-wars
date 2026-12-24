shader_type spatial;

// One material for a whole kind of unit. UV2.x: 0 hull, 1 turret, 2 barrel, 3 fan or radar. UV2.y: 1 on team paint.
uniform sampler2D colour_map : source_color, filter_linear_mipmap_anisotropic; // A: glow
uniform sampler2D detail_map : filter_linear_mipmap_anisotropic;               // normal, normal, roughness, metal
uniform vec3 ring;
uniform vec3 axle;
uniform float recoil;
uniform float spin_forward; // 1: spins around the length of the unit, 0: around the mast

varying flat vec3 team;
varying flat float enemy;
varying flat float burnt;
varying float paint;

vec2 turned(vec2 v, float angle) {
	float s = sin(angle), c = cos(angle);
	return vec2(c * v.x + s * v.y, c * v.y - s * v.x);
}

void vertex() {
	float part = floor(UV2.x + 0.5);
	paint = UV2.y;
	team = COLOR.rgb;
	enemy = COLOR.a;
	burnt = INSTANCE_CUSTOM.a;
	if (part == 1.0 || part == 2.0) {
		if (part == 2.0) VERTEX.z -= recoil * INSTANCE_CUSTOM.y;
		VERTEX -= ring;
		VERTEX.xz = turned(VERTEX.xz, INSTANCE_CUSTOM.x);
		VERTEX += ring;
		NORMAL.xz = turned(NORMAL.xz, INSTANCE_CUSTOM.x);
		TANGENT.xz = turned(TANGENT.xz, INSTANCE_CUSTOM.x);
		BINORMAL.xz = turned(BINORMAL.xz, INSTANCE_CUSTOM.x);
	} else if (part == 3.0) {
		vec3 v = VERTEX - axle;
		if (spin_forward > 0.5) {
			v.xy = turned(v.xy, INSTANCE_CUSTOM.z);
			NORMAL.xy = turned(NORMAL.xy, INSTANCE_CUSTOM.z);
		} else {
			v.xz = turned(v.xz, INSTANCE_CUSTOM.z);
			NORMAL.xz = turned(NORMAL.xz, INSTANCE_CUSTOM.z);
		}
		VERTEX = v + axle;
	}
}

void fragment() {
	vec4 colour = texture(colour_map, UV);
	vec4 detail = texture(detail_map, UV);
	float bright = dot(colour.rgb, vec3(0.3, 0.6, 0.1));
	// Both sides use the same models. Blue keeps the white hull; red paints the whole hull, so nobody mixes them up.
	vec3 hull = mix(colour.rgb * vec3(0.93, 0.97, 1.04), mix(colour.rgb, vec3(bright), 0.6) * vec3(0.62, 0.17, 0.12), enemy);
	vec3 trim = mix(team, vec3(0.055, 0.05, 0.05), enemy * 0.92);
	vec3 painted = mix(hull, trim * (0.35 + 0.9 * bright), step(0.5, paint));
	painted = mix(painted, vec3(0.025, 0.022, 0.02) + 0.06 * colour.rgb, burnt);
	ALBEDO = painted;
	NORMAL_MAP = vec3(detail.rg, 1.0);
	ROUGHNESS = mix(clamp(detail.b, 0.25, 1.0), 0.95, burnt);
	METALLIC = detail.a * 0.8 * (1.0 - burnt);
	EMISSION = colour.rgb * colour.a * 2.2 * (1.0 - burnt);
}
