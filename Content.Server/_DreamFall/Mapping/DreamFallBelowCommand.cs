using Content.Server.Administration;
using Content.Server._DreamFall.Levels;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._DreamFall.Mapping;

[AdminCommand(AdminFlags.Mapping)]
public sealed partial class DreamFallBelowCommand : IConsoleCommand
{
    [Dependency] private IEntityManager _entities = default!;
    public string Command => "dfbelow";
    public string Description => Loc.GetString("dreamfall-below-command");
    public string Help => "dfbelow <upper-grid-net-id> <lower-grid-net-id>";

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 2 ||
            !NetEntity.TryParse(args[0], out var top) || !_entities.TryGetEntity(top, out var upper) ||
            !NetEntity.TryParse(args[1], out var bottom) || !_entities.TryGetEntity(bottom, out var lower) ||
            !_entities.System<DreamFallFloorSystem>().Link(upper.Value, lower.Value))
        {
            shell.WriteError(Help);
            return;
        }
        shell.WriteLine(Loc.GetString("dreamfall-below-ready"));
    }
}
