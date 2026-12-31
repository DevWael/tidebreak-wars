// The way of puffs whose whole life is known when they are born: see Plumes.cs. Nobody moves them, so they cost no work.
// Where one is born stands in the place of its instance; its first axis is how it moves at first, its second one its size,
// how much it grows and how long it lives, its third one when it was born, how fast it rises and what it is made of.
// INSTANCE_CUSTOM: seed, when it ends (0: with its life; otherwise it begins again and again until then), how much it brakes, how low it may sink.
uniform float plume_clock;
uniform vec3 plume_wind;

void vertex() {
	vec3 way = MODEL_MATRIX[0].xyz, size_of = MODEL_MATRIX[1].xyz, middle = MODEL_MATRIX[3].xyz;
	float seed = INSTANCE_CUSTOM.x, life = max(size_of.z, 0.01), age = plume_clock - MODEL_MATRIX[2].x, brake = max(INSTANCE_CUSTOM.z, 0.05);
	float left = 1.0;
	if (INSTANCE_CUSTOM.y > 0.0) {
		// A fire that burns: the same puff again and again, each time a little elsewhere, and smaller towards the end.
		left = clamp((INSTANCE_CUSTOM.y - age) / (0.45 * INSTANCE_CUSTOM.y), 0.0, 1.0);
		float times = floor(age / life);
		age = age < 0.0 || age > INSTANCE_CUSTOM.y ? -1.0 : mod(age, life);
		seed = fract(seed + times * 0.618);
		middle.xz += (vec2(fract(seed * 7.13), fract(seed * 3.71)) - 0.5) * size_of.x * (MODEL_MATRIX[2].z > 1.5 ? 0.5 : 1.6); // smoke stays one column
	}
	puff = vec4(MODEL_MATRIX[2].z, age / life, seed, seed * 6.28 + age * (seed - 0.5) * 0.7);
	paint = COLOR;
	paint.a *= mix(0.25, 1.0, left);
	float slow = (1.0 - exp(-brake * age)) / brake, size = (size_of.x + size_of.y * slow) * mix(0.45, 1.0, left);
	middle += way * slow + vec3(plume_wind.x, 0.0, plume_wind.z) * age * (puff.x > 0.5 && puff.x < 1.5 ? 0.35 : 1.0) + vec3(0.0, MODEL_MATRIX[2].y * age, 0.0);
	bool drops = puff.x > 2.5 && puff.x < 3.5, blast = puff.x > 7.5 && puff.x < 8.5, flame = puff.x > 8.5;
	if (drops) middle.y -= 5.5 * age * age; // drops fall
	if (flame) {
		// It stands on its foot and moves with nothing. At its end it gets small.
		middle = MODEL_MATRIX[3].xyz + way * age;
		size = size_of.x * smoothstep(0.0, 0.5, age) * mix(0.30, 1.0, smoothstep(life, life * 0.55, age)) * (1.0 + 0.10 * sin(age * 2.1 + seed * 30.0));
		puff.w = plume_clock * 22.0 + seed * 640.0;
	} else middle.y = max(middle.y, INSTANCE_CUSTOM.w + size * 0.30);
	lit_by = vec3(0.0);
	light_way = vec2(0.0);
	sky_way = vec3(0.0, 1.0, middle.y);
	if (night.x + night.y > 0.0 && puff.x > 1.5) {
		paint.rgb = dusked(paint.rgb);
		lit_by = min(lamps(middle.xz), vec3(1.2)) * vec3(0.075, 0.066, 0.056);
	}
	float sees = fog_on < 0.5 ? 1.0 : textureLod(fog_map, middle.xz / fog_size, 0.0).g;
	if (age < 0.0 || age > life || sees < 0.05) POSITION = vec4(0.0, 0.0, -2.0, 1.0);
	else {
		paint.a *= smoothstep(0.05, 0.6, sees);
		vec3 at = (VIEW_MATRIX * vec4(middle, 1.0)).xyz;
		bool fire = puff.x > 0.5 && puff.x < 1.5;
		float turn = fire ? 0.5 * sin(puff.w * 3.0) : puff.w, s = sin(turn), c = cos(turn);
		vec2 stretch = vec2(1.0);
		if (puff.x > 1.5 && puff.x < 2.5 && dusty(paint.rgb) < 0.5) { stretch = vec2(1.0, 1.0 + 0.35 * smoothstep(0.0, 0.3, puff.y)); s = 0.5 * sin(seed * 91.0) - 0.2; c = sqrt(1.0 - s * s); } // it stands
		if (blast) { s = 0.35 * sin(seed * 91.0); c = sqrt(1.0 - s * s); }
		if (flame) { s = -0.10 - 0.08 * sin(plume_clock * 1.7 + seed * 40.0); c = sqrt(1.0 - s * s); }
		if (drops) {
			// Water in the air is drawn out along its way: jets and sheets, not balls.
			vec2 flies = (VIEW_MATRIX * vec4(way * exp(-brake * age) - vec3(0.0, 11.0 * age, 0.0), 0.0)).xy;
			float fast = length(flies);
			stretch = vec2(1.0 - 0.25 * smoothstep(2.0, 12.0, fast), 1.0 + min(fast * 0.09, 1.5));
			if (fast > 0.5) { s = -flies.x / fast; c = flies.y / fast; }
		}
		vec2 corner = (VERTEX.xy + vec2(0.0, flame ? 0.86 : blast ? 0.30 : 0.0)) * stretch;
		at.xy += vec2(c * corner.x - s * corner.y, s * corner.x + c * corner.y) * size * (puff.x > 1.5 && puff.x < 2.5 ? mix(vec2(1.0), vec2(1.45, 0.85), dusty(paint.rgb)) : vec2(1.0)); // dust lies wide and flat
		// Nearer to the eye by its own size, at the same point of the screen, or the ground would cut it in half.
		at *= 1.0 - min(size * 1.05, 0.6 * length(at)) / length(at);
		vec2 sun = (VIEW_MATRIX * vec4(0.45, 0.74, 0.50, 0.0)).xy;
		light_way = vec2(c * sun.x + s * sun.y, c * sun.y - s * sun.x);
		sky_way.xy = vec2(s, c);
		// The four corners share it by themselves, so the colour alone carries it to every point.
		if (puff.x > 1.5 && puff.x < 2.5) paint.a *= clear_of(CAMERA_POSITION_WORLD, MODEL_MATRIX[3].xyz, middle, MODEL_MATRIX[3].y - 2.0);
		POSITION = PROJECTION_MATRIX * vec4(at, 1.0);
	}
}
