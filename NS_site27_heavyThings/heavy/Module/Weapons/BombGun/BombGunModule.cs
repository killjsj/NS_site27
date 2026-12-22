using InventorySystem.Items.Pickups;
using Item = LabApi.Features.Wrappers.Item;
using Pickup = LabApi.Features.Wrappers.Pickup;
using LabApi.Events.Handlers;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp914Events;
using NS_site27_heavy.Core;
using System.Collections.Generic;
using UnityEngine;

namespace NS_site27_heavy.Modules.Weapons.BombGun
{
    public class BombGunConfig : NS_site27_api.Core.ModuleConfigBase
    {
        public int MaxBombs { get; set; } = 100;
        public float ShootForce { get; set; } = 25f;
    }

    public class BombGunModule : HeavyModule<BombGunConfig>
    {
        public override string ModuleName => "BombGun";
        public static HashSet<ushort> BombGunSerials = new();
        internal static readonly HashSet<ushort> Grenades = new();
        public static int ActiveGrenades => Grenades.Count;
        public static BombGunModule Ins { get; private set; }
        public static int MaxActiveGrenades => (Ins?.Config.MaxBombs + 200) ?? 300;

        public BombHandle Handler = new();

        public override void OnEnable()
        {
            Ins = this;
            ServerEvents.RoundRestarted += Reset;
            ItemPickupBase.OnPickupDestroyed += PickupDestroyed;
            PlayerEvents.ShotWeapon += Handler.OnPlayerShotWeapon;
            Scp914Events.ProcessingPickup += Handler.OnUpgradingPickup;
            Scp914Events.ProcessingInventoryItem += Handler.OnUpgradingInventoryItem;
        }

        public override void OnDisable()
        {
            Ins = null;
            ServerEvents.RoundRestarted -= Reset;
            ItemPickupBase.OnPickupDestroyed -= PickupDestroyed;
            PlayerEvents.ShotWeapon -= Handler.OnPlayerShotWeapon;
            Scp914Events.ProcessingPickup -= Handler.OnUpgradingPickup;
            Scp914Events.ProcessingInventoryItem -= Handler.OnUpgradingInventoryItem;
            Reset();
        }

        private static void PickupDestroyed(ItemPickupBase pickup) => Grenades.Remove(pickup.ItemId.SerialNumber);

        private static void Reset()
        {
            Grenades.Clear();
            BombGunSerials.Clear();
        }
    }

    public class BombHandle
    {
        public void OnPlayerShotWeapon(PlayerShotWeaponEventArgs ev)
        {
            var player = ev.Player;
            var gun = ev.FirearmItem;

            if (!BombGunModule.BombGunSerials.Contains(gun.Serial))
            {
                return;
            }

            if (BombGunModule.ActiveGrenades >= BombGunModule.MaxActiveGrenades)
            {
                return;
            }

            var pos = player.Camera.position + (player.Camera.forward * UnityEngine.Random.value);
            var pickup = Pickup.Create(ItemType.GrenadeHE, pos, Quaternion.identity);

            if (pickup?.Rigidbody != null)
            {
                pickup.Rigidbody.AddForce(player.Camera.forward * BombGunModule.Ins.Config.ShootForce, ForceMode.Impulse);
                BombGunModule.Grenades.Add(pickup.Serial);
            }
        }

        public void OnUpgradingPickup(Scp914ProcessingPickupEventArgs ev)
        {
            if (ev.Pickup != null && BombGunModule.BombGunSerials.Contains(ev.Pickup.Serial))
            {
                ev.IsAllowed = false;
            }
        }

        public void OnUpgradingInventoryItem(Scp914ProcessingInventoryItemEventArgs ev)
        {
            if (ev.Item != null && BombGunModule.BombGunSerials.Contains(ev.Item.Serial))
            {
                ev.IsAllowed = false;
            }
        }

        public static void RegisterGun(Item gun)
        {
            if (!BombGunModule.BombGunSerials.Contains(gun.Serial))
            {
                _ = BombGunModule.BombGunSerials.Add(gun.Serial);
            }
        }

        public static void RegisterGun(Pickup gun)
        {
            if (!BombGunModule.BombGunSerials.Contains(gun.Serial))
            {
                _ = BombGunModule.BombGunSerials.Add(gun.Serial);
            }
        }
    }
}
