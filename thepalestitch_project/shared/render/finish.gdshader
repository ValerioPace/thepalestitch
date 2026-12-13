// Light screen finish of the engraving look (M2.1, D-23, revision 3 point 6):
// paper grain, a weak vignette and a cold toning, as a canvas_item shader on a
// full-screen rect. Never strokes over the whole screen (rejected in D-23).
// The grain is a fixed pattern of the paper, not time noise: nothing random.
shader_type canvas_item;

uniform sampler2D screen_tex : hint_screen_texture, filter_linear;
uniform float grain = 0.035;
uniform float vignette = 0.22;
uniform vec3 toning : source_color = vec3(0.93, 0.95, 1.0);

float paper(vec2 p) {
    vec2 i = floor(p);
    return fract(sin(dot(i, vec2(12.9898, 78.233))) * 43758.5453);
}

void fragment() {
    vec3 colour = texture(screen_tex, SCREEN_UV).rgb;
    colour *= toning;
    float g = paper(FRAGCOORD.xy) - 0.5;
    colour += g * grain;
    vec2 c = SCREEN_UV - 0.5;
    colour *= 1.0 - vignette * smoothstep(0.25, 0.75, length(c));
    COLOR = vec4(max(colour, vec3(0.0)), 1.0);
}
