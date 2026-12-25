shader_type canvas_item;
render_mode unshaded, blend_add;

// A dying red sun far behind a fight. Never yellow, because that means a target.
uniform vec3 tint = vec3(0.85, 0.1, 0.065);
uniform float seed = 0.0;

// The sun itself, as a part of the picture. The rest is its glow.
const float RADIUS = 0.42;

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7)) + seed) * 43758.5453);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), u.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

float cloud(vec2 p) {
	return noise(p) * 0.55 + noise(p * 2.1) * 0.28 + noise(p * 4.3) * 0.17;
}

void fragment() {
	vec2 p = (UV - 0.5) * 2.0;
	float away = length(p) / RADIUS;
	float inside = smoothstep(1.0, 0.975, away);
	float boil = cloud(p * 9.0 + TIME * 0.03 + cloud(p * 6.0 - TIME * 0.02) * 2.0);
	float flames = cloud(p / max(length(p), 0.001) * 3.5 + vec2(TIME * 0.02, away * 0.35 - TIME * 0.05));

	// Darker toward its middle, so that ships in front of it stand out
	float face = mix(0.03, 0.15, pow(min(away, 1.0), 5.0)) * mix(0.55, 1.3, boil);
	float glow = exp(-max(away - 1.0, 0.0) * 3.6) * (1.0 - inside) * mix(0.05, 0.16, flames);

	// Nothing left at the edge of the picture
	glow *= smoothstep(1.0, 0.7, length(p));

	// With a little grain, or the dark parts have steps
	COLOR = vec4(tint * (face * inside + glow) * (0.92 + 0.16 * hash(FRAGCOORD.xy)), 1.0);
}
