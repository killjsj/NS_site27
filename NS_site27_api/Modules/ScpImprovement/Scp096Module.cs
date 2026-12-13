using CustomPlayerEffects;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp096;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using YamlDotNet.Serialization;

namespace NS_site27_api.Modules.ScpImprovement
{
    public class Scp096Config : ModuleConfigBase
    {
        [YamlMember(Description = "启用血量移速加成")]
        public bool EnableLowHealthSpeed { get; set; } = true;

        [YamlMember(Description = "最大速度（m/s，100 血及以下）")]
        public float MaxSpeed { get; set; } = 5.4f;

        [YamlMember(Description = "低血量阈值")]
        public float LowHealthThreshold { get; set; } = 100f;

        [YamlMember(Description = "正常血量（达到后不再加成）")]
        public float NormalHealth { get; set; } = 1000f;

        [YamlMember(Description = "Enraged 时每名观察者额外移速倍率")]
        public float PerSpectatorBoost { get; set; } = 0.08f;

        [YamlMember(Description = "最大观察者加成人数")]
        public int MaxSpectators { get; set; } = 5;

        [YamlMember(Description = "移速启动人数限制（0 = 不限制）")]
        public int MinPlayers { get; set; } = 7;

        [YamlMember(Description = "回血：满血倍率")]
        public float RegenMinMultiplier { get; set; } = 1f;

        [YamlMember(Description = "回血：低血倍率")]
        public float RegenMaxMultiplier { get; set; } = 2.5f;

        [YamlMember(Description = "回血：低血阈值")]
        public float RegenLowHealth { get; set; } = 100f;

        [YamlMember(Description = "回血：正常血量")]
        public float RegenNormalHealth { get; set; } = 1500f;

        [YamlMember(Description = "回血：启用倍率的最低人数")]
        public int RegenMinPlayers { get; set; } = 6;
        [YamlMember(Description = "回血：每名玩家加成启用的最低人数(超出时 倍率为每多一个+RegenPerPlayer)")]

        public int RegenPerPlayerMinPlayers { get; set; } = 11;

        [YamlMember(Description = "回血：每名玩家加成")]
        public float RegenPerPlayer { get; set; } = 0.1f;

        [YamlMember(Description = "回血：人数加成上限max:（RegenMaxMultiplier * (1+RegenMaxPlayerBoost))")]
        public float RegenMaxPlayerBoost { get; set; } = 0.8f;

        [YamlMember(Description = "刷新间隔（秒）")]
        public float TickInterval { get; set; } = 0.5f;
    }

    public class Scp096Module : ModuleBase<Scp096Config>, IModifyHeal
    {
        public override string ModuleName => "Scp096";

        public static Scp096Module Instance { get; private set; }

        private CoroutineHandle _loop;

        public override void OnEnable()
        {
            Instance = this;
            HealModifiers.Register(this);
            _loop = Timing.RunCoroutine(Loop());
        }

        public override void OnDisable()
        {
            HealModifiers.Unregister(this);
            Instance = null;
            if (_loop.IsRunning)
            {
                Timing.KillCoroutines(_loop);
            }
        }

        public float GetHealMultiplier(Player player)
        {
            if (player == null || !player.IsAlive || player.Role != RoleTypeId.Scp096)
            {
                return 1f;
            }

            Scp096Config config = Config;
            int players = Player.ReadyList.Count(x=>x != null && x.IsAlive && !x.IsSCP);

            if (players < config.RegenMinPlayers)
            {
                return 1f;
            }
            float healthMultiplier = player.Health >= config.RegenNormalHealth
                ? config.RegenMinMultiplier
                : Mathf.Lerp(config.RegenMinMultiplier, config.RegenMaxMultiplier,
                    Mathf.InverseLerp(config.RegenNormalHealth, config.RegenLowHealth, player.Health));

            float playerMultiplier = 1+Mathf.Min(config.RegenMaxPlayerBoost,
                Mathf.Max(0, players - config.RegenPerPlayerMinPlayers) * config.RegenPerPlayer);

            return healthMultiplier * playerMultiplier;
        }

        public static float GetSpeedMultiplier(Player player)
        {
            Scp096Module module = Instance;
            if (module == null || player == null || !player.IsAlive || player.Role != RoleTypeId.Scp096)
            {
                return 1f;
            }

            Scp096Config config = module.Config;
            if (config.MinPlayers > 0 && Player.List.Count() < config.MinPlayers)
            {
                return 1f;
            }

            if (player.RoleBase is not Scp096Role role)
            {
                return 1f;
            }

            if (role.StateController.RageState == Scp096RageState.Enraged)
            {
                int targets = 0;
                if (role.SubroutineModule.TryGetSubroutine(out Scp096TargetsTracker tracker))
                {
                    targets = Mathf.Min(config.MaxSpectators, tracker.Targets.Count);
                }

                return 1f + targets * config.PerSpectatorBoost;
            }

            if (!config.EnableLowHealthSpeed || player.Health >= config.NormalHealth)
            {
                return 1f;
            }

            float ratio = Mathf.InverseLerp(config.LowHealthThreshold, config.NormalHealth, player.Health);
            float target = Mathf.Lerp(config.MaxSpeed, 3.6f, ratio);
            return target / 3.6f;
        }

        private IEnumerator<float> Loop()
        {
            while (true)
            {
                float interval = Mathf.Max(0.1f, Config.TickInterval);
                try
                {
                    foreach (Player player in Player.ReadyList.ToArray())
                    {
                        if (player == null || !player.IsAlive || player.Role != RoleTypeId.Scp096 || player.IsDummy)
                        {
                            continue;
                        }

                        float boost = GetSpeedMultiplier(player);
                        if (boost <= 1.0001f)
                        {
                            //player.DisableEffect<MovementBoost>();
                            continue;
                        }

                        byte intensity = (byte)Mathf.Clamp(Mathf.RoundToInt((boost - 1f) * 100f), 0, 255);
                        player.EnableEffect<MovementBoost>(intensity, interval + 0.2f, true);
                    }
                }
                catch (Exception ex)
                {
                    LabApi.Features.Console.Logger.Error($"[Scp096] {ex}");
                }

                yield return Timing.WaitForSeconds(interval);
            }
        }
    }
}
