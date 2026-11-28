using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Console;
using NS_site27_api.Core;
using NS_site27_api.Modules.MySQL;
using NS_site27_api.Modules.PlayerManagement;
using System;
using System.Collections.Generic;

namespace NS_site27_api.Modules.Badge
{
    public class BadgeAssignConfig : ModuleConfigBase
    {

    }
    public class BadgeAssignModule : ModuleBase<BadgeAssignConfig>
    {
        public static MySQLConnect sql => Plugin.Instance?.connect;
        public override string ModuleName => "BadgeAssignModule";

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
                if (sql == null)
                {
                    return;
                }

                List<(string player_name, string badge, string color, DateTime expiration_date, bool is_permanent, string notes)> PB = await sql.QueryBadgeAsync(userid: ev.Player.UserId);
                if (PB != null)
                {
                    if (PB.Count > 0)
                    {

                        foreach ((string player_name, string badge, string color, DateTime expiration_date, bool is_permanent, string notes) in PB)
                        {
                            if (is_permanent || expiration_date <= DateTime.Now)
                            {
                                string text = badge;
                                List<string> colors = new();
                                color.Split(',').ForEach(colors.Add);
                                PlayerStateManager.badges[ev.Player.UserId] = (player_name, text, colors, expiration_date, is_permanent, notes);
                                break;
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { Logger.Error($"[BadgeAssign] Player_Verified: {ex}"); }
        }
    }
}
