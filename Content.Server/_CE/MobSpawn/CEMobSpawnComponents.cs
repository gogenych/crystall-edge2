namespace Content.Server._CE.MobSpawn;

/// <summary>
/// A mob brought by the spawn director or its command: counts toward the director's limits.
/// </summary>
[RegisterComponent]
public sealed partial class CESpawnedMobComponent : Component
{
    /// <summary>
    /// Last time a player was close enough to keep the mob around.
    /// </summary>
    [DataField]
    public TimeSpan LastPlayerNearby;
}

/// <summary>
/// The pause of the spawn director for this player. Players close to each other share the latest one.
/// </summary>
[RegisterComponent]
public sealed partial class CEMobSpawnCooldownComponent : Component
{
    /// <summary>
    /// No pack is brought around the player before this time.
    /// </summary>
    [DataField]
    public TimeSpan NextSpawn;
}
