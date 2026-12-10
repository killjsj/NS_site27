

using DisplayKit.Elements;
using DisplayKit.Enums;
using Interactables.Interobjects;
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Firearms.Modules.Scp127;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp049Events;
using LabApi.Events.Arguments.Scp079Events;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Console;
using LabApi.Features.Extensions;
using LabApi.Features.Wrappers;
using MapGeneration.Distributors;
using MEC;
using NS_site27_api.Core;
using NS_site27_api.Core.UI.DisplayKit;
using NS_site27_api.Modules.MySQL;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp079;
using PlayerRoles.Spectating;
using PlayerStatsSystem;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using Logger = LabApi.Features.Console.Logger;

namespace NS_site27_api.Modules.PlayerManagement
{
    public class PlayerManagementModule : ModuleBase<PlayerManagementConfig>
    {
        public override string ModuleName => "PlayerManagement";

        public override void OnEnable()
        {
            PlayerEvents.Dying += Dying;

            PlayerEvents.ChangingRole += OnChangingRole;
            PlayerEvents.Joined += OnVerified;
            PlayerEvents.Death += OnDied;
            PlayerEvents.Escaped += OnEscaped;
            PlayerEvents.ShotWeapon += Shot;
            PlayerEvents.DroppingAmmo += DroppingAmmo;
            PlayerEvents.ChangedItem += ChangedItem;
            PlayerEvents.Left += OnLeft;
            PlayerEvents.Hurting += Hurting;
            ServerEvents.RoundRestarted += OnRestarting;
            ServerEvents.WaitingForPlayers += OnWaiting;
            ServerEvents.RoundEnded += OnRoundEnded;
            ServerEvents.GeneratorActivating += OnGeneratorActivating;
            Scp079Events.GainingExperience += GainingExperience;
            Scp049Events.ResurrectedBody += FinishingRecall;
            PlayerEvents.UsedItem += UsedItem;
            Scp127TierManagerModule.ServerOnLevelledUp += Scp127TierManagerModule_ServerOnLevelledUp;
            PlayerHUDManager.Init();
            //StaticUnityMethods.OnUpdate += StaticUnityMethods_OnUpdate;
            _ = Timing.RunCoroutine(PlayerRefreshLoop());
        }

        private void StaticUnityMethods_OnUpdate()
        {
            //foreach (ReferenceHub item in ReferenceHub.AllHubs)
            //{
            //    item.inventory.Network_syncMovementLimiter = 9999f;
            //}
        }
        public void Dying(PlayerDyingEventArgs ev)
        {
            Player player = ev.Player;
            try
            {
                if (player == null || !ev.IsAllowed)
                {
                    return;
                }
                foreach (var ammo in player.Ammo.Keys.ToList())
                {
                    player.Ammo[ammo] = 0;
                }
            }
            catch (Exception e) { Logger.Warn($"Dying: {e}"); }
        }
        public override void OnDisable()
        {
            PlayerEvents.Dying -= Dying;

            PlayerEvents.ChangingRole -= OnChangingRole;
            PlayerEvents.DroppingAmmo -= DroppingAmmo;
            PlayerEvents.Joined -= OnVerified;
            PlayerEvents.Death -= OnDied;
            PlayerEvents.ShotWeapon -= Shot;
            PlayerEvents.Hurting -= Hurting;
            PlayerEvents.Escaped -= OnEscaped;
            PlayerEvents.UsedItem -= UsedItem;
            PlayerEvents.Left -= OnLeft;
            PlayerEvents.ChangedItem -= ChangedItem;
            ServerEvents.RoundRestarted -= OnRestarting;
            ServerEvents.WaitingForPlayers -= OnWaiting;
            ServerEvents.RoundEnded -= OnRoundEnded;
            Scp079Events.GainingExperience -= GainingExperience;
            Scp049Events.ResurrectedBody -= FinishingRecall;
            Scp127TierManagerModule.ServerOnLevelledUp -= Scp127TierManagerModule_ServerOnLevelledUp;
            //StaticUnityMethods.OnUpdate -= StaticUnityMethods_OnUpdate;

            ServerEvents.GeneratorActivating -= OnGeneratorActivating;

            PlayerHUDManager.Deinit();
        }
        public void DroppingAmmo(PlayerDroppingAmmoEventArgs ev)
        {
            ev.IsAllowed = false;
        }
        public void ChangedItem(PlayerChangedItemEventArgs ev)
        {
                        Player player = ev.Player;
            try
            {
                if (player == null)
                {
                    return;
                }
                if (ev.NewItem is FirearmItem Fi && Fi.AmmoType != ItemType.None && Fi.AmmoType != ItemType.ParticleDisruptor && Fi.AmmoType != ItemType.GunSCP127)
                {
                    player.SetAmmo(Fi.AmmoType, 200);
                }
            }
            catch (Exception e) { Logger.Warn($"[PM] ChangedItem: {e}"); }

        }
        public void Hurting(PlayerHurtingEventArgs ev)
        {
            if (ev.Player != null
                && ev.DamageHandler is UniversalDamageHandler universal
                && universal.TranslationId == DeathTranslations.Scp207.Id)
            {
                ev.IsAllowed = false;
            }
        }

