using CommandSystem;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core;
using NS_site27_api.Modules.SettingManagement;
using PlayerRoles;
using PlayerStatsSystem;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using YamlDotNet.Serialization;

namespace NS_site27_api.Modules.ScpImprovement
{
    public class Scp049ControlConfig : ModuleConfigBase
    {
        [YamlMember(Description = "每个 SCP-049 最多同时控制的僵尸数量")]
        public int MaxBots { get; set; } = 3;

        [YamlMember(Description = "生成僵尸的默认按键")]
        public KeyCode SpawnKey { get; set; } = KeyCode.Mouse1;

        [YamlMember(Description = "指挥僵尸的默认按键")]
        public KeyCode CommandKey { get; set; } = KeyCode.Mouse2;

        [YamlMember(Description = "僵尸存在时间（秒），0 = 不自动消失")]
        public float BotLifetime { get; set; } = 60f;

        [YamlMember(Description = "生成按键设置 ID")]
        public int SpawnSettingId { get; set; } = 64001;

        [YamlMember(Description = "指挥按键设置 ID")]
        public int CommandSettingId { get; set; } = 64002;
    }

    public class Scp049ControlModule : ModuleBase<Scp049ControlConfig>
    {
        public override string ModuleName => "Scp049Control";

        public static Scp049ControlModule Instance { get; private set; }
        public static readonly Dictionary<Player, List<BetterZombie>> Bots = new();
        private static readonly Dictionary<Player, float> SpawnCooldowns = new();
        private static readonly Dictionary<Player, float> CommandCooldowns = new();

        private KeybindSetting _spawnSetting;
        private KeybindSetting _commandSetting;

        public override void OnEnable()
        {
            Instance = this;
            _spawnSetting = new KeybindSetting(
                Config.SpawnSettingId,
                "SCP-049 生成僵尸",
                Config.SpawnKey,
                false,
                false,
                "按下后生成一只受你控制的僵尸",
                byte.MaxValue,
                null,
                OnSpawnKey);

            _commandSetting = new KeybindSetting(
                Config.CommandSettingId,
                "SCP-049 指挥僵尸",
                Config.CommandKey,
                false,
                false,
                "指向目标/位置，按下后指挥所有僵尸",
                byte.MaxValue,
                null,
                OnCommandKey);

            PlayerEvents.ChangingRole += OnChangingRole;
            PlayerEvents.Left += OnLeft;
            PlayerStats.OnAnyPlayerDamaged += OnPlayerDamaged;
            ServerEvents.RoundEnded += OnRoundEnded;
        }

        public override void OnDisable()
        {
            PlayerEvents.ChangingRole -= OnChangingRole;
            PlayerEvents.Left -= OnLeft;
            PlayerStats.OnAnyPlayerDamaged -= OnPlayerDamaged;
            ServerEvents.RoundEnded -= OnRoundEnded;

            foreach (List<BetterZombie> list in Bots.Values)
            {
                foreach (BetterZombie bot in list)
                {
                    bot?.DestroyZombie();
                }
            }

            Bots.Clear();
            SpawnCooldowns.Clear();
            CommandCooldowns.Clear();
            SettingManager manager = SettingManager.Instance;
            if (manager != null && _spawnSetting != null)
            {
                foreach (Player player in Player.List.ToArray())
                {
                    manager.UnregisterForPlayer(player, _spawnSetting);
                    manager.UnregisterForPlayer(player, _commandSetting);
                }
            }

            _spawnSetting = null;
            _commandSetting = null;
            Instance = null;
        }

        private static void OnPlayerDamaged(ReferenceHub victim, DamageHandlerBase handler)
        {
            if (handler is not Scp049DamageHandler { DamageSubType: Scp049DamageHandler.AttackType.Scp0492 } bite)
                return;

            var attacker = bite.Attacker.Hub;
            if (attacker == null || !attacker.IsDummy) return;

            foreach (var pair in Bots)
            {
                foreach (var bot in pair.Value)
                {
                    if (bot?.Zombie == null || bot.Zombie.ReferenceHub != attacker) continue;
                    if (!pair.Key.IsDestroyed && pair.Key.Role == RoleTypeId.Scp049)
                        pair.Key.SendHitMarker(0.7f);
                    return;
                }
            }
        }

