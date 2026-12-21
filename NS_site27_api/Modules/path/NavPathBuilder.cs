using FacilityNavigation.Runtime;
using LabApi.Features.Wrappers;
using MapGeneration;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace FacilityNavigation
{
    public static class NavPathBuilder
    {
        public const float MaxSampleDistance = 6f;

        public static bool TryBuildFullPath(Vector3 from, Vector3 to,
            out List<Vector3> corners, out List<RoomNode> rooms)
        {
            return TryBuildFullPath(null, from, to, out corners, out rooms);
        }

        public static bool TryBuildFullPath(Player player, Vector3 target,
            out List<Vector3> corners, out List<RoomNode> rooms)
        {
            if (player == null || player.ReferenceHub == null)
            {
                corners = new();
                rooms = new();
                return false;
            }
            return TryBuildFullPath(player.ReferenceHub, player.Position, target, out corners, out rooms);
        }

        private static bool TryBuildFullPath(ReferenceHub hub, Vector3 from, Vector3 to,
            out List<Vector3> corners, out List<RoomNode> rooms)
        {
            rooms = new();
            if (!PathModule.IsReady)
            {
                corners = new();
                return false;
            }

            var navigator = new RuntimeBotNavigator(hub, PathModule.Runtime);
            if (!navigator.TryBuildFullPath(from, to, out corners)) return false;

            // A straight leg may cross several rooms without producing another corner.
            // Sample the actual route, skipping the empty space between elevator landings.
            RoomGraph.EnsureBuilt();
            for (int i = 0; i < corners.Count; i++)
            {
                var end = corners[i];
                if (i > 0)
                {
                    var start = corners[i - 1];
                    if (!PathModule.Runtime.Links.TryGetLinkBetween(start, end, 3f, out _))
                    {
                        int steps = Mathf.CeilToInt(Vector3.Distance(start, end) / 2f);
                        for (int step = 1; step < steps; step++)
                            AddRoom(Vector3.Lerp(start, end, (float)step / steps), rooms);
                    }
                }
                AddRoom(end, rooms);
            }
            return true;
        }

        private static void AddRoom(Vector3 point, List<RoomNode> rooms)
        {
            if (!RoomUtils.TryGetRoom(point + Vector3.up * 0.5f, out var room) || room == null) return;
            if (rooms.Count > 0 && rooms[rooms.Count - 1].Room.Base == room) return;
            if (RoomGraph.TryGetNode(room, out var node)) rooms.Add(node);
        }

        public static bool TryBuildRoomRoute(Vector3 from, Vector3 to, out List<RoomNode> rooms)
        {
            return TryBuildFullPath(from, to, out _, out rooms) && rooms.Count > 0;
        }

        public static Vector3 Snap(Vector3 position)
        {
            return PathModule.IsReady && NavMesh.SamplePosition(position, out var hit, MaxSampleDistance, NavMesh.AllAreas)
                ? hit.position
                : position;
        }
    }
}