        //[Obsolete]
        public void Shot(PlayerShotWeaponEventArgs ev)
        {
                        Player player = ev.Player;
            Item item = ev.FirearmItem == null ? null : ev.FirearmItem;
            if (ev.FirearmItem is FirearmItem Fi && Fi.AmmoType != ItemType.None && Fi.AmmoType != ItemType.ParticleDisruptor && Fi.AmmoType != ItemType.GunSCP127)
            {
                player.SetAmmo(ev.FirearmItem.AmmoType, 120);
            }
        }
        private void Scp127TierManagerModule_ServerOnLevelledUp(InventorySystem.Items.Firearms.Firearm obj)
        {
            Player player = Player.Get(obj.Owner);
            if (player != null)
            {
                _ = PlayerDataManager.AddPoint(player, 1, AddPointReason.Scp127Upgrade);
            }
        }

        private void UsedItem(PlayerUsedItemEventArgs ev)
        {
                        Player player = ev.Player;
            if (player == null || ev.UsableItem == null)
            {
                return;
            }

            switch (ev.UsableItem.Type)
            {
                case ItemType.SCP207:
                case ItemType.SCP268:
                case ItemType.SCP2176:
                case ItemType.SCP1853:
                case ItemType.SCP1576:
                case ItemType.AntiSCP207:
                case ItemType.SCP1344:
                case ItemType.SCP1509:
                case ItemType.Scp021J:
                    _ = PlayerDataManager.AddPoint(player, 1, AddPointReason.UseScpItem);
                    break;
            }
        }
        private void FinishingRecall(Scp049ResurrectedBodyEventArgs ev)
        {
                        Player player = ev.Player;
            if (player != null)
            {
                _ = PlayerDataManager.AddPoint(player, 1, AddPointReason.Scp049Revive);
            }
        }
        private void GainingExperience(Scp079GainingExperienceEventArgs ev)
        {
                        Player player = ev.Player;
            if (player == null)
            {
                return;
            }

            switch (ev.Reason)
            {
                case Scp079HudTranslation.ExpGainHidStopped:
                    _ = PlayerDataManager.AddPoint(player, 1, AddPointReason.Scp079StopHid);
                    break;
                case Scp079HudTranslation.ExpGainBlockingHuman:
                    _ = PlayerDataManager.AddPoint(player, 1, AddPointReason.Scp079BlockHuman);
                    break;
                case Scp079HudTranslation.ExpGainTeammateProtection:
                    _ = PlayerDataManager.AddPoint(player, 1, AddPointReason.Scp079ProtectTeammate);
                    break;
                case Scp079HudTranslation.ExpGainTerminationAssist:
                    _ = PlayerDataManager.AddPoint(player, 1, AddPointReason.Scp079KillAssist);
                    break;
            }
        }
        private MySQLConnect SQL => Plugin.Instance?.connect;

        private async void OnVerified(PlayerJoinedEventArgs ev)
        {
            try
            {
                            Player player = ev.Player;
                if (player == null || player.IsDummy)
                {
                    return;
                }

                MySQLConnect sql = SQL;
                if (sql != null)
                {
                    _ = PlayerDataManager.GetServerTime(player);
                    _ = sql.UpdateAsync(player.UserId, player.Nickname, last_time: DateTime.Now, ip: player.IpAddress);
                }

                PlayerHUDManager.RegisterPlayer(player);
            }
            catch (Exception ex) { Logger.Error($"[PM] OnVerified: {ex}"); }
        }
        public static ItemBase GetItemBase(ItemType type)
        {
            return !InventoryItemLoader.AvailableItems.TryGetValue(type, out ItemBase value) ? null : value;
        }
        public static ItemType[] allItems = null;
        private void OnChangingRole(PlayerChangingRoleEventArgs ev)
        {
                        Player player = ev.Player;
            if (player == null)
            {
                return;
            }

            _ = Timing.CallDelayed(0.4f, () =>
            {
                try
                {
                    allItems ??= (ItemType[])Enum.GetValues(typeof(ItemType));
                    foreach (ItemType itemType in allItems)
                    {
                        if (GetItemBase(itemType)?.Category != ItemCategory.Ammo) { continue; }
                        player.Inventory.ServerSetAmmo(itemType, 200);
                    }
                }
                catch (Exception e) { Logger.Warn($"[PM] ChangingRole: {e}"); }
            });
        }

