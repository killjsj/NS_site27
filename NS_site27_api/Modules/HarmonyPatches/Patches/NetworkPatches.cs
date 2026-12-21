using CentralAuth;
using HarmonyLib;
using LabApi.Features.Console;
using Mirror;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace NS_site27_api.Modules.HarmonyPatches.Patches
{
    [HarmonyPatch]
    public static class DedicatedServerDisconnectPatch
    {
        [HarmonyTargetMethods]
        public static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(NetworkConnectionToClient), nameof(NetworkConnectionToClient.Disconnect));
            yield return AccessTools.Method(typeof(NetworkConnectionToServer), nameof(NetworkConnectionToServer.Disconnect));
            yield return AccessTools.Method(typeof(LocalConnectionToClient), nameof(LocalConnectionToClient.Disconnect));
            yield return AccessTools.Method(typeof(LocalConnectionToServer), nameof(LocalConnectionToServer.Disconnect));
        }

        public static bool Prefix(NetworkConnection __instance)
        {
            if (__instance.connectionId != 0)
            {
                return true;
            }

            ReferenceHub hub = __instance.identity != null
                ? __instance.identity.GetComponent<ReferenceHub>()
                : null;

            if (hub != null && hub.Mode == ClientInstanceMode.DedicatedServer)
            {
                Logger.Info("Critical: attempted to disconnect the dedicated server pass_player.");
                return false;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(NetworkServer), "UnpackAndInvoke")]
    public static class HostDisconnectPatch
    {
        public static void Postfix(ref bool __result, NetworkConnectionToClient connection, NetworkReader reader, int channelId)
        {
            if (connection.connectionId != 0 || connection.identity == null)
            {
                return;
            }

            ReferenceHub hub = connection.identity.GetComponent<ReferenceHub>();
            if (hub != null && hub.Mode == ClientInstanceMode.DedicatedServer)
            {
                __result = true;
            }
        }
    }
}
