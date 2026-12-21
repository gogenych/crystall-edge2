using Content.Shared._CE.DayCycle;
using Robust.Shared.Map;

namespace Content.Shared._CE.EntityEffect.Conditions;

/// <summary>
/// Passes at night on the map of the entity or targeted position. The day cycle is shared by every z-level of the
/// station, so it is night underground at the same time as on the surface.
/// </summary>
public sealed partial class IsNight : CEEntityConditionBase<IsNight>
{
    protected override bool SupportsPosition => true;

    protected override bool CheckPosition(EntityCoordinates position, CEEntityEffectArgs args)
    {
        return args.EntityManager.System<CEIsNightEffectConditionSystem>().IsNight(position);
    }
}

public sealed partial class CEIsNightEffectConditionSystem : CEEntityConditionSystem<IsNight>
{
    [Dependency] private CEDayCycleSystem _dayCycle = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    protected override void Condition(ref CEEntityConditionEvent<IsNight> args)
    {
        args.Result = IsNight(Transform(args.Entity).Coordinates);
    }

    public bool IsNight(EntityCoordinates position)
    {
        return _transform.GetMap(position) is { } map && !_dayCycle.IsDayNow(map);
    }
}