        private void OnDied(PlayerDeathEventArgs ev)
        {
                        Player player = ev.Player;
            Player attacker = ev.Attacker == null ? null : Player.Get(ev.Attacker.ReferenceHub);
            if (player == null)
            {
                return;
            }

            _ = GetOrCreateStats(player);

            if (attacker == null)
            {
                return;
            }

            if (player != attacker) { _ = PlayerDataManager.AddPoint(attacker, 2, AddPointReason.Kill); }

            _ = PlayerDataManager.AddDeath(player);
            _ = PlayerDataManager.AddKills(attacker);

            bool isScpKill = ev.OldRole.IsScp() && ev.OldRole != RoleTypeId.Scp0492;
            bool isAttackerScp0492 = attacker.Role == RoleTypeId.Scp0492;
            if (isScpKill)
            {
                _ = PlayerDataManager.AddPoint(attacker, 2, AddPointReason.KillScp);
            }

            bool isFirearmDamage = ev.DamageHandler is FirearmDamageHandler;
            if (isAttackerScp0492 && !isFirearmDamage)
            {
                _ = PlayerDataManager.AddPoint(attacker, 1, AddPointReason.KillScp0492);
            }

            if (attacker.Role == RoleTypeId.Scp106)
            {
                _ = PlayerDataManager.AddPoint(attacker, 1, AddPointReason.KillScp106);
            }

            if (ev.DamageHandler is UniversalDamageHandler universal
                && universal.TranslationId == DeathTranslations.PocketDecay.Id)
            {
                _ = PlayerDataManager.AddPoint(attacker, 1, AddPointReason.PocketDimensionKill);
            }

            if (attacker.Role == RoleTypeId.Scp939)
            {
                _ = PlayerDataManager.AddPoint(attacker, 1, AddPointReason.KillScp939);
            }
        }

        private void OnEscaped(PlayerEscapedEventArgs ev)
        {
                        Player player = ev.Player;
            if (player == null)
            {
                return;
            }

            _ = PlayerDataManager.AddPoint(player, 2, AddPointReason.Escape);
            _ = PlayerDataManager.AddEscape(player);
        }

        private async void OnLeft(PlayerLeftEventArgs ev)
        {
            try
            {
                            Player player = ev.Player;
                MySQLConnect sql = SQL;
                if (sql == null || player == null || player.IsDummy)
                {
                    return;
                }

                TimeSpan session = PlayerDataManager.GetServerTime(player);
                (int uid, string name, int experience, double? expMultiplier, int point, string ip, DateTime? last_time, TimeSpan? total_duration, TimeSpan? today_duration) = await sql.QueryUserAsync(player.UserId);
                TimeSpan total = (total_duration ?? TimeSpan.Zero) + session;
                await sql.UpdateAsync(player.UserId, name: player.Nickname, today_duration: PlayerDataManager.GetTodayTime(player), total_duration: total);
                await sql.UpdateAsync(player.UserId, point: (await GetOrCreateStats(player)).Points);

                PlayerDataManager.StopServerTime(player);
                _ = PlayerDataManager.TodayTimers.Remove(player);
                _ = PlayerStateManager.HasRenamedPlayers.Remove(player);
                _ = PlayerDataManager.TodayTimeCache.Remove(player);
                player.RemoveLayer("PlayerManager");

            }
            catch (Exception ex) { Logger.Error($"[PM] OnLeft: {ex}"); }
        }

        private async void OnRestarting()
        {
            try
            {
                MySQLConnect sql = SQL;
                if (sql == null)
                {
                    return;
                }

                foreach (KeyValuePair<Player, Stopwatch> kv in PlayerDataManager.TodayTimers.ToArray())
                {
                    kv.Value.Stop();
                    TimeSpan session = PlayerDataManager.GetServerTime(kv.Key);
                    PlayerDataManager.StopServerTime(kv.Key);
                    (int uid, string name, int experience, double? expMultiplier, int point, string ip, DateTime? last_time, TimeSpan? total_duration, TimeSpan? today_duration) = await sql.QueryUserAsync(kv.Key.UserId);
                    await sql.UpdateAsync(kv.Key.UserId, name: kv.Key.Nickname, today_duration: PlayerDataManager.GetTodayTime(kv.Key), total_duration: (total_duration ?? TimeSpan.Zero) + session);
                }
                foreach (KeyValuePair<Player, RoundStatistics> item in RoundStats)
                {
                    await sql.UpdateAsync(item.Key.UserId, point: item.Value.Points);

                }
                PlayerDataManager.TodayTimeCache.Clear();
                PlayerStateManager.HasRenamedPlayers.Clear();
                PlayerDataManager.TodayTimers.Clear();
            }
            catch (Exception ex) { Logger.Error($"[PM] OnRestarting: {ex}"); }
        }

