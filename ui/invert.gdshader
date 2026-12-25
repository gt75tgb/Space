shader_type canvas_item;

// A sign on a background of the opposite color: dark lines become light, and the other way
void fragment() {
	COLOR.rgb = vec3(1.0) - COLOR.rgb;
}
