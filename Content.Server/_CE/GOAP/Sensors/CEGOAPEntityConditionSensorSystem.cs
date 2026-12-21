using Content.Shared._CE.EntityEffect;
using Content.Shared._CE.GOAP.Components;
using Content.Shared._CE.GOAP.Selectors;
using Robust.Shared.Timing;

namespace Content.Server._CE.GOAP.Sensors;

public sealed partial class CEGOAPEntityConditionSensorEntry
    : CEGOAPSensorEntry<CEGOAPEntityConditionSensorEntry, CEGOAPEntityConditionSensorComponent>
{
    /// <summary>
    /// Conditions the target slot's entity must all pass. The agent is the condition's user,
    /// the slot's entity is its target.
    /// </summary>
    [DataField(required: true)]
    public List<CEEntityCondition> Conditions = new();
}

/// <summary>
/// Writes true when the target slot's entity passes every listed <see cref="CEEntityCondition"/>.
/// False while the slot resolves to nothing. Polled while the agent is active.
/// </summary>
[RegisterComponent]
public sealed partial class CEGOAPEntityConditionSensorComponent : CEGOAPSensorComponent<CEGOAPEntityConditionSensorEntry>
{
    [DataField]
    public TimeSpan UpdateInterval = TimeSpan.FromSeconds(0.3);

    [ViewVariables]
    public TimeSpan NextUpdateTime;
}

public sealed partial class CEGOAPEntityConditionSensorSystem
    : CEGOAPSensorSystem<CEGOAPEntityConditionSensorComponent, CEGOAPEntityConditionSensorEntry>
{
    [Dependency] private IGameTiming _timing = default!;

    [Dependency] private EntityQuery<CEGOAPComponent> _goapQuery = default!;

    public override void Update(float frameTime)
    {
        var curTime = _timing.CurTime;
        var query = EntityQueryEnumerator<CEGOAPEntityConditionSensorComponent, CEGOAPComponent, CEActiveGOAPComponent>();
        while (query.MoveNext(out var uid, out var sensor, out var goap, out _))
        {
            if (curTime < sensor.NextUpdateTime)
                continue;

            sensor.NextUpdateTime = curTime + sensor.UpdateInterval;
            EvaluateAll((uid, sensor), goap);
        }
    }

    protected override bool Evaluate(EntityUid agent, CEGOAPEntityConditionSensorEntry entry, CEGOAPSelectorResult target)
    {
        if (target.Entity is not { } entity || TerminatingOrDeleted(entity))
            return Write(agent, entry, false);

        var args = new CEEntityEffectArgs(EntityManager, agent, null, Angle.Zero, 1f, entity, null);
        foreach (var condition in entry.Conditions)
        {
            if (!condition.Passes(args))
                return Write(agent, entry, false);
        }

        return Write(agent, entry, true);
    }

    /// <summary>
    /// Replans right away when the value flips instead of waiting for the plan cooldown:
    /// a lost or won weapon changes what the agent should do now.
    /// </summary>
    private bool Write(EntityUid agent, CEGOAPEntityConditionSensorEntry entry, bool value)
    {
        if (_goapQuery.TryComp(agent, out var goap) && goap.WorldState.GetValueOrDefault(entry.ConditionKey) != value)
            goap.NextPlanTime = TimeSpan.Zero;

        return value;
    }
}
