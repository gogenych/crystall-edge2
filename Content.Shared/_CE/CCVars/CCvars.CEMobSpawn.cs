using Content.Shared.Administration;
using Content.Shared.CCVar.CVarAccess;
using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

public sealed partial class CCVars
{
    /// <summary>
    /// Whether the spawn director brings mobs around players outside the city.
    /// </summary>
    [CVarControl(AdminFlags.VarEdit)]
    public static readonly CVarDef<bool> CEMobSpawnEnabled =
        CVarDef.Create("ce.mob_spawn.enabled", true, CVar.SERVERONLY);

    /// <summary>
    /// Multiplier of how often the director brings packs: both the chance of a pack and the shrinking of the pause after it.
    /// 1 is the base rate, 0.5 half as often, 2 twice as often, 0 or less none.
    /// </summary>
    [CVarControl(AdminFlags.VarEdit)]
    public static readonly CVarDef<float> CEMobSpawnRate =
        CVarDef.Create("ce.mob_spawn.rate", 1f, CVar.SERVERONLY);

    /// <summary>
    /// The director brings no mobs while this many of its mobs are alive on the whole server.
    /// </summary>
    [CVarControl(AdminFlags.VarEdit)]
    public static readonly CVarDef<int> CEMobSpawnServerLimit =
        CVarDef.Create("ce.mob_spawn.server_limit", 80, CVar.SERVERONLY);
}
