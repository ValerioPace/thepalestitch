// World and character material of the engraving look (M2.1, D-23, D-42, ADR-025).
//
// It does not draw colours: it writes, in the opaque buffer, the light the
// LightSensor would measure on this surface, so that the screen pass
// (hatch_screen.gdshader) can turn the SUMMED light into strokes:
//   R = ambient floor + sum of the game lights (sensor curve, shadows from the engine)
//   G = the part of R that comes from flames (warm lights)
//   B = palette entry and character flag (HatchRules.EncodeCode)
// Only the lights EngravingLook passes in (the stealth_light group) count:
// any other light adds nothing (R1: no decorative light lights the dark).
shader_type spatial;
render_mode ambient_light_disabled, specular_disabled, fog_disabled;

const int MAX_LIGHTS = 8;

// Lamps (omni and spot) of the stealth_light group, set every frame by EngravingLook.
uniform int lamp_count = 0;
// xyz: world position; w: range.
uniform vec4 lamp_pos_range[MAX_LIGHTS];
// x: energy x LightSensor.LocalLightWeight; y: engine attenuation exponent;
// z: 1 for a spot; w: 1 for a flame (warm).
uniform vec4 lamp_params[MAX_LIGHTS];
// xyz: spot direction (world, -Z of the light); w: cosine of the spot angle.
uniform vec4 lamp_spot[MAX_LIGHTS];
// x: engine spot angle attenuation exponent.
uniform vec4 lamp_spot_extra[MAX_LIGHTS];
// Moon: energy x LightSensor.SkyLightWeight (0 when there is no moon).
uniform float sky_light = 0.0;
// LightSensor.AmbientFloor.
uniform float ambient_floor = 0.04;
// Character surfaces: sparser strokes and an outline in the screen pass (R3).
uniform bool is_character = false;

// Palette entry of this instance (HatchRules.PaletteSize entries).
instance uniform int palette_code = 0;
// Roof reveal (D-01): 0 solid, 1 gone; stitch-dot dissolve in between.
instance uniform float fade = 0.0;

varying vec3 world_pos;

void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    if (fade > 0.0) {
        // Stitch dots on a 25 cm world grid open up as the fade grows.
        vec2 cell = fract(world_pos.xz * 4.0 + world_pos.y * 2.0) - 0.5;
        if (length(cell) < fade * 0.75) {
            discard;
        }
    }
    float code = float(clamp(palette_code, 0, 15) + (is_character ? 16 : 0));
    ALBEDO = vec3(1.0, 1.0, 0.0);
    ROUGHNESS = 1.0;
    METALLIC = 0.0;
    SPECULAR = 0.0;
    EMISSION = vec3(ambient_floor, 0.0, (code + 0.5) / 32.0);
}

// Engine distance attenuation of an omni or spot light (Godot 4 clustered lights).
float engine_attenuation(float d, float range, float decay) {
    float nd = d / range;
    nd *= nd;
    nd *= nd;
    nd = max(1.0 - nd, 0.0);
    nd *= nd;
    return nd * pow(max(d, 0.0001), -decay);
}

void light() {
    float lit = 0.0;
    float warm = 0.0;
    if (LIGHT_IS_DIRECTIONAL) {
        // The moon: ATTENUATION is its shadow; the sensor's ray is all or nothing.
        lit = sky_light * step(0.5, ATTENUATION);
    } else {
        vec3 dir = normalize((INV_VIEW_MATRIX * vec4(LIGHT, 0.0)).xyz);
        for (int i = 0; i < MAX_LIGHTS; i++) {
            if (i >= lamp_count) {
                break;
            }
            vec3 to_lamp = lamp_pos_range[i].xyz - world_pos;
            float d = length(to_lamp);
            // The engine calls light() once per light: find which lamp this is by its direction.
            if (dot(to_lamp / max(d, 0.0001), dir) < 0.9995) {
                continue;
            }
            float range = lamp_pos_range[i].w;
            if (d >= range) {
                break;
            }
            float engine = engine_attenuation(d, range, lamp_params[i].y);
            if (lamp_params[i].z > 0.5) {
                // Spot: hard cone like the sensor; the engine's soft rim only to read the shadow.
                float cos_angle = dot(-to_lamp / max(d, 0.0001), lamp_spot[i].xyz);
                if (cos_angle < lamp_spot[i].w) {
                    break;
                }
                float cutoff = lamp_spot[i].w;
                float rim = max(0.0001, (1.0 - max(cos_angle, cutoff)) / max(1.0 - cutoff, 0.0001));
                engine *= 1.0 - pow(rim, lamp_spot_extra[i].x);
            }
            float visible = step(0.5, ATTENUATION / max(engine, 0.00001));
            float t = 1.0 - d / range;
            lit = lamp_params[i].x * t * t * visible;
            warm = lit * lamp_params[i].w;
            break;
        }
    }
    DIFFUSE_LIGHT += vec3(lit, warm, 0.0);
}
