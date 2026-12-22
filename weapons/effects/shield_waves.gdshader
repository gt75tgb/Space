shader_type canvas_item;
render_mode unshaded;

// Waves that run over a shield from where it was hit. The bubble is flat, but they run
// over it as if it was a low dome that is seen from above, see ShieldWaves.
const int MOST = 8;

// Half of the width and height of the bubble
uniform vec2 radius = vec2(100.0);
uniform vec3 color = vec3(0.5, 1.2, 2.2);
uniform int count = 0;

// Where it was hit (1 is the edge), how far the wave has come and how strong it is
uniform vec4 waves[MOST];

// How wide each wave is, and how much there is of those that follow it, from 0 to 1.
// All distances are parts of the radius.
uniform vec2 shapes[MOST];

// On a whole ball, waves from the edge would look like straight lines
const float HEIGHT = 0.5;

varying vec2 place;

vec3 on_dome(vec2 p) {
	return vec3(p, HEIGHT * sqrt(max(1.0 - dot(p, p), 0.0)));
}

float crest(float from, float width) {
	float x = from / width;
	return exp(-x * x);
}

void vertex() {
	place = VERTEX / radius;
}

void fragment() {
	float r = length(place);
	vec3 here = on_dome(place);
	float light = 0.0;

	for (int i = 0; i < count; i++) {
		float away = distance(here, on_dome(waves[i].xy));
		float behind = waves[i].z - away;
		float width = shapes[i].x;

		// A strong one in front and two weaker ones that follow it after a big hit
		float wave = crest(behind, width) +
			shapes[i].y * (0.5 * crest(behind - 2.6 * width, width) +
			0.22 * crest(behind - 5.2 * width, width));

		// What it was hit with still glows for a moment
		wave += 0.8 * crest(away, width * 2.0) * waves[i].w;
		light += wave * waves[i].w;
	}

	// Brighter at the edge, where more of the shield is behind each other
	light *= 0.45 + 0.55 * r * r;
	COLOR = vec4(color, min(light, 0.85) * smoothstep(1.0, 0.96, r));
}
