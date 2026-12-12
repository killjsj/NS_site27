using LabApi.Features.Wrappers;
using NS_site27_api.Core;
using PlayerRoles;
using System.Linq;
using UnityEngine;
using YamlDotNet.Serialization;

namespace NS_site27_api.Modules.ScpImprovement
{
    public class Scp173RegenConfig : ModuleConfigBase
    {
        [YamlMember(Description = "回血：满血倍率")]
        public float RegenMinMultiplier { get; set; } = 1f;

        [YamlMember(Description = "回血：低血倍率")]
        public float RegenMaxMultiplier { get; set; } = 2.3f;

        [YamlMember(Description = "回血：低血阈值")]
        public float RegenLowHealth { get; set; } = 250f;

        [YamlMember(Description = "回血：正常血量")]
        public float RegenNormalHealth { get; set; } = 1500f;

        [YamlMember(Description = "回血倍率启动人数限制")]
        public int RegenMinPlayers { get; set; } = 7;

        [YamlMember(Description = "回血：每名玩家加成启用的最低人数")]
        public int RegenPerPlayerMinPlayers { get; set; } = 12;

        [YamlMember(Description = "回血：每名玩家加成")]
        public float RegenPerPlayer { get; set; } = 0.1f;

        [YamlMember(Description = "回血：人数加成上限")]
        public float RegenMaxPlayerBoost { get; set; } = 0.7f;
    }

    public class Scp173RegenModule : ModuleBase<Scp173RegenConfig>, IModifyHeal
    {
        public override string ModuleName => "Scp173Regen";

        public override void OnEnable()
        {
            HealModifiers.Register(this);
        }

        public override void OnDisable()
        {
            HealModifiers.Unregister(this);
        }

        public float GetHealMultiplier(Player player)
        {
            if (player == null || !player.IsAlive || player.Role != RoleTypeId.Scp173)
            {
                return 1f;
            }

            Scp173RegenConfig config = Config;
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
    }
}
