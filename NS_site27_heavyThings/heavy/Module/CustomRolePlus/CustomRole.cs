// -----------------------------------------------------------------------
// <copyright file="CustomRole.cs" company="ExMod Team">
// Copyright (c) ExMod Team. All rights reserved.
// Licensed under the CC BY-SA 3.0 license.
// </copyright>
// -----------------------------------------------------------------------

// Adapted for Heavy and LabAPI from ExMod-Team/EXILED v9.15.3.
// https://github.com/ExMod-Team/EXILED/blob/v9.15.3/EXILED/Exiled.CustomRoles/API/Features/CustomRole.cs
// This adaptation is licensed under CC BY-SA 3.0. See LICENSE-EXILED.txt.
// Changes: LabAPI player operations, Heavy inventory and ability hooks,
// single-role tracking and cleanup via Registry instead of EXILED events.

using System;
using System.Collections.Generic;
using System.Linq;
using Player = LabApi.Features.Wrappers.Player;
using PlayerRoles;
using PlayerRoles.FirstPersonControl;
using UnityEngine;
using YamlDotNet.Serialization;

namespace NS_site27_heavy.Modules.CustomContent
{
    public abstract class CustomRole
    {
        private static readonly Dictionary<Type, CustomRole> typeLookupTable = new();

        private static readonly Dictionary<string, CustomRole> stringLookupTable = new();

        private static readonly Dictionary<uint, CustomRole> idLookupTable = new();

        /// <summary>
        /// Gets a list of all registered custom roles.
        /// </summary>
        public static HashSet<CustomRole> Registered { get; } = new();

        /// <summary>
        /// Gets or sets a value indicating whether the role is enabled.
        /// </summary>
        public virtual bool IsEnabled { get; set; } = true;

        /// <summary>
        /// Gets or sets the custom RoleID of the role.
        /// </summary>
        public abstract uint Id { get; set; }

        /// <summary>
        /// Gets or sets the max <see cref="Player.Health"/> for the role.
        /// </summary>
        public abstract int MaxHealth { get; set; }

        /// <summary>
        /// Gets or sets the name of this role.
        /// </summary>
        public abstract string Name { get; set; }

        /// <summary>
        /// Gets or sets the description of this role.
        /// </summary>
        public abstract string Description { get; set; }

        /// <summary>
        /// Gets or sets the CustomInfo of this role.
        /// </summary>
        public abstract string CustomInfo { get; set; }

        /// <summary>
        /// Gets all of the players currently set to this role.
        /// </summary>
        [YamlIgnore]
        public HashSet<Player> TrackedPlayers { get; } = new();

        /// <summary>
        /// Gets or sets the <see cref="RoleTypeId"/> to spawn this role as.
        /// </summary>
        public virtual RoleTypeId Role { get; set; }
        public virtual List<string> Inventory { get; set; } = new();
        public virtual Dictionary<ItemType, ushort> Ammo { get; set; } = new();
        public virtual bool KeepPositionOnSpawn { get; set; }
        public virtual bool KeepInventoryOnSpawn { get; set; }
        public virtual bool RemovalKillsPlayer { get; set; } = true;
        public virtual bool DisplayCustomItemMessages { get; set; } = true;
        public virtual Vector3 Scale { get; set; } = Vector3.one;
        public virtual Vector3? Gravity { get; set; }

        public static CustomRole Get(uint id) => idLookupTable.TryGetValue(id, out var role) ? role : null;
        public static CustomRole Get(Type t) => typeLookupTable.TryGetValue(t, out var role) ? role : null;
        public static CustomRole Get(string name) => stringLookupTable.TryGetValue(name, out var role) ? role : null;
        public static CustomRole For(Player player) => Registered.FirstOrDefault(role => role.Check(player));

        public static bool TryGet(uint id, out CustomRole customRole)
        {
            customRole = Get(id);

            return customRole is not null;
        }

        public static bool TryGet(string name, out CustomRole customRole)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentNullException(nameof(name));

            customRole = uint.TryParse(name, out uint id) ? Get(id) : Get(name);

            return customRole is not null;
        }

        public static bool TryGet(Type t, out CustomRole customRole)
        {
            customRole = Get(t);

            return customRole is not null;
        }

        public static bool TryGet(Player player, out IReadOnlyCollection<CustomRole> customRoles)
        {
            if (player is null)
                throw new ArgumentNullException(nameof(player));

            customRoles = Registered.Where(role => role.Check(player)).ToArray();
            return customRoles.Count > 0;
        }

        public override string ToString() => $"{Name} ({Id})";

