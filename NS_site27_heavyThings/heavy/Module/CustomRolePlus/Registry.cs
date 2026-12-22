using CommandSystem;
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Pickups;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using Logger = LabApi.Features.Console.Logger;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core.UI.DisplayKit;
using NS_site27_heavy.Modules.Abilities;
using System;
using System.Collections.Generic;
using System.Linq;

namespace NS_site27_heavy.Modules.CustomContent
{
    [AttributeUsage(AttributeTargets.Class)]
    internal sealed class HeavyItemAttribute : Attribute
    {
        public ItemType Type { get; }
        public HeavyItemAttribute(ItemType type) => Type = type;
    }

    internal static class Registry
    {
        internal static readonly Dictionary<uint, CustomItemPlus> Items = new();
        internal static readonly Dictionary<uint, CustomRolePlus> Roles = new();
        private static readonly abilitiesLayer Layer = new();
        private static CoroutineHandle checker;
        private static bool layerRegistered;

        internal static void Enable()
        {
            if (DisplayKitRunner.Instance != null)
            {
                Layer.OnEnable();
                layerRegistered = true;
            }
            foreach (var type in typeof(Registry).Assembly.GetTypes().Where(t => !t.IsAbstract))
            {
                try
                {
                    if (typeof(CustomRolePlus).IsAssignableFrom(type))
                    {
                        var role = (CustomRolePlus)Activator.CreateInstance(type);
                        if (Roles.ContainsKey(role.Id)) throw new InvalidOperationException($"Duplicate role ID {role.Id}");
                        try { role.Init(); }
                        catch { role.Destroy(); throw; }
                        Roles.Add(role.Id, role);
                    }
                    else if (typeof(CustomItemPlus).IsAssignableFrom(type))
                    {
                        var item = (CustomItemPlus)Activator.CreateInstance(type);
                        var attribute = (HeavyItemAttribute)Attribute.GetCustomAttribute(type, typeof(HeavyItemAttribute));
                        if (attribute != null) item.Type = attribute.Type;
                        if (Items.ContainsKey(item.Id)) throw new InvalidOperationException($"Duplicate item ID {item.Id}");
                        try { item.Register(); }
                        catch { item.Unregister(); throw; }
                        Items.Add(item.Id, item);
                    }
                }
                catch (Exception ex) { Logger.Error($"Failed to register {type.FullName} - {ex}"); }
            }

            PlayerEvents.ChangedRole += ChangedRole;
            PlayerEvents.Left += Left;
            PlayerEvents.PickedUpItem += PickedUp;
            PlayerEvents.PickedUpArmor += PickedUpArmor;
            PlayerEvents.DroppedItem += Dropped;
            PlayerEvents.UsedItem += Used;
            PlayerEvents.FlippedCoin += Flipped;
            InventoryExtensions.OnItemRemoved += Removed;
            ItemPickupBase.OnPickupDestroyed += Destroyed;
            ServerEvents.RoundRestarted += Reset;
            Logger.Info($"Heavy registered {Roles.Count} roles and {Items.Count} items.");
            checker = Timing.RunCoroutine(CustomItemPlus.AvailabilityChecker());
        }

        internal static void Disable()
        {
            PlayerEvents.ChangedRole -= ChangedRole;
            PlayerEvents.Left -= Left;
            PlayerEvents.PickedUpItem -= PickedUp;
            PlayerEvents.PickedUpArmor -= PickedUpArmor;
            PlayerEvents.DroppedItem -= Dropped;
            PlayerEvents.UsedItem -= Used;
            PlayerEvents.FlippedCoin -= Flipped;
            InventoryExtensions.OnItemRemoved -= Removed;
            ItemPickupBase.OnPickupDestroyed -= Destroyed;
            ServerEvents.RoundRestarted -= Reset;
            if (checker.IsRunning) Timing.KillCoroutines(checker);
            Reset();
            foreach (var item in Items.Values)
                try { item.Unregister(); } catch (Exception ex) { Logger.Error(ex); }
            foreach (var role in Roles.Values)
                try { role.Destroy(); } catch (Exception ex) { Logger.Error(ex); }
            Items.Clear();
            Roles.Clear();
            if (layerRegistered && DisplayKitRunner.Instance != null) Layer.OnDisable();
            layerRegistered = false;
        }

