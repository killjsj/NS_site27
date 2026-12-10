using HarmonyLib;
using InventorySystem;
using InventorySystem.Configs;
using InventorySystem.Items;
using InventorySystem.Items.Armor;
using InventorySystem.Items.Usables;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace NS_site27_api.Modules.HarmonyPatches.Patches
{
    [HarmonyPatch(typeof(InventoryLimits))]
    public class InventoryLimitsPatch
    {
        [HarmonyPatch(nameof(InventoryLimits.GetAmmoLimit), typeof(BodyArmor), typeof(ItemType))]
        [HarmonyPrefix]
        public static bool Prefix(BodyArmor armor, ItemType ammoType, ref ushort __result)
        {
            __result = 150;
            return false;
        }
        [HarmonyPatch(nameof(InventoryLimits.GetCategoryLimit), typeof(BodyArmor), typeof(ItemCategory))]
        [HarmonyPrefix]
        public static bool FireArmnPrefix(BodyArmor armor, ItemCategory category, ref sbyte __result)
        {
            __result = 8;
            return false;
        }
    }
}
