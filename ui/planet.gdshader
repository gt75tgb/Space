shader_type canvas_item;
render_mode unshaded;

// A planet far behind a fight, mostly in its own shadow. Kept dark, so that small enemies
// can still be seen in front of it.
uniform vec3 tint = vec3(0.35, 0.5, 0.65);
uniform float seed = 0.0;
uniform float angle = 0.8;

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
	// The picture reaches a bit further than the planet, for the air around it
	vec2 p = (UV - 0.5) * 2.24;
	float away = length(p);
	vec2 sun = vec2(cos(angle), sin(angle));
	float inside = smoothstep(1.0, 0.992, away);

	vec3 normal = vec3(p, sqrt(max(1.0 - away * away, 0.0)));
	float light = smoothstep(-0.12, 0.95, dot(normal, normalize(vec3(sun, 0.12))));

	// Bands that are bent by clouds
	vec2 turned = mat2(vec2(0.94, 0.34), vec2(-0.34, 0.94)) * p / (0.6 + 0.4 * normal.z);
	float bands = cloud(vec2(turned.x * 1.6, turned.y * 6.5 + cloud(turned * 2.2) * 2.4));
	vec3 ground = tint * mix(0.45, 1.15, bands);

	float air = exp(-max(away - 1.0, 0.0) * 34.0) * (1.0 - inside) * smoothstep(-0.25, 0.9, dot(p / max(away, 0.001), sun));
	float rim = pow(clamp(away, 0.0, 1.0), 9.0) * light * inside;
	vec3 color = ground * (light * 0.1 + 0.003) * inside + tint * (rim * 0.06 + air * 0.09);

	// A little grain, or the dark parts have steps
	color *= 0.94 + 0.12 * hash(FRAGCOORD.xy);

	COLOR = vec4(color, max(inside, air));
}
