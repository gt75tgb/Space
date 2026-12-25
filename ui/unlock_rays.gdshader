shader_type canvas_item;
render_mode unshaded, blend_add;

// Soft rays around the middle, behind a new unlock. The color is that of the control.
uniform float open = 1.0;
uniform float turn = 0.0;
uniform float strength = 0.3;

void fragment() {
	vec2 p = (UV - 0.5) * 2.0;
	float angle = atan(p.y, p.x);

	// Two sets that turn against each other, so that it never looks like a wheel
	float wide = pow(0.5 + 0.5 * cos((angle + turn) * 7.0), 3.0);
	float thin = pow(0.5 + 0.5 * cos((angle - turn * 0.6) * 11.0), 5.0);
	float fade = pow(clamp(1.0 - length(p) / max(open, 0.01), 0.0, 1.0), 2.0);

	COLOR.a *= (wide + 0.6 * thin) * fade * strength;
}
