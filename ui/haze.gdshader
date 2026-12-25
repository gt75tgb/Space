shader_type canvas_item;
render_mode unshaded, blend_add;

// Wide, faint clouds far behind a fight. Much bigger and darker than a nebula that one
// can hide in.
uniform vec3 tint = vec3(0.1, 0.4, 0.34);
uniform vec3 other = vec3(0.12, 0.2, 0.42);
uniform float seed = 0.0;

// How bright the clouds are, what is left of them where there are none, and how far they
// drift. That is a circle of half an hour, because TIME starts again after a full one.
uniform float strength = 0.085;
uniform float rest = 0.0;
uniform float drift = 0.0;

// Where the middle of the picture is, and how big it is
uniform vec2 center = vec2(0.0);
uniform vec2 size = vec2(6000.0);

float hash(vec2 p) {
	p = fract(p * vec2(0.1031, 0.1030) + seed);
	p += dot(p, p.yx + 33.33);
	return fract((p.x + p.y) * p.x);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), u.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

float cloud(vec2 p) {
	float sum = 0.0;
	float part = 0.5;

	for (int i = 0; i < 4; i++) {
		sum += noise(p) * part;
		p = p * 2.03 + vec2(17.3, 9.1);
		part *= 0.5;
	}

	return sum;
}

void fragment() {
	vec2 p = (center + (UV - 0.5) * size) / 1500.0 + drift * vec2(cos(TIME * TAU / 1800.0), sin(TIME * TAU / 1800.0));
	float bend = cloud(p * 0.7 + 4.0);
	float thick = smoothstep(0.42, 0.85, cloud(p + bend * 1.6));
	float hue = smoothstep(0.3, 0.7, cloud(p * 0.5 + 11.0));

	// With a little grain, or the dark parts have steps
	COLOR = vec4(mix(tint, other, hue) * (rest + thick * strength) * (0.9 + 0.2 * hash(FRAGCOORD.xy)), 1.0);
}
