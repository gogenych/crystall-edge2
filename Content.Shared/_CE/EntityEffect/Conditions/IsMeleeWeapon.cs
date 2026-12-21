using Content.Shared._CE.MeleeWeapon;

namespace Content.Shared._CE.EntityEffect.Conditions;

/// <summary>
/// Passes when the entity is an item that can be swung: it has weapon animations for the primary button.
/// </summary>
public sealed partial class IsMeleeWeapon : CEEntityConditionBase<IsMeleeWeapon>
{
}

public sealed partial class CEIsMeleeWeaponConditionSystem : CEEntityConditionSystem<IsMeleeWeapon>
{
    [Dependency] private CESharedWeaponSystem _weapon = default!;

    protected override void Condition(ref CEEntityConditionEvent<IsMeleeWeapon> args)
    {
        args.Result = _weapon.IsMeleeWeapon(args.Entity);
    }
}
