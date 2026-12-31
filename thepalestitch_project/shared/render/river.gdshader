// The river at night (M2.21): dark water that runs south (+z), short pale
// dashes of moon on the ripples, thicker where the moon falls. World position
// and time only: it looks the same from the four corners of the camera.
// Presentation: nothing of the game reads it.
shader_type spatial;
render_mode cull_back;

uniform vec3 deep : source_color = vec3(0.025, 0.04, 0.055);
uniform vec3 swell : source_color = vec3(0.055, 0.085, 0.11);
uniform vec3 moon : source_color = vec3(0.62, 0.74, 0.92);
uniform float speed = 0.4;
// The road of the moon on the water: a point of it (x, z), its way and half its width.
uniform vec2 road_at = vec2(-121.0, 45.0);
uniform vec2 road_way = vec2(-0.5, 0.866);
uniform float road_width = 4.0;

varying vec3 world_pos;

float hash(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float noise(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

// Dashes of light: rows across the current, each at its own pace, coming and going.
float dashes(vec2 p, float row_height, float stride, float pace) {
    float row = floor(p.x / row_height);
    float mine = hash(vec2(row, 5.0));
    float t = (p.y - TIME * speed * (0.6 + 0.8 * mine) * pace) / stride + mine * 13.0;
    float cell = floor(t);
    float alive = 0.5 + 0.5 * sin(TIME * (0.9 + mine) + 6.283 * hash(vec2(row, cell)));
    float length_ = 0.15 + 0.4 * hash(vec2(cell, row));
    float body = smoothstep(0.0, 0.08, fract(t)) * (1.0 - smoothstep(length_, length_ + 0.1, fract(t)));
    float edge = 1.0 - smoothstep(0.18, 0.42, abs(fract(p.x / row_height) - 0.5));
    return body * edge * alive * step(0.82, hash(vec2(cell * 3.1, row)));
}

void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    vec2 p = world_pos.xz;
    float body = noise(p * vec2(0.5, 0.22) + vec2(0.0, -TIME * speed * 0.25));
    vec2 bent = p + 0.12 * vec2(sin(p.y * 1.3 + TIME * 0.7), 0.0);
    float glint = max(dashes(bent, 0.16, 1.5, 1.0), 0.7 * dashes(bent + vec2(4.3, 9.7), 0.27, 2.6, 0.7));
    float off = abs(dot(p - road_at, vec2(-road_way.y, road_way.x)));
    float road = exp(-(off * off) / (road_width * road_width));
    float light = glint * (0.07 + 0.75 * road);
    ALBEDO = mix(mix(deep, swell, body), moon, light * 0.7);
    EMISSION = moon * light * 0.35 + swell * road * 0.22;
    ROUGHNESS = 0.4;
    SPECULAR = 0.12;
    METALLIC = 0.0;
}
