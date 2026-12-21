using Content.Shared._CE.EntityEffect;
using Content.Shared.EntityTable.EntitySelectors;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom.Prototype.Array;

namespace Content.Server._CE.MobSpawn;

/// <summary>
/// A kind of mob pack the spawn director can bring outside the city.
/// </summary>
[Prototype("mobSpawn")]
public sealed partial class CEMobSpawnPrototype : IPrototype, IInheritingPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [ParentDataField(typeof(AbstractPrototypeIdArraySerializer<CEMobSpawnPrototype>))]
    public string[]? Parents { get; private set; }

    [NeverPushInheritance]
    [AbstractDataField]
    public bool Abstract { get; private set; }

    /// <summary>
    /// Rolled separately for every member of the pack, so one pack can mix different mobs.
    /// </summary>
    [DataField(required: true)]
    public EntityTableSelector Table = default!;

    /// <summary>
    /// How often the director picks this entry relative to the others.
    /// </summary>
    [DataField]
    public float Weight = 1f;

    /// <summary>
    /// Price of every mob of the pack: the pause after the pack grows with it.
    /// </summary>
    [DataField]
    public float Cost = 1f;

    [DataField]
    public int MinPack = 1;

    [DataField]
    public int MaxPack = 1;

    /// <summary>
    /// Chance that a pack appears already knowing where the players are.
    /// </summary>
    [DataField]
    public float AwareChance = 1f;

    /// <summary>
    /// All of them must pass on the spawn position.
    /// </summary>
    [DataField]
    public List<CEEntityCondition> Conditions = new();
}
