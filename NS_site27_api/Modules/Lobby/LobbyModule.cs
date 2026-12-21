using CentralAuth;
using GameCore;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core;
using NS_site27_api.Core.UI.DisplayKit;
using System;
using System.Collections.Generic;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;

namespace NS_site27_api.Modules.Lobby
{
    public class LobbyModule : ModuleBase<LobbyConfig>
    {
        public override string ModuleName => "LobbyModule";

        public override void OnDisable()
        {
            PlayerEvents.Joined -= Verified;
            ServerEvents.RoundStarted -= RoundStarted;
            ServerEvents.WaitingForPlayers -= WaitingForPlayers;
        }

        public override void OnEnable()
        {
            PlayerEvents.Joined += Verified;
            ServerEvents.RoundStarted += RoundStarted;
            ServerEvents.WaitingForPlayers += WaitingForPlayers;
        }
        public void Verified(PlayerJoinedEventArgs ev)
        {
                        Player player = ev.Player;
            if (Round.IsRoundStarted) return;
            player.ReferenceHub.roleManager.ServerSetRole(PlayerRoles.RoleTypeId.Tutorial, PlayerRoles.RoleChangeReason.None, PlayerRoles.RoleSpawnFlags.All);
            player.AddLayer("PlayerCountLayer");
        }
        public CoroutineHandle handle;
        public void RoundStarted()
        {
            _ = Timing.KillCoroutines(handle);
            foreach (Player item in Player.ReadyList)
            {
                item.RemoveLayer("PlayerCountLayer");
            }
        }
        public void WaitingForPlayers()
        {
            GameObject.Find("StartRound").transform.localScale = Vector3.zero;
            handle = Timing.RunCoroutine(PlayerRefreshLoop());
        }
        public static string ShowingString = "";
        private IEnumerator<float> PlayerRefreshLoop()
        {
            while (!(Round.IsRoundEnded || Round.IsRoundStarted) && RoundStart.singleton.Timer != -1)
            {
                try
                {
                    string re = $"<size=23><color=#00FFFF>👥当前玩家数量:{ReferenceHub.GetPlayerCount(ClientInstanceMode.ReadyClient, ClientInstanceMode.Host, ClientInstanceMode.Dummy)} ";
                    if (RoundStart.LobbyLock)
                    {
                        re += "<color=yellow>大厅锁定 ";

                    }
                    else if (RoundStart.singleton.Timer == -2)
                    {
                        re += "<color=red>玩家数量不足! ";
                    }
                    else
                    {
                        re += $"距离开始还剩:{RoundStart.singleton.Timer} 秒! ";
                    }
                    re += "</size></color>";
                    ShowingString = re;
                }
                catch (Exception e)
                {
                    Logger.Error(e);
                }
                yield return Timing.WaitForSeconds(0.2f);
            }
            ShowingString = "";
        }

    }

    public class LobbyConfig : ModuleConfigBase
    {
    }
}
