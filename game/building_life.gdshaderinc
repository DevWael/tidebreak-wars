// What moves on a building while it works or waits: a pump, a drill, the turrets on a wall, a dragon that breathes. Each has a few lines here, and BuildingLife.cs says which
// building has which. Two numbers rule all of it: how far its clock has gone (it stands still without power), and how far a great weapon is loaded. See docs/bases-work.md.
uniform int lives; // 0 nothing, or a number of BuildingLife.Lives
uniform vec3 sun_way = vec3(0.4, 0.8, 0.45); // to the sun, in the world

vec2 swung(vec2 v, float angle) {
	float s = sin(angle), c = cos(angle);
	return vec2(c * v.x + s * v.y, c * v.y - s * v.x);
}

// Turns a part around an upright axle.
void around_axle(vec2 axle_, float angle, inout vec3 at, inout vec3 normal, inout vec3 tangent, inout vec3 binormal) {
	at.xz = swung(at.xz - axle_, angle) + axle_;
	normal.xz = swung(normal.xz, angle); tangent.xz = swung(tangent.xz, angle); binormal.xz = swung(binormal.xz, angle);
}

// at: the place on the model. part: of UV2. clock: 0 to TAU, and it begins again, so only whole rounds of it do not jump. load: 0 to 1. stands: turns the world into the model.
void live(mat3 stands, float part, float clock, float load, inout vec3 at, inout vec3 normal, inout vec3 tangent, inout vec3 binormal) {
	vec3 a = at;
	float far = length(a.xz);
	if (lives == 1) { // Brine Extractor: two collars go against each other on the pipe below the tank. The piston above it is in BuildingWork.cs
		if (part == 0.0 && far > 0.52 && far < 1.1 && a.y > 2.25 && a.y < 7.5) at.y += a.y > 6.0 ? -0.55 + 0.75 * sin(clock * 2.0) : a.y < 4.0 ? -0.1 - 0.45 * sin(clock * 2.0) : 0.0;
	} else if (lives == 2) { // Extractor Bunker: the drill is screwed up, and falls
		float s = clock / TAU;
		if (part == 3.0) at.y += 0.75 * (smoothstep(0.0, 0.84, s) - smoothstep(0.88, 0.95, s)) - 0.12;
	} else if (lives == 3) { // Command Bastion: two turrets look over the land, each for itself
		float side = sign(a.x);
		vec2 off = vec2(abs(a.x), a.z) - 8.14;
		float out_ = (off.x + off.y) * 0.7071, beside = abs(off.x - off.y) * 0.7071, d = length(off);
		if (part == 0.0 && a.z > 0.0 && (d < 2.25 && a.y > 8.55 && a.y < 11.0 || a.y > 9.1 && a.y < 10.2 && out_ > 0.4 && out_ < 4.6 && beside < 1.25 && !(abs(a.y - 9.7) < 0.03 && d > 2.5 && d < 3.0)))
			around_axle(vec2(8.14 * side, 8.14), 0.55 * sin(clock + side) + 0.20 * side * sin(clock * 2.0), at, normal, tangent, binormal);
	} else if (lives == 4) { // Airship Mast: the great lamp looks for its ship, and the cable to the winch goes with it
		if (part == 0.0 && (a.y > 28.35 || a.z > 6.3 && a.y > 27.5 || abs(a.x) < 0.1 && a.z > 5.5 && a.z < 6.2))
			around_axle(vec2(0.0), 0.42 * sin(clock) * smoothstep(2.6, 28.2, a.y), at, normal, tangent, binormal);
	} else if (lives == 5) { // Sunflower Array: closed while it is empty, open when it is full, and it leans to the sun
		if (part == 3.0) {
			float r = far - 3.6;
			if (r > 0.0) {
				float shut = 0.80 * pow(1.0 - load, 1.3) - 0.10 * load + (0.035 + 0.045 * load) * sin(clock * 3.0 + 2.0 * sin(atan(a.x, a.z) * 2.0));
				vec2 q = swung(vec2(r, a.y - 14.4), -shut);
				vec2 outward = a.xz / far;
				at = vec3(outward * (3.6 + q.x), 14.4 + q.y).xzy;
				vec2 n = swung(vec2(dot(normal.xz, outward), normal.y), -shut);
				normal = vec3(normal.xz + outward * (n.x - dot(normal.xz, outward)), n.y).xzy;
			}
			vec3 sun = stands * sun_way;
			float turn = atan(sun.x, sun.z) + 0.35 * sin(clock);
			mat2 to = mat2(vec2(cos(turn), sin(turn)), vec2(-sin(turn), cos(turn)));
			at.xz = to * at.xz; normal.xz = to * normal.xz;
			at.yz = swung(at.yz - vec2(13.2, 0.0), -0.20 - 0.03 * sin(clock * 2.0)) + vec2(13.2, 0.0);
			normal.yz = swung(normal.yz, -0.20);
			at.xz = transpose(to) * at.xz; normal.xz = transpose(to) * normal.xz;
		}
	} else if (lives == 6) { // Dragon Battery: a breath runs through its coil. Its head sways, rises the more it is loaded, and opens its mouth
		if (a.y > 0.7 && a.y < 5.8 && far > 3.6 && far < 9.8) {
			vec3 heart = vec3(a.xz / far * 6.4, 2.2).xzy;
			at += (a - heart) * smoothstep(0.8, 1.9, a.y) * (0.030 + 0.030 * load) * sin(clock * 2.0 - atan(a.x, a.z));
		}
		if (part == 0.0) {
			float head = a.y > 5.5 ? 1.0 : smoothstep(3.8, 5.5, a.y) * smoothstep(5.3, 4.4, far);
			if (head > 0.0) {
				if (a.y < 7.0 && a.y > 5.5 && a.z > -1.45 && abs(a.x) < 1.61) at.yz = swung(at.yz - vec2(6.9, -1.4), 0.05 + (0.10 + 0.16 * load) * (0.5 + 0.5 * sin(clock * 2.0))) + vec2(6.9, -1.4);
				at.yz = swung(at.yz - vec2(4.5, -3.2), head * (0.05 * sin(clock * 2.0 + 0.6) - 0.10 * load)) + vec2(4.5, -3.2);
				at.y += head * 0.5 * load;
				around_axle(vec2(0.0, -3.2), head * (0.17 * sin(clock) + 0.05 * sin(clock * 3.0)), at, normal, tangent, binormal);
			}
		}
	} else if (lives == 7) { // High Dam Sluice: the wheels of the gate
		float side = sign(a.x);
		vec2 off = vec2(abs(a.x) - 6.1, a.y - 14.9);
		if (part == 0.0 && a.z > 0.0 && a.z < 0.9 && length(off) < 1.75) {
			at.xy = swung(a.xy - vec2(6.1 * side, 14.9), clock * side) + vec2(6.1 * side, 14.9);
			normal.xy = swung(normal.xy, clock * side);
		}
	} else if (lives == 8) { // Ash Mast: eight bowls around its mouth. A flame stands up in the next one with each eighth that is loaded
		if (part == 0.0 && a.y > 15.5 && far > 7.0) {
			float bowl = mod(floor(atan(a.x, a.z) / TAU * 8.0), 8.0), high = a.y - 15.3;
			float turn = 2.0 * min(bowl, 7.0 - bowl) + step(3.5, bowl), lit = smoothstep(turn / 8.0, (turn + 0.8) / 8.0, load); // first the two in front, then to the back on both sides
			vec2 middle = 7.58 * vec2(sin((bowl + 0.5) * TAU / 8.0), cos((bowl + 0.5) * TAU / 8.0));
			at.y = 15.3 + 1.35 * high * lit * (1.0 + 0.16 * sin(TIME * 6.3 + bowl * 2.1 + high));
			at.xz = middle + (a.xz - middle) * lit * 1.45 + 0.11 * high * lit * vec2(sin(TIME * 4.7 - high * 1.6 + bowl), cos(TIME * 3.9 - high * 1.4 + bowl * 1.7));
		}
	} else if (lives == 9) { // Tsar Bomb: the propellers of the bomber, one pair after the other when it is nearly loaded
		float inner = step(a.z, 4.5); // 0 the pair near the hull
		vec2 off = vec2(abs(a.x) - mix(4.7, 8.9, inner), a.y - 4.17);
		if (part == 1.0 && load > 0.70 + 0.12 * inner && length(off) < 1.9 && (a.z > 5.72 && a.z < 7.0 || a.z > 2.36 && a.z < 3.6))
			at.xy = swung(off * vec2(sign(a.x), 1.0), clock * (load > 0.95 ? 3.0 : 1.0)) + vec2(mix(4.7, 8.9, inner) * sign(a.x), 4.17);
	} else if (lives == 11) { // Thunder Gun: the lightning between its rails winds the more, the more it holds
		if (part == 2.0 && abs(a.x) < 0.95 && a.z > 1.07 && a.y > 6.4 && a.z < 12.5) {
			float free = smoothstep(1.0, 3.0, a.z) * (0.25 + 0.75 * load);
			at.x += 0.30 * free * sin(a.z * 1.7 - clock * 8.0);
			at.y += 0.24 * free * cos(a.z * 1.3 - clock * 6.0);
		}
	} else if (lives == 16) { // Oil Rig: the block goes up and down in its tower
		vec2 off = abs(a.xz - vec2(-0.85, -0.75));
		if (part == 0.0 && a.y > 10.1 && a.y < 11.9 && max(off.x, off.y) < 1.52 && !(a.y > 11.22 && a.y < 11.45)) at.y -= 1.9 - 1.9 * cos(clock);
		// The flame at the end of its arm licks and leans. What is higher moves more.
		vec2 burner = a.xz - vec2(4.05, -2.6);
		if (part == 0.0 && a.y > 14.62 && length(burner) < 1.7) {
			float high = a.y - 14.5, own = atan(burner.x, burner.y);
			at.xz += high * (0.10 * vec2(sin(TIME * 5.3 - high * 1.3), cos(TIME * 4.1 - high * 1.1)) + 0.05 * vec2(sin(TIME * 9.7 + own * 2.0 - high), sin(TIME * 8.3 + own * 3.0)) + vec2(0.06, 0.03));
			at.y += high * (0.10 * sin(TIME * 6.9 + own * 2.0) + 0.07 * sin(TIME * 11.3 + own * 3.0 + high));
		}
	} else if (lives == 17) { // Airfield: the fuel truck goes to the next place and back, and the wind sock moves
		if (part == 0.0 && a.x > -9.3 && a.x < -3.9 && a.z > -5.3 && a.z < -3.4 && a.y > 0.51 && a.y < 3.0 && abs(a.y - 0.585) > 0.015) at.x += 4.2 * smoothstep(-0.55, 0.55, sin(clock)) - 6.3 * smoothstep(-0.2, -0.95, cos(clock));
		if (part == 0.0 && a.x > 17.3 && a.y > 3.4 && a.y < 4.4 && a.z < -5.6) at.xz = swung(a.xz - vec2(17.2, -6.4), 0.30 * sin(TIME * 0.9) + 0.10 * sin(TIME * 2.3)) + vec2(17.2, -6.4);
	} else if (lives == 20 || lives == 21) { // both oil refineries: the flame on its stack licks and leans. What is higher moves more
		vec3 burner = a - (lives == 20 ? vec3(2.75, 11.45, -6.0) : vec3(2.6, 11.6, -6.0));
		if (part == 0.0 && burner.y > 0.05 && length(burner.xz) < 0.95) {
			float high = burner.y, own = atan(burner.x, burner.z);
			at.xz += high * (0.12 * vec2(sin(TIME * 5.9 - high * 1.5), cos(TIME * 4.7 - high * 1.3)) + 0.05 * vec2(sin(TIME * 10.3 + own * 2.0 - high), sin(TIME * 8.9 + own * 3.0)) + vec2(0.06, 0.03));
			at.y += high * (0.12 * sin(TIME * 7.3 + own * 2.0) + 0.08 * sin(TIME * 11.9 + own * 3.0 + high));
		}
	}
}

