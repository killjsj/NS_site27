using NS_site27_api.Core;
using MEC;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace NS_site27_heavy.Core
{
    public static class HeavyCorePlugin
    {
        public static ModuleConfigStore Configs { get; } = new();
        public static Plugin Instance { get; internal set; }
        public static HarmonyLib.Harmony Harmony { get; internal set; }
        public static List<IModule> Modules { get; } = new List<IModule>();
        public static List<CoroutineHandle> ClearOnEnd { get; } = new List<CoroutineHandle>();

        public static string ConfigFolder => LabApi.Loader.ConfigurationLoader.GetConfigDirectory(Instance).FullName;

        public static CoroutineHandle RunCoroutine(IEnumerator<float> coroutine, bool stopOnEnd = true)
        {
            var ch = Timing.RunCoroutine(coroutine);
            if (stopOnEnd)
            {
                ClearOnEnd.Add(ch);
            }

            return ch;
        }
        public static T GetModule<T>() where T : IModule
        {
            return Modules.OfType<T>().FirstOrDefault();
        }
        public static void RestartingRound()
        {
            foreach (var item in ClearOnEnd)
            {
                if (item.IsRunning)
                {
                    _ = Timing.KillCoroutines(item);
                }
            }
            ClearOnEnd.Clear();
            GameServices.Reset();
        }
    }
    public abstract class HeavyModule<T> : ModuleBase<T> where T : ModuleConfigBase, new()
    {
        public override T GetConfig() => HeavyCorePlugin.Configs.Get<T>(ModuleName);
    }

    public class PluginConfig
    {
        [Description("插件是否启用")]
        public bool IsEnabled { get; set; } = true;
        public bool Debug { get; set; }
    }
}
