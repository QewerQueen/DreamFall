using Content.Server.Administration;
using Content.Shared.Administration;
using Content.Shared.Teleportation.Components;
using Content.Shared.Teleportation.Systems;
using Robust.Shared.Console;

namespace Content.Server._DreamFall.Mapping;

[AdminCommand(AdminFlags.Mapping)]
public sealed partial class DreamFallStairsCommand : IConsoleCommand
{
    [Dependency] private IEntityManager _entities = default!;

    public string Command => "dfstairs";
    public string Description => Loc.GetString("dreamfall-stairs-command");
    public string Help => "dfstairs <first-net-id> <second-net-id>";

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 2 ||
            !TryLanding(args[0], out var first) ||
            !TryLanding(args[1], out var second) ||
            first == second)
        {
            shell.WriteError(Help);
            return;
        }

        var links = _entities.System<LinkedEntitySystem>();
        if (links.GetLink(first, out _) || links.GetLink(second, out _) ||
            !links.TryLink(first, second))
        {
            shell.WriteError(Loc.GetString("dreamfall-stairs-linked"));
            return;
        }

        shell.WriteLine(Loc.GetString("dreamfall-stairs-ready"));
    }

    private bool TryLanding(string value, out EntityUid uid)
    {
        uid = default;
        if (!NetEntity.TryParse(value, out var net) ||
            !_entities.TryGetEntity(net, out var entity) ||
            !_entities.TryGetComponent<MetaDataComponent>(entity, out var meta) ||
            meta.EntityPrototype?.ID != "DreamFallStairs" ||
            !_entities.HasComponent<PortalComponent>(entity))
            return false;

        uid = entity.Value;
        return true;
    }
}
