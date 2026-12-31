using Content.Server.Administration;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._DreamFall.Mapping;

[AdminCommand(AdminFlags.Mapping)]
public sealed partial class DreamFallDemoCommand : IConsoleCommand
{
    [Dependency] private IEntityManager _entities = default!;
    public string Command => "dfdemo";
    public string Description => Loc.GetString("dreamfall-demo-command");
    public string Help => Command;

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var (loft, hall) = _entities.System<DreamFallDemoSystem>().GetOrCreate();
        shell.WriteLine(Loc.GetString("dreamfall-demo-ready",
            ("upper", _entities.GetComponent<TransformComponent>(loft).MapID.ToString()),
            ("lower", _entities.GetComponent<TransformComponent>(hall).MapID.ToString())));
    }
}
