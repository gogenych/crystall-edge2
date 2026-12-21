using Robust.Shared.Containers;

namespace Content.Shared._CE.EntityEffect.Conditions;

/// <summary>
/// Passes when the entity is inside a container: held in hands, worn, stored in a bag, etc.
/// Use with <see cref="CEEntityCondition.Inverted"/> to require an entity lying out in the open.
/// </summary>
public sealed partial class InContainer : CEEntityConditionBase<InContainer>
{
}

public sealed partial class CEInContainerConditionSystem : CEEntityConditionSystem<InContainer>
{
    [Dependency] private SharedContainerSystem _container = default!;

    protected override void Condition(ref CEEntityConditionEvent<InContainer> args)
    {
        args.Result = _container.IsEntityInContainer(args.Entity);
    }
}
