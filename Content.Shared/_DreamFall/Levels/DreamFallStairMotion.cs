using Content.Shared.Movement.Systems;
using Robust.Shared.GameStates;

namespace Content.Shared._DreamFall.Levels;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DreamFallStairMotionComponent : Component
{
    [DataField, AutoNetworkedField] public float Lift;
}

public sealed partial class DreamFallStairMotionSystem : EntitySystem
{
    [Dependency] private MovementSpeedModifierSystem _movement = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DreamFallStairMotionComponent, ComponentStartup>((uid, _, _) => Refresh(uid));
        SubscribeLocalEvent<DreamFallStairMotionComponent, ComponentShutdown>((uid, _, _) => Refresh(uid));
        SubscribeLocalEvent<DreamFallStairMotionComponent, RefreshMovementSpeedModifiersEvent>((_, motion, args) =>
        {
            if (motion.Running && motion.LifeStage < ComponentLifeStage.Stopping)
                args.ModifySpeed(0.63f, 0.63f);
        });
    }

    private void Refresh(EntityUid uid)
    {
        if (!TerminatingOrDeleted(uid))
            _movement.RefreshMovementSpeedModifiers(uid);
    }
}
