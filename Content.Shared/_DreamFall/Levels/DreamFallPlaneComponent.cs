using Robust.Shared.GameStates;

namespace Content.Shared._DreamFall.Levels;

/// <summary>Ashford's stationary, tile-aligned maps share one horizontal coordinate system.</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DreamFallPlaneComponent : Component
{
    [DataField, AutoNetworkedField] public int Height;
    [DataField, AutoNetworkedField] public EntityUid Grid;
    [DataField, AutoNetworkedField] public EntityUid? LowerGrid;
}

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DreamFallLookingUpComponent : Component
{
    [DataField, AutoNetworkedField] public EntityUid UpperGrid;
}
