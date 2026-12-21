using HarmonyLib;
using LabApi.Events;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.WarheadEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MapGeneration.Distributors;
using MEC;
using NS_site27_api.Core;
using NS_site27_api.Modules.MessageModule;
using NS_site27_api.Modules.SettingManagement;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp079;
using PlayerRoles.PlayableScps.Scp079.Cameras;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using YamlDotNet.Serialization;

namespace NS_site27_api.Modules.ScpImprovement
{
    public class Scp079Config : ModuleConfigBase
    {
        [YamlMember(Description = "按存活人类数量提高电力回复")]
        public bool EnableRegenByPlayers { get; set; } = true;

        [YamlMember(Description = "每名人类增加的电力回复倍率")]
        public float RegenPerPlayer { get; set; } = 0.08f;

        [YamlMember(Description = "最大电力回复倍率")]
        public float MaxMultiplier { get; set; } = 2.5f;

        [YamlMember(Description = "启动人数限制（0 = 不限制）")]
        public int MinPlayers { get; set; } = 7;

        [YamlMember(Description = "开局强化")]
        public bool EnableStartBuff { get; set; } = true;

        [YamlMember(Description = "开局授予经验（ServerGrantExperience）")]
        public int StartExperience { get; set; } = 200;

        [YamlMember(Description = "开局电量百分比")]
        public float StartAuxPercent { get; set; } = 0.5f;

        [YamlMember(Description = "重置电板按键")]
        public KeyCode ResetKey { get; set; } = KeyCode.R;

        [YamlMember(Description = "随机找人按键")]
        public KeyCode RandomFindKey { get; set; } = KeyCode.F;

        [YamlMember(Description = "重置电板按键设置 ID")]
        public int ResetSettingId { get; set; } = 64003;

        [YamlMember(Description = "随机找人按键设置 ID")]
        public int RandomFindSettingId { get; set; } = 64004;

        [YamlMember(Description = "重置电板按钮设置 ID")]
        public int ResetButtonId { get; set; } = 64005;

        [YamlMember(Description = "随机找人按钮设置 ID")]
        public int RandomFindButtonId { get; set; } = 64006;

        [YamlMember(Description = "每局最多重置次数")]
        public int MaxResetChances { get; set; } = 3;

        [YamlMember(Description = "重置电板冷却时间（秒）")]
        public float ResetCooldownSeconds { get; set; } = 70f;

        [YamlMember(Description = "随机找人冷却时间（秒）")]
        public float RandomFindCooldownSeconds { get; set; } = 20f;

        [YamlMember(Description = "每次重置消耗的电量比例")]
        public float ResetAuxCostPercent { get; set; } = 0.5f;

        [YamlMember(Description = "充能比例低于该值的发电机回退（0.45 = 45%）")]
        public float ResetMaxChargePercent { get; set; } = 0.45f;

        [YamlMember(Description = "低充能发电机回退到的充能比例（0.5 = 50%）")]
        public float ResetRevertToPercent { get; set; } = 0.5f;
    }
    [HarmonyPatch(typeof(MapGeneration.Distributors.EmergencyGenerator), "set_Activating")]
    public static class EmergencyGeneratorActivatingPatch
    {
        [HarmonyPostfix]
        public static void Postfix(ref bool ____forcedCountdown)
        {
            ____forcedCountdown = false;
        }
    }
    public class Scp079Module : ModuleBase<Scp079Config>
    {
        public override string ModuleName => "Scp079";

        public static Scp079Module Instance { get; private set; }
        public void OnDetonated(WarheadDetonatedEventArgs ev)
        {
            foreach (var item in ResetUsed.ToList())
            {
                if(item.Value >= Config.MaxResetChances)
                {
                    continue;
                }
                ResetUsed[item.Key] = Config.MaxResetChances - 1;
            }
        }

        private static readonly Dictionary<Player, int> ResetUsed = new();
        private static readonly Dictionary<Player, float> ResetCooldowns = new();
        private static readonly Dictionary<Player, float> RandomFindCooldowns = new();

