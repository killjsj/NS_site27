using CentralAuth;
using GameCore;
using HarmonyLib;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MEC;
using Mirror;
using NS_site27_api.Core;
using PlayerRoles;
using PlayerRoles.PlayableScps.Trackers;
using RoundRestarting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using static RoundSummary;

namespace NS_site27_api.Modules.ExiledThings
{
    public class Round_IgnoredPlayer : ModuleBase<NullModuleConfig>
    {
        public static HashSet<ReferenceHub> IgnoredPlayers = new();

        public override string ModuleName => "ExiledThings_Round_IgnoredPlayer";
        public static void RestartRound()
        {
            IgnoredPlayers.Clear();
        }
        public override void OnDisable()
        {
            ServerEvents.RoundRestarted -= RestartRound;
        }

        public override void OnEnable()
        {
            ServerEvents.RoundRestarted += RestartRound;
        }
    }

//    [HarmonyPatch]
//    internal static class RoundEnd
//    {
//        static Type exiledRound_cache = null;
//        static Type exiledRound
//        {
//            get
//            {
//                if (exiledRound_cache == null)
//                {
//                    Type exiledRound = AppDomain.CurrentDomain.GetAssemblies()
//    .Select(assembly => assembly.GetType("Exiled.API.Features.Round", false))
//    .FirstOrDefault(type => type != null);
//                    exiledRound_cache = exiledRound;
//                }
//                return exiledRound_cache;
//            }
//        }
//        static PropertyInfo exiledIgnoredPlayers_cache = null;
//        static PropertyInfo exiledIgnoredPlayers
//        {
//            get
//            {
//                if (exiledIgnoredPlayers_cache == null)
//                {
//                    PropertyInfo ignoredPlayers = exiledRound?.GetProperty("IgnoredPlayers", BindingFlags.Public | BindingFlags.Static);
//                    exiledIgnoredPlayers_cache = ignoredPlayers;
//                }
//                return exiledIgnoredPlayers_cache;
//            }
//        }
//        static PropertyInfo exiledLastClassList_cache = null;
//        static PropertyInfo exiledLastClassList
//        {
//            get
//            {
//                if (exiledLastClassList_cache == null)
//                {
//                    var p = exiledRound?.GetProperty("LastClassList", BindingFlags.Public | BindingFlags.Static);
//                    exiledLastClassList_cache = p;
//                }
//                return exiledLastClassList_cache;
//            }
//        }

//#pragma warning disable SA1600 // Elements should be documented
//        private static MethodInfo TargetMethod()
//        {
//            return AccessTools.Method(typeof(RoundSummary), "_ProcessServerSideCode")
//                ?? throw new Exception("RoundSummary._ProcessServerSideCode method not found.");
//        }

//        private static bool Prefix(RoundSummary __instance, ref IEnumerator<float> __result)
//        {
//            __result = ProcessServerSideCode(__instance);
//            return false;
//        }

//        private static IEnumerator<float> ProcessServerSideCode(RoundSummary summary)
//        {
//            float startTime = Time.unscaledTime;
//            while (summary != null)
//            {
//                yield return Timing.WaitForSeconds(2.5f);
//                if (NetworkServer.active)
//                {
//                    AccessTools.Method(typeof(RoundSummary), "UpdateTargetCount")?.Invoke(summary, null);
//                }

//                if (!summary.IsRoundEnded)
//                {
//                    if (RoundSummary.RoundLock)
//                    {
//                        continue;
//                    }

//                    if (summary.KeepRoundOnOne && ReferenceHub.AllHubs.Count(x => x.authManager.InstanceMode != ClientInstanceMode.DedicatedServer) < 2)
//                    {
//                        continue;
//                    }

//                    if (!RoundSummary.RoundInProgress() || Time.unscaledTime - startTime < 15f)
//                    {
//                        continue;
//                    }
//                }

//                SumInfo_ClassList newList = default;
//                foreach (ReferenceHub hub in ReferenceHub.AllHubs)
//                {
//                    if (IsIgnored(hub))
//                    {
//                        continue;
//                    }

//                    switch (hub.GetTeam())
//                    {
//                        case Team.SCPs:
//                            if (hub.GetRoleId() == RoleTypeId.Scp0492)
//                            {
//                                newList.zombies++;
//                            }
//                            else
//                            {
//                                newList.scps_except_zombies++;
//                            }
//                            break;
//                        case Team.FoundationForces:
//                            newList.mtf_and_guards++;
//                            break;
//                        case Team.ChaosInsurgency:
//                            newList.chaos_insurgents++;
//                            break;
//                        case Team.Scientists:
//                            newList.scientists++;
//                            break;
//                        case Team.ClassD:
//                            newList.class_ds++;
//                            break;
//                        case Team.Flamingos:
//                            newList.flamingos++;
//                            break;
//                    }
//                }

//                yield return float.NegativeInfinity;
//                newList.warhead_kills = AlphaWarheadController.Detonated ? AlphaWarheadController.Singleton.WarheadKills : -1;
//                SetExiledLastClassList(newList);
//                yield return float.NegativeInfinity;

//                int foundation = newList.mtf_and_guards + newList.scientists;
//                int chaos = newList.chaos_insurgents + newList.class_ds;
//                int scps = newList.scps_except_zombies + newList.zombies;
//                int escapedClassD = newList.class_ds + RoundSummary.EscapedClassD;
//                int escapedScientists = newList.scientists + RoundSummary.EscapedScientists;
//                int flamingos = newList.flamingos;
//                AccessTools.Property(typeof(RoundSummary), "SurvivingSCPs")?.SetValue(null, newList.scps_except_zombies);

//                int activeTeams = 0;
//                if (foundation > 0) activeTeams++;
//                if (chaos > 0) activeTeams++;
//                if (scps > 0) activeTeams++;
//                if (flamingos > 0) activeTeams++;
//                if (summary.ExtraTargets > 0) activeTeams++;

//                summary.IsRoundEnded = activeTeams <= 1;
//                var conditionsEvent = new RoundEndingConditionsCheckEventArgs(summary.IsRoundEnded);
//                ServerEvents.OnRoundEndingConditionsCheck(conditionsEvent);
//                summary.IsRoundEnded = conditionsEvent.CanEnd;

//                if (!summary.IsRoundEnded)
//                {
//                    continue;
//                }

//                float classDEscapedRatio = summary.classlistStart.class_ds == 0 ? 0f : (float)escapedClassD / summary.classlistStart.class_ds;
//                float scientistsEscapedRatio = summary.classlistStart.scientists == 0 ? 1f : (float)escapedScientists / summary.classlistStart.scientists;
//                var leadingTeam = GetLeadingTeam(foundation, chaos, scps, flamingos);

//                var endingEvent = new RoundEndingEventArgs(leadingTeam);
//                ServerEvents.OnRoundEnding(endingEvent);
//                summary.IsRoundEnded = endingEvent.IsAllowed;
//                leadingTeam = endingEvent.LeadingTeam;
//                if (!summary.IsRoundEnded)
//                {
//                    continue;
//                }

//                RoundSummary.RoundEnded onRoundEnded = AccessTools.Field(typeof(RoundSummary), "OnRoundEnded")?.GetValue(null) as RoundSummary.RoundEnded;
//                onRoundEnded?.Invoke(leadingTeam, newList);

//                AccessTools.Field("FriendlyFireConfig:PauseDetector")?.SetValue(null, true);
//                string log = $"Round finished! Anomalies: {scps} | Chaos: {chaos} | Facility Forces: {foundation} | D escaped percentage: {classDEscapedRatio} | S escaped percentage: {scientistsEscapedRatio}.";
//                global::GameCore.Console.AddLog(log, Color.gray, false, ConsoleLogType.Log);
//                ServerLogs.AddLog(ServerLogs.Modules.GameLogic, log, ServerLogs.ServerLogType.GameEvent, false);

//                yield return Timing.WaitForSeconds(1.5f);
//                var endedEvent = new RoundEndedEventArgs(leadingTeam);
//                ServerEvents.OnRoundEnded(endedEvent);

//                int restartTime = Mathf.Clamp(ConfigFile.ServerConfig.GetInt("auto_round_restart_time", 10), 5, 1000);
//                if (summary != null && endedEvent.ShowSummary)
//                {
//                    AccessTools.Method(typeof(RoundSummary), "RpcShowRoundSummary")?.Invoke(summary, new object[]
//                    {
//                        summary.classlistStart,
//                        newList,
//                        leadingTeam,
//                        RoundSummary.EscapedClassD,
//                        RoundSummary.EscapedScientists,
//                        RoundSummary.KilledBySCPs,
//                        restartTime,
//                        (int)RoundStart.RoundLength.TotalSeconds,
//                    });
//                }

//                IEnumerator<float> restartCoroutine = AccessTools.Method(typeof(RoundSummary), "InitiateRoundEnd")?.Invoke(summary, new object[] { restartTime }) as IEnumerator<float>;
//                if (restartCoroutine != null)
//                {
//                    CoroutineHandle handle = Timing.RunCoroutine(restartCoroutine, Segment.FixedUpdate);
//                    AccessTools.Field(typeof(RoundSummary), "_roundEndCoroutine")?.SetValue(summary, handle);
//                    yield return Timing.WaitUntilDone(handle);
//                }
//            }
//        }

//        private static RoundSummary.LeadingTeam GetLeadingTeam(int foundation, int chaos, int scps, int flamingos)
//        {
//            bool hasFoundation = foundation > 0;
//            bool hasChaos = chaos > 0;
//            bool hasScps = scps > 0;
//            bool hasFlamingos = flamingos > 0;
//            RoundSummary.LeadingTeam leadingTeam = RoundSummary.LeadingTeam.Draw;
//            if (hasFoundation)
//            {
//                leadingTeam = RoundSummary.EscapedScientists >= RoundSummary.EscapedClassD
//                    ? RoundSummary.LeadingTeam.FacilityForces
//                    : RoundSummary.LeadingTeam.Draw;
//            }
//            else if (hasScps)
//            {
//                leadingTeam = RoundSummary.EscapedClassD > RoundSummary.SurvivingSCPs
//                    ? RoundSummary.LeadingTeam.ChaosInsurgency
//                    : RoundSummary.SurvivingSCPs > RoundSummary.EscapedScientists
//                        ? RoundSummary.LeadingTeam.Anomalies
//                        : RoundSummary.LeadingTeam.Draw;
//            }
//            else if (hasChaos)
//            {
//                leadingTeam = RoundSummary.EscapedClassD >= RoundSummary.EscapedScientists
//                    ? RoundSummary.LeadingTeam.ChaosInsurgency
//                    : RoundSummary.LeadingTeam.Draw;
//            }
//            else if (hasFlamingos)
//            {
//                leadingTeam = RoundSummary.LeadingTeam.Flamingos;
//            }

//            return leadingTeam;
//        }

//        public static bool IsIgnored(ReferenceHub hub)
//        {
//            if (Round_IgnoredPlayer.IgnoredPlayers.Contains(hub))
//            {
//                return true;
//            }
//            return exiledIgnoredPlayers?.GetValue(null) is IEnumerable<ReferenceHub> players && players.Contains(hub);
//        }

//        private static void SetExiledLastClassList(SumInfo_ClassList list)
//        {
//            exiledLastClassList?.SetValue(null, list);
//        }
//    }
//    [HarmonyPatch(typeof(LastHumanTracker), "TryGetLastTarget")]
//    public class LastTarget
//    {
//        public static bool TryGetLastTarget_ff(out ReferenceHub lastTarget)
//        {
//            lastTarget = null;
//            int num = 0;
//            int num2 = 0;
//            foreach (ReferenceHub allHub in ReferenceHub.AllHubs.Where(x=>!Round_IgnoredPlayer.IgnoredPlayers.Contains(x)))
//            {
//                if (allHub.IsHuman())
//                {
//                    num++;
//                    lastTarget = allHub;
//                }
//                else if (allHub.IsSCP())
//                {
//                    num2++;
//                }
//            }

//            if (num == 1)
//            {
//                return num2 > 0;
//            }

//            return false;
//        }
//        [HarmonyPrefix]
//        public static bool Prefix(out ReferenceHub lastTarget,ref bool __result)
//        {
//            var r = TryGetLastTarget_ff(out lastTarget);
//            __result = r;
//            return !r;
//        }
//    }
}
