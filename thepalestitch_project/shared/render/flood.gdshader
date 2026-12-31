// The flood of a channel (M2.16, revision 4): a body of water whose height is
// worked out at every point from the clock of the wave, so that the front runs
// down the way without steps, white where it breaks. The rule is CanalRules.Height.
// World position and the wave's clock only. Presentation: nothing of the game reads it.
shader_type spatial;
render_mode cull_back, depth_draw_always, specular_disabled;

uniform vec3 deep : source_color = vec3(0.07, 0.16, 0.22);
uniform vec3 foam : source_color = vec3(0.72, 0.82, 0.88);
uniform float opacity = 0.88;
uniform float brim = 0.3;
uniform float speed = 14.0;

// The wave: seconds since the rumble began, and how long rumble, surge and ebb last.
instance uniform float clock = 0.0;
instance uniform vec3 lasts = vec3(3.0, 3.0, 1.5);
// This stretch: its middle on the plan, the way of the water there, and how late the front is at the middle.
instance uniform vec2 middle = vec2(0.0);
instance uniform vec2 flow = vec2(1.0, 0.0);
instance uniform float late = 0.0;

varying vec3 at;
varying float up;

float here(vec2 plan) {
    return clock - late - dot(plan - middle, flow) / speed;
}

float hash(vec2 p) {
    return fract(sin(dot(p, vec2(41.3, 289.1))) * 43758.5453);
}

void vertex() {
    vec3 world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    float t = here(world.xz);
    float height = t < lasts.x ? brim * clamp(clock / lasts.x, 0.0, 1.0)
        : t < lasts.x + lasts.y ? 1.0 : max(0.0, 1.0 - (t - lasts.x - lasts.y) / lasts.z);
    // The model stands on the floor of its own node: heights are its local ones.
    vec3 foot = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
    vec3 local_up = (inverse(MODEL_MATRIX) * vec4(0.0, 1.0, 0.0, 0.0)).xyz;
    float above = world.y - foot.y;
    VERTEX -= local_up * above * (1.0 - height);
    at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    up = (mat3(MODEL_MATRIX) * NORMAL).y;
}

void fragment() {
    float t = here(at.xz) - lasts.x;
    // Ragged lanes of foam that run with the water, thick at the front and thinning behind it.
    vec2 across = vec2(-flow.y, flow.x);
    float side = dot(at.xz, across) / 0.09, lane = floor(side);
    float along = (dot(at.xz, flow) - TIME * (5.0 + 2.0 * hash(vec2(lane, 3.0)))) / 1.7 + hash(vec2(lane, 5.0));
    float grain = hash(vec2(lane, floor(along)));
    // Each thread is thin at its ends and across.
    float streak = smoothstep(0.5, 1.0, grain) * pow(sin(fract(along) * 3.14159), 1.5) * (1.0 - pow(abs(fract(side) * 2.0 - 1.0), 2.0));
    float front = smoothstep(-0.03, 0.02, t) * (1.0 - smoothstep(0.08, 0.32, t + 0.1 * hash(vec2(lane, 7.0))));
    float running = step(0.0, t) * (1.0 - smoothstep(lasts.y, lasts.y + lasts.z, t));
    float top = clamp(up, 0.0, 1.0);
    float white = max(front * mix(0.45, 1.0, top), streak * top * (0.75 * running + 0.2));
    ALBEDO = mix(deep, foam, white);
    EMISSION = foam * white * 0.12;
    ROUGHNESS = 0.9;
    ALPHA = clamp(opacity + 0.1 * white, 0.0, 1.0);
}
