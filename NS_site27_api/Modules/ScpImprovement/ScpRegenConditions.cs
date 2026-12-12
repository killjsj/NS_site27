using LabApi.Features.Wrappers;

namespace NS_site27_api.Modules.ScpImprovement
{
    public static class ScpRegenConditions
    {
        public static float GetMultiplier(Player player)
        {
            return HealModifiers.GetMultiplier(player);
        }
    }
}