        private KeybindSetting _resetSetting;
        private KeybindSetting _randomFindSetting;
        private ButtonSetting _resetButton;
        private ButtonSetting _randomFindButton;

        public override void OnEnable()
        {
            Instance = this;
            _resetSetting = new KeybindSetting(
                Config.ResetSettingId,
                "重置电板",
                Config.ResetKey,
                false,
                false,
                "消耗一次机会，减 50% 电，关闭所有已开启发电机",
                byte.MaxValue,
                null,
                OnResetKey);

            _randomFindSetting = new KeybindSetting(
                Config.RandomFindSettingId,
                "随机找人",
                Config.RandomFindKey,
                false,
                false,
                "随机传送到一个存活玩家附近的摄像头",
                byte.MaxValue,
                null,
                OnRandomFindKey);

            _resetButton = new ButtonSetting(
                Config.ResetButtonId,
                "重置电板",
                "重置",
                0f,
                "消耗一次机会，减 50% 电，关闭所有已开启发电机",
                null,
                OnResetButton);

            _randomFindButton = new ButtonSetting(
                Config.RandomFindButtonId,
                "随机找人",
                "",
                0f,
                "随机传送到一个存活玩家附近的摄像头",
                null,
                OnRandomFindButton);

            PlayerEvents.ChangingRole += OnChangingRole;
            ServerEvents.RoundStarted += OnRoundStarted;
            WarheadEvents.Detonated += OnDetonated;
        }

        public override void OnDisable()
        {
            PlayerEvents.ChangingRole -= OnChangingRole;
            ServerEvents.RoundStarted -= OnRoundStarted;
            WarheadEvents.Detonated -= OnDetonated;
            ResetUsed.Clear();
            ResetCooldowns.Clear();
            RandomFindCooldowns.Clear();

            SettingManager manager = SettingManager.Instance;
            if (manager != null)
            {
                foreach (Player player in Player.List.ToArray())
                {
                    UnregisterPlayer(manager, player);
                }
            }

            _resetSetting = null;
            _randomFindSetting = null;
            _resetButton = null;
            _randomFindButton = null;
            Instance = null;
        }

        private void OnRoundStarted()
        {
            ResetUsed.Clear();
            ResetCooldowns.Clear();
            RandomFindCooldowns.Clear();
        }

        private void OnChangingRole(PlayerChangingRoleEventArgs ev)
        {
            if (ev.Player == null)
            {
                return;
            }

            ResetCooldowns.Remove(ev.Player);
            RandomFindCooldowns.Remove(ev.Player);
            SetKeys(ev.Player, ev.NewRole == RoleTypeId.Scp079);
            ResetUsed[ev.Player] = 0;

            if (!Config.EnableStartBuff || ev.NewRole != RoleTypeId.Scp079)
            {
                return;
            }

            _ = Timing.CallDelayed(0.5f, () =>
            {
                try
                {
                    if (ev.Player?.RoleBase is not Scp079Role role)
                    {
                        return;
                    }

                    if (role.SubroutineModule.TryGetSubroutine(out Scp079TierManager tier))
                    {
                        tier.ServerGrantExperience(Config.StartExperience, Scp079HudTranslation.ExpGainAdminCommand, RoleTypeId.None);
                    }

                    if (role.SubroutineModule.TryGetSubroutine(out Scp079AuxManager aux))
                    {
                        aux.CurrentAux = aux.MaxAux * Mathf.Clamp01(Config.StartAuxPercent);
                    }
                }
                catch (Exception ex)
                {
                    LabApi.Features.Console.Logger.Error($"[Scp079] start buff failed: {ex}");
                }
            });
        }

