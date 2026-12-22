using LabApi.Features.Console;
using LabApi.Loader;
using System;
using System.Collections.Generic;
using System.IO;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace NS_site27_api.Core
{
    public abstract class ModuleConfigBase
    {
        [YamlIgnore]
        public string ModuleName { get; set; }
        [YamlMember(Description = "是否启用 reload不重载这个 需要重启服务器")]
        public bool IsEnabled { get; set; } = true;

    }
    public class NullModuleConfig : ModuleConfigBase
    {

    }

    public static class ModuleConfigManager
    {
        private static readonly ModuleConfigStore Store = new();
        public static string ConfigDir => Store.ConfigDir;
        public static void Initialize(Plugin plugin) => Store.Initialize(plugin);
        public static void ClearCache() => Store.ClearCache();
        public static T Get<T>(string moduleName) where T : ModuleConfigBase, new() => Store.Get<T>(moduleName);
    }

    public sealed class ModuleConfigStore
    {
        private static readonly IDeserializer Deserializer = new DeserializerBuilder()
            .WithNamingConvention(UnderscoredNamingConvention.Instance)
                        .IncludeNonPublicProperties()
            .Build();

        private static readonly ISerializer Serializer = new SerializerBuilder()
            .WithNamingConvention(UnderscoredNamingConvention.Instance)
            .ConfigureDefaultValuesHandling(DefaultValuesHandling.OmitDefaults)
            .Build();

        private readonly Dictionary<string, object> ConfigCache = new();
        public string ConfigDir { get; private set; }

        public void Initialize(LabApi.Loader.Features.Plugins.Plugin plugin)
        {
            ClearCache();
            ConfigDir = Path.Combine(ConfigurationLoader.GetConfigDirectory(plugin).FullName, "ModulesConfig", ServerStatic.ServerPort.ToString());
            if (!Directory.Exists(ConfigDir))
            {
                _ = Directory.CreateDirectory(ConfigDir);
            }
        }

        public void ClearCache()
        {
            ConfigCache.Clear();
        }
        public T Get<T>(string moduleName) where T : ModuleConfigBase, new()
        {
            if (ConfigCache.TryGetValue(moduleName, out object cached))
            {
                return (T)cached;
            }

            string path = Path.Combine(ConfigDir, $"{moduleName}.yml");

            if (File.Exists(path))
            {
                try
                {
                    string yaml = File.ReadAllText(path);
                    T config = Deserializer.Deserialize<T>(yaml);
                    config.ModuleName = moduleName;
                    ConfigCache[moduleName] = config;
                    return config;
                }
                catch (Exception ex)
                {
                    Logger.Warn($"Failed to load config for {moduleName}, using defaults: {ex.Message}");
                    var fallback = new T { ModuleName = moduleName };
                    ConfigCache[moduleName] = fallback;
                    return fallback;
                }
            }

            var defaultConfig = new T { ModuleName = moduleName };
            ConfigCache[moduleName] = defaultConfig;

            try
            {
                _ = Directory.CreateDirectory(ConfigDir);
                File.WriteAllText(path, Serializer.Serialize(defaultConfig));
                Logger.Info($"Created default config for module {moduleName} at {path}");
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to write default config for {moduleName}: {ex}");
            }

            return defaultConfig;
        }
    }
}
