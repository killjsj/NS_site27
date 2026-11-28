using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using NS_site27_api.Core;
using NS_site27_api.Modules.MySQL;

namespace NS_site27_api.Modules.Admin
{
    public class AdminLoggerConfig : ModuleConfigBase
    {

    }
    public class AdminLoggerModule : ModuleBase<AdminLoggerConfig>
    {
        public static MySQLConnect sql => Plugin.Instance?.connect;
        public override string ModuleName => "AdminLoggerModule";

        public override void OnDisable()
        {
            ServerEvents.CommandExecuted -= SentValidCommand;
        }

        public override void OnEnable()
        {
            ServerEvents.CommandExecuted += SentValidCommand;
        }

        public static void SentValidCommand(CommandExecutedEventArgs ev)
        {
            if (!ev.ExecutedSuccessfully
                || ev.CommandType != LabApi.Features.Enums.CommandType.RemoteAdmin)
            {
                return;
            }

            Player player = Player.Get(ev.Sender);
            if (player == null || !player.RemoteAdminAccess)
            {
                return;
            }

            _ = player.ReferenceHub.serverRoles.Group;
            if (AdminAssignModule.CachedGroups.ContainsKey(player))
            {
                _ = AdminAssignModule.CachedGroups[player];
            }

            string query = ev.CommandName;
            if (ev.Arguments.Count > 0)
            {
                query += " " + string.Join(" ", ev.Arguments);
            }

            _ = sql?.LogAdminPermissionAsync(
                player.UserId,
                player.ReferenceHub.nicknameSync.DisplayName,
                LabApi.Features.Wrappers.Server.Port,
                query,
                ev.Response,
                group: player.ReferenceHub.serverRoles.Group.Name);
        }
    }
}
