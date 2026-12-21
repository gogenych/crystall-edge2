using Content.Shared.Destructible;
using Content.Shared.Mind;
using Robust.Shared.Prototypes;

namespace Content.Server._CE.Mind;

/// <summary>
/// Leaves another entity behind when this one is destroyed, and moves its mind into it, if there is one.
/// </summary>
[RegisterComponent]
public sealed partial class CETransferMindOnDestructionComponent : Component
{
    /// <summary>
    /// What is left where the entity was destroyed, and gets its mind.
    /// </summary>
    [DataField(required: true)]
    public EntProtoId Heir;
}

public sealed partial class CETransferMindOnDestructionSystem : EntitySystem
{
    [Dependency] private SharedMindSystem _mind = default!;

    [SubscribeLocalEvent]
    private void OnDestruction(Entity<CETransferMindOnDestructionComponent> ent, ref DestructionEventArgs args)
    {
        var heir = Spawn(ent.Comp.Heir, Transform(ent).Coordinates);

        if (_mind.TryGetMind(ent, out var mindId, out var mind))
            _mind.TransferTo(mindId, heir, mind: mind);
    }
}
