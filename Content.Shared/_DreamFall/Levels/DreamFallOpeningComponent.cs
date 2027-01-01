using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._DreamFall.Levels;

[RegisterComponent, NetworkedComponent]
public sealed partial class DreamFallOpeningComponent : Component;

[Serializable, NetSerializable]
public enum DreamFallView : byte
{
    Floor,
    Variant,
    Depth,
    Viewpoint,
}
