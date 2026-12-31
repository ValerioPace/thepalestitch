// A sheet of water whose pale threads run one way (M2.16, revision 2): the
// only guide of the channel is where the water goes. World position and time
// only. Presentation: nothing of the game reads it.
shader_type spatial;
render_mode cull_back;

uniform vec3 water : source_color = vec3(0.15, 0.25, 0.28);
uniform vec3 foam : source_color = vec3(0.62, 0.74, 0.8);
uniform vec3 leaf_colour : source_color = vec3(0.55, 0.42, 0.2);
uniform vec3 scum : source_color = vec3(0.24, 0.3, 0.2);
uniform float speed = 0.9;
// Width of a lane of threads and metres from one thread to the next, along it.
uniform float lane = 0.13;
uniform float stride = 3.2;
uniform float brightness = 0.55;

// Way of the water on the plan (x, z), unit length; zero = still.
instance uniform vec2 flow = vec2(0.0, 0.0);

varying vec3 world_pos;

float hash(float n) {
    return fract(sin(n * 91.345) * 47453.545);
}

void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    float thread = 0.0;
    if (dot(flow, flow) > 0.0) {
        float along = dot(world_pos.xz, flow);
        float across = dot(world_pos.xz, vec2(-flow.y, flow.x)) + 0.05 * sin(along * 1.7 - TIME * 0.8);
        float row = floor(across / lane);
        float mine = hash(row);
        float t = fract((along - TIME * speed * (0.7 + 0.6 * mine)) / stride + mine * 7.0);
        float body = smoothstep(0.0, 0.05, t) * (1.0 - smoothstep(0.12 + 0.2 * mine, 0.4, t));
        float edge = 1.0 - smoothstep(0.12, 0.3, abs(fract(across / lane) - 0.5));
        thread = body * edge * step(0.35, hash(row + 17.0));
    }
    // Standing water (no flow): dull, with scum that does not move. Running water carries a leaf now and then.
    vec3 body_colour = water;
    if (dot(flow, flow) > 0.0) {
        vec2 stream = vec2(dot(world_pos.xz, flow) - TIME * speed * 0.8, dot(world_pos.xz, vec2(-flow.y, flow.x)));
        vec2 cell = floor(stream / vec2(1.9, 0.55));
        float leaf = step(0.72, hash(cell.x * 7.0 + cell.y * 31.0));
        vec2 at = fract(stream / vec2(1.9, 0.55)) - vec2(0.3 + 0.4 * hash(cell.x + 3.0), 0.5);
        body_colour = mix(water, leaf_colour, leaf * step(length(at * vec2(1.9, 0.9)), 0.075));
    } else {
        vec2 still = world_pos.xz * 1.6;
        float blot = 0.0;
        for (int i = 0; i < 9; i++) {
            vec2 cell = floor(still) + vec2(float(i % 3) - 1.0, float(i / 3) - 1.0);
            vec2 centre = cell + vec2(hash(cell.x * 13.0 + cell.y * 57.0), hash(cell.x * 29.0 + cell.y * 11.0));
            blot = max(blot, step(length(still - centre), 0.1 + 0.34 * hash(cell.x * 5.0 + cell.y * 17.0)));
        }
        body_colour = mix(water * 0.62, scum, blot * 0.75);
    }
    ALBEDO = mix(body_colour, foam, thread * brightness);
    EMISSION = foam * thread * brightness * 0.05;
    ROUGHNESS = 0.22;
    METALLIC = 0.1;
}
