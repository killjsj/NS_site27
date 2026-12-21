using NS_site27_api.Core;
using YamlDotNet.Serialization;

namespace FacilityNavigation
{
    public sealed class NavigationConfig : ModuleConfigBase
    {
        [YamlMember(Description = "首次烘焙后定期检查场景变化的间隔（秒，1 至 600）。")]
        public float ReconcileIntervalSeconds { get; set; } = 5f;

        [YamlMember(Description = "烘焙体素大小（米，0.05 至 0.3）。")]
        public float VoxelSize { get; set; } = 0.09f;

        [YamlMember(Description = "按角色与背包中的门卡权限规划路径。")]
        public bool KeycardAreaRouting { get; set; } = true;

        [YamlMember(Description = "遇阻后临时封锁通道的时长（秒，5 至 600）。")]
        public float BlockedCrossingSeconds { get; set; } = 45f;

        public void Normalize(System.Collections.Generic.ICollection<string> changes)
        {
            ReconcileIntervalSeconds = Clamp(nameof(ReconcileIntervalSeconds), ReconcileIntervalSeconds, 1f, 600f, changes);
            VoxelSize = Clamp(nameof(VoxelSize), VoxelSize, 0.05f, 0.3f, changes);
            BlockedCrossingSeconds = Clamp(nameof(BlockedCrossingSeconds), BlockedCrossingSeconds, 5f, 600f, changes);
        }

        private static float Clamp(string name, float value, float minimum, float maximum, System.Collections.Generic.ICollection<string> changes)
        {
            var original = value;
            value = float.IsNaN(value) ? minimum : System.Math.Max(minimum, System.Math.Min(maximum, value));
            if (value != original)
            {
                changes.Add($"Navigation.{name} {original} -> {value}");
            }

            return value;
        }
    }
}
