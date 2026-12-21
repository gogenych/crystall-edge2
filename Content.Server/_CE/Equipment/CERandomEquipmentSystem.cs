using Content.Shared.EntityTable;
using Content.Shared.EntityTable.EntitySelectors;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Storage;
using Content.Shared.Storage.EntitySystems;

namespace Content.Server._CE.Equipment;

/// <summary>
/// Dresses and arms the entity with random items when it appears. Every slot rolls on its own,
/// so a selector that can pick nothing (<see cref="NoneSelector"/>, or a <c>prob</c> below 1)
/// leaves that slot empty.
/// </summary>
[RegisterComponent]
public sealed partial class CERandomEquipmentComponent : Component
{
    /// <summary>
    /// Inventory slot name to what goes into it. Only the first item the selector rolls is worn.
    /// </summary>
    [DataField]
    public Dictionary<string, EntityTableSelector> Slots = new();

    /// <summary>
    /// What goes into the hands: every item rolled takes the next empty hand, so list the item that
    /// must end up in the active hand first.
    /// </summary>
    [DataField]
    public List<EntityTableSelector> Hands = new();

    /// <summary>
    /// Inventory slot name to what is put inside the storage worn in that slot. Skipped when the slot
    /// came up empty or holds no storage.
    /// </summary>
    [DataField]
    public Dictionary<string, EntityTableSelector> Storage = new();
}

public sealed partial class CERandomEquipmentSystem : EntitySystem
{
    [Dependency] private EntityTableSystem _table = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedStorageSystem _storage = default!;

    // Hands are created on the same event.
    [SubscribeLocalEvent(after: [typeof(SharedHandsSystem)])]
    private void OnMapInit(Entity<CERandomEquipmentComponent> ent, ref MapInitEvent args)
    {
        var coords = Transform(ent).Coordinates;

        foreach (var (slot, selector) in ent.Comp.Slots)
        {
            foreach (var proto in _table.GetSpawns(selector))
            {
                var item = Spawn(proto, coords);
                if (!_inventory.TryEquip(ent, item, slot, silent: true, force: true))
                    QueueDel(item);

                break;
            }
        }

        foreach (var (slot, selector) in ent.Comp.Storage)
        {
            if (!_inventory.TryGetSlotEntity(ent, slot, out var container) ||
                !TryComp<StorageComponent>(container, out var storage))
            {
                continue;
            }

            foreach (var proto in _table.GetSpawns(selector))
            {
                var item = Spawn(proto, coords);
                if (!_storage.Insert(container.Value, item, out _, storageComp: storage, playSound: false))
                    QueueDel(item);
            }
        }

        var firstHeld = true;
        foreach (var selector in ent.Comp.Hands)
        {
            foreach (var proto in _table.GetSpawns(selector))
            {
                if (!_hands.TryGetEmptyHand(ent.Owner, out var hand))
                    return;

                var item = Spawn(proto, coords);
                if (!_hands.TryPickup(ent, item, hand, checkActionBlocker: false))
                {
                    QueueDel(item);
                    continue;
                }

                if (firstHeld)
                    _hands.TrySetActiveHand(ent.Owner, hand);

                firstHeld = false;
            }
        }
    }
}
