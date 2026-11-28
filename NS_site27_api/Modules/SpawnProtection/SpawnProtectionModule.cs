
using CustomPlayerEffects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using NS_site27_api.Core;
using System;
using System.Collections.Generic;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;


namespace NS_site27_api.Modules.SpawnProtection
{
    public class SpawnProtectionConfig : ModuleConfigBase
    {
        public int ProtectTime { get; set; } = 30;
        public bool NoProtectWhenShoot { get; set; } = true;
        public string OutProtect { get; set; } = "<size=27><color=#00FFFF>保护已取消 - 因开枪</color></size>";
        public string InProtect { get; set; } = "<size=24><color=#4DFFB8>保护剩余 {remainingTime} 秒\n开枪将取消保护</color></size>";
    }

    public class SpawnProtectionModule : ModuleBase<SpawnProtectionConfig>
    {
        public static Dictionary<Player, (bool lost, float time)> LoseProtectAt = new();
        public override string ModuleName => "SpawnProtection";
        public override void OnEnable()
        {
            ServerEvents.RoundEnding += OnRoundEnd;
            PlayerEvents.Left += OnPlayerLeave;
            PlayerEvents.ChangingRole += ChangingRole;
            PlayerEvents.ShotWeapon += Shot;
            ServerEvents.WaveRespawned += RespawnedTeam;
        }

        public override void OnDisable()
        {
            ServerEvents.RoundEnding -= OnRoundEnd;
            PlayerEvents.Left -= OnPlayerLeave;
            PlayerEvents.ChangingRole -= ChangingRole;
            PlayerEvents.ShotWeapon -= Shot;
            ServerEvents.WaveRespawned -= RespawnedTeam;
        }

        private void RespawnedTeam(WaveRespawnedEventArgs ev)
        {
            if (Round.IsRoundEnded)
            {
                return;
            }

            foreach (Player labPlayer in ev.Players)
            {
                Player player = Player.Get(labPlayer.ReferenceHub);
                if (player != null)
                {
                    ApplySpawnProtection(player);
                }
            }
        }

        private void ApplySpawnProtection(Player player)
        {
            try
            {
                player.EnableEffect<SpawnProtected>(1,Config.ProtectTime);
                LoseProtectAt[player] = (false, Time.time);

            }
            catch (Exception ex)
            {
                Logger.Error($"[SpawnProtection] Error: {ex.Message}");
            }
        }
        private void Shot(PlayerShotWeaponEventArgs ev)
        {
            Player player = Player.Get(ev.Player.ReferenceHub);
            if (player == null)
            {
                return;
            }

            if (player.GetEffect<SpawnProtected>() != null)
            {
                StatusEffectBase effect = player.GetEffect<SpawnProtected>();

                if (Config.NoProtectWhenShoot && effect.IsEnabled && effect.TimeLeft > 0)
                {
                    try
                    {
                        LoseProtectAt[player] = (true, Time.time);
                        if (effect.Intensity != 0)
                        {
                            effect.ServerDisable();
                            effect.TimeLeft = 0;
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.Error($"[SpawnProtection] Shot cancel error: {ex.Message}");
                    }
                }
            }
        }

        private void OnPlayerLeave(PlayerLeftEventArgs ev)
        {
        }

        private void OnRoundEnd(RoundEndingEventArgs ev)
        {

        }

        private void ChangingRole(PlayerChangingRoleEventArgs ev)
        {
            Player player = Player.Get(ev.Player.ReferenceHub);
            player?.DisableEffect<SpawnProtected>();
        }
    }
}
