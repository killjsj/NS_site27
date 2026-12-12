using Interactables.Interobjects.DoorUtils;
using InventorySystem.Items.Firearms.Modules;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Extensions;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core;
using NS_site27_api.Modules.Admin;
using NS_site27_api.Modules.ScpImprovement;
using PlayerRoles.FirstPersonControl;
using PlayerRoles.Spectating;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;


namespace NS_site27_api.Modules.PlayerManagement
{
    public static class PlayerStateManager
    {

        public static Dictionary<string, (string player_name, string badge, List<string> color, DateTime expiration_date, bool is_permanent, string notes)> badges = new();
        public static Dictionary<Player, HashSet<Player>> SpecList = new();
        public static Dictionary<Player, CoroutineHandle> rainbowC = new();
        public static Dictionary<Player, (Stopwatch stand, double lastTime, Vector3 lastPos)> ScpStandHP = new();

        public static List<string> colors = new() { "red", "green", "yellow", "cyan", "magenta" };
        public static Dictionary<Player, CoroutineHandle> RainbowCoroutines = new();

        public static void Init()
        {
            PlayerEvents.InteractingDoor += OnInteractDoor;
            PlayerEvents.LeavingPocketDimension += OnFailPocket;
        }

        public static void Deinit()
        {
            PlayerEvents.InteractingDoor -= OnInteractDoor;
            PlayerEvents.LeavingPocketDimension -= OnFailPocket;
        }

        private static readonly Dictionary<Player, Player> _scp106Catchers = new();

        private static void OnInteractDoor(PlayerInteractingDoorEventArgs ev)
        {
                        Player player = ev.Player;
            Door door = Door.Get(ev.Door.Base);
            if (player == null || door == null
                || !(door.ExactState is 0 || door.ExactState is 1) || door.IsLocked)
            {
                return;
            }

            foreach (Item item in player.Items)
            {
                if (item.Base is IDoorPermissionProvider dp)
                {
                    if (door.Base.CheckPermissions(dp, out PermissionUsed _))
                    {
                        ev.IsAllowed = true;
                    }
                }
            }
        }

