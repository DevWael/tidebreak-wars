// The old sea chart that lies over everything nobody has seen yet. Ground and sea both draw it, on one flat sheet in
// the air, so that no hill, cliff or shore shows through.
global uniform sampler2D chart_map : filter_linear_mipmap_anisotropic, repeat_disable; // distance to the ink, over the whole world

const vec4 CHART_PLACE = vec4(-320.0, -320.0, 1088.0, 1040.0); // corner and size of the drawing in m
const vec3 PAPER = vec3(0.285, 0.205, 0.120), INK = vec3(0.022, 0.011, 0.006);

// Where the look through a point of the ground meets the sheet.
vec2 on_sheet(vec3 place, vec3 eye) { return place.xz + (eye.xz - place.xz) * (1.0 - place.y) / (eye.y - place.y); }

float ink_line(float away, float wide, float point) { return smoothstep(0.5 * wide + 0.75 * point, 0.5 * wide - 0.25 * point, abs(away)) * min(1.0, wide / point + 0.35); }

// Straight lines out of a compass rose, as sailors used them. The main winds are stronger.
float rhumbs(vec2 from, float winds, float point) {
	float far = length(from), turn = atan(from.x, from.y) / TAU * winds, nearest = round(turn);
	float line = ink_line(far * sin((turn - nearest) / winds * TAU), 0.30, point);
	return line * smoothstep(18.0, 24.0, far) * (mod(nearest, winds / 8.0) < 0.5 ? 0.55 : 0.26);
}

// The colour of the chart at a place.
vec3 chart(vec2 at) {
	float point = max(length(fwidth(at)) * 0.7, 0.001);
	vec2 soft = texture(paper_map, at / 310.0).rg, close = texture(paper_map, at.yx / 47.0).rg;
	vec3 paper = PAPER * (0.80 + 0.34 * soft.r) * (0.93 + 0.14 * close.r) * (0.94 + 0.12 * close.g);
	// Damp has left brown rings.
	float ring = abs(texture(paper_map, at / 173.0 + 0.31).r - 0.55);
	paper *= mix(vec3(0.80, 0.70, 0.56), vec3(1.0), smoothstep(0.0, 0.035, ring) * 0.35 + 0.65);
	// It was folded many times.
	vec2 fold = abs(fract((at + vec2(0.0, 24.0)) / vec2(149.3, 133.3)) - 0.5) * vec2(149.3, 133.3);
	vec2 crease = smoothstep(vec2(2.6), vec2(0.0), fold), sharp = smoothstep(vec2(0.5 + point), vec2(0.0), fold);
	paper *= 1.0 - 0.10 * max(crease.x, crease.y) - 0.13 * max(sharp.x, sharp.y);

	float ink = max(rhumbs(at - vec2(250.0, 150.0), 32.0, point), max(rhumbs(at - vec2(-130.0, 340.0), 16.0, point), rhumbs(at - vec2(610.0, 40.0), 16.0, point)));
	// The border of the map: a ruled frame with a scale of black and white bars, like degrees.
	vec2 half_size = FOG_SIZE * 0.5, away = abs(at - half_size) - half_size;
	float edge = max(away.x, away.y);
	float along = away.x > away.y ? at.y : at.x;
	ink = max(ink, 0.8 * max(ink_line(edge - 2.0, 0.55, point), max(ink_line(edge - 5.0, 0.45, point), ink_line(edge - 8.0, 1.0, point))));
	if (edge > 2.0 && edge < 5.0) ink = max(ink, 0.7 * smoothstep(-point / 8.0, point / 8.0, abs(fract(along / 16.0) - 0.5) - 0.25));
	float drawn = texture(chart_map, (at - CHART_PLACE.xy) / CHART_PLACE.zw).r, blur = clamp(point * 2.0 / 12.0, 0.012, 0.35);
	ink = max(ink, 0.80 * smoothstep(0.5 - blur, 0.5 + blur, drawn));
	return mix(paper, INK, ink * (0.80 + 0.25 * close.g));
}

// How much of the chart covers a place that is known this much: ink runs over the paper in an uneven line.
float chart_cover(float found, vec2 at) {
	float uneven = texture(paper_map, at / 61.0).r * 0.62 + texture(paper_map, at / 17.0).r * 0.38 - 0.5;
	return 1.0 - smoothstep(0.42, 0.50, found + 0.55 * uneven * (1.0 - abs(2.0 * found - 1.0)));
}

// Land that comes out of the chart: first a dark line of wet ink, then a brown wash, then its own colours.
vec3 fresh_ink(vec3 colour, float found, vec2 at) {
	float uneven = texture(paper_map, at / 61.0).r * 0.62 + texture(paper_map, at / 17.0).r * 0.38 - 0.5;
	float drawn = found + 0.55 * uneven * (1.0 - abs(2.0 * found - 1.0));
	vec3 wash = PAPER * (0.35 + 1.1 * dot(colour, vec3(0.3, 0.55, 0.15)));
	colour = mix(wash, colour, smoothstep(0.58, 0.97, drawn));
	return mix(INK, colour, smoothstep(0.50, 0.60, drawn));
}
