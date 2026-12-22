using Interactables.Interobjects.DoorUtils;
using LabApi.Features.Wrappers;
using MEC;
using Mirror;
using NetworkManagerUtils.Dummies;
using NS_site27_api.Modules.ExiledThings;
using PlayerRoles;
using PlayerRoles.FirstPersonControl.Thirdperson.Subcontrollers.Wearables;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NS_site27_heavy.Core
{
    internal static class GameServices
    {
        private static readonly HashSet<Player> Dummies = new();
        private static readonly Dictionary<Door, CoroutineHandle> Locks = new();

        public static Player SpawnDummy(string name, RoleTypeId role, bool ignored, Vector3? position = null)
        {
            var hub = DummyUtils.SpawnDummy(name);
            var player = Player.Get(hub);
            Dummies.Add(player);
            if (ignored) Round_IgnoredPlayer.IgnoredPlayers.Add(hub);
            hub.serverRoles.NetworkHideFromPlayerList = true;
            player.SetRole(role);
            if (position.HasValue) player.Position = position.Value;
            return player;
        }

        public static void DestroyDummy(Player player)
        {
            if (player == null || !Dummies.Remove(player)) return;
            Round_IgnoredPlayer.IgnoredPlayers.Remove(player.ReferenceHub);
            if (!player.IsDestroyed) NetworkServer.Destroy(player.GameObject);
        }

        public static void CopyHeldItem(Player master, Player dummy)
        {
            if (master.CurrentItem?.Type != dummy.CurrentItem?.Type)
            {
                dummy.CurrentItem = master.CurrentItem == null ? null :
                    dummy.Items.FirstOrDefault(item => item.Type == master.CurrentItem.Type) ??
                    dummy.AddItem(master.CurrentItem.Type);
            }
            if (WearableSync.TryGetData(master.ReferenceHub, out WearableSyncMessage data))
            {
                WearableSync.PayloadWriter.Reset();
                if (data.Payload != null) WearableSync.PayloadWriter.WriteBytes(data.Payload, 0, data.Payload.Length);
                var message = new WearableSyncMessage(dummy.ReferenceHub, data.Flags, WearableSync.PayloadWriter);
                WearableSync.UpdateDatabaseEntry(message);
                NetworkServer.SendToAll(message);
            }
        }

        public static void ExplodeEffect(Vector3 position, ItemType type) =>
            TimedGrenadeProjectile.PlayEffect(position, type);

        public static Door ClosestDoor(Vector3 point, out float distance)
        {
            var door = Door.List.OrderBy(d => (d.Position - point).sqrMagnitude).FirstOrDefault();
            distance = door == null ? float.PositiveInfinity : Vector3.Distance(door.Position, point);
            return door;
        }

        public static void Lock(Door door, float seconds)
        {
            if (Locks.TryGetValue(door, out var previous)) Timing.KillCoroutines(previous);
            else if ((door.LockReason & DoorLockReason.Regular079) != 0) return;
            door.IsOpened = false;
            door.Lock(DoorLockReason.Regular079, true);
            Locks[door] = Timing.CallDelayed(seconds, () =>
            {
                Locks.Remove(door);
                if (door.Base != null) door.Lock(DoorLockReason.Regular079, false);
            });
        }

        internal static void Reset()
        {
            foreach (var dummy in Dummies.ToArray()) DestroyDummy(dummy);
            foreach (var pair in Locks)
            {
                Timing.KillCoroutines(pair.Value);
                if (pair.Key.Base != null) pair.Key.Lock(DoorLockReason.Regular079, false);
            }
            Locks.Clear();
        }
    }
}
