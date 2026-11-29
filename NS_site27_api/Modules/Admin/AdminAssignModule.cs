using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;
using NS_site27_api.Core;
using NS_site27_api.Modules.MySQL;
using RemoteAdmin;
using System;
using System.Collections.Generic;

namespace NS_site27_api.Modules.Admin
{
    public class AdminAssignConfig : ModuleConfigBase
    {

    }
    public class AdminAssignModule : ModuleBase<AdminAssignConfig>
    {
        public static MySQLConnect sql => Plugin.Instance?.connect;
        public override string ModuleName => "AdminAssignModule";
        public static Dictionary<Player, UserGroup> CachedGroups = new();
        public override void OnDisable()
        {
            PlayerEvents.Joined -= Player_Verified;

        }

        public override void OnEnable()
        {
            PlayerEvents.Joined += Player_Verified;
        }
        public static async void Player_Verified(PlayerJoinedEventArgs ev)
        {
            try
            {
                Player player = Player.Get(ev.Player.ReferenceHub);
                if (player == null)
                {
                    return;
                }

                if (sql == null)
                {
                    return;
                }

                List<(string player_name, string port, string permissions, DateTime expiration, bool permanent, string notes)> PA = await sql.QueryAdminAsync(userid: player.UserId);
                (string player_name, string port, string permissions, DateTime expiration_date, bool is_permanent, string notes)? target = null;
                if (PA != null)
                {
                    if (PA.Count > 0)
                    {
                        foreach ((string player_name, string port, string permissions, DateTime expiration, bool permanent, string notes) item in PA)
                        {
                            if (item.port == ServerStatic.ServerPort.ToString() || item.port == "0")
                            {

                                target = item;
                                break;
                            }
                        }
                        if (target != null)
                        {
                            UserGroup UserGroup = ServerStatic.PermissionsHandler.GetGroup(target.Value.permissions);
                            if (UserGroup != null)
                            {

                                if (
                                    //true||
                                    player.ReferenceHub.serverRoles.Group == null 
                                    || (player.ReferenceHub.serverRoles.Group != null && new PlayerCommandSender(player.ReferenceHub).KickPower < UserGroup.KickPower)
                                    )
                                {
                                    Logger.Info($"pass_player {player} set group:{UserGroup.Name} due AdminSystem");
                                    player.ReferenceHub.serverRoles.Group = UserGroup.Clone();
                                    player.ReferenceHub.serverRoles.Network_myText = $"({UserGroup.Name})";
                                }
                            }
                            else
                            {
                                Logger.Info($"failed to Set group! target:{target.Value.permissions}");
                            }
                        }
                    }
                }
                if (player.ReferenceHub.serverRoles.Group != null)
                {
                    CachedGroups[player] = player.ReferenceHub.serverRoles.Group.Clone();
                }
            }
            catch (Exception ex) { Logger.Error($"[AdminAssign] Player_Verified: {ex}"); }
        }
    }
}
