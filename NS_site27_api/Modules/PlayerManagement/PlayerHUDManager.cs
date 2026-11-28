using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp914Events;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Arguments.WarheadEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core.UI.DisplayKit;
using PlayerRoles;
using Scp914;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;

namespace NS_site27_api.Modules.PlayerManagement
{
    public static class PlayerHUDManager
    {
        public static int doc, ntf, gruad, chaos, dd;
        public static int ntfWave, ChaosCount;
        public static Stopwatch WaveCalc = new();

        public static List<ScoreChange> ScoreQueue = new();
        public static Queue<(Player p, Scp914KnobSetting knob, bool act)> Scp914q = new();

        public struct ScoreChange { public Player Player; public int Amount; public string Reason; public float Time; }
        public struct ElevatorInteractInfo { public Vector3 InteractAt; public Player Interactor; public float InteractTime; }
        public struct NukeInteractInfo { public Player Interactor; public float InteractTime; public bool acted; }
        public static List<ElevatorInteractInfo> ElevatorInteractions = new();
        public static List<NukeInteractInfo> NukeInteractions = new();



        public static void Init()
        {
            PlayerEvents.InteractingElevator += InteractingElevator;
            Scp914Events.KnobChanging += ChangingKnobSetting;
            Scp914Events.Activating += Activating;
            WarheadEvents.Starting += Starting;
            WarheadEvents.Stopping += Stopping;
            PlayerEvents.ChangingRole += ChangingRole;
            ServerEvents.WaitingForPlayers += WaitingForPlayers;
            PlayerEvents.Death += Died;
            PlayerEvents.Left += Left;
            ServerEvents.WaveRespawned += RespawnedTeam;
        }

        public static void Deinit()
        {
            PlayerEvents.InteractingElevator -= InteractingElevator;
            WarheadEvents.Starting -= Starting;
            WarheadEvents.Stopping -= Stopping;
            Scp914Events.KnobChanging -= ChangingKnobSetting;
            Scp914Events.Activating -= Activating;
            PlayerEvents.ChangingRole -= ChangingRole;
            ServerEvents.WaitingForPlayers -= WaitingForPlayers;
            PlayerEvents.Death -= Died;
            PlayerEvents.Left -= Left;
            ServerEvents.WaveRespawned -= RespawnedTeam;
        }
        public static void Starting(WarheadStartingEventArgs ev)
        {
            Player player = ev.Player == null ? null : Player.Get(ev.Player.ReferenceHub);
            NukeInteractions.Add(new NukeInteractInfo { Interactor = player, InteractTime = Time.time, acted = true });
        }
        public static void Stopping(WarheadStoppingEventArgs ev)
        {
            Player player = ev.Player == null ? null : Player.Get(ev.Player.ReferenceHub);
            NukeInteractions.Add(new NukeInteractInfo { Interactor = player, InteractTime = Time.time, acted = false });
        }
        public static void ChangingRole(PlayerChangingRoleEventArgs ev)
        {
            Player player = Player.Get(ev.Player.ReferenceHub);
            if (player == null)
            {
                return;
            }

            if (Scp.Contains(player))
            {
                RemoveScp(player);
            }
            _ = Timing.CallDelayed(0.2f, () =>
            {
                if (IsScpRole(player.Role))
                {
                    AddScp(player, ev.NewRole);
                }
                else
                {
                    if (Scp.Contains(player))
                    {
                        RemoveScp(player);
                    }
                }
                PlayerManagerDisplayKitHUD.ClearCacheForPlayer(player);

            });
        }
        private static bool IsScpRole(RoleTypeId role)
        {
            return role is RoleTypeId.Scp173 or RoleTypeId.Scp106 or RoleTypeId.Scp049 or
                   RoleTypeId.Scp079 or RoleTypeId.Scp096 or RoleTypeId.Scp0492 or
                   RoleTypeId.Scp939 or RoleTypeId.Scp3114;
        }

        public static void RegisterPlayer(Player player)
        {
            if (player == null)
            {
                return;
            }

            player.AddLayer("PlayerManager");
        }