        private void SetKeys(Player player, bool register)
        {
            SettingManager manager = SettingManager.Instance;
            if (manager == null)
            {
                return;
            }

            if (register)
            {
                manager.RegisterForPlayer(player, _resetSetting);
                manager.RegisterForPlayer(player, _randomFindSetting);
                manager.RegisterForPlayer(player, _resetButton);
                manager.RegisterForPlayer(player, _randomFindButton);
            }
            else
            {
                UnregisterPlayer(manager, player);
            }
        }

        private void UnregisterPlayer(SettingManager manager, Player player)
        {
            if (_resetSetting != null) manager.UnregisterForPlayer(player, _resetSetting);
            if (_randomFindSetting != null) manager.UnregisterForPlayer(player, _randomFindSetting);
            if (_resetButton != null) manager.UnregisterForPlayer(player, _resetButton);
            if (_randomFindButton != null) manager.UnregisterForPlayer(player, _randomFindButton);
        }

        private static void OnResetKey(Player player, SettingBase setting)
        {
            if (player == null || setting is not KeybindSetting keybind || !keybind.IsPressed)
            {
                return;
            }

            if (TryResetGenerators(player, out string message))
            {
                player.AddHint("Scp079Reset", 3f, "重置电板", message);
            }
        }

        private static void OnRandomFindKey(Player player, SettingBase setting)
        {
            if (player == null || setting is not KeybindSetting keybind || !keybind.IsPressed)
            {
                return;
            }

            _ = TryRandomFind(player, out _);
        }

        private static void OnResetButton(Player player, SettingBase setting)
        {
            if (TryResetGenerators(player, out string message))
            {
                player?.AddHint("Scp079Reset", 3f, "重置电板", message);
            }
        }

        private static void OnRandomFindButton(Player player, SettingBase setting)
        {
            _ = TryRandomFind(player, out _);
        }

        public static int GetResetChancesLeft(Player player)
        {
            Scp079Config config = Instance?.Config;
            if (config == null || player == null)
            {
                return 0;
            }

            ResetUsed.TryGetValue(player, out int used);
            return Mathf.Max(0, config.MaxResetChances - used);
        }

        public static bool TryResetGenerators(Player player, out string message)
        {
            Scp079Config config = Instance?.Config;
            if (config == null)
            {
                message = "模块未启用";
                return false;
            }

            if (player == null || player.Role != RoleTypeId.Scp079 || !player.IsAlive || player.RoleBase is not Scp079Role role)
            {
                message = "仅079可用";
                return false;
            }

            if (IsOnCooldown(ResetCooldowns, player, config.ResetCooldownSeconds, out float cooldownRemaining))
            {
                message = $"冷却中，还需 {cooldownRemaining:F1} 秒";
                return false;
            }

            if (!role.SubroutineModule.TryGetSubroutine(out Scp079AuxManager aux))
            {
                message = "无法获取电量";
                return false;
            }

            ResetUsed.TryGetValue(player, out int used);
            if (used >= config.MaxResetChances)
            {
                message = "次数已用完";
                return false;
            }
            float cost = aux.MaxAux * Mathf.Clamp01(config.ResetAuxCostPercent);

            if (aux.CurrentAux < cost)
            {
                message = "电量不足";
                return false;
            }


            Generator[] generators = Generator.List
                .Where(g => g.Base != null &&
                            g.Activating &&
                            !g.Engaged)
                .ToArray();

            int closed = 0;
            int reset = 0;

            foreach (Generator generator in generators)
            {
                float total = generator.TotalActivationTime;
                short remaining = generator.RemainingTime;

                generator.Activating = false;
                closed++;

                if (total <= 0f)
                    continue;

                float ratio = remaining / total;

                if (ratio > Mathf.Clamp01(config.ResetMaxChargePercent))
                    continue;

                short target = (short)Mathf.Clamp(
                    Mathf.CeilToInt(
                        total * Mathf.Clamp01(config.ResetRevertToPercent)),
                    0f,
                    Mathf.Min(total, short.MaxValue));

                if (target <= remaining)
                    continue;

                generator.RemainingTime = target;
                reset++;
            }
            if (closed == 0)
            {
                message = $"无电板可关闭";
                return false;
            }
            aux.CurrentAux -= cost;
            ResetUsed[player] = used + 1;
            StartCooldown(ResetCooldowns, player, config.ResetCooldownSeconds);
            message = $"已关闭 {closed} 个电板 减缓 {reset} 个电板（剩余 {config.MaxResetChances - used - 1} 次）";
            return true;
        }