// ---- What flows ----

// Veins of light that wander: water from above, or the crust of something that melts. 0 to 1.
float veins(vec2 p, float pace) {
	float t = TIME * pace;
	p += 0.55 * vec2(sin(p.y * 1.3 + t), sin(p.x * 1.1 - t * 0.8));
	p += 0.35 * vec2(sin(p.y * 2.9 - t * 1.3), sin(p.x * 2.7 + t * 1.1));
	return 1.0 - abs(sin(p.x * 1.5) * cos(p.y * 1.4 + 0.6 * sin(p.x)));
}

// A band of light that runs along something.
float band(float along) { float f = fract(along); return smoothstep(0.0, 0.25, f) * smoothstep(0.60, 0.25, f); }

// The legs of the Brine Extractor: plates with bolts, rust that runs down from their seams, a warning in yellow and black where trucks pass, and salt at the foot.
void tower(vec3 at, vec3 up, inout vec4 colour, inout vec4 detail) {
	float pale = smoothstep(0.30, 0.42, min(min(colour.r, colour.g), colour.b)), low = smoothstep(0.35, 0.10, abs(up.y));
	if (pale * low < 0.01 || at.y > 11.5) return;
	float along = at.x * 0.74 + at.z * 0.67 + 1.7 * abs(up.x), seam = (fract(at.y / 1.7 + 0.35) - 0.5) * 1.7, flange = smoothstep(0.24, 0.21, abs(seam)), line = smoothstep(0.045, 0.015, abs(seam));
	float bolt = smoothstep(0.075, 0.045, length(vec2((fract(along / 0.34) - 0.5) * 0.34, abs(seam) - 0.13)));
	float lane = floor(along * 7.0), luck = fract(sin(lane * 12.99 + floor(at.y / 1.7 + 0.35) * 78.2) * 43758.5), below = fract(0.5 - seam / 1.7 - 0.13);
	float runs = smoothstep(0.35, 0.95, luck) * smoothstep(luck, 0.0, below) * smoothstep(0.5, 0.2, abs(fract(along * 7.0) - 0.5));
	float warns = smoothstep(1.35, 1.45, at.y) * smoothstep(2.75, 2.65, at.y), stripe = step(0.5, fract((at.y + along) * 0.85));
	vec3 paint_ = mix(colour.rgb, colour.rgb * vec3(0.52, 0.56, 0.60), 0.75 * flange);
	paint_ = mix(paint_, stripe > 0.5 ? vec3(0.62, 0.33, 0.02) : vec3(0.020), warns * (1.0 - 0.8 * flange));
	paint_ = mix(paint_, vec3(0.20, 0.072, 0.022), 0.80 * runs);
	paint_ *= 1.0 - 0.80 * line - 0.35 * smoothstep(3.0, 0.6, at.y) * (0.5 + 0.5 * luck);
	paint_ = mix(paint_, vec3(0.085), 0.85 * bolt);
	colour.rgb = mix(colour.rgb, paint_, pale * low);
	detail.a = mix(detail.a, 0.85, pale * low * max(bolt, 0.5 * flange));
	detail.b = mix(detail.b, 0.42, pale * low * bolt);
}

