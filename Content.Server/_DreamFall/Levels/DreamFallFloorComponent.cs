namespace Content.Server._DreamFall.Levels;

/// <summary>Runtime links between aligned grids. Map load order has no significance.</summary>
[RegisterComponent]
public sealed partial class DreamFallFloorComponent : Component
{
    public EntityUid? Below;
    public EntityUid? Above;
}