        private static void OnSpawnKey(Player player, SettingBase setting)
        {
            if (player == null || setting is not KeybindSetting keybind || !keybind.IsPressed)
            {
                return;
            }

            _ = TrySpawnBot(player, out _);
        }

        internal static bool TrySpawnBot(Player player, out string response)
        {
            if (Instance == null || player == null || player.Role != RoleTypeId.Scp049 || !player.IsAlive)
            {
                response = "仅存活的 SCP-049 可以生成僵尸。";
                return false;
            }

            if (IsOnCooldown(SpawnCooldowns, player, out float cooldownRemaining))
            {
                response = $"冷却中，还需 {cooldownRemaining:F1} 秒";
                return false;
            }

            if (!Bots.TryGetValue(player, out List<BetterZombie> list))
            {
                list = new List<BetterZombie>();
                Bots[player] = list;
            }

            if (GetCurrentMaxBot(player, list) <= 0)
            {
                response = "僵尸数量已达控制上限。";
                player.SendHint("<size=24><color=red>僵尸数量已达控制上限</color></size>", 3f);
                return false;
            }

            BetterZombie bot = BetterZombie.Create(player);
            if (bot == null)
            {
                response = "僵尸生成失败。";
                return false;
            }

            list.Add(bot);
            SpawnCooldowns[player] = Time.time + 0.5f;
            int remainingBots = GetCurrentMaxBot(player, list);
            int currentBots = Instance.Config.MaxBots - remainingBots;
            response = $"已生成僵尸 ({currentBots}/{Instance.Config.MaxBots})。";
            player.SendHint($"<size=22><color=#07CDC6>已生成僵尸 ({currentBots}/{Instance.Config.MaxBots})</color></size>", 3f);

            if (Instance.Config.BotLifetime > 0f)
            {
                float lifetime = Instance.Config.BotLifetime;
                _ = Timing.CallDelayed(lifetime, () =>
                {
                    if (Bots.TryGetValue(player, out List<BetterZombie> current) && current.Remove(bot))
                    {
                        bot.DestroyZombie();
                    }
                });
            }

            return true;
        }

        private static int GetCurrentMaxBot(Player player, List<BetterZombie> list)
        {
            if (Instance == null || player == null || list == null)
            {
                return 0;
            }

            int currentBots = list.Count(bot =>
                bot != null
                && bot.Owner == player
                && bot.Zombie != null
                && bot.Zombie.GameObject != null
                && bot.Zombie.Role == RoleTypeId.Scp0492);

            return Math.Max(0, Instance.Config.MaxBots - currentBots);
        }

        private static void OnCommandKey(Player player, SettingBase setting)
        {
            if (player == null || setting is not KeybindSetting keybind || !keybind.IsPressed)
            {
                return;
            }

            _ = TryCommandBots(player, out _);
        }

