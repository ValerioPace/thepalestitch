// Screen pass of the engraving look (M2.1, D-42, ADR-025): reads the light
// the materials wrote (hatch.gdshader) and turns the SUMMED light into
// colour and strokes, with the same thresholds as the guards' eyes
// (HatchRules, read from PerceptionRules by EngravingLook). Drawn on a
// full-screen quad before any other transparent object.
shader_type spatial;
render_mode unshaded, depth_draw_never, depth_test_disabled, cull_disabled, fog_disabled, shadows_disabled;

uniform sampler2D screen_tex : hint_screen_texture, filter_nearest;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;

// Thresholds of HatchRules (dense below dark_below, none at or above lit_at).
uniform float dark_below = 0.08;
uniform float lit_at = 0.3;
uniform float edge_blend = 0.02;

// Palette (linear colours in rgb; vec4 so every renderer packs the array the same way) and the fixed inks of the bible (Design n. 3 §2).
uniform vec4 palette[16];
uniform vec3 night_color : source_color = vec3(0.051, 0.059, 0.071);
uniform vec3 ink_color : source_color = vec3(0.051, 0.059, 0.071);
uniform vec3 moon_color : source_color = vec3(0.498, 0.557, 0.639);
uniform vec3 flame_color : source_color = vec3(0.878, 0.627, 0.314);
uniform vec3 bone_color : source_color = vec3(0.851, 0.824, 0.753);

// Tone of the paper: material brightness in the dark, in the light, and how much the light's colour tints it.
uniform float dark_gain = 0.6;
uniform float lit_gain = 1.6;
uniform float tint_gain = 3.2;

// Stroke spacing in metres on the world (stable when the camera moves) and width in pixels.
uniform float stroke_spacing = 0.18;
uniform float stroke_width_px = 1.0;
// Characters: strokes this many times sparser (R3).
uniform float character_sparsity = 2.0;
// Character outline opacity (constant: it never says how lit he is, R3).
uniform float outline_strength = 0.85;

// Engraved contours where the depth jumps (silhouettes of walls, steps, blocks): ink, never light.
uniform float contour_depth = 0.12;
uniform float contour_strength = 0.6;

// Zone fog (not volumetric): boxes in world space, never brighter than the night.
uniform int fog_count = 0;
uniform vec4 fog_min[4];
uniform vec4 fog_max[4];
uniform float fog_density = 0.35;
uniform vec3 fog_color : source_color = vec3(0.106, 0.122, 0.149);

// 1: flat bands for the A2 pixel check (white none, grey medium = 0.2 linear, black dense); 2: raw light.
uniform int debug_bands = 0;

void vertex() {
    POSITION = vec4(VERTEX.xy, 1.0, 1.0);
}

float raw_depth(vec2 uv) {
    return texture(depth_tex, uv).r;
}

bool is_sky(float depth) {
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
    return depth >= 0.99999;
#else
    return depth <= 0.00001;
#endif
}

vec3 world_at(vec2 uv, float depth, mat4 inv_projection, mat4 inv_view) {
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
    vec3 ndc = vec3(uv, depth) * 2.0 - 1.0;
#else
    vec3 ndc = vec3(uv * 2.0 - 1.0, depth);
#endif
    vec4 view = inv_projection * vec4(ndc, 1.0);
    view.xyz /= view.w;
    return (inv_view * vec4(view.xyz, 1.0)).xyz;
}

int code_at(vec2 uv) {
    return int(floor(texture(screen_tex, uv).b * 32.0));
}

// Anti-aliased line of constant pixel width, fading to a flat tone where the strokes get finer than pixels.
float strokes(float u, float width_px) {
    float d = abs(fract(u) - 0.5);
    float w = max(fwidth(u), 0.00001);
    float line = 1.0 - smoothstep(w * 0.5 * width_px, w * (0.5 * width_px + 1.0), d);
    float flat_tone = clamp(width_px * w, 0.0, 0.5);
    return mix(line, flat_tone, smoothstep(0.25, 0.5, w));
}

