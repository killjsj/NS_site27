using CustomPlayerEffects;
using HarmonyLib;
using LabApi.Events.Arguments.Scp939Events;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp939;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using YamlDotNet.Serialization;

namespace NS_site27_api.Modules.ScpImprovement
{
    public class Scp939Config : ModuleConfigBase
    {
        [YamlMember(Description = "池内人数越多普攻伤害越高")]
        public bool EnablePoolDamage { get; set; } = true;

        [YamlMember(Description = "伤害加成阶梯：键为玩家序号范围[起始,结束)，值为每名玩家的伤害加成")]
        public Dictionary<(int, int), float> DamageAddPerPoolMemberByCount { get; set; } = new Dictionary<(int, int), float>
        {
            [(0, 3)] = 0.2f,
            [(3, 6)] = 0.14f,
            [(6, 9)] = 0.09f,
        };

        [YamlMember(Description = "最大伤害倍率")]
        public float MaxBonus { get; set; } = 2.8f;

        [YamlMember(Description = "伤害启动人数限制（0 = 不限制）")]
        public int MinPlayers { get; set; } = 5;

        [YamlMember(Description = "攻击目标不在屁里时的伤害倍率（0.5 = 减半）")]
        public float NoEffectMultiplier { get; set; } = 0.5f;
        [YamlMember(Description = "攻击目标不在屁里时上多少屁效果时长")]
        public float NoEffectDuration { get; set; } = 4f;

        [YamlMember(Description = "回血：满血倍率")]
        public float RegenMinMultiplier { get; set; } = 1f;

        [YamlMember(Description = "回血：低血倍率")]
        public float RegenMaxMultiplier { get; set; } = 2f;

        [YamlMember(Description = "回血：低血阈值")]
        public float RegenLowHealth { get; set; } = 250f;

        [YamlMember(Description = "回血：正常血量")]
        public float RegenNormalHealth { get; set; } = 1200f;
        [YamlMember(Description = "回血：启用倍率的最低人数")]
        public int RegenMinPlayers { get; set; } = 5;
        [YamlMember(Description = "回血：每名玩家加成启用的最低人数(超出时 倍率为每多一个+RegenPerPlayer)")]
        public int RegenPerPlayerMinPlayers { get; set; } = 12;

        [YamlMember(Description = "回血：每名玩家加成")]
        public float RegenPerPlayer { get; set; } = 0.1f;
        [YamlMember(Description = "回血：人数加成上限max:（RegenMaxMultiplier * (1+RegenMaxPlayerBoost))")]
        public float RegenMaxPlayerBoost { get; set; } = 0.7f;
    }

    public class Scp939Module : ModuleBase<Scp939Config>, IModifyHeal
    {
        public override string ModuleName => "Scp939";

        public static Scp939Module Instance { get; private set; }

        public override void OnEnable()
        {
            Instance = this;
            HealModifiers.Register(this);
            LabApi.Events.Handlers.Scp939Events.Attacked += Attacked;
        }

        public override void OnDisable()
        {
            HealModifiers.Unregister(this);
            Instance = null;
            LabApi.Events.Handlers.Scp939Events.Attacked -= Attacked;
        }

        public float GetHealMultiplier(Player player)
        {
            if (player == null || !player.IsAlive || player.Role != RoleTypeId.Scp939)
            {
                return 1f;
            }

            Scp939Config config = Config;
            int players = Player.ReadyList.Count(x => x != null && x.IsAlive && !x.IsSCP);
            if (players < config.RegenMinPlayers)
            {
                return 1f;
            }

            float healthMultiplier = player.Health >= config.RegenNormalHealth
                ? config.RegenMinMultiplier
                : Mathf.Lerp(config.RegenMinMultiplier, config.RegenMaxMultiplier,
                    Mathf.InverseLerp(config.RegenNormalHealth, config.RegenLowHealth, player.Health));

            float playerMultiplier = 1f + Mathf.Min(config.RegenMaxPlayerBoost,
                Mathf.Max(0, players - config.RegenPerPlayerMinPlayers) * config.RegenPerPlayer);
            return healthMultiplier * playerMultiplier;
        }
        public void Attacked(Scp939AttackedEventArgs ev)
        {
            if (ev.Target != null && !ev.Target.HasEffect<AmnesiaVision>())
            {
                ev.Target.EnableEffect<AmnesiaVision>(1, Config.NoEffectDuration);
                var o = new Effects.Outlines.OutlineEffect(ev.Attacker.NetworkId, 0, Color.red, 1f, 0f, true, true, null);
                ev.Target.TryAddOutline(o);
                Timing.CallDelayed(Config.NoEffectDuration, () =>
                {
                    ev.Target.TryRemoveOutline(o);
                });
            }
        }

        public static float GetDamageMultiplier()
        {
            Scp939Config config = Instance?.Config;
            if (config == null || !config.EnablePoolDamage)
            {
                return 1f;
            }

            if (config.MinPlayers > 0 && Player.List.Count() < config.MinPlayers)
            {
                return 1f;
            }

            int count = Player.ReadyList.Count(p => p != null && p.IsAlive && !p.IsSCP && p.HasEffect<AmnesiaVision>());
            if (count <= 0)
            {
                return 1f;
            }

            float totalBonus = 0f;
            for (int i = 0; i < count; i++)
            {
                foreach (KeyValuePair<(int, int), float> tier in config.DamageAddPerPoolMemberByCount.OrderBy(x => x.Key.Item1))
                {
                    if (i >= tier.Key.Item1 && i < tier.Key.Item2)
                    {
                        totalBonus += Mathf.Max(0f, tier.Value);
                        break;
                    }
                }
            }

            return Mathf.Min(config.MaxBonus, totalBonus + 1f);
        }
    }

    [HarmonyPatch(typeof(Scp939ClawAbility), "DamagePlayer")]
    public static class Scp939DamagePatch
    {
        [HarmonyPrefix]
        public static void Prefix(Scp939ClawAbility __instance, ReferenceHub __0, ref float __1)
        {
            if (__instance?.Owner == null)
            {
                return;
            }

            float multiplier = Scp939Module.GetDamageMultiplier();
            Scp939Config config = Scp939Module.Instance?.Config;
            if (config != null)
            {
                Player target = __0 != null ? Player.Get(__0) : null;
                if (target == null || !target.HasEffect<AmnesiaVision>())
                {
                    if (multiplier * config.NoEffectMultiplier >= 1)
                    {
                            multiplier *= config.NoEffectMultiplier;
                    }
                    else
                    {
                        multiplier = 1f;
                    }
                }
            }
            __1 *= multiplier;
        }
    }
}