        private static void Reset()
        {
            foreach (var player in CustomRolePlus.Active.Keys.Union(CustomItemPlus.PlayerItems.Keys).ToArray())
            {
                try { Clear(player); }
                catch (Exception ex) { Logger.Error(ex); }
            }
            CustomRolePlus.Active.Clear();
            KeyAbility.activeAbilities.Clear();
            PassAbility.activeAbilities.Clear();
            ItemKeyAbility.activeAbilities.Clear();
            CustomItemPlus.PlayerItems.Clear();
            CustomItemPlus.ItemMappingBySerial.Clear();
            CustomItemPlus.ItemAbilities.Clear();
            PlayerAbilitySet.PlayerAbilities.Clear();
        }

        private static void Clear(Player player)
        {
            CustomRolePlus.Remove(player);
            if (CustomItemPlus.PlayerItems.TryGetValue(player, out var items))
                foreach (var (serial, _) in items.ToArray()) CustomItemPlus.Detach(player, serial);
            PlayerAbilitySet.PlayerAbilities.Remove(player);
            CustomRolePlus.RemoveAbilityMessage(player);
        }

        private static void Left(PlayerLeftEventArgs ev)
        {
            if (ev.Player != null) Clear(ev.Player);
        }
        private static void ChangedRole(PlayerChangedRoleEventArgs ev) => CustomRolePlus.Remove(ev.Player);
        private static void PickedUp(PlayerPickedUpItemEventArgs ev) => ev.Item.GetItemsCustom()?.Acquire(ev.Player, ev.Item);
        private static void PickedUpArmor(PlayerPickedUpArmorEventArgs ev) => ev.Item.GetItemsCustom()?.Acquire(ev.Player, ev.Item);
        private static void Used(PlayerUsedItemEventArgs ev) => ev.Item.GetItemsCustom()?.Use(ev.Player, ev.Item);
        private static void Flipped(PlayerFlippedCoinEventArgs ev) => ev.Item.GetItemsCustom()?.Use(ev.Player, ev.Item);

        private static void Dropped(PlayerDroppedItemEventArgs ev)
        {
            if (CustomItemPlus.ItemMappingBySerial.TryGetValue(ev.Pickup.Serial, out var item))
            {
                ev.Pickup.Weight = item.Weight;
                ev.Pickup.Transform.localScale = item.Scale;
            }
        }

        private static void Removed(ReferenceHub hub, ItemBase item, ItemPickupBase pickup)
        {
            if (item == null) return;
            ushort serial = item.ItemId.SerialNumber;
            if (!CustomItemPlus.ItemMappingBySerial.ContainsKey(serial)) return;
            if (Player.Get(hub) is Player player) CustomItemPlus.Detach(player, serial);
            if (pickup == null) CheckDestroyed(serial);
        }

        private static void Destroyed(ItemPickupBase pickup) => CheckDestroyed(pickup.ItemId.SerialNumber);

        // A pickup and its inventory item share a serial during transfer.
        private static void CheckDestroyed(ushort serial)
        {
            if (!CustomItemPlus.ItemMappingBySerial.TryGetValue(serial, out var custom)) return;
            Timing.CallDelayed(0f, () =>
            {
                if (Item.Get(serial) != null || Pickup.Get(serial) != null) return;
                if (CustomItemPlus.ItemMappingBySerial.TryGetValue(serial, out var current) && current == custom)
                    CustomItemPlus.ItemMappingBySerial.Remove(serial);
            });
        }
    }

    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public sealed class HeavyGiveCommand : ICommand
    {
        public string Command => "s27_give";
        public string[] Aliases => Array.Empty<string>();
        public string Description => "s27_give <item|role> <id> <player id>";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (!sender.CheckPermission(PlayerPermissions.ServerConfigs, out response)) return false;
            var args = arguments.ToArray();
            response = Description;
            if (args.Length != 3 || !uint.TryParse(args[1], out var id) || !int.TryParse(args[2], out var target))
                return false;
            var player = Player.Get(target);
            if (player == null) { response = "Player not found."; return false; }
            bool success;
            if (args[0] == "role")
            {
                success = Registry.Roles.TryGetValue(id, out var role) && role.AddRole(player);
            }
            else if (args[0] == "item")
                success = Registry.Items.TryGetValue(id, out var item) && item.Give(player);
            else return false;
            response = success ? "Assigned." : "Unknown ID or assignment failed.";
            return success;
        }
    }
}
