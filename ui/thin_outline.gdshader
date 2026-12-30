shader_type canvas_item;

// A thin line around a picture. Whoever draws it leaves room around the picture, because some
// go up to their own edge, see RampageOutline. The size is that of the normal picture, because those of other styles have more pixels.
uniform vec4 line_color : source_color = vec4(1.0);
uniform vec2 picture_size = vec2(32.0);
uniform float width = 1.0;

// From the modulate
varying float strength;

void vertex() {
	strength = COLOR.a;
}

float get_alpha(sampler2D picture, vec2 uv) {
	vec2 is_inside = step(vec2(0.0), uv) * step(uv, vec2(1.0));

	return texture(picture, uv).a * is_inside.x * is_inside.y;
}

void fragment() {
	float around = 0.0;

	for (int i = 0; i < 12; i++) {
		float angle = TAU * float(i) / 12.0;

		around = max(around, get_alpha(TEXTURE, UV + vec2(cos(angle), sin(angle)) * width / picture_size));
	}

	COLOR = vec4(line_color.rgb, line_color.a * around * (1.0 - get_alpha(TEXTURE, UV)) * strength);
}
