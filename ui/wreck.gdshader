shader_type canvas_item;

// One half of a ship that breaks apart, see DyingShip. Every picture on the ship is cut
// along the same jagged line, so it has to know where it is on the ship.
uniform vec2 across = vec2(1.0, 0.0);
uniform vec2 along = vec2(0.0, 1.0);
uniform vec2 middle = vec2(0.0);

// Which half: 1 is the rear one and -1 the front one
uniform float side = 1.0;
uniform float seed = 0.0;

// How much the edge glows, and how dark the rest is
uniform float heat = 0.0;
uniform float burnt = 0.0;
uniform vec3 tint = vec3(1.0);

varying vec2 place;

float triangle(float x) {
	return abs(fract(x) - 0.5) * 2.0;
}

float cut(float x) {
	return triangle(x * 0.021 + seed) * 30.0 + triangle(x * 0.077 + seed * 3.0) * 13.0 - 21.0;
}

void vertex() {
	place = across * VERTEX.x + along * VERTEX.y + middle;
}

void fragment() {
	float from = (place.y - cut(place.x)) * side;

	if (from < 0.0) {
		discard;
	}

	COLOR.rgb *= tint * mix(1.0, 0.25, burnt);
	COLOR.rgb += vec3(2.4, 0.75, 0.2) * heat * exp(-from * 0.11);
}
