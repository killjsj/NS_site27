using HarmonyLib;
using Logger = LabApi.Features.Console.Logger;
using PlayerRoles.Ragdolls;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace NS_site27_api.Modules.HarmonyPatches.Patches
{
    [HarmonyPatch]
    internal static class RagdollPatch
    {
        private static MethodBase TargetMethod() => AccessTools.DeclaredMethod(
            typeof(AutoHumanRagdoll), "CreateNewFromSourceModel", new[] { typeof(GameObject) });

        private static bool Prepare()
        {
            if (TargetMethod() != null) return true;
            Logger.Warn("Skipping ragdoll optimization: CreateNewFromSourceModel was not found.");
            return false;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var setter = AccessTools.PropertySetter(typeof(SkinnedMeshRenderer),
                nameof(SkinnedMeshRenderer.updateWhenOffscreen));
            var code = new List<CodeInstruction>(instructions);
            for (int i = 1; i < code.Count; i++)
            {
                if (code[i - 1].opcode != OpCodes.Ldc_I4_1 || !code[i].Calls(setter)) continue;

                // Keep the original labels and exception blocks. Only change the setter argument.
                code[i - 1].opcode = OpCodes.Ldc_I4_0;
                return code;
            }

            Logger.Warn("Ragdoll updateWhenOffscreen = true was not found. Leaving the method unchanged.");
            return code;
        }
    }
}
