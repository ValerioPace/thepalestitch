// Silhouette of the character through walls (M2.1 step 4, D-01, Design n. 3 §3):
// an overlay pass without depth test that draws only where the character is
// hidden by something nearer, as a dashed bone contour at 40 %. It shows
// WHERE he is, never how lit he is (R3): no light enters this shader.
shader_type spatial;
render_mode unshaded, depth_draw_never, depth_test_disabled, cull_back, fog_disabled, shadows_disabled, blend_mix;

uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;
uniform vec3 bone_color : source_color = vec3(0.851, 0.824, 0.753);
uniform float opacity = 0.4;
// Rim width: 0 the whole body, 1 nothing.
uniform float rim = 0.55;
// Dash period in pixels.
uniform float dash_px = 6.0;

// What hides him must be nearer than him by this much, metres: his own arm in
// front of his chest is no wall (M2.25).
uniform float own_depth = 0.6;

void fragment() {
    float scene = texture(depth_tex, SCREEN_UV).r;
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
    vec3 ndc = vec3(SCREEN_UV, scene) * 2.0 - 1.0;
#else
    vec3 ndc = vec3(SCREEN_UV * 2.0 - 1.0, scene);
#endif
    vec4 view = INV_PROJECTION_MATRIX * vec4(ndc, 1.0);
    bool hidden = VERTEX.z < view.z / view.w - own_depth;
    if (!hidden) {
        discard;
    }
    float edge = 1.0 - abs(dot(normalize(NORMAL), normalize(VIEW)));
    float dash = step(0.5, fract((FRAGCOORD.x + FRAGCOORD.y) / dash_px));
    float a = step(rim, edge) * dash * opacity;
    if (a <= 0.0) {
        discard;
    }
    ALBEDO = bone_color;
    ALPHA = a;
}
