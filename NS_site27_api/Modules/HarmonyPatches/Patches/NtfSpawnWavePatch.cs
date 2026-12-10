using HarmonyLib;
using LabApi.Features.Wrappers;
using NS_site27_api.Core;
using NS_site27_api.Modules.EventHandle;
using PlayerRoles;
using PlayerStatsSystem;
using Respawning.Waves;
using System.Linq;

namespace NS_site27_api.Modules.HarmonyPatches.Patches
{

    [HarmonyPatch(typeof(NtfSpawnWave))]
    public static class NtfSpawnWavePatch
    {
        [HarmonyPatch("PopulateQueue")]
        [HarmonyPostfix]
        public static void Postfix(System.Collections.Generic.Queue<RoleTypeId> queueToFill, int playersToSpawn)
        {
            queueToFill.Enqueue(RoleTypeId.NtfCaptain);
        }
    }
}
