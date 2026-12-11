using HarmonyLib;
using LabApi.Features.Wrappers;
using NS_site27_api.Modules.PlayerManagement;
using PlayerRoles;
using PlayerRoles.FirstPersonControl;
using PlayerRoles.Voice;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace NS_site27_api.Modules.HarmonyPatches.Patches
{
    [HarmonyPatch(typeof(FpcStateProcessor))]
    public static class FpcStateProcessorPatch
    {
        private static readonly PropertyInfo hubField = typeof(FpcStateProcessor).GetProperty("Hub", BindingFlags.NonPublic | BindingFlags.Instance);
        [HarmonyPatch("get_ServerUseRate")]
        [HarmonyPrefix]
        public static bool Prefix(FpcStateProcessor __instance, ref float __result)
        {
            ReferenceHub hub = (ReferenceHub)hubField?.GetValue(__instance);
            if (hub != null)
            {
                var role = hub.roleManager.CurrentRole.RoleTypeId;
                if (role is RoleTypeId.Scp939 or RoleTypeId.Scp106)
                {
                    return true;
                }
            }

            __result = 0;
            return false;
        }
    }


    [HarmonyPatch(typeof(PlayerRoles.Voice.Intercom))]
    public class IntercomPatch
    {
        private static readonly MethodInfo CheckRangeMethod = AccessTools.Method(typeof(Intercom), "CheckRange", new[] { typeof(ReferenceHub) });

        [HarmonyPatch("CheckPlayer", typeof(ReferenceHub))]
        [HarmonyPrefix]
        public static bool Prefix(Intercom __instance, ReferenceHub hub, ref bool __result)
        {
            if (IsAuthorizedScp(__instance, hub))
            {
                __result = true;
                return false;
            }
            return true;
        }

        public static bool IsAuthorizedScp(Intercom intercom, ReferenceHub hub)
        {
            if (IsAuthorizedScp079(hub))
            {
                return true;
            }

            Player player = hub == null ? null : Player.Get(hub);
            return player != null
                && ScpToPlayerChat.TalkTohumanScp.Contains(player)
                && intercom != null
                && CheckRangeMethod != null
                && (bool)CheckRangeMethod.Invoke(intercom, new object[] { hub });
        }

        public static bool IsAuthorizedScp079(ReferenceHub hub)
        {
            return hub != null
                && hub.roleManager.CurrentRole.RoleTypeId == RoleTypeId.Scp079
                && ScpToPlayerChat.Scp079AllowIntercom.Contains(hub);
        }
    }
    [HarmonyPatch(typeof(CharacterClassManager))]
    public static class CharacterClassManagerPatch
    {
        [HarmonyPatch("ForceRoundStart")]
        [HarmonyPrefix]
        public static bool Prefix()
        {
            foreach (Player item in Player.List)
            {
                if (item.Role != RoleTypeId.Overwatch)
                {
                    item.ReferenceHub.roleManager.ServerSetRole(RoleTypeId.Spectator, RoleChangeReason.RoundStart);
                }
            }
            return true;
        }
    }
}
