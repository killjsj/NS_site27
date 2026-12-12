using CommandSystem;
using LabApi.Features.Wrappers;
using System;

namespace NS_site27_api.Modules.ScpImprovement
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public class Scp079ResetCommand : ICommand
    {
        public string Command => "079reset";

        public string[] Aliases => new[] { "079r" };

        public string Description => "重置所有已开启发电机";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            Player player = Player.Get(sender);
            return Scp079Module.TryResetGenerators(player, out response);
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public class Scp079FindCommand : ICommand
    {
        public string Command => "079find";

        public string[] Aliases => new[] { "079f" };

        public string Description => "随机传送到一个存活玩家附近的摄像头";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            Player player = Player.Get(sender);
            return Scp079Module.TryRandomFind(player, out response);
        }
    }
}