        private void OnWaiting()
        {
            Scp330Interobject.MaxAmountPerLife = 4;
            RoundStats.Clear();
            PlayerStateManager.HasRenamedPlayers.Clear();
        }

        private void OnGeneratorActivating(GeneratorActivatingEventArgs ev)
        {
            Player activator = GetGeneratorLastActivator(ev.Generator);
            if (activator != null)
            {
                foreach (Player p in Player.ReadyList.Where(x => x.RoleBase.Team == activator.RoleBase.Team))
                {
                    _ = PlayerDataManager.AddPoint(p, 1, AddPointReason.GeneratorActivation);
                }
            }
        }

        private static readonly FieldInfo GeneratorLastActivatorField =
            typeof(Scp079Generator).GetField("_lastActivator", BindingFlags.Instance | BindingFlags.NonPublic);

        private static Player GetGeneratorLastActivator(LabApi.Features.Wrappers.Generator generator)
        {
            if (generator?.Base == null || GeneratorLastActivatorField == null)
            {
                return null;
            }

            object value = GeneratorLastActivatorField.GetValue(generator.Base);
            return value is Footprinting.Footprint footprint && footprint.Hub != null ? Player.Get(footprint.Hub) : null;
        }

        private void OnRoundEnded(RoundEndedEventArgs ev)
        {
        }

        private IEnumerator<float> PlayerRefreshLoop()
        {
            while (true)
            {
                try
                {
                    PlayerHUDManager.ntf = 0;
                    PlayerHUDManager.doc = 0;
                    PlayerHUDManager.dd = 0;
                    PlayerHUDManager.gruad = 0;
                    PlayerHUDManager.chaos = 0;

                    foreach (Player player in Player.ReadyList)
                    {
                        if (player == null)
                        {
                            continue;
                        }

                        switch (player.Role)
                        {
                            case RoleTypeId.NtfCaptain:
                            case RoleTypeId.NtfSpecialist:
                            case RoleTypeId.NtfPrivate:
                            case RoleTypeId.NtfSergeant:
                                PlayerHUDManager.ntf++; break;
                            case RoleTypeId.Scientist: PlayerHUDManager.doc++; break;
                            case RoleTypeId.FacilityGuard: PlayerHUDManager.gruad++; break;
                            case RoleTypeId.ChaosRifleman:
                            case RoleTypeId.ChaosConscript:
                            case RoleTypeId.ChaosMarauder:
                            case RoleTypeId.ChaosRepressor:
                                PlayerHUDManager.chaos++; break;
                            case RoleTypeId.ClassD: PlayerHUDManager.dd++; break;
                        }
                        if (player == null)
                        {
                            continue;
                        }

                        if (!player.IsDummy)
                        {
                            PlayerStateManager.HandleBadgeSync(player, player.ReferenceHub);
                        }

                        if (player.RoleBase is SpectatorRole spectatorRole)
                        {
                            PlayerStateManager.HandleSpectatorTracking(player, spectatorRole);
                        }
                        else if (player.RoleBase is OverwatchRole overwatch)
                        {
                            PlayerStateManager.HandleSpectatorTracking(player, overwatch);
                        }

                        try { PlayerStateManager.HandleScpStandHeal(player); }
                        catch (Exception e) { Logger.Error($"[scpheal] {player?.Nickname ?? "Unknown"}: {e.GetType().Name} - {e.Message}"); }
                        if (!player.IsDummy)
                        {
                            PlayerStateManager.HandlePlayerRenamer(player);
                        }
                    }
                }
                catch (Exception e) { Logger.Error($"[PM] Refresh: {e}"); }

                yield return Timing.WaitForSeconds(0.3f);
            }
        }

        public static PlayerManagementModule Get()
        {
            return CorePlugin.Modules.OfType<PlayerManagementModule>().FirstOrDefault();
        }

        public class RoundStatistics
        {
            public int Kills;
            public int Escapes;
            public int Deaths;
            public int Points;
        }

        public static Dictionary<Player, RoundStatistics> RoundStats = new();

        public static async Task<RoundStatistics> GetOrCreateStats(Player player)
        {
            if (player == null)
            {
                return null;
            }

            if (!RoundStats.ContainsKey(player))
            {
                RoundStats[player] = new RoundStatistics
                {
                    Points = await PlayerDataManager.GetPoint(player)
                };
            }
            return RoundStats[player];
        }
    }
}
