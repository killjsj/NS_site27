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
        [HarmonyPatch("CheckPlayer", typeof(ReferenceHub))]
        [HarmonyTranspiler]
        public static IEnumerable<CodeInstruction> CheckPlayerTranspiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            List<CodeInstruction> codes = new(instructions);
            int rangeCallIndex = codes.FindIndex(code =>
                code.opcode == OpCodes.Call && code.operand is MethodInfo method && method.Name == "CheckRange");
            int muteCallIndex = codes.FindIndex(code =>
                code.opcode == OpCodes.Call && code.operand is MethodInfo method && method.Name == "IsMuted");

            if (rangeCallIndex < 0 || rangeCallIndex + 1 >= codes.Count || muteCallIndex < 2
                || !(codes[rangeCallIndex + 1].opcode == OpCodes.Brtrue || codes[rangeCallIndex + 1].opcode == OpCodes.Brtrue_S)
                || codes[rangeCallIndex + 1].operand is not Label rangeSuccessLabel
                || codes[muteCallIndex - 2].opcode != OpCodes.Ldarg_1
                || codes[muteCallIndex - 1].opcode != OpCodes.Ldc_I4_1)
            {
                return codes;
            }

            int rangeSuccessIndex = codes.FindIndex(code => code.labels.Contains(rangeSuccessLabel));
            if (rangeSuccessIndex < 0)
            {
                return codes;
            }

            Label muteCheckLabel = generator.DefineLabel();
            codes[muteCallIndex - 2].labels.Add(muteCheckLabel);

            CodeInstruction authorizationCheck = new(OpCodes.Ldarg_1);
            authorizationCheck.labels.AddRange(codes[rangeSuccessIndex].labels);
            authorizationCheck.blocks.AddRange(codes[rangeSuccessIndex].blocks);
            codes[rangeSuccessIndex].labels.Clear();
            codes[rangeSuccessIndex].blocks.Clear();

            codes.InsertRange(rangeSuccessIndex, new[]
            {
                authorizationCheck,
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(IntercomPatch), nameof(IsAuthorizedScp079))),
                new CodeInstruction(OpCodes.Brtrue, muteCheckLabel),
            });

            return codes;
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
