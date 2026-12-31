using Content.Shared.Doors;
using Content.Shared.Hands.EntitySystems;

namespace Content.Shared._DreamFall.Doors;

[RegisterComponent]
public sealed partial class DreamFallLockComponent : Component
{
    [DataField] public string Code = "";
    [DataField] public bool Locked = true;
    [DataField] public bool Master;
}

[RegisterComponent]
public sealed partial class DreamFallKeyComponent : Component
{
    [DataField(required: true)] public string Code = "";
}

public sealed partial class DreamFallLockSystem : EntitySystem
{
    [Dependency] private SharedHandsSystem _hands = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DreamFallLockComponent, BeforeDoorOpenedEvent>(BeforeOpen);
    }

    private void BeforeOpen(EntityUid uid, DreamFallLockComponent door, BeforeDoorOpenedEvent args)
    {
        if (!door.Locked)
            return;
        if (args.User is { } user)
        {
            foreach (var item in _hands.EnumerateHeld(user))
            {
                if (!TryComp<DreamFallKeyComponent>(item, out var key))
                    continue;
                if (key.Code == "*" ? door.Master : door.Code.Length > 0 && key.Code == door.Code)
                    return;
            }
        }
        args.Cancel();
    }
}
