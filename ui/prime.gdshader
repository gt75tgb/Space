shader_type canvas_item;

// Colors a picture, and keeps its light and dark parts. Works on the dark
// pictures as well as on pencil drawings.
uniform vec4 tint : source_color = vec4(1.0, 0.2, 0.32, 1.0);
uniform float strength = 0.75;

void fragment() {
	float light = dot(COLOR.rgb, vec3(0.299, 0.587, 0.114));

	// Never above 1, or it would glow
	vec3 colored = min(tint.rgb * (light * 1.5 + 0.12), vec3(1.0));
	COLOR.rgb = mix(COLOR.rgb, colored, strength);
}