void fragment() {
    vec2 uv = SCREEN_UV;
    float depth = raw_depth(uv);
    vec4 s = texture(screen_tex, uv);
    if (is_sky(depth)) {
        ALBEDO = night_color;
    } else {
        float light = clamp(s.r, 0.0, 1.0);
        int code = int(floor(s.b * 32.0));
        bool character = code >= 16;
        int entry = clamp(code % 16, 0, 15);
        if (debug_bands == 1) {
            float level = light < dark_below ? 0.0 : (light < lit_at ? 0.2 : 1.0);
            ALBEDO = vec3(level);
        } else if (debug_bands == 2) {
            ALBEDO = vec3(light);
        } else if (debug_bands == 3) {
            ALBEDO = palette[entry].rgb;
        } else {
            vec3 world = world_at(uv, depth, INV_PROJECTION_MATRIX, INV_VIEW_MATRIX);
            float warm_share = clamp(s.g / max(s.r, 0.0001), 0.0, 1.0);
            vec3 tint = mix(moon_color, flame_color, warm_share);
            vec3 base = palette[entry].rgb;
            bool self_lit = entry >= 14;
            // Tone: night where the sensor says dark, the material in the light's colour where it says lit.
            vec3 lit_colour = base * mix(vec3(lit_gain), tint * tint_gain, 0.5);
            vec3 dark_colour = night_color + base * dark_gain;
            vec3 colour = mix(dark_colour, lit_colour, smoothstep(0.0, lit_at * 1.5, light));

            // Strokes stable on the world, projected on the camera plane.
            vec3 right = INV_VIEW_MATRIX[0].xyz;
            vec3 up = INV_VIEW_MATRIX[1].xyz;
            float spacing = stroke_spacing * (character ? character_sparsity : 1.0);
            vec2 p = vec2(dot(world, right), dot(world, up)) / spacing;
            float medium = 1.0 - smoothstep(lit_at - edge_blend, lit_at + edge_blend, light);
            float dense = 1.0 - smoothstep(dark_below - edge_blend, dark_below + edge_blend, light);
            if (character) {
                dense *= 0.5;
            }
            float ink = max(strokes(p.x + p.y, stroke_width_px) * medium,
                            strokes(p.x - p.y, stroke_width_px) * dense);
            colour = mix(colour, ink_color, ink * 0.85);

            // Contours: a jump in distance along the view towards the right or lower neighbour.
            vec2 px = 1.0 / VIEWPORT_SIZE;
            vec3 forward = -INV_VIEW_MATRIX[2].xyz;
            float jump = 0.0;
            for (int k = 0; k < 2; k++) {
                vec2 nuv = uv + (k == 0 ? vec2(px.x, 0.0) : vec2(0.0, px.y));
                float nd = raw_depth(nuv);
                if (is_sky(nd)) {
                    jump = 1.0;
                } else {
                    vec3 nw = world_at(nuv, nd, INV_PROJECTION_MATRIX, INV_VIEW_MATRIX);
                    jump = max(jump, abs(dot(nw - world, forward)));
                }
            }
            colour = mix(colour, ink_color, step(contour_depth, jump) * contour_strength);

            // Zone fog: amount grows towards the ground of the box.
            for (int i = 0; i < 4; i++) {
                if (i >= fog_count) {
                    break;
                }
                vec3 lo = fog_min[i].xyz;
                vec3 hi = fog_max[i].xyz;
                if (all(greaterThanEqual(world, lo)) && all(lessThanEqual(world, hi))) {
                    float h = 1.0 - clamp((world.y - lo.y) / max(hi.y - lo.y, 0.001), 0.0, 1.0);
                    colour = mix(colour, fog_color, fog_density * h);
                }
            }
            ALBEDO = self_lit ? base : colour;
        }

        // Character outline: one bone-coloured pixel outside the character mask, always the same (R3).
        if (!character && debug_bands == 0) {
            vec2 px = 1.0 / VIEWPORT_SIZE;
            bool near_character = code_at(uv + vec2(px.x, 0.0)) >= 16 || code_at(uv - vec2(px.x, 0.0)) >= 16
                || code_at(uv + vec2(0.0, px.y)) >= 16 || code_at(uv - vec2(0.0, px.y)) >= 16;
            if (near_character) {
                ALBEDO = mix(ALBEDO, bone_color, outline_strength);
            }
        }
    }
}
