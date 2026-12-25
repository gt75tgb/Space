shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

// The supermassive black hole in the second half of the last sector: a disk of gas seen from
// its edge, bent around the shadow by its gravity. All of that is in the picture, which comes
// from tools/make_black_hole.py. Nothing in it moves, because the user wants it that way.
uniform sampler2D picture : source_color, filter_linear_mipmap, repeat_disable;

// Below 1, so that nothing of it glows and ships in front of it can still be seen
uniform float brightness = 0.5;

float hash(vec2 p) {
	p = fract(p * vec2(0.1031, 0.1030));
	p += dot(p, p.yx + 33.33);
	return fract((p.x + p.y) * p.x);
}

void fragment() {
	// The picture is twice as wide as high, and its edge is empty
	vec4 hole = texture(picture, vec2(UV.x, (UV.y - 0.5) * 2.0 + 0.5));

	// With a little grain, or the dark parts have steps
	COLOR = vec4(hole.rgb * hole.a * brightness * (0.96 + 0.08 * hash(FRAGCOORD.xy)), hole.a);
}
