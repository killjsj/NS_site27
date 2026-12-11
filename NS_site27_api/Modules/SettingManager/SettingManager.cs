
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UserSettings.ServerSpecific;
namespace NS_site27_api.Modules.SettingManagement
{
    public class SettingManager : ModuleBase<SettingManagerConfig>
    {
        public static SettingManager Instance { get; private set; }

        public override string ModuleName => "SettingManager";
        public List<SettingBase> MenuCache { get; } = new List<SettingBase>();
        public Dictionary<Player, List<SettingBase>> PlayerMenuCache { get; } = new Dictionary<Player, List<SettingBase>>();

        public override void OnEnable()
        {
            LabApi.Events.Handlers.PlayerEvents.Left += OnPlayerLeft;
            LabApi.Events.Handlers.PlayerEvents.Joined += OnPlayerJoined;
            ServerSpecificSettingsSync.ServerOnSettingValueReceived += SettingBase.OnSettingUpdated;
            Instance = this;
        }

        public override void OnDisable()
        {
            MenuCache.Clear();
            LabApi.Events.Handlers.PlayerEvents.Left -= OnPlayerLeft;
            LabApi.Events.Handlers.PlayerEvents.Joined -= OnPlayerJoined;
            ServerSpecificSettingsSync.ServerOnSettingValueReceived -= SettingBase.OnSettingUpdated;

            PlayerMenuCache.Clear();
            Instance = null;
        }
        private void OnPlayerLeft(PlayerLeftEventArgs ev)
        {
            _ = PlayerMenuCache.Remove(ev.Player);
        }

        private void OnPlayerJoined(PlayerJoinedEventArgs ev)
        {
            Player player = ev.Player;
            if (player == null)
            {
                return;
            }

            Timing.CallDelayed(1f, () =>
            {
                if (player == null || Instance == null)
                {
                    return;
                }

                List<SettingBase> menu = new();
                if (MenuCache.Count > 0)
                {
                    menu.AddRange(MenuCache);
                }

                if (PlayerMenuCache.TryGetValue(player, out List<SettingBase> list) && list.Count > 0)
                {
                    menu.AddRange(list);
                }

                HashSet<int> seen = new();
                menu = menu.Where(x => x != null && seen.Add(x.Id)).ToList();
                if (menu.Count == 0)
                {
                    return;
                }

                SettingBase.SendToPlayer(player, menu);
            });
        }

        public IEnumerable<SettingBase> Register(Player player, SettingBase setting, bool bypassCheck = false)
        {
            return Register(player, new SettingBase[] { setting }, bypassCheck);
        }

        public IEnumerable<SettingBase> Register(Player player, IEnumerable<SettingBase> settings, bool bypassCheck = false)
        {
            if (player == null)
            {
                return Enumerable.Empty<SettingBase>();
            }

            if (!PlayerMenuCache.TryGetValue(player, out List<SettingBase> playerMenu))
            {
                playerMenu = new List<SettingBase>();
                PlayerMenuCache[player] = playerMenu;
            }

            List<SettingBase> result = SettingBase.RegisterForPlayer(
                player,
                (settings ?? Enumerable.Empty<SettingBase>()).Where(x => x != null && (bypassCheck || !playerMenu.Any(y => y.Id == x.Id)))
            ).ToList();

            foreach (SettingBase setting in result)
            {
                if (!playerMenu.Any(existing => existing.Id == setting.Id))
                {
                    playerMenu.Add(setting);
                }
            }

            SettingBase.SendToPlayer(player);
            SettingBase.SendToPlayer(player, playerMenu);
            return result;
        }

        public IEnumerable<SettingBase> Unregister(Player player, SettingBase setting = null, bool bypassCheck = false)
        {
            return Unregister(player, setting == null ? null : new SettingBase[] { setting }, bypassCheck);
        }

        public IEnumerable<SettingBase> Unregister(Player player, IEnumerable<SettingBase> settings = null, bool bypassCheck = false)
        {
            if (player == null)
            {
                return Enumerable.Empty<SettingBase>();
            }

            if (!PlayerMenuCache.TryGetValue(player, out List<SettingBase> playerMenu) || playerMenu.Count == 0)
            {
                return Enumerable.Empty<SettingBase>();
            }

            HashSet<int> settingIds = settings == null || !settings.Any(x => x != null)
                ? null
                : new HashSet<int>(settings.Where(x => x != null).Select(x => x.Id));
            List<SettingBase> result = playerMenu
                .Where(x => settingIds == null || settingIds.Contains(x.Id))
                .ToList();
            HashSet<int> orphanedHeaderIds = new HashSet<int>(result
                .Where(x => x.Header != null)
                .Select(x => x.Header.Id)
                .Where(id => !playerMenu.Any(x => !result.Contains(x) && x.Header?.Id == id)));
            result.AddRange(playerMenu.Where(x => x is HeaderSetting && orphanedHeaderIds.Contains(x.Id) && !result.Contains(x)));

            _ = playerMenu.RemoveAll(result.Contains);
            SettingBase.SendToPlayer(player, playerMenu);
            return result;
        }
        public SettingBase GetOrCreateKeybindSetting(
            int keyId,
            string name,
            KeyCode key,
            string desc,
            Action<Player, bool> onPressed)
        {
            SettingBase existing = MenuCache.FirstOrDefault(x => x.Id == keyId);
            if (existing != null)
            {
                return existing;
            }

            try
            {
                KeybindSetting setting = new(
                    keyId,
                    name,
                    key,
                    true,
                    hintDescription: desc,
                    onChanged: (p, sb) =>
                    {
                        if (sb is KeybindSetting kbs && kbs.Id == keyId)
                        {
                            onPressed(p, kbs.IsPressed);
                        }
                    });
                MenuCache.Add(setting);
                return setting;
            }
            catch
            {
                return null;
            }
        }
        public void RegisterForPlayer(Player player, SettingBase setting)
        {
            if (player == null || setting == null)
            {
                return;
            }

            Register(player, setting); 
        }
        public void UnregisterForPlayer(Player player, SettingBase setting)
        {
            if (player == null || setting == null)
            {
                return;
            }

            Unregister(player, setting);
        }
    }
}
