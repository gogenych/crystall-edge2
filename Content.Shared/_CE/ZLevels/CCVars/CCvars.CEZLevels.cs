/*
 * This file is sublicensed under MIT License
 * https://github.com/space-wizards/space-station-14/blob/master/LICENSE.TXT
 */

using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

public sealed partial class CCVars
{
    public static readonly CVarDef<float>
        CEBaseFallingDamage = CVarDef.Create("zlevels.ce_base_falling_damage", 0.75f, CVar.SERVER | CVar.REPLICATED);

    public static readonly CVarDef<float>
        CEBaseFallingOtherDamage = CVarDef.Create("zlevels.ce_base_falling_other_damage", 0.4f, CVar.SERVER | CVar.REPLICATED);

    public static readonly CVarDef<float>
        CEBaseFallingStunTime = CVarDef.Create("zlevels.ce_base_falling_stun_time", 0.1f, CVar.SERVER | CVar.REPLICATED);

    public static readonly CVarDef<float>
        CEBaseFallingOtherStunTime = CVarDef.Create("zlevels.ce_base_falling_other_stun_time", 0.06f, CVar.SERVER | CVar.REPLICATED);

    public static readonly CVarDef<int> ZLevelsPhysicsTickRate =
        CVarDef.Create("zlevels.ce_physics.tick_rate", 60, CVar.ARCHIVE);

    public static readonly CVarDef<bool> ZLevelsPhysicsClientSimulation =
        CVarDef.Create("zlevels.ce_physics.client_simulation", true, CVar.ARCHIVE | CVar.CLIENT);

    /**
     * Physics
     */

    public static readonly CVarDef<float>
        CEZLevelsPhysicsGravityForce = CVarDef.Create("ce.zlevels.physics.gravity_force", 9.8f, CVar.SERVER | CVar.REPLICATED);

    public static readonly CVarDef<float>
        CEZLevelsPhysicsVelocityLimit = CVarDef.Create("ce.zlevels.physics.velocity_limit", 20f, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    /// The minimum speed required to trigger LandEvent events.
    /// </summary>
    public static readonly CVarDef<float>
        CEZLevelsPhysicsImpactVelocity = CVarDef.Create("ce.zlevels.physics.impact_velocity", 3f, CVar.SERVER | CVar.REPLICATED);

    /**
     * Rendering
     */

    public static readonly CVarDef<int>
        CEZLevelsRenderingMaxZLevelsBelowRendering = CVarDef.Create("ce.zlevels.rendering.max_zLevels_below_rendering", 1, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    /// Draws a lip under tile edges bordering an opening into the z-level below, giving floors visual thickness.
    /// </summary>
    public static readonly CVarDef<bool>
        CEZLevelsRenderingTileVolume = CVarDef.Create("ce.zlevels.rendering.tile_volume", true, CVar.ARCHIVE | CVar.CLIENTONLY);

    /**
     * Lighting
     */

    /// <summary>
    /// Lets the finished light of upper z-levels fall through floor openings onto the levels below.
    /// </summary>
    public static readonly CVarDef<bool>
        CEZLevelsLightEnabled = CVarDef.Create("ce.zlevels.light.enabled", true, CVar.ARCHIVE | CVar.CLIENTONLY);

    /// <summary>
    /// Multiplier for light that passes one floor opening; chained openings multiply it. 1 = the light lands below as bright as it is above.
    /// </summary>
    public static readonly CVarDef<float>
        CEZLevelsLightTransmission = CVarDef.Create("ce.zlevels.light.transmission", 1f, CVar.ARCHIVE | CVar.CLIENTONLY);

    /// <summary>
    /// How many z-levels above the topmost rendered level are sampled for light.
    /// Every level costs one extra low-resolution light probe render.
    /// </summary>
    public static readonly CVarDef<int>
        CEZLevelsLightMaxLevels = CVarDef.Create("ce.zlevels.light.max_levels", 1, CVar.ARCHIVE | CVar.CLIENTONLY);

    /// <summary>
    /// Resolution of the light probe renders, in pixels per metre. The main viewport renders at 32.
    /// </summary>
    public static readonly CVarDef<int>
        CEZLevelsLightProbeResolution = CVarDef.Create("ce.zlevels.light.probe_resolution", 16, CVar.ARCHIVE | CVar.CLIENTONLY);

    /**
     * Audio
     */

    /// <summary>
    /// How many decibels of volume are subtracted from a PVS-positioned sound for every Z-level
    /// it is away from the listener.
    /// </summary>
    public static readonly CVarDef<float>
        CEZLevelsAudioPerLevelAttenuation = CVarDef.Create("ce.zlevels.audio.per_level_attenuation_db", 9f, CVar.ARCHIVE | CVar.CLIENT);

    /// <summary>
    /// Occlusion added to a cross-Z-level sound when an opaque tile blocks the floor/ceiling between
    /// the source and the listener, on top of the flat per-level attenuation.
    /// </summary>
    public static readonly CVarDef<float>
        CEZLevelsAudioFloorOcclusion = CVarDef.Create("ce.zlevels.audio.floor_occlusion", 3f, CVar.ARCHIVE | CVar.CLIENT);
}