        public static bool TryRandomFind(Player player, out string message)
        {
            Scp079Config config = Instance?.Config;
            if (config == null)
            {
                message = "模块未启用";
                return false;
            }

            if (player == null || player.Role != RoleTypeId.Scp079 || !player.IsAlive || player.RoleBase is not Scp079Role role)
            {
                message = "仅079可用";
                return false;
            }

            if (IsOnCooldown(RandomFindCooldowns, player, config.RandomFindCooldownSeconds, out float cooldownRemaining))
            {
                message = $"冷却中，还需 {cooldownRemaining:F1} 秒";
                return false;
            }

            Player[] candidates = Player.ReadyList
                .Where(x => x != null && x.Role.IsHuman())
                .ToArray();

            if (candidates.Length == 0)
            {
                message = "没有可找的目标";
                return false;
            }

            float totalWeight = 0f;
            float[] weights = new float[candidates.Length];
            for (int i = 0; i < candidates.Length; i++)
            {
                int nearby = candidates.Count(x => Vector3.Distance(x.Position, candidates[i].Position) <= 12f);
                weights[i] = 1f / nearby;
                totalWeight += weights[i];
            }

            float pick = UnityEngine.Random.Range(0f, totalWeight);
            Player target = candidates[candidates.Length - 1];
            for (int i = 0; i < candidates.Length; i++)
            {
                pick -= weights[i];
                if (pick <= 0f)
                {
                    target = candidates[i];
                    break;
                }
            }

            if (!Scp079Camera.TryGetClosestCamera(target.Position, _ => true, out Scp079Camera camera) || camera == null)
            {
                message = "附近没有可用摄像头";
                return false;
            }

            role.CurrentCameraSync.SetCurrentCamera(camera);
            StartCooldown(RandomFindCooldowns, player, config.RandomFindCooldownSeconds);
            message = "已传送到目标附近";
            return true;
        }

        private static bool IsOnCooldown(Dictionary<Player, float> cooldowns, Player player, float cooldownSeconds, out float remaining)
        {
            remaining = 0f;
            if (cooldownSeconds <= 0f)
            {
                cooldowns.Remove(player);
                return false;
            }

            if (!cooldowns.TryGetValue(player, out float cooldownUntil))
            {
                return false;
            }

            remaining = cooldownUntil - Time.time;
            if (remaining > 0f)
            {
                return true;
            }

            cooldowns.Remove(player);
            remaining = 0f;
            return false;
        }

        private static void StartCooldown(Dictionary<Player, float> cooldowns, Player player, float cooldownSeconds)
        {
            if (cooldownSeconds > 0f)
            {
                cooldowns[player] = Time.time + cooldownSeconds;
            }
        }

        public static float GetRegenMultiplier()
        {
            Scp079Config config = Instance?.Config;
            if (config == null || !config.EnableRegenByPlayers)
            {
                return 1f;
            }

            if (config.MinPlayers > 0 && Player.ReadyList.Count(x=>x.IsHuman) < config.MinPlayers)
            {
                return 1f;
            }

            int humans = Player.ReadyList.Count(x => x != null && x.IsHuman);
            return Mathf.Min(config.MaxMultiplier, 1f + humans * config.RegenPerPlayer);
        }
    }

    [HarmonyPatch(typeof(Scp079AuxManager), "get_RegenSpeed")]
    internal static class Scp079RegenPatch
    {
        [HarmonyPostfix]
        public static void Postfix(ref float __result)
        {
            __result *= Scp079Module.GetRegenMultiplier();
        }
    }
}
