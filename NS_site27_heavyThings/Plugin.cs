global using ItemType = InventorySystem.Items.ItemType;
using Log = LabApi.Features.Console.Logger;
using LabApi.Events.Handlers;
using CommandSystem;
using HarmonyLib;
using NS_site27_heavy.Core;
using IModule = NS_site27_api.Core.IModule;
using NS_site27_heavy.heavy.SpecialWaveManager;
using System;
using System.Linq;
using System.Reflection;
using NS_site27_heavy.Modules.CustomContent;
using LabApi.Loader.Features.Plugins.Enums;

namespace NS_site27_heavy
{
    public class Plugin : LabApi.Loader.Features.Plugins.Plugin<PluginConfig>
    {
        public override string Name => "NS_site27_heavy";
        public override string Author => "killjsj";
        public override string Description => "Site27 special waves, roles, items and abilities";
        public override Version RequiredApiVersion => LabApi.Features.LabApiProperties.CurrentVersion;
        public override LoadPriority Priority => LoadPriority.Low;

        public static Plugin Instance { get; private set; }

        public override void Enable()
        {
            if (Config?.IsEnabled == false || Instance != null) return;
            Instance = this;
            HeavyCorePlugin.Instance = this;
            Log.Info("NS_site27 <color=red>heavy</color> plugin starting...");

            try
            {
                HeavyCorePlugin.Configs.Initialize(this);
                HeavyCorePlugin.Harmony = new Harmony("NS_site27.plugin.heavy");
                HeavyCorePlugin.Harmony.PatchAll(typeof(Plugin).Assembly);
                DiscoverAndLoadModules();
                Registry.Enable();
            }
            catch
            {
                Disable();
                throw;
            }

            ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
            ServerEvents.RoundRestarted += OnRestartingRound;
            Log.Info($"NS_site27 heavy plugin enabled with {HeavyCorePlugin.Modules.Count} modules.");
        }

        public override void Disable()
        {
            if (Instance != this) return;
            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
            ServerEvents.RoundRestarted -= OnRestartingRound;
            Registry.Disable();
            HeavyCorePlugin.RestartingRound();

            foreach (var module in HeavyCorePlugin.Modules.Reverse<IModule>())
            {
                try { module.OnDisable(); }
                catch (Exception ex) { Log.Error($"Error disabling module {module.ModuleName}: {ex}"); }
            }

            HeavyCorePlugin.Modules.Clear();
            HeavyCorePlugin.Harmony?.UnpatchAll(HeavyCorePlugin.Harmony.Id);
            HeavyCorePlugin.Harmony = null;
            HeavyCorePlugin.Instance = null;

            Log.Info("NS_site27 plugin heavy disabled.");
            Instance = null;
            HeavyCorePlugin.Configs.ClearCache();
        }

        public static void DiscoverAndLoadModules()
        {
            var assembly = typeof(Plugin).Assembly;
            var moduleTypes = assembly.GetTypes()
                .Where(t => !t.IsAbstract && !t.IsInterface && typeof(IModule).IsAssignableFrom(t)
                    && !typeof(NS_site27_api.Core.UI.DisplayKit.DisplayLayer).IsAssignableFrom(t))
                .ToList();

            foreach (var type in moduleTypes)
            {
                try
                {

                    var obj = (IModule)Activator.CreateInstance(type);
                    if (!obj.IsEnabled)
                    {
                        continue;
                    }

                    obj.OnEnable();
                    HeavyCorePlugin.Modules.Add(obj);

                    Log.Info($"Module '{obj.ModuleName}' loaded.");
                }
                catch (Exception ex)
                {
                    Log.Error($"Failed to load module {type.FullName}: {ex}");
                }
            }

        }
        private void OnWaitingForPlayers()
        {
            HeavyCorePlugin.RestartingRound();
        }

        private void OnRestartingRound()
        {
            HeavyCorePlugin.RestartingRound();
        }

    }

    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public class ReloadConfigCommand : ICommand
    {
        public string Command => "site27_reload_heavy";
        public string[] Aliases => new[] { "s27rlh" };
        public string Description => "Reload all module configs in heavy from disk";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (!sender.CheckPermission(PlayerPermissions.ServerConfigs, out response))
            {
                return false;
            }
            HeavyCorePlugin.Configs.ClearCache();

            foreach (var module in HeavyCorePlugin.Modules)
            {
                try { module.OnReloadConfig(); }
                catch (Exception ex) { Log.Error($"Error reloading module {module.ModuleName}: {ex}"); }
            }

            response = $"Config cache cleared, {HeavyCorePlugin.Modules.Count} modules reloaded.";
            return true;
        }
    }

    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public class ForceWaveCommand : ICommand
    {
        public string Command => "s27_forcewave";
        public string[] Aliases => new[] { "s27fw" };
        public string Description => "Force start a special wave by name";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (!sender.CheckPermission(PlayerPermissions.ServerConfigs, out response))
            {
                return false;
            }

            if (arguments.Count == 0)
            {
                response = "Usage: s27_forcewave <WaveName>,available waves:";
                foreach (var module in SpecWaveManager.RegWaves)
                {
                    response += $"\n- {module.WaveName}";
                }
                return false;
            }

            var waveName = arguments.First();
            var manager = HeavyCorePlugin.GetModule<SpecWaveManager>();
            if (manager == null)
            {
                response = "SpecWaveManager module is not loaded.";
                return false;
            }

            if (SpecWaveManager.StartWave(SpecWaveManager.GetWave(waveName)))
            {
                response = $"Started wave '{waveName}'.";
                return true;
            }

            response = $"Failed to start wave '{waveName}'. Check the wave name or whether another wave animation is running.";
            return false;
        }
    }
}
