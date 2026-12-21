using CustomPlayerEffects;
using Effects.Outlines;
using Effects.Outlines.OutlineModifiers;
using LabApi.Events.Arguments.Scp049Events;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core;
using PlayerRoles;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using YamlDotNet.Serialization;

namespace NS_site27_api.Modules.ScpImprovement
{
    public class Scp049Config : ModuleConfigBase
    {
        [YamlMember(Description = "移速随存活人类数量上升")]
        public bool EnablePlayerCountSpeed { get; set; } = true;

        [YamlMember(Description = "最大速度（m/s）")]
        public float MaxSpeed { get; set; } = 5.4f;

        [YamlMember(Description = "每名人类增加的进度")]
        public float PerPlayerBoost { get; set; } = 0.1f;

        [YamlMember(Description = "移速启动人数限制（0 = 不限制）")]
        public int MinPlayers { get; set; } = 3;
        [YamlMember(Description = "回血：满血倍率")]
        public float RegenMinMultiplier { get; set; } = 1f;

        [YamlMember(Description = "回血：低血倍率")]
        public float RegenMaxMultiplier { get; set; } = 2f;

        [YamlMember(Description = "回血：低血阈值")]
        public float RegenLowHealth { get; set; } = 250f;

        [YamlMember(Description = "回血：正常血量")]
        public float RegenNormalHealth { get; set; } = 1400f;
        [YamlMember(Description = "回血：启用倍率的最低人数")]
        public int RegenMinPlayers { get; set; } = 5;
        [YamlMember(Description = "回血：每名玩家加成启用的最低人数(超出时 倍率为每多一个+RegenPerPlayer)")]
        public int RegenPerPlayerMinPlayers { get; set; } = 6;

        [YamlMember(Description = "回血：每名玩家加成")]
        public float RegenPerPlayer { get; set; } = 0.1f;
        [YamlMember(Description = "回血：人数加成上限max:（RegenMaxMultiplier * (1+RegenMaxPlayerBoost))")]
        public float RegenMaxPlayerBoost { get; set; } = 0.7f;

        [YamlMember(Description = "刷新间隔（秒）")]
        public float TickInterval { get; set; } = 0.5f;
    }

    public class Scp049Module : ModuleBase<Scp049Config>, IModifyHeal
    {
        public override string ModuleName => "Scp049";

        public static Scp049Module Instance { get; private set; }

        private CoroutineHandle _loop;

        public override void OnEnable()
        {
            Instance = this;
            HealModifiers.Register(this);
            Scp049Events.Attacked += Attacked;
            _loop = Timing.RunCoroutine(Loop());
        }
        public void Attacked(Scp049AttackedEventArgs ev)
        {
            if(ev.InstantKill || ev.Target == null)
            {
                return;
            }
            CorePlugin.RunCoroutine(OutLineLoop(ev.Target));
        }
        public override void OnDisable()
        {
            HealModifiers.Unregister(this);
            Instance = null;
            if (_loop.IsRunning)
            {
                Timing.KillCoroutines(_loop);
            }
            Scp049Events.Attacked -= Attacked;
        }
        public float GetHealMultiplier(Player player)
        {
            if (player == null || !player.IsAlive || player.Role != RoleTypeId.Scp049)
            {
                return 1f;
            }

            var config = Config;
            int players = Player.ReadyList.Count(x=>x != null && x.IsHuman);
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
        public static float GetSpeedMultiplier(Player player)
        {
            Scp049Module module = Instance;
            if (module == null || player == null || !player.IsAlive || player.Role != RoleTypeId.Scp049 || player.IsDummy)
            {
                return 1f;
            }

            Scp049Config config = module.Config;
            if (!config.EnablePlayerCountSpeed)
            {
                return 1f;
            }

            int humans = Player.ReadyList.Count(x => x != null && x.IsAlive && !x.IsSCP);
            if (config.MinPlayers > 0 && humans < config.MinPlayers)
            {
                return 1f;
            }

            float t = Mathf.Clamp01(humans * config.PerPlayerBoost);
            float target = Mathf.Lerp(4.6f, config.MaxSpeed, t);
            return target / 4.6f;
        }

        private IEnumerator<float> OutLineLoop(Player player)
        {
            var l = new List<OutlineEffect>();
            foreach (Player item in Player.ReadyList.ToArray())
            {
                if (!item.IsSCP) continue;
                var o = new Effects.Outlines.OutlineEffect(item.NetworkId, 15, Color.paleVioletRed, 6f, 4f, true, false, new(){ new DistanceBasedOutlineModifier(0,0.4f,8,10)});
                l.Add(o);
                player.TryAddOutline(o);
            }
            yield return Timing.WaitForSeconds(0.2f);
            while(player != null && player.HasEffect<CardiacArrest>())
            {
                yield return Timing.WaitForSeconds(0.2f);
            }
            if(player != null)
            {
                foreach (var item in l)
                {
                    player.TryRemoveOutline(item
                        );
                }
            }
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
                        if (player == null || !player.IsAlive)
                        {
                            continue;
                        }
                        if(player.Role == RoleTypeId.Scp049){
                            float boost = GetSpeedMultiplier(player);
                            if (boost <= 1.0001f)
                            {
                                //player.DisableEffect<MovementBoost>();
                                continue;
                            }

                            byte intensity = (byte)Mathf.Clamp(Mathf.RoundToInt((boost - 1f) * 100f), 0, 255);
                            player.EnableEffect<MovementBoost>(intensity, interval + 0.2f, true);
                        }
                        else
                        {
                        }
                    }
                }
                catch (Exception ex)
                {
                    LabApi.Features.Console.Logger.Error($"[Scp049] {ex}");
                }

                yield return Timing.WaitForSeconds(interval);
            }
        }
    }
}
