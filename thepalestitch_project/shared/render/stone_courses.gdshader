// Courses of dressed stone on a vertical face, from the world position alone
// (M2.16, revision 2): rows of a fixed height, staggered joints, every block a
// little lighter or darker than the next. Presentation only.
shader_type spatial;
render_mode cull_back, specular_disabled;

uniform vec3 stone : source_color = vec3(0.3, 0.29, 0.27);
uniform vec3 mortar : source_color = vec3(0.09, 0.09, 0.09);
uniform float row_height = 0.36;
uniform float block_length = 0.85;
uniform float joint = 0.03;
// How much darker the foot of the wall is: damp.
uniform float damp = 0.45;
uniform float foot = -4.0;

varying vec3 world_pos;
varying vec3 world_normal;

float hash(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    world_normal = normalize(mat3(MODEL_MATRIX) * NORMAL);
}

void fragment() {
    float height = world_pos.y - foot;
    float row = floor(height / row_height);
    float along = dot(world_pos.xz, normalize(vec2(-world_normal.z, world_normal.x))) / block_length + 0.5 * mod(row, 2.0) + 0.23 * hash(vec2(row, 3.0));
    float block = floor(along);
    vec2 at = vec2(fract(along) * block_length, fract(height / row_height) * row_height);
    float cut = min(min(at.x, block_length - at.x), min(at.y, row_height - at.y));
    float tone = 0.8 + 0.4 * hash(vec2(block, row));
    vec3 colour = mix(mortar, stone * tone, step(joint * 0.5, cut));
    ALBEDO = colour * mix(1.0 - damp, 1.0, smoothstep(0.0, 1.1, height));
    ROUGHNESS = 0.95;
}
