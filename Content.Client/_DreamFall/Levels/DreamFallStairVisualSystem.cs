using System.Numerics;
using Content.Shared._DreamFall.Levels;
using Robust.Client.GameObjects;

namespace Content.Client._DreamFall.Levels;

public sealed partial class DreamFallStairVisualSystem : EntitySystem
{
    [Dependency] private SpriteSystem _sprite = default!;
    private readonly Dictionary<EntityUid, float> _offsets = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DreamFallStairMotionComponent, ComponentRemove>(OnLeave);
    }

    private void OnLeave(EntityUid uid, DreamFallStairMotionComponent motion, ComponentRemove args)
    {
        if (_offsets.Remove(uid, out var old) && TryComp<SpriteComponent>(uid, out var sprite))
            _sprite.SetOffset((uid, sprite), sprite.Offset - Vector2.UnitY * old);
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);
        var query = EntityQueryEnumerator<DreamFallStairMotionComponent, SpriteComponent>();
        while (query.MoveNext(out var uid, out var motion, out var sprite))
        {
            var old = _offsets.GetValueOrDefault(uid);
            var lift = old + (motion.Lift - old) * Math.Min(frameTime * 20f, 1f);
            _sprite.SetOffset((uid, sprite), sprite.Offset + Vector2.UnitY * (lift - old));
            _offsets[uid] = lift;
        }
    }
}
