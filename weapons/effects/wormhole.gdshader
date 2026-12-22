shader_type canvas_item;
render_mode unshaded;

// Bends what is behind it, with a black hole in the middle, a bright ring around
// that and arms that turn.
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear;
uniform float open = 0.0;
uniform float bends = 1.0;

const vec3 RING = vec3(1.5, 0.55, 2.7);
const vec3 HAZE = vec3(0.42, 0.12, 0.95);

void fragment() {
	vec2 p = (UV - 0.5) * 2.0;
	float r = length(p);
	float a = atan(p.y, p.x);
	float hole = 0.40 * open;

	// How strong everything is at this distance: nothing at the edge
	float near = smoothstep(1.0, 0.25, r) * open;

	float turned = a + near * near * 2.4;
	vec2 from = vec2(cos(turned), sin(turned)) * r * (1.0 + 0.35 * near);
	vec2 pixels = (from - p) * 0.5 / vec2(dFdx(UV.x), dFdy(UV.y));
	vec3 behind = texture(screen, SCREEN_UV + pixels * SCREEN_PIXEL_SIZE * bends).rgb;

	float arms = pow(0.5 + 0.5 * sin(a * 3.0 + 8.0 * log(max(r, 0.02)) + TIME * 4.5), 3.0);
	float thin = pow(0.5 + 0.5 * sin(a * 7.0 + 11.0 * log(max(r, 0.02)) + TIME * 7.0), 6.0);
	float outside = smoothstep(hole * 0.9, hole * 1.25, r);
	float ring = exp(-pow((r - hole) / (0.02 + 0.035 * open), 2.0)) * open;

	vec3 color = behind * smoothstep(hole * 0.8, hole, r);
	color += HAZE * near * outside * (0.15 + 0.75 * arms);
	color += RING * near * outside * thin * 0.35;
	color += RING * ring;

	COLOR = vec4(color, smoothstep(1.0, 0.82, r) * step(0.001, open));
}
