using LabApi.Features.Wrappers;
using NS_site27_api.Core;
using System.Collections.Generic;

namespace NS_site27_api.Modules.ScpImprovement

{
    public interface IModifyHeal : IModule
    {
        float GetHealMultiplier(Player player);
    }

    public static class HealModifiers
    {
        private static readonly List<IModifyHeal> List = new();

        public static void Register(IModifyHeal modifier)
        {
            if (modifier != null && !List.Contains(modifier))
            {
                List.Add(modifier);
            }
        }

        public static void Unregister(IModifyHeal modifier)
        {
            if (modifier != null)
            {
                _ = List.Remove(modifier);
            }
        }

        public static float GetMultiplier(Player player)
        {
            float multiplier = 1f;
            if (player == null)
            {
                return multiplier;
            }

            for (int i = 0; i < List.Count; i++)
            {
                IModifyHeal modifier = List[i];
                if (modifier != null && modifier.IsEnabled)
                {
                    multiplier *= modifier.GetHealMultiplier(player);
                }
            }

            return multiplier;
        }
    }
}
