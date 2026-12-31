// The dark beyond a corner (M2.16, revision 4): a sheet over the view that
// blackens what lies farther than a mouth shows, by where each point is on the
// plan. Drawn after the solid things and before the transparent ones.
// Presentation: nothing of the game reads it.
shader_type spatial;
render_mode unshaded, depth_test_disabled, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

uniform sampler2D depth_texture : hint_depth_texture, filter_nearest;
uniform vec2 middle = vec2(0.0);
uniform vec2 reach = vec2(3.0);
uniform float fade = 1.0;
uniform float strength : hint_range(0.0, 1.0) = 0.0;

void vertex() {
    POSITION = vec4(VERTEX.xy, 1.0, 1.0);
}

void fragment() {
    vec4 seen = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, texture(depth_texture, SCREEN_UV).r, 1.0);
    vec3 at = (INV_VIEW_MATRIX * vec4(seen.xyz / seen.w, 1.0)).xyz;
    vec2 past = abs(at.xz - middle) - reach;
    ALBEDO = vec3(0.0);
    ALPHA = strength * smoothstep(0.0, 1.0, max(past.x, past.y) / fade);
}