        internal static bool TryCommandBots(Player player, out string response)
        {
            if (Instance == null || player == null || player.Role != RoleTypeId.Scp049 || !player.IsAlive)
            {
                response = "仅存活的 SCP-049 可以指挥僵尸。";
                return false;
            }

            if (IsOnCooldown(CommandCooldowns, player, out float cooldownRemaining))
            {
                response = $"冷却中，还需 {cooldownRemaining:F1} 秒";
                return false;
            }

            if (!Bots.TryGetValue(player, out List<BetterZombie> list) || list.Count == 0)
            {
                response = "你没有可指挥的僵尸。";
                return false;
            }

            Ray ray = new(player.Camera.position + (player.Camera.forward * 0.8f), player.Camera.forward);
            if (!Physics.Raycast(ray, out RaycastHit hit, 45f, LayerMask.GetMask("Default", "Hitbox", "Glass", "CCTV", "Door")))
            {
                response = "未找到可指挥的目标或位置。";
                return false;
            }

            if (hit.collider.TryGetComponent(out HitboxIdentity hitbox))
            {
                Player target = Player.Get(hitbox.TargetHub);
                if (target == null || target.IsDestroyed || !target.IsAlive ||
                    !HitboxIdentity.IsEnemy(player.ReferenceHub, target.ReferenceHub))
                {
                    response = "不能将僵尸指向该目标。";
                    return false;
                }

                foreach (BetterZombie bot in list)
                {
                    bot?.LockTo(target);
                }

                response = $"僵尸目标：{target.Nickname}";
                player.SendHint($"<size=22><color=#FF9999>僵尸目标: {target.Nickname}</color></size>", 2f);
            }
            else
            {
                foreach (BetterZombie bot in list)
                {
                    bot?.MoveToPosition(hit.point);
                }

                response = "僵尸已前往标记位置。";
                player.SendHint("<size=22><color=#07CDC6>僵尸前往标记位置</color></size>", 2f);
            }

            CommandCooldowns[player] = Time.time + 0.5f;
            return true;
        }

        private static bool IsOnCooldown(Dictionary<Player, float> cooldowns, Player player, out float remaining)
        {
            remaining = 0f;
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

        private static void OnChangingRole(PlayerChangingRoleEventArgs ev)
        {
            if (ev.Player == null)
            {
                return;
            }

            SpawnCooldowns.Remove(ev.Player);
            CommandCooldowns.Remove(ev.Player);
            if (ev.OldRole.RoleTypeId == RoleTypeId.Scp049 && ev.NewRole != RoleTypeId.Scp049)
            {
                DestroyBots(ev.Player);
            }

            SettingManager manager = SettingManager.Instance;
            if (manager == null)
            {
                return;
            }

            if (ev.NewRole == RoleTypeId.Scp049)
            {
                manager.RegisterForPlayer(ev.Player, Instance._spawnSetting);
                manager.RegisterForPlayer(ev.Player, Instance._commandSetting);
            }
            else
            {
                manager.UnregisterForPlayer(ev.Player, Instance._spawnSetting);
                manager.UnregisterForPlayer(ev.Player, Instance._commandSetting);
            }
        }

        private static void OnLeft(PlayerLeftEventArgs ev)
        {
            if (ev.Player != null)
            {
                SpawnCooldowns.Remove(ev.Player);
                CommandCooldowns.Remove(ev.Player);
                DestroyBots(ev.Player);
            }
        }

        private static void OnRoundEnded(LabApi.Events.Arguments.ServerEvents.RoundEndedEventArgs ev)
        {
            foreach (List<BetterZombie> list in Bots.Values)
            {
                foreach (BetterZombie bot in list)
                {
                    bot?.DestroyZombie();
                }
            }

            Bots.Clear();
        }

        private static void DestroyBots(Player owner)
        {
            if (!Bots.TryGetValue(owner, out List<BetterZombie> list))
            {
                return;
            }

            foreach (BetterZombie bot in list)
            {
                bot?.DestroyZombie();
            }

            _ = Bots.Remove(owner);
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public class Scp049SpawnCommand : ICommand
    {
        public string Command => "049spawn";

        public string[] Aliases => new[] { "049s" };

        public string Description => "生成一只受你控制的僵尸";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            return Scp049ControlModule.TrySpawnBot(Player.Get(sender), out response);
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public class Scp049CommandBotsCommand : ICommand
    {
        public string Command => "049command";

        public string[] Aliases => new[] { "049c" };

        public string Description => "指挥僵尸前往准星指向的目标或位置";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            return Scp049ControlModule.TryCommandBots(Player.Get(sender), out response);
        }
    }
}