        internal bool TryRegister()
        {
            if (!IsEnabled || string.IsNullOrWhiteSpace(Name) || Get(Id) != null ||
                Get(Name) != null || Get(GetType()) != null || !Registered.Add(this))
                return false;

            try { Init(); }
            catch
            {
                TryUnregister();
                throw;
            }
            return true;
        }

        internal bool TryUnregister()
        {
            if (!Registered.Contains(this)) return false;
            foreach (Player player in TrackedPlayers.ToArray())
            {
                try { Detach(player); }
                catch (Exception ex) { LabApi.Features.Console.Logger.Error(ex); }
            }
            try { Destroy(); }
            finally { Registered.Remove(this); }
            return true;
        }

        public virtual bool Check(Player player) => player is not null && TrackedPlayers.Contains(player);

        public virtual void Init()
        {
            idLookupTable.Add(Id, this);
            typeLookupTable.Add(GetType(), this);
            stringLookupTable.Add(Name, this);
            SubscribeEvents();
        }

        public virtual void Destroy()
        {
            idLookupTable.Remove(Id);
            typeLookupTable.Remove(GetType());
            stringLookupTable.Remove(Name);
            UnsubscribeEvents();
        }

        public virtual bool AddRole(Player player)
        {
            if (!Registered.Contains(this) || player == null || player.IsDestroyed) return false;
            if (Role != RoleTypeId.None)
            {
                var flags = KeepPositionOnSpawn ? RoleSpawnFlags.None : RoleSpawnFlags.UseSpawnpoint;
                if (!KeepInventoryOnSpawn || !player.IsAlive) flags |= RoleSpawnFlags.AssignInventory;
                player.SetRole(Role, RoleChangeReason.RemoteAdmin, flags);
                if (player.IsDestroyed || player.Role != Role) return false;
            }

            // ChangedRole normally detaches the previous role synchronously.
            Remove(player);
            TrackedPlayers.Add(player);
            try
            {
                player.MaxHealth = MaxHealth;
                player.Health = MaxHealth;
                if (Scale != Vector3.one) player.Scale = Scale;
                if (Gravity.HasValue) player.Gravity = Gravity.Value;
                if (!string.IsNullOrEmpty(CustomInfo)) player.CustomInfo = CustomInfo;

                // Leave the vanilla loadout intact unless the role specifies a replacement.
                if (!KeepInventoryOnSpawn && Inventory.Count > 0) player.ClearInventory();
                foreach (string itemName in Inventory) TryAddItem(player, itemName);
                foreach (var pair in Ammo) player.SetAmmo(pair.Key, pair.Value);

                RoleAdded(player);
                ShowMessage(player);
                return true;
            }
            catch
            {
                Detach(player);
                throw;
            }
        }

        protected virtual bool TryAddItem(Player player, string itemName)
        {
            if (string.IsNullOrWhiteSpace(itemName)) return false;
            CustomItemPlus custom;
            if (uint.TryParse(itemName, out uint id))
                Registry.Items.TryGetValue(id, out custom);
            else
                custom = Registry.Items.Values.FirstOrDefault(item => item.Name == itemName);
            if (custom != null) return custom.Give(player, DisplayCustomItemMessages);
            return Enum.TryParse(itemName, true, out ItemType type) && type != ItemType.None &&
                Enum.IsDefined(typeof(ItemType), type) && player.AddItem(type) != null;
        }

        public virtual void RemoveRole(Player player)
        {
            if (!Check(player)) return;
            Detach(player);
            if (RemovalKillsPlayer && !player.IsDestroyed) player.SetRole(RoleTypeId.Spectator);
        }

        // A leave, round reset or completed role change must never force a second role change.
        internal static void Remove(Player player) => For(player)?.Detach(player);

        private void Detach(Player player)
        {
            if (!TrackedPlayers.Remove(player)) return;
            try
            {
                if (player.IsDestroyed) return;
                if (!string.IsNullOrEmpty(CustomInfo) && player.CustomInfo == CustomInfo)
                    player.CustomInfo = string.Empty;
                if (Scale != Vector3.one && player.Scale == Scale) player.Scale = Vector3.one;
                if (Gravity.HasValue && player.Gravity == Gravity.Value) player.Gravity = FpcGravityController.DefaultGravity;
            }
            finally { RoleRemoved(player); }
        }

        protected virtual void SubscribeEvents() { }
        protected virtual void UnsubscribeEvents() { }
        protected virtual void ShowMessage(Player player) { }
        protected virtual void RoleAdded(Player player) { }
        protected virtual void RoleRemoved(Player player) { }
    }
}
