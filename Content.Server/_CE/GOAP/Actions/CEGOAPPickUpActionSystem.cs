using Content.Shared._CE.GOAP;
using Content.Shared._CE.GOAP.Components;
using Content.Shared.Hands.EntitySystems;

namespace Content.Server._CE.GOAP.Actions;

/// <summary>
/// Picks the target item up into a free hand and makes that hand active, so the item is the one in use.
/// Set <see cref="CEGOAPAction.Range"/> so the orchestrator brings the agent next to the item first.
/// Unplannable while every hand is full.
/// </summary>
public sealed partial class CEGOAPPickUpAction : CEGOAPActionBase<CEGOAPPickUpAction>;

public sealed partial class CEGOAPPickUpActionSystem : CEGOAPActionSystem<CEGOAPPickUpAction>
{
    [Dependency] private SharedHandsSystem _hands = default!;

    protected override void OnCanExecute(
        Entity<CEGOAPComponent> ent,
        ref CEGOAPActionCanExecuteEvent<CEGOAPPickUpAction> args)
    {
        if (!_hands.TryGetEmptyHand(ent.Owner, out _))
            args.CanExecute = false;
    }

    protected override void OnActionUpdate(
        Entity<CEGOAPComponent> ent,
        ref CEGOAPActionUpdateEvent<CEGOAPPickUpAction> args)
    {
        if (Goap.ResolveTarget(ent, args.Action.Target).Entity is not { } target
            || !_hands.TryGetEmptyHand(ent.Owner, out var hand)
            || !_hands.TryPickup(ent, target, hand))
        {
            args.Status = CEGOAPActionStatus.Failed;
            return;
        }

        _hands.TrySetActiveHand(ent.Owner, hand);
        args.Status = CEGOAPActionStatus.Finished;
    }
}