        public static HashSet<Player> Scp = new();
        private static CoroutineHandle refresher;
        private static void WaitingForPlayers()
        {
            UpdateTip();
            Scp.Clear();
            if (refresher.IsRunning)
            {
                _ = Timing.KillCoroutines(refresher);
            }
            refresher = Timing.RunCoroutine(Refresher());
        }
        private static void Died(PlayerDeathEventArgs ev)
        {
            Player player = Player.Get(ev.Player.ReferenceHub);
            if (player == null)
            {
                return;
            }

            if (Scp.Contains(player))
            {
                RemoveScp(player);
            }
            PlayerManagerDisplayKitHUD.ClearCacheForPlayer(player);
        }

        private static void Left(PlayerLeftEventArgs ev)
        {
            Player player = Player.Get(ev.Player.ReferenceHub);
            if (player == null)
            {
                return;
            }

            if (Scp.Contains(player))
            {
                RemoveScp(player);
            }
            PlayerManagerDisplayKitHUD.ClearCacheForPlayer(player);
        }

        private static void AddScp(Player player, RoleTypeId role)
        {
            if (Scp.Contains(player))
            {
                return;
            }

            _ = Scp.Add(player);
        }

        private static void RemoveScp(Player player)
        {
            if (!Scp.Contains(player))
            {
                return;
            }

            _ = Scp.Remove(player);
        }
        public static IEnumerator<float> Refresher()
        {
            while (true)
            {
                try
                {
                    if (Scp914q.Count != 0)
                    {
                        int max = 6;
                        if (Scp914q.Count > max)
                        {
                            while (Scp914q.Count > max)
                            {
                                _ = Scp914q.Dequeue();
                            }
                        }

                        string t = "";
                        while (Scp914q.TryDequeue(out (Player p, Scp914KnobSetting knob, bool act) k))
                        {
                            string trans = k.knob switch
                            {
                                Scp914KnobSetting.Rough => "超粗",
                                Scp914KnobSetting.Coarse => "粗加",
                                Scp914KnobSetting.OneToOne => "1:1",
                                Scp914KnobSetting.Fine => "精加",
                                Scp914KnobSetting.VeryFine => "超精",
                                _ => ""
                            };
                            t += $"<size=22>{(k.act ? $"<color=green>{k.p.Nickname} 激活了914 模式:<color=yellow>{trans}" : "")}</color></size>\n";
                        }
                        Scp914Str = (t, Time.time);
                    }
                    if (Time.time - Scp914Str.startTime > 15f)
                    {
                        Scp914Str = ("", 0f);
                    }
                }
                catch (Exception e)
                {
                    Logger.Error(e);
                }
                yield return Timing.WaitForSeconds(0.2f);
            }
        }
        public static string CurrentTip = "";
        public static int ntfReinforceCount = 0;
        public static int ChaosReinforceCount = 0;

        public static int GetWaveCount(Player player)
        {
            try { return player.IsNTF ? ntfWave : ChaosCount; }
            catch { return 0; }
        }
        public static (string str, float startTime) Scp914Str = ("", 0f);

        public static void InteractingElevator(PlayerInteractingElevatorEventArgs ev)
        {
            Player player = Player.Get(ev.Player.ReferenceHub);
            if (ev.IsAllowed && ev.Elevator != null && player != null && ev.Elevator.IsReady)
            {
                _ = ElevatorInteractions.RemoveAll(x => x.Interactor == player && (Time.time - x.InteractTime) < 0.3f);
                ElevatorInteractions.Add(new ElevatorInteractInfo { InteractAt = player.Position, Interactor = player, InteractTime = Time.time });
            }
        }

        public static void ChangingKnobSetting(Scp914KnobChangingEventArgs ev)
        {
            Player player = Player.Get(ev.Player.ReferenceHub);
            if (player != null)
            {
                Scp914q.Enqueue((player, ev.KnobSetting, false));
            }
        }

        public static void Activating(Scp914ActivatingEventArgs ev)
        {
            Player player = Player.Get(ev.Player.ReferenceHub);
            if (player != null)
            {
                Scp914q.Enqueue((player, ev.KnobSetting, true));
            }
        }
        public static void UpdateTip()
        {
            CurrentTip = PlayerManagementModule.Get().Config.tips.RandomItem();
        }
        public static void RespawnedTeam(WaveRespawnedEventArgs ev)
        {
            if (ev.Wave is LabApi.Features.Wrappers.MtfWave)
            {
                UpdateTip();
                ntfWave++;
            }
            else if (ev.Wave is LabApi.Features.Wrappers.ChaosWave)
            {
                UpdateTip();
                ChaosCount++;
            }
        }
    }
}
