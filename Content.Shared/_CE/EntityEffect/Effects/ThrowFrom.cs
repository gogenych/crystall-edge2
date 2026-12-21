using System.Numerics;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.Projectiles;
using Content.Shared.Throwing;
using Robust.Shared.Prototypes;

namespace Content.Shared._CE.EntityEffect.Effects;

/// <summary>
/// Throws the effect target away from the entity resolved by <see cref="Origin"/>.
/// </summary>
public sealed partial class ThrowFrom : CEEntityEffectBase<ThrowFrom>
{
    [DataField]
    public CEEffectTarget Origin = CEEffectTarget.User;

    [DataField]
    public float ThrowPower = 10f;

    [DataField]
    public float Distance = 2.5f;

    public override string EntityEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys) =>
        EntityEffectGuidebookText(prototype, entSys, 1f);

    public override string EntityEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys, float power) =>
        Loc.GetString("ce-entity-effect-guidebook-throw-from", ("power", Math.Round((double) (ThrowPower * power), 1)));
}

public sealed partial class CEThrowFromEffectSystem : CEEntityEffectSystem<ThrowFrom>
{
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private MovementModStatusSystem _movementMod = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedProjectileSystem _projectile = default!;

    protected override void Effect(ref CEEntityEffectEvent<ThrowFrom> args)
    {
        if (ResolveEffectEntity(args.Args, args.Effect.EffectTarget) is not { } targetEntity)
            return;

        var originEntity = ResolveEffectEntity(args.Args, args.Effect.Origin) ?? args.Args.Source;
        var fromWorldPos = _transform.GetWorldPosition(originEntity);
        var targetWorldPos = _transform.GetWorldPosition(targetEntity);
        var dir = targetWorldPos - fromWorldPos;
        if (dir == Vector2.Zero)
            return;

        if (TryComp<EmbeddableProjectileComponent>(targetEntity, out var embeddable))
            _projectile.EmbedDetach(targetEntity, embeddable);

        var distance = args.Effect.Distance * args.Args.Power;
        var speed = args.Effect.ThrowPower * args.Args.Power;

        // Movement friction is removed for the flight time, as in Dash: otherwise it eats a mob's throw almost at once
        if (speed > 0f && HasComp<MovementSpeedModifierComponent>(targetEntity))
            _movementMod.TryAddFrictionModDuration(targetEntity, TimeSpan.FromSeconds(MathF.Abs(distance) / speed), 0f);

        _throwing.TryThrow(
            targetEntity,
            Vector2.Normalize(dir) * distance,
            speed,
            doSpin: true);
    }
}
