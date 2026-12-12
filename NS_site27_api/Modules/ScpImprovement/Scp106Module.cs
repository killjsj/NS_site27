using CustomPlayerEffects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core;
using NS_site27_api.Modules.MessageModule;
using PlayerRoles;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using YamlDotNet.Serialization;

namespace NS_site27_api.Modules.ScpImprovement
{
    public class Scp106Config : ModuleConfigBase
    {
        [YamlMember(Description = "血量越低移速越快")]
        public bool EnableLowHealthSpeed { get; set; } = true;

        [YamlMember(Description = "最大速度（m/s，100 血及以下）")]
        public float MaxSpeed { get; set; } = 5.4f;

        [YamlMember(Description = "低血量阈值")]
        public float LowHealthThreshold { get; set; } = 100f;

        [YamlMember(Description = "正常血量（达到后不再加成）")]
        public float NormalHealth { get; set; } = 950f;

        [YamlMember(Description = "移速启动人数限制（0 = 不限制）")]
        public int MinPlayers { get; set; } = 0;

        [YamlMember(Description = "回血：满血倍率")]
        public float RegenMinMultiplier { get; set; } = 1f;

        [YamlMember(Description = "回血：低血倍率")]
        public float RegenMaxMultiplier { get; set; } = 1.5f;

        [YamlMember(Description = "回血：低血阈值")]
        public float RegenLowHealth { get; set; } = 100f;

        [YamlMember(Description = "回血：正常血量")]
        public float RegenNormalHealth { get; set; } = 1000f;

        [YamlMember(Description = "回血：每名玩家加成启用的最低人数(超出时 倍率为每多一个+RegenPerPlayer)")]
        public int RegenMinPlayers { get; set; } = 10;

        [YamlMember(Description = "回血：每名玩家加成")]
        public float RegenPerPlayer { get; set; } = 0.1f;

        [YamlMember(Description = "回血：人数加成上限")]
        public float RegenMaxPlayerBoost { get; set; } = 0.5f;

        [YamlMember(Description = "刷新间隔（秒）")]
        public float TickInterval { get; set; } = 0.5f;
    }

    public class Scp106Module : ModuleBase<Scp106Config>, IModifyHeal
    {
        public override string ModuleName => "Scp106";

        public static Scp106Module Instance { get; private set; }

        private CoroutineHandle _loop;

        public override void OnEnable()
        {
            Instance = this;
            HealModifiers.Register(this);
            LabApi.Events.Handlers.PlayerEvents.LeftPocketDimension += OnLeftPocketDimension;
            _loop = Timing.RunCoroutine(Loop());
        }

        public override void OnDisable()
        {
            HealModifiers.Unregister(this);
            Instance = null;
            LabApi.Events.Handlers.PlayerEvents.LeftPocketDimension -= OnLeftPocketDimension;
            if (_loop.IsRunning)
            {
                Timing.KillCoroutines(_loop);
            }
        }

        public float GetHealMultiplier(Player player)
        {
            if (player == null || !player.IsAlive || player.Role != RoleTypeId.Scp106)
            {
                return 1f;
            }

            Scp106Config config = Config;
            int players = Player.List.Count;
            if (players < config.RegenMinPlayers)
            {
                return 1f;
            }

            float healthMultiplier = player.Health >= config.RegenNormalHealth
                ? config.RegenMinMultiplier
                : Mathf.Lerp(config.RegenMinMultiplier, config.RegenMaxMultiplier,
                    Mathf.InverseLerp(config.RegenNormalHealth, config.RegenLowHealth, player.Health));

            float playerMultiplier = 1f + Mathf.Min(config.RegenMaxPlayerBoost,
                Mathf.Max(0, players - config.RegenMinPlayers) * config.RegenPerPlayer);
            return healthMultiplier * playerMultiplier;
        }
        public void OnLeftPocketDimension(PlayerLeftPocketDimensionEventArgs ev)
        {
            if (ev.IsSuccessful)
            {
                foreach (var player in Player.ReadyList)
                {
                    if (player == null || !player.IsAlive || player.Role != RoleTypeId.Scp106 || player.IsDummy)
                    {
                        continue;
                    }
                    var o = new Effects.Outlines.OutlineEffect(player.NetworkId, 12, Color.greenYellow, 1f, 0f, true, false, null);
                    ev.Player.TryAddOutline(o);
                    Timing.CallDelayed(4, () =>
                    {
                        ev.Player.TryRemoveOutline(o);
                    });
                    player.AddHint("PDLosePlayer", 4f, "你的口袋看起来有点漏风","");
                }
            }
        }

        public static float GetSpeedMultiplier(Player player)
        {
            Scp106Module module = Instance;
            if (module == null || player == null || !player.IsAlive || player.Role != RoleTypeId.Scp106)
            {
                return 1f;
            }

            Scp106Config config = module.Config;
            if (config.MinPlayers > 0 && Player.List.Count() < config.MinPlayers)
            {
                return 1f;
            }

            if (!config.EnableLowHealthSpeed || player.Health >= config.NormalHealth || 4.5f <= 0f)
            {
                return 1f;
            }

            float ratio = Mathf.InverseLerp(config.LowHealthThreshold, config.NormalHealth, player.Health);
            float target = Mathf.Lerp(config.MaxSpeed, 4.5f, ratio);
            return target / 4.5f;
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
                        if (player == null || !player.IsAlive || player.Role != RoleTypeId.Scp106 || player.IsDummy)
                        {
                            continue;
                        }

                        float boost = GetSpeedMultiplier(player);
                        byte intensity = (byte)Mathf.Clamp(Mathf.RoundToInt((boost - 1f) * 100f), 0, 255);
                        player.EnableEffect<MovementBoost>(intensity, interval + 0.2f, true);
                    }
                }
                catch (Exception ex)
                {
                    LabApi.Features.Console.Logger.Error($"[Scp106] {ex}");
                }

                yield return Timing.WaitForSeconds(interval);
            }
        }
    }
}
