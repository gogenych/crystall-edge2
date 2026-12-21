using Robust.Shared.Prototypes;

namespace Content.Server._CE.MobSpawn;

/// <summary>
/// Which mobs appear around players outside the city of this station, and how far from them.
/// </summary>
[RegisterComponent]
public sealed partial class CEStationMobSpawnComponent : Component
{
    [DataField(required: true)]
    public List<ProtoId<CEMobSpawnPrototype>> Spawns = new();

    /// <summary>
    /// No mob appears closer than this to any living player, measured in plane across all z-levels.
    /// </summary>
    [DataField]
    public float MinDistance = 10f;

    /// <summary>
    /// How far from the player a pack may appear.
    /// </summary>
    [DataField]
    public float MaxDistance = 15f;

    /// <summary>
    /// How far from the first mob of a pack the others may appear.
    /// </summary>
    [DataField]
    public float PackSpread = 2f;

    /// <summary>
    /// Random tiles tried per mob before it is skipped.
    /// </summary>
    [DataField]
    public int Attempts = 30;

    [DataField]
    public TimeSpan UpdateInterval = TimeSpan.FromSeconds(1);

    [DataField]
    public TimeSpan NextUpdate;

    /// <summary>
    /// Players this close on one level are one cluster.
    /// </summary>
    [DataField]
    public float ClusterRadius = 20f;

    /// <summary>
    /// Living mobs around a lone player after which no new pack comes; a pack may still overshoot it.
    /// </summary>
    [DataField]
    public int ClusterLimit = 8;

    [DataField]
    public int LimitPerExtraPlayer = 3;

    /// <summary>
    /// Mobs within this distance of any cluster member count toward its limit.
    /// </summary>
    [DataField]
    public float CountRadius = 35f;

    /// <summary>
    /// The least a lone player waits for a new pack after one appeared.
    /// </summary>
    [DataField]
    public TimeSpan MinPause = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Pause after a pack per unit of its price (the cost of all its mobs): big packs rest the player for longer.
    /// </summary>
    [DataField]
    public TimeSpan PausePerCost = TimeSpan.FromSeconds(8);

    /// <summary>
    /// Average wait for a pack of a lone player once the pause is over; the moment itself is random.
    /// </summary>
    [DataField]
    public TimeSpan MeanWait = TimeSpan.FromSeconds(15);

    /// <summary>
    /// How much more often packs come for every next member of a cluster; below 1 a group gets less than the sum of
    /// its members.
    /// </summary>
    [DataField]
    public float ExtraPlayerRate = 0.5f;

    /// <summary>
    /// How long a mob that appeared aware remembers where the players were.
    /// </summary>
    [DataField]
    public TimeSpan AwareMemory = TimeSpan.FromSeconds(30);

    /// <summary>
    /// A living spawned mob with no player within this distance for <see cref="DespawnDelay"/> is removed.
    /// </summary>
    [DataField]
    public float DespawnDistance = 35f;

    [DataField]
    public TimeSpan DespawnDelay = TimeSpan.FromSeconds(30);
}
