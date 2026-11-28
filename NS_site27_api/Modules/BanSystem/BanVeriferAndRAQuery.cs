using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Console;
using NS_site27_api.Core;
using NS_site27_api.Modules.MySQL;
using System;

namespace NS_site27_api.Modules.BanSystem
{
    public class BanSystemConfig : Core.ModuleConfigBase
    {
        public bool EnableCustomBan { get; set; } = true;
    }

    public class BanVeriferAndRAQuery : ModuleBase<BanSystemConfig>
    {
        public override string ModuleName => "BanVeriferAndRAQuery";
        public override void OnDisable()
        {
            PlayerEvents.PreAuthenticating -= OnPreVerifer;
            PlayerEvents.RequestedRaPlayerInfo -= PlayerEvents_RequestedRaPlayerInfo;
        }

        public override void OnEnable()
        {
            PlayerEvents.RequestedRaPlayerInfo += PlayerEvents_RequestedRaPlayerInfo;
            PlayerEvents.PreAuthenticating += OnPreVerifer;
        }

        private void PlayerEvents_RequestedRaPlayerInfo(PlayerRequestedRaPlayerInfoEventArgs ev)
        {
        }

        public async void OnPreVerifer(PlayerPreAuthenticatingEventArgs ev)
        {
            try
            {
                if (GetSQL() != null)
                {
                    (string issuer_name, string issuer_userid, string name, string userid, string reason, DateTime start, DateTime end, string port)? re = await GetSQL().QueryBanAsync(ev.UserId);

                    if (re != null && re.HasValue)
                    {
                        bool thisServer = re.Value.port == "0"
                            || re.Value.port == LabApi.Features.Wrappers.Server.Port.ToString();

                        if (re?.end > DateTime.UtcNow && thisServer)
                        {
                            ev.RejectBanned(re?.reason, re.Value.end.Ticks);
                        }
                    }
                }
            }
            catch (Exception ex) { Logger.Error($"[BanVerifer] OnPreVerifer: {ex}"); }
        }
        private static MySQLConnect GetSQL()
        {
            return CorePlugin.Instance?.connect;
        }
    }
}
