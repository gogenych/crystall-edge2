using Content.Shared._CE.MeleeWeapon;

namespace Content.Shared._CE.EntityEffect.Conditions;

/// <summary>
/// Passes when any hand of the entity holds a melee weapon, see <see cref="IsMeleeWeapon"/>.
/// </summary>
public sealed partial class HoldingMeleeWeapon : CEEntityConditionBase<HoldingMeleeWeapon>
{
}

public sealed partial class CEHoldingMeleeWeaponConditionSystem : CEEntityConditionSystem<HoldingMeleeWeapon>
{
    [Dependency] private CESharedWeaponSystem _weapon = default!;

    protected override void Condition(ref CEEntityConditionEvent<HoldingMeleeWeapon> args)
    {
        args.Result = _weapon.IsHoldingMeleeWeapon(args.Entity);
    }
}
