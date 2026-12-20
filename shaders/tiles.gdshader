// Пол и стены: цвет из MultiMesh, а стены между камерой и героем
// растворяются точечным узором, чтобы героя всегда было видно.
shader_type spatial;

uniform vec3 player_pos = vec3(0.0, -1000.0, 0.0);
uniform float cut_enabled = 0.0;
uniform float radius = 2.6;

varying vec3 world_pos;

const float BAYER[16] = float[16](0.0, 8.0, 2.0, 10.0, 12.0, 4.0, 14.0, 6.0, 3.0, 11.0, 1.0, 9.0, 15.0, 7.0, 13.0, 5.0);

vec3 srgb_to_linear(vec3 c) {
	return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
}

void vertex() {
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	if (cut_enabled > 0.5 && world_pos.y > 0.3) {
		vec3 cam = INV_VIEW_MATRIX[3].xyz;
		vec3 to_p = player_pos - cam;
		float pdist = length(to_p);
		vec3 d = to_p / pdist;
		vec3 v = world_pos - cam;
		float t = dot(v, d);
		float perp = length(v - d * t);
		if (t < pdist - 0.5 && perp < radius) {
			float k = smoothstep(radius, radius * 0.55, perp);
			ivec2 cell = ivec2(mod(floor(FRAGCOORD.xy), 4.0));
			float bayer = (BAYER[cell.y * 4 + cell.x] + 0.5) / 16.0;
			if (bayer < k * 0.92) {
				discard;
			}
		}
	}
	vec3 c = COLOR.rgb;
	if (!OUTPUT_IS_SRGB) {
		c = srgb_to_linear(c);
	}
	ALBEDO = c;
	ROUGHNESS = 0.9;
}
