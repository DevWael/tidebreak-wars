// The marks that shots leave on a building: HitMarks.cs. For each building a row with eight of them, two points each:
// where it is on the model and how large; what it is, how hot it still is, which way it lies and a number of its own.
uniform sampler2D hit_marks : filter_nearest, repeat_disable;

// Changes the paint at a place of the model. Returns what glows there.
vec3 marked(inout vec3 painted, int row, vec3 at, vec3 looks) {
	vec3 glow = vec3(0.0);
	vec3 bent = at * 0.17;
	float coarse = texture(paper_map, bent.xz * 0.5 + bent.y * vec2(0.35, 0.2)).r, fine = texture(paper_map, bent.zx * 1.3 + bent.y * vec2(0.9, 1.1)).r; // from afar it is even, or it would glitter
	float ember = texture(paper_map, bent.xz * 5.0 + bent.y * vec2(3.1, 4.3)).g; // once for all eight
	for (int n = 0; n < 8; n++) {
		vec4 where = texelFetch(hit_marks, ivec2(n * 2, row), 0);
		if (where.w <= 0.0) break;
		vec3 off = at - where.xyz;
		float size = where.w;
		if (dot(off, off) > size * size * 6.0) continue;
		vec4 what = texelFetch(hit_marks, ivec2(n * 2 + 1, row), 0);
		float far = length(off) / size, ragged = far + (coarse - 0.5) * 0.9 + (fine - 0.5) * 0.35, hot = what.y;
		if (what.x < 2.5) {
			// A shell knocks a hole with a pale broken rim; a rocket a larger one, and its soot is blown upwards.
			float great = step(1.5, what.x), up = off.y > 0.0 ? mix(0.85, 0.5, great) : 1.25;
			float blown = length(off * vec3(1.0, up, 1.0)) / size + (coarse - 0.5) * 0.7;
			float rays = 0.5 + 0.5 * sin(atan(off.x + off.z, off.y + 0.6 * off.z) * 9.0 + what.w * 20.0 + coarse * 4.0);
			painted *= mix(1.0, 0.10, smoothstep(1.05 + 0.35 * rays, 0.35, blown));
			painted = mix(painted, vec3(0.42, 0.37, 0.31) * (0.5 + fine), 0.85 * smoothstep(0.50, 0.44, ragged) * smoothstep(0.24, 0.32, ragged));
			float hole = smoothstep(0.34, 0.27, ragged);
			painted = mix(painted, vec3(0.008), hole);
			glow += (vec3(1.7, 0.42, 0.05) * hole + vec3(1.2, 0.22, 0.02) * smoothstep(0.75, 0.35, ragged) * smoothstep(0.5, 0.62, fine)) * hot * 1.5;
		} else if (what.x < 3.5) {
			// Fire licks upwards and leaves a broad char with an edge that goes on glowing.
			float licks = length(off * vec3(1.0, off.y > 0.0 ? 0.45 : 1.3, 1.0)) / size + (coarse - 0.5) * 1.1;
			float burnt = smoothstep(1.0, 0.72, licks);
			painted = mix(painted, vec3(0.014, 0.011, 0.010) * (0.6 + fine), 0.96 * burnt);
			glow += vec3(1.9, 0.46, 0.05) * hot * (0.35 * smoothstep(0.06, 0.01, abs(licks - 0.90)) + 0.9 * burnt * smoothstep(0.62, 0.80, ember));
		} else if (what.x < 4.5) {
			// A beam draws a line: white hot, then a black groove with a brown edge.
			vec3 along = normalize(vec3(cos(what.z), 0.35 * sin(what.z * 3.0), sin(what.z)));
			vec3 beside = off - along * clamp(dot(off, along), -size * 1.8, size * 1.8);
			float line = length(beside) / size * 0.75 + (fine - 0.5) * 0.10;
			painted *= mix(1.0, 0.25, smoothstep(0.62, 0.15, line));
			painted = mix(painted, vec3(0.006), smoothstep(0.24, 0.15, line));
			glow += mix(vec3(1.8, 0.35, 0.03), vec3(3.0, 1.9, 1.0), hot * hot) * smoothstep(0.26, 0.05, line) * hot * 1.6;
		} else if (what.x < 5.5) {
			// Lightning runs over the wall and burns its branches into it.
			float turn = atan(off.x + 0.5 * off.y, off.z + 0.7 * off.y) + (coarse - 0.5) * 1.5 * far;
			float branch = abs(fract(turn * 1.115 + what.w) - 0.5) * 2.0 * far, twig = abs(fract(turn * 2.4 + what.w * 3.0 + 0.6 * far) - 0.5) * 2.0 * far * 0.6;
			float ends = smoothstep(1.7, 0.9, far), black = max(smoothstep(0.17, 0.09, branch), smoothstep(0.42, 0.25, far)) * ends;
			black = max(black, 0.7 * smoothstep(0.12, 0.05, twig) * step(0.4, far) * ends);
			painted = mix(painted * mix(1.0, 0.55, ends), vec3(0.010, 0.010, 0.016), black);
			glow += vec3(0.45, 0.95, 3.0) * black * hot * 1.4;
		} else if (what.x < 6.5) {
			// Cold lies white over it, blue at its edge, and thaws slowly.
			float ice = smoothstep(1.15, 0.75, ragged + 0.5 * (1.0 - hot) + 0.4 * (fine - 0.5)) * min(1.0, 0.35 + hot);
			painted = mix(painted, mix(vec3(0.12, 0.40, 0.80), vec3(0.62, 0.84, 1.0), smoothstep(1.0, 0.35, ragged)) * (0.45 + 0.8 * fine), (0.62 + 0.30 * smoothstep(0.45, 0.6, coarse)) * ice);
			glow += vec3(0.05, 0.12, 0.18) * ice * hot;
		} else {
			// Bullets: a handful of small holes.
			vec3 cell = floor(off / (size * 0.42)), in_it = off / (size * 0.42) - cell - 0.5;
			float there = fract(sin(dot(cell, vec3(12.9, 78.2, 37.7)) + what.w * 50.0) * 43758.5), dot_ = length(in_it) + 0.5 * step(0.55, there) + 0.35 * smoothstep(0.6, 1.0, far);
			painted *= mix(1.0, 0.35, smoothstep(0.55, 0.30, dot_));
			painted = mix(painted, vec3(0.01), smoothstep(0.26, 0.20, dot_));
			glow += vec3(1.4, 0.5, 0.1) * smoothstep(0.24, 0.12, dot_) * hot * 0.7;
		}
	}
	return glow;
}
