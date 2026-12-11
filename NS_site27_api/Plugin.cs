using CommandSystem;
using DisplayKit.Elements;
using DisplayKit.Interfaces;
using HarmonyLib;
using InventorySystem.Items.Firearms.Modules.Scp127;
using LabApi.Events.Handlers;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;
using LabApi.Loader.Features.Plugins.Enums;
using NS_site27_api.Core;
using NS_site27_api.Core.UI.DisplayKit;
using NS_site27_api.Modules.MySQL;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Collections.Concurrent;
using UnityEngine.UIElements;


namespace NS_site27_api
{
    public class Plugin : LabApi.Loader.Features.Plugins.Plugin<PluginConfig>
    {
        public override string Name => "NS_site27";
        public override string Description => "NS_site27 server API plugin";
        public override string Author => "killjsj";
        public override Version RequiredApiVersion => LabApi.Features.LabApiProperties.CurrentVersion;

        public override LoadPriority Priority => LoadPriority.High;
        public static Plugin Instance { get; private set; }
        public MySQLConnect connect = new();

        public override void Enable()
        {
            Instance = this;
            CorePlugin.Instance = this;
            Logger.Info("NS_site27 plugin starting...");

            ModuleConfigManager.Initialize(this);

            DisplayKitRunner d = new();
            d.Enable();
            if (Config.IsEnableDatabase)
            {
                _ = connect.ConnectAsync(Config.IpAddress, Config.Port, Config.Username, Config.Password, Config.Database);
            }

            CorePlugin.Harmony = new Harmony("NS_site27.plugin");
            PatchDisplayKitBaseElementGetters(CorePlugin.Harmony);
            CorePlugin.Harmony.PatchAll();

            DiscoverAndLoadModules();
            ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
            ServerEvents.RoundRestarted += OnRestartingRound;

            Logger.Info($"NS_site27 plugin enabled with {CorePlugin.Modules.Count} modules.");
        }

        public override void Disable()
        {
            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
            ServerEvents.RoundRestarted -= OnRestartingRound;

            DisplayKitRunner.Instance?.Disable();

            foreach (IModule module in CorePlugin.Modules.Reverse<IModule>())
            {
                try { module.OnDisable(); }
                catch (Exception ex) { Logger.Error($"Error disabling module {module.ModuleName}: {ex}"); }
            }

            CorePlugin.Modules.Clear();
            CorePlugin.Harmony.UnpatchAll();
            CorePlugin.Harmony = null;
            CorePlugin.Instance = null;
            connect.Close();

            Logger.Info("NS_site27 plugin disabled.");
        }

        public override void LoadConfigs()
        {
            base.LoadConfigs();
        }

        private static void PatchDisplayKitBaseElementGetters(Harmony harmony)
        {
            MethodInfo prefix = typeof(Plugin).GetMethod(nameof(EnsureDisplayKitBaseElementPrepared), BindingFlags.Static | BindingFlags.NonPublic);
            HarmonyMethod harmonyPrefix = new(prefix);

            foreach (Type elementType in new[] { typeof(DisplayElement), typeof(DisplayText) })
            {
                MethodInfo getter = elementType.BaseType.GetProperty(nameof(IDisplayElement.BaseElement), BindingFlags.Public | BindingFlags.Instance).GetGetMethod();
                harmony.Patch(getter, prefix: harmonyPrefix);
            }
        }

        private static readonly ConcurrentDictionary<Type, PropertyInfo> BaseProperties = new();

        private static void EnsureDisplayKitBaseElementPrepared(object __instance)
        {
            if (__instance is not IDisplayElement element)
            {
                return;
            }

            PropertyInfo baseProperty = BaseProperties.GetOrAdd(__instance.GetType(), type => type.GetProperty("Base", BindingFlags.Public | BindingFlags.Instance));
            if (baseProperty.GetValue(__instance) == null)
            {
                element.InternalPrepare();
            }
        }

        public static void DiscoverAndLoadModules()
        {
            Assembly assembly = Assembly.GetCallingAssembly();
            List<Type> moduleTypes = assembly.GetTypes()
                .Where(t => !t.IsAbstract && !t.IsInterface && typeof(IModule).IsAssignableFrom(t))
                .ToList();

            foreach (Type type in moduleTypes)
            {
                try
                {

                    IModule obj = (IModule)Activator.CreateInstance(type, true);
                    if (!obj.IsEnabled)
                    {
                        continue;
                    }

                    obj.OnEnable();
                    CorePlugin.Modules.Add(obj);

                    Logger.Info($"Module '{obj.ModuleName}' loaded.");
                }
                catch (Exception ex)
                {
                    Logger.Error($"Failed to load module {type.FullName}: {ex}");
                }
            }

        }
        private void OnWaitingForPlayers()
        {
            CorePlugin.RestartingRound();
        }

        private void OnRestartingRound()
        {
            CorePlugin.RestartingRound();
        }
    }

    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public class FuckItGetAllSCP127LinesCommand : ICommand
    {
        public string Command => "FIGA127";
        public string[] Aliases => new[] { "" };
        public string Description => ";";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if(Player.TryGet(sender, out Player player) && Enum.TryParse(arguments.First(), out Scp127VoiceLinesTranslation line))
            {
                bool s = false;
                foreach (var item in player.Items)
                {
                    if (item is Scp127Firearm scp127)
                    {
                        scp127.PlayVoiceline(line, Scp127VoiceTriggerBase.VoiceLinePriority.VeryHigh);
                        s = true;
                        break;
                    }
                }
                if (!s)
                {
                    response = "You don't have SCP-127.";
                    return false;
                }
            }
            response = "Success.";
            return true;
        }
    }
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public class ReloadConfigCommand : ICommand
    {
        public string Command => "site27_reload";
        public string[] Aliases => new[] { "s27rl" };
        public string Description => "Reload all module configs from disk";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (!sender.CheckPermission(PlayerPermissions.ServerConfigs, out response))
            {
                return false;
            }
            ModuleConfigManager.ClearCache();

            foreach (IModule module in CorePlugin.Modules)
            {
                try { module.OnReloadConfig(); }
                catch (Exception ex) { Logger.Error($"Error reloading module {module.ModuleName}: {ex}"); }
            }

            response = $"Config cache cleared, {CorePlugin.Modules.Count} modules reloaded.";
            return true;
        }
    }
}