        private static void OnFailPocket(PlayerLeavingPocketDimensionEventArgs ev)
        {
            if (ev.IsSuccessful)
            {
                return;
            }

                        Player player = ev.Player;
            if (player != null && _scp106Catchers.TryGetValue(player, out _))
            {
                _ = _scp106Catchers.Remove(player);
            }
        }
        public static void HandleScpStandHeal(Player player)
        {
            if (player.RoleBase is not IFpcRole || !player.IsSCP)
            {
                return;
            }

            float interval = 1f;

            if (!ScpStandHP.TryGetValue(player, out _))
            {
                ScpStandHP[player] = (Stopwatch.StartNew(), 0.0, player.Position);
            }

            (Stopwatch stopwatch, double lastHealTime, Vector3 lastPos) = ScpStandHP[player];
            double elapsed = stopwatch.Elapsed.TotalSeconds;

            if (Vector3.Distance(player.Position, lastPos) < 0.5f)
            {
                if (elapsed >= CorePlugin.GetModule<PlayerManagementModule>().Config.ScpStandHealTime)
                {
                    if (elapsed - lastHealTime >= interval)
                    {
                        float baseAmount = player.Role.IsScp()
                            ? CorePlugin.GetModule<PlayerManagementModule>().Config.ScpStandHealAmount
                            : CorePlugin.GetModule<PlayerManagementModule>().Config.ScpStandHealAmount / 2f;
                        float multiplier = ScpRegenConditions.GetMultiplier(player);
                        float rate = baseAmount * multiplier / interval;
                        player.AddRegeneration(rate, interval);
                        ScpStandHP[player] = (stopwatch, elapsed, player.Position);
                    }
                }
            }
            else
            {
                stopwatch.Restart();
                ScpStandHP[player] = (stopwatch, 0.0, player.Position);
            }
        }
        public static HashSet<string> IgnoredUpdatePlayers = new();
        public static void HandleBadgeSync(Player player, ReferenceHub hub)
        {
            if (hub == null)
            {
                return;
            }

            if (player == null)
            {
                return;
            }

            _ = ("", "", new List<string>(new[] { "white" }), DateTime.UtcNow, true, "");
            if (!badges.TryGetValue(player.UserId, out (string player_name, string badge, List<string> color, DateTime expiration_date, bool is_permanent, string notes) badgeData))
            {
                return;
            }

            if (IgnoredUpdatePlayers.Contains(player.UserId))
            {
                return;
            }

            string text = badgeData.badge;
            if (player.RemoteAdminAccess && AdminAssignModule.CachedGroups.ContainsKey(player))
            {
                text += $"({AdminAssignModule.CachedGroups[player].BadgeText})";
            }
            if (hub.serverRoles.Network_myText == null)
            {
                player.ReferenceHub.serverRoles.Network_myText = text;
            }
            else if (!hub.serverRoles.Network_myText.Contains(text))
            {
                player.ReferenceHub.serverRoles.Network_myText = text;
            }
            var runColor = badgeData.color == null ? new List<string> { "yellow" } : (badgeData.color.Contains("rainbow") ? colors : badgeData.color);
            if (!rainbowC.ContainsKey(player))
            {
                rainbowC[player] = CorePlugin.RunCoroutine(RainbowTimeCoroutine(player, runColor));
            }
            else if (!rainbowC[player].IsRunning)
            {
                rainbowC[player] = CorePlugin.RunCoroutine(RainbowTimeCoroutine(player, runColor));
            }
        }
        public static IEnumerator<float> RainbowTimeCoroutine(Player player, List<string> colorsList)
        {
            if (player == null)
            {
                yield break;
            }

            if (colorsList == null)
            {
                yield break;
            }

            while (player != null)
            {
                foreach (string color in colorsList)
                {
                    if (player == null)
                    {
                        break;
                    }

                    player.ReferenceHub.serverRoles.Network_myColor = color;
                    yield return Timing.WaitForSeconds(1.5f);
                }
                if (player == null)
                {
                    break;
                }

                yield return Timing.WaitForSeconds(1.5f);
            }
        }
        public static void HandleSpectatorTracking(Player player, SpectatorRole spectatorRole)
        {
            if (player == null || !player.IsReady || spectatorRole == null)
            {
                return;
            }
            Player.TryGet(spectatorRole.SyncedSpectatedNetId, out Player target);
            if (target != null && !target.IsReady)
            {
                target = null;
            }

            foreach (Player kv in SpecList.Keys.ToList())
            {
                if (kv == null || !kv.IsReady)
                {
                    _ = SpecList.Remove(kv);
                }
            }

            var keysToUpdate = new HashSet<Player>();
            foreach (KeyValuePair<Player, HashSet<Player>> entry in SpecList.ToList())
            {
                if (entry.Value.Contains(player))
                {
                    _ = keysToUpdate.Add(entry.Key);
                }
            }

            foreach (Player key in keysToUpdate)
            {
                _ = SpecList[key].Remove(player);
                if (SpecList[key].Count == 0)
                {
                    _ = SpecList.Remove(key);
                }
            }

            if (target == null)
            {
                return;
            }

            if (!SpecList.ContainsKey(target))
            {
                SpecList[target] = new HashSet<Player>();
            }

            if (!SpecList[target].Contains(player))
            {
                _ = SpecList[target].Add(player);
            }
        }

        public static void HandleSpectatorTracking(Player player, OverwatchRole overwatch)
        {
            HandleSpectatorTracking(player, overwatch as SpectatorRole);
        }

        public static void RemoveFromSpectatorLists(Player player)
        {
            var keysToUpdate = new List<Player>();
            foreach (KeyValuePair<Player, HashSet<Player>> entry in SpecList.ToList())
            {
                if (entry.Value.Contains(player))
                {
                    keysToUpdate.Add(entry.Key);
                }
            }
            foreach (Player key in keysToUpdate)
            {
                _ = SpecList[key].Remove(player);
                if (SpecList[key].Count == 0)
                {
                    _ = SpecList.Remove(key);
                }
            }
        }
        public static HashSet<Player> HasRenamedPlayers = new();
        public static async void HandlePlayerRenamer(Player player)
        {
            if (player == null || HasRenamedPlayers.Contains(player))
            {
                return;
            }

            string pstr = await PhaseManager.GetPhaseProgressString(player);
            if (!HasRenamedPlayers.Contains(player))
            {
                player.ReferenceHub.nicknameSync.DisplayName = $"{pstr}{player.ReferenceHub.nicknameSync.MyNick}";
                _ = HasRenamedPlayers.Add(player);
            }
        }
    }
}