// Changes what the picture of the model says at this point. Gives back 1 where something flows, on which no snow lies.
float flow(vec3 at, vec3 up, float load, inout vec4 colour) {
	if (lives == 5) { if (colour.b > colour.r) colour.a *= 0.55 + (0.5 + 1.1 * load) * band(at.y * 0.16 - TIME * (0.10 + 0.35 * load)); }
	else if (lives == 6) { // what is in its belly wanders along the coil and up to its throat, the brighter the more it holds
		float far = length(at.xz), warm = smoothstep(0.15, 1.0, load);
		float runs = far > 3.6 && far < 9.8 && at.y > 0.9 && at.y < 5.8 ? band(atan(at.x, at.z) / TAU - TIME * (0.06 + 0.06 * load)) : at.y > 5.5 && at.y < 8.2 && at.z > -1.5 && abs(at.x) < 1.55 ? 0.35 + 0.65 * band(0.4 - TIME * (0.06 + 0.06 * load)) : 0.0;
		float hot = warm * runs * (0.15 + 0.85 * smoothstep(0.06, 0.25, colour.r));
		colour.rgb = mix(colour.rgb, vec3(1.0, 0.27, 0.02), 0.70 * hot);
		colour.a = max(colour.a, 0.20 * hot);
	}
	else if (lives == 7) { // the water of the dam: white runs down through the falls, and lines of foam go out from their foot
		if (colour.b > 1.15 * colour.r && colour.a > 0.08 && at.y < 11.1 && at.z > -1.3) {
			if (at.y > 1.75) {
				float thread = 0.5 + 0.5 * sin(at.x * 7.0 + 2.0 * sin(at.x * 17.0)), runs = band(at.y * 0.22 + TIME * (0.70 + 0.30 * load) + 0.9 * thread);
				colour.rgb = mix(colour.rgb * (0.80 + 0.20 * thread), vec3(0.86, 0.97, 1.0), 0.70 * runs);
				colour.a += 0.10 * runs;
			} else {
				float swell = 0.5 + 0.5 * sin(at.z * 3.0 - TIME * (1.5 + load) + 1.3 * sin(at.x * 1.1 + TIME * 0.35)), foot = smoothstep(7.2, 4.0, at.z);
				colour.rgb = mix(colour.rgb, vec3(0.88, 0.97, 1.0), (0.18 + 0.42 * foot) * swell * swell);
			}
			return 1.0;
		}
	}
	else if (lives == 8) { // the fire climbs in the cracks of the rock and in the slots of the ribs, and what it has not reached yet is black
		float far = length(at.xz);
		if (colour.r > 2.0 * colour.b && colour.a > 0.03 && at.y < 18.0 && !(far > 7.0 && at.y > 14.9) && !(at.y < 3.3 && abs(at.x) < 1.2 && abs(at.z) > 7.4)) {
			if (at.y > 12.9 && far < 6.0 && up.y > 0.3) { // the mouth: a crust that tears open from its hottest places
				float closed = 1.15 * (1.0 - load), heat = smoothstep(closed - 0.10, closed + 0.28, 1.5 * colour.g + 0.35 * veins(at.xz * 0.55, 0.30));
				colour.rgb *= mix(vec3(0.62, 0.46, 0.42), vec3(1.0, 1.0 + 0.5 * load, 1.0), heat);
				colour.a *= mix(0.30, 0.8 + 0.7 * load, heat);
			} else {
				float front = 16.4 * load, edge = at.y + 0.35 * sin(at.x * 2.3 + at.z * 1.9), lit = smoothstep(front + 0.25, front - 0.45, edge), head = exp(-1.4 * abs(edge - front)) * step(0.01, load) * step(load, 0.99);
				colour.rgb = colour.rgb * mix(vec3(0.55, 0.42, 0.40), vec3(1.0), max(lit, head)) + head * vec3(0.10, 0.22, 0.05);
				colour.a *= (0.26 + lit * (1.0 + 0.30 * sin(at.y * 0.9 - TIME * (1.2 + 2.0 * load))) + 0.9 * head) / (0.45 + 0.55 * load);
			}
		}
	}
	else if (lives == 22) { // Fusion Plant: what burns in its glass rises in rings, with threads of light that wind around each other
		if (colour.b > 1.15 * colour.r && colour.a > 0.03) {
			float around = at.x * 1.1 + at.z * 1.3, rises = band(at.y * 0.16 - TIME * (0.22 + 0.10 * load)), thread = pow(veins(vec2(around, at.y * 0.9 - TIME * 1.6), 0.5), 5.0);
			colour.rgb = mix(colour.rgb * vec3(0.30, 0.52, 0.72), vec3(0.72, 0.98, 1.0), clamp(0.85 * rises + 0.55 * thread, 0.0, 1.0));
			colour.a *= 0.55 + 1.7 * rises + 0.9 * thread;
		}
	}
	else if (lives == 11) { if (colour.b > 1.3 * colour.r) colour.a *= 0.45 + (0.5 + 1.2 * load) * band(at.y * 0.35 - TIME * (0.12 + 0.6 * load) + at.x * 0.05); }
	else if (lives == 12) { if (colour.b > 1.15 * colour.r) colour.a *= 0.40 + (0.5 + 1.2 * load) * band(length(at.xz) * 0.14 + at.y * 0.08 + TIME * (0.10 + 0.5 * load)); }
	else if (lives == 13) {
		if (at.y > 2.4 && colour.r > 2.2 * colour.b && length(at.xz) < 2.6) {
			float runs = band(at.y * 0.16 - TIME * 0.13 + 0.05 * sin(at.x * 3.0 + at.z * 2.0)), vein = smoothstep(0.86, 1.0, veins(vec2(at.x + at.z, at.y) * 0.9, 0.25));
			runs *= runs; // a wave of light with dark salt before and behind it, so that one sees it climb from the height of play too
			colour.a = max(min(colour.a, 0.22), 0.02 + 0.80 * runs + 0.16 * vein * (0.3 + runs));
			colour.rgb = mix(colour.rgb * (0.30 + 0.80 * runs), vec3(1.0, 0.44, 0.15), 0.22 * vein + 0.50 * runs);
		}
	} else if (lives == 14 || lives == 15) {
		if (up.y > 0.6 && at.y < 1.0 && length(at.xz) < 10.6 && (lives == 14 ? colour.r > 2.0 * colour.b && colour.a > 0.02 : colour.b > 1.15 * colour.r)) {
			float v = veins(at.xz * (lives == 14 ? 0.62 : 0.42), lives == 14 ? 0.22 : 0.8);
			if (lives == 14) {
				// A crust that drifts, bright where it tears, and a deeper glow below it that comes and goes.
				float fine_ = veins(at.zx * 1.35 + 3.0, 0.30), torn = smoothstep(0.80, 1.0, v) + 0.55 * smoothstep(0.86, 1.0, fine_), deep = 0.5 + 0.5 * sin(at.x * 0.45 + TIME * 0.35) * sin(at.z * 0.5 - TIME * 0.27);
				colour = vec4(mix(mix(vec3(0.16, 0.022, 0.006), vec3(0.55, 0.10, 0.012), 0.75 * deep * v), vec3(1.0, 0.50, 0.08), min(torn, 1.0)), 0.07 + 0.20 * deep + 0.60 * min(torn, 1.0) * (0.7 + 0.3 * load));
			}
			else {
				float ring = sin(length(at.xz) * 2.6 - TIME * 1.5) * 0.5 + 0.5;
				colour = vec4(mix(mix(vec3(0.010, 0.11, 0.15), vec3(0.03, 0.30, 0.36), 0.5 * v + 0.5 * ring), vec3(0.55, 0.85, 0.88), 0.55 * smoothstep(0.90, 1.0, v)), max(0.05, 0.5 * colour.a));
			}
			return 1.0;
		}
	}
	else if (lives == 20 || lives == 21) { // yellow tongues run up through the flame
		vec3 burner = at - (lives == 20 ? vec3(2.75, 11.45, -6.0) : vec3(2.6, 11.6, -6.0));
		if (burner.y > 0.05 && length(burner.xz) < 0.95 && colour.a > 0.2) {
			float tongue = veins(vec2(at.x + at.z, at.y * 0.7 - TIME * 3.0) * 1.5, 1.5);
			colour.rgb = mix(vec3(0.90, 0.11, 0.005), vec3(1.0, 0.58, 0.10), clamp(0.15 + 0.9 * tongue - 0.25 * burner.y, 0.0, 1.0));
			colour.a = 0.24 + 0.26 * tongue * (1.0 - 0.18 * burner.y);
		}
	}
	else if (lives == 16) { // the flame of the Oil Rig: yellow tongues run up through it
		float high = at.y - 14.5;
		if (high > 0.1 && high < 5.4 && length(at.xz - vec2(4.05, -2.6)) < 1.7 && colour.a > 0.2) {
			float tongue = veins(vec2(at.x + at.z, at.y * 0.55 - TIME * 2.6) * 1.1, 1.3);
			colour.rgb = mix(vec3(0.90, 0.11, 0.005), vec3(1.0, 0.58, 0.10), clamp(0.15 + 0.9 * tongue - 0.16 * high, 0.0, 1.0));
			colour.a = 0.24 + 0.26 * tongue * (1.0 - 0.12 * high);
		}
	}
	return 0.0;
}
