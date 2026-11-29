using Google.Protobuf.WellKnownTypes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NS_site27_api.Modules.FFSystem
{
    using CustomPlayerEffects;

#pragma warning disable SA1402
    using Footprinting;
    using HarmonyLib;
    using LabApi.Features.Wrappers;
    using MapGeneration;
    using PlayerRoles;
    using PlayerStatsSystem;
    using System;
    using System.Collections.Generic;
    using System.Reflection.Emit;
    using UnityEngine.Pool;
    using static HarmonyLib.AccessTools;
    public static class FFExtensions
    {
        public static void SetFriendlyFire(this Player player, RoleTypeId roleToAdd, float ffMult)
        {
            if (IndividualFriendlyFire.FriendlyFireMultiplier.TryGetValue(player, out var dict))
            {
                dict[roleToAdd] = ffMult;
            }
        }
        public static bool TryRemoveFriendlyFire(this Player player, RoleTypeId roleToRemove)
        {
            if(IndividualFriendlyFire.FriendlyFireMultiplier.TryGetValue(player,out var dict))
            {
                return dict.Remove(roleToRemove);
            }
            return false;
        }
    }
        /// <summary>
        /// Checks friendly fire rules.
        /// </summary>
        public static class IndividualFriendlyFire
    {
        public static  Dictionary<Player, Dictionary<RoleTypeId, float>> FriendlyFireMultiplier { get; set; } = new();

        /// <summary>
        /// Checks if there can be damage between two players, according to the FF rules.
        /// </summary>
        /// <param name="attackerHub">The person attacking.</param>
        /// <param name="victimHub">The person being attacked.</param>
        /// <returns>True if the attacker can damage the victim.</returns>
        /// <remarks>Use <see cref="CheckFriendlyFirePlayer(Footprint, ReferenceHub)"/> instead of this if the damage is not done instantly.</remarks>
        public static bool CheckFriendlyFirePlayer(ReferenceHub attackerHub, ReferenceHub victimHub) => CheckFriendlyFirePlayer(new Footprint(attackerHub), victimHub);

        /// <summary>
        /// Checks if there can be damage between two players, according to the FF rules.
        /// </summary>
        /// <param name="attackerFootprint">The person attacking.</param>
        /// <param name="victimHub">The person being attacked.</param>
        /// <returns>True if the attacker can damage the victim.</returns>
        public static bool CheckFriendlyFirePlayer(Footprint attackerFootprint, ReferenceHub victimHub) => CheckFriendlyFirePlayerRules(attackerFootprint, victimHub, out _);

        /// <summary>
        /// Checks if there can be damage between two players, according to the FF rules.
        /// </summary>
        /// <param name="attackerHub">The person attacking.</param>
        /// <param name="victimHub">The person being attacked.</param>
        /// <returns>True if the attacker can damage the victim.</returns>
        /// <remarks>Use <see cref="CheckFriendlyFirePlayerHitbox(Footprint, ReferenceHub)"/> instead of this if the damage is not done instantly.</remarks>
        public static bool CheckFriendlyFirePlayerHitbox(ReferenceHub attackerHub, ReferenceHub victimHub) => CheckFriendlyFirePlayerHitbox(new Footprint(attackerHub), victimHub, out _);

        /// <summary>
        /// Checks if there can be damage between two players, according to the FF rules.
        /// </summary>
        /// <param name="attackerFootprint">The person attacking.</param>
        /// <param name="victimHub">The person being attacked.</param>
        /// <returns>True if the attacker can damage the victim.</returns>
        public static bool CheckFriendlyFirePlayerHitbox(Footprint attackerFootprint, ReferenceHub victimHub, out float ffMultiplier) => CheckFriendlyFirePlayerRules(attackerFootprint, victimHub, out ffMultiplier);

        /// <summary>
        /// Checks if there can be damage between two players, according to the FF rules.
        /// </summary>
        /// <param name="attackerHub">The person attacking.</param>
        /// <param name="victimHub">The person being attacked.</param>
        /// <param name="ffMultiplier"> FF multiplier. </param>
        /// <returns> True if the attacker can damage the victim.</returns>
        /// <remarks> Friendly fire multiplier is also provided back if needed. </remarks>
        /// <remarks>Use <see cref="CheckFriendlyFirePlayerRules(Footprint, ReferenceHub, out float)"/> instead of this if the damage is not done instantly.</remarks>
        public static bool CheckFriendlyFirePlayerRules(ReferenceHub attackerHub, ReferenceHub victimHub, out float ffMultiplier) => CheckFriendlyFirePlayerRules(new Footprint(attackerHub), victimHub, out ffMultiplier);

        /// <summary>
        /// Checks if there can be damage between two players, according to the FF rules.
        /// </summary>
        /// <param name="attackerFootprint">The person attacking.</param>
        /// <param name="victimHub">The person being attacked.</param>
        /// <param name="ffMultiplier"> FF multiplier. </param>
        /// <returns> True if the attacker can damage the victim.</returns>
        /// <remarks> Friendly fire multiplier is also provided back if needed. </remarks>
        public static bool CheckFriendlyFirePlayerRules(Footprint attackerFootprint, ReferenceHub victimHub, out float ffMultiplier)
        {
            ffMultiplier = 1f;

            // Return false, no custom friendly fire allowed, default to NW logic for FF. No point in processing if FF is enabled across the board.
            if (Server.FriendlyFire)
            {
                return false;
            }

            // Always allow damage from Server.Host
            if (attackerFootprint.Hub == Server.Host.ReferenceHub)
                return false;

            // Only check friendlyFire if the FootPrint hasn't changed (Fix for Grenade not dealing damage because it's from a dead player)
            if (attackerFootprint.LifeIdentifier != new Footprint(attackerFootprint.Hub).LifeIdentifier)
            {
                return false;
            }

            // Check if attackerFootprint.Hub or victimHub is null and log debug information
            if (attackerFootprint.Hub is null || victimHub is null)
            {

                Log.Debug($"CheckFriendlyFirePlayerRules, Attacker hub null: {attackerFootprint.Hub is null}, Victim hub null: {victimHub is null}");
                return false;
            }

            try
            {
                Player attacker = Player.Get(attackerFootprint.Hub);
                Player victim = Player.Get(victimHub);

                if (attacker is null || victim is null)
                {
                    Log.Debug($"CheckFriendlyFirePlayerRules, Attacker null: {attacker is null}, Victim null: {victim is null}");

                    return false;
                }

                if (attacker == victim)
                {
                    Log.Debug("CheckFriendlyFirePlayerRules, Attacker player was equal to Victim, likely suicide");
                    return false;
                }

                Log.Debug($"CheckFriendlyFirePlayerRules, Attacker role {attacker.Role} and Victim {victim.Role}");
                if (!FriendlyFireMultiplier.IsEmpty() &&
                    FriendlyFireMultiplier.TryGetValue(attacker,out var ff) && !ff.IsEmpty() && ff.TryGetValue(victim.Role, out ffMultiplier) && ffMultiplier != 0)
                {
                    return true;
                }
            }
            catch (Exception ex)
            {
                Log.Error($"CheckFriendlyFirePlayerRules failed to handle friendly fire because: {ex}");
            }

            return false;
        }
    }

    /// <summary>
    /// Patches <see cref="HitboxIdentity.IsDamageable(ReferenceHub, ReferenceHub)"/>.
    /// </summary>
    [HarmonyPatch(typeof(HitboxIdentity), nameof(HitboxIdentity.IsDamageable), typeof(ReferenceHub), typeof(ReferenceHub))]
    internal static class HitboxIdentityCheckFriendlyFire
    {
        [HarmonyPrefix]
        private static bool Prefix(ReferenceHub attacker, ReferenceHub victim,ref bool __result)
        {
            var damageable = IndividualFriendlyFire.CheckFriendlyFirePlayer(attacker, victim);
            __result = damageable;
            return !damageable;
        }
    }

    /// <summary>
    /// Patches <see cref="AttackerDamageHandler.ProcessDamage(ReferenceHub)"/> to allow or disallow friendly fire.
    /// </summary>
    [HarmonyPatch(typeof(AttackerDamageHandler), nameof(AttackerDamageHandler.ProcessDamage))]
    internal static class ProcessDamagePatch
    {
        private static bool DisableSpawnProtect(ReferenceHub attacker, ReferenceHub target)
        {
            return !(attacker == null) && (SpawnProtected.CanShoot && SpawnProtected.CheckPlayer(attacker)) && attacker != target;
        }
        [HarmonyPrefix]
        private static bool Prefix(AttackerDamageHandler __instance,ReferenceHub ply)
        {
            var damageable = IndividualFriendlyFire.CheckFriendlyFirePlayerRules(__instance.Attacker, ply,out var ffMultiplier);
            if (damageable)
            {
                if (DisableSpawnProtect(__instance.Attacker.Hub, ply))
                {
                    __instance.Damage = 0f;
                    return false;
                }
                __instance.ForceFullFriendlyFire = true;
                if (ply.networkIdentity.netId == __instance.Attacker.NetId || __instance.ForceFullFriendlyFire)
                {
                    if (!__instance.AllowSelfDamage && !__instance.ForceFullFriendlyFire)
                    {
                        __instance.Damage = 0f;
                        return false;
                    }
                    if(ply.networkIdentity.netId == __instance.Attacker.NetId)
                        __instance.IsSuicide = true;
                    __instance.Damage *= ffMultiplier;
                }
                StatusEffectBase[] allEffects = ply.playerEffectsController.AllEffects;
                for (int i = 0; i < allEffects.Length; i++)
                {
                    IDamageModifierEffect damageModifierEffect = allEffects[i] as IDamageModifierEffect;
                    if (damageModifierEffect != null && damageModifierEffect.DamageModifierActive)
                    {
                        __instance.Damage *= damageModifierEffect.GetDamageModifier(__instance.Damage, __instance, __instance.Hitbox);
                    }
                }
                return false;
            }
            return true;
        }
    }
}
