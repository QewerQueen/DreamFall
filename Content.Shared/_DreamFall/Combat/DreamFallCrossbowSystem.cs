using Content.Shared.Containers.ItemSlots;
using Content.Shared.DoAfter;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction.Events;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._DreamFall.Combat;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DreamFallCrossbowComponent : Component
{
    [DataField] public float DrawTime = 4f;
    [DataField] public bool Mobile;
    [DataField, AutoNetworkedField] public bool Cocked;
}

[Serializable, NetSerializable]
public sealed partial class DreamFallDrawEvent : SimpleDoAfterEvent;

public sealed partial class DreamFallCrossbowSystem : EntitySystem
{
    [Dependency] private readonly SharedDoAfterSystem _actions = default!;
    [Dependency] private readonly SharedHandsSystem _hands = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DreamFallCrossbowComponent, UseInHandEvent>(Draw, before: [typeof(ItemSlotsSystem)]);
        SubscribeLocalEvent<DreamFallCrossbowComponent, DreamFallDrawEvent>(Finish);
        SubscribeLocalEvent<DreamFallCrossbowComponent, AttemptShootEvent>(Check);
        SubscribeLocalEvent<DreamFallCrossbowComponent, GunShotEvent>(Release);
    }

    private void Draw(Entity<DreamFallCrossbowComponent> weapon, ref UseInHandEvent args)
    {
        if (args.Handled || weapon.Comp.Cocked || !_hands.IsHolding(args.User, weapon.Owner))
            return;

        args.Handled = true;
        _actions.TryStartDoAfter(new DoAfterArgs(EntityManager, args.User, weapon.Comp.DrawTime,
            new DreamFallDrawEvent(), weapon.Owner, used: weapon.Owner)
        {
            NeedHand = true,
            BreakOnMove = !weapon.Comp.Mobile,
            BreakOnDamage = true,
        });
    }

    private void Finish(Entity<DreamFallCrossbowComponent> weapon, ref DreamFallDrawEvent args)
    {
        if (args.Handled || args.Cancelled || !_hands.IsHolding(args.User, weapon.Owner))
            return;

        args.Handled = true;
        weapon.Comp.Cocked = true;
        Dirty(weapon);
    }

    private void Check(Entity<DreamFallCrossbowComponent> weapon, ref AttemptShootEvent args)
    {
        if (args.Cancelled || weapon.Comp.Cocked)
            return;

        args.Cancelled = true;
        args.Message = Loc.GetString("df-crossbow-draw");
    }

    private void Release(Entity<DreamFallCrossbowComponent> weapon, ref GunShotEvent args)
    {
        weapon.Comp.Cocked = false;
        Dirty(weapon);
    }
}
