using HarmonyLib;
using NS_site27_api.Core;
using PlayerRoles;
using Respawning;
using Respawning.Objectives;
using Respawning.Waves;
using YamlDotNet.Serialization;

namespace NS_site27_api.Modules.ScpImprovement
{
    public class ScpRespawnConfig : ModuleConfigBase
    {
        [YamlMember(Description = "启用票数/刷新时间调整")]
        public bool Enable { get; set; } = true;

        [YamlMember(Description = "票数积分倍率（1.5 = 原来的1.5倍）")]
        public float TokenMultiplier { get; set; } = 1.5f;

        [YamlMember(Description = "旁观者界面提示")]
        public string SpecHint { get; set; } = "票数积分×1.5，敌方阵营刷新时间缩短";
    }

    public class ScpRespawnModule : ModuleBase<ScpRespawnConfig>
    {
        public override string ModuleName => "ScpRespawn";

        public static ScpRespawnModule Instance { get; private set; }

        public override void OnEnable()
        {
            Instance = this;
        }

        public override void OnDisable()
        {
            Instance = null;
        }

        public static PlayerRoles.Faction GetEnemy(PlayerRoles.Faction faction)
        {
            return faction switch
            {
                PlayerRoles.Faction.FoundationStaff => PlayerRoles.Faction.FoundationEnemy,
                PlayerRoles.Faction.FoundationEnemy => PlayerRoles.Faction.FoundationStaff,
                _ => faction,
            };
        }
    }

    [HarmonyPatch(typeof(ObjectiveFootprintBase), "ServerWriteRpc")]
    internal static class ObjectiveFootprintPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ObjectiveFootprintBase __instance)
        {
            ScpRespawnConfig config = ScpRespawnModule.Instance?.Config;
            if (config == null || !config.Enable)
            {
                return;
            }

            __instance.InfluenceReward *= config.TokenMultiplier;
        }
    }

    [HarmonyPatch(typeof(FactionObjectiveBase), "GrantInfluence")]
    internal static class FactionObjectiveGrantPatch
    {
        [HarmonyPrefix]
        private static void Prefix(ref float __1)
        {
            ScpRespawnConfig config = ScpRespawnModule.Instance?.Config;
            if (config == null || !config.Enable)
            {
                return;
            }

            __1 *= config.TokenMultiplier;
        }
    }

    [HarmonyPatch(typeof(FactionObjectiveBase), "ReduceTimer")]
    internal static class FactionObjectiveTimerPatch
    {
        [HarmonyPrefix]
        private static void Prefix(ref PlayerRoles.Faction __0, ref float __1)
        {
            ScpRespawnConfig config = ScpRespawnModule.Instance?.Config;
            if (config == null || !config.Enable)
            {
                return;
            }

            __0 = ScpRespawnModule.GetEnemy(__0);
        }
    }
}
