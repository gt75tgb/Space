shader_type canvas_item;

// Only the line around a picture, not the picture itself.
uniform vec4 line_color : source_color = vec4(1.0);
uniform float width = 3.0;

void fragment() {
	float around = 0.0;

	for (int i = 0; i < 12; i++) {
		float angle = TAU * float(i) / 12.0;
		vec2 side = vec2(cos(angle), sin(angle)) * width * TEXTURE_PIXEL_SIZE;
		around = max(around, texture(TEXTURE, UV + side).a);
	}

	float inside = texture(TEXTURE, UV).a;
	COLOR = vec4(line_color.rgb, line_color.a * around * (1.0 - inside));
}
