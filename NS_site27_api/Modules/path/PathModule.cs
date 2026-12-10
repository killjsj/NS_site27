using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MapGeneration;
using NS_site27_api.Core;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;
using Logger = LabApi.Features.Console.Logger;

namespace FacilityNavigation
{
    public class PathModule : ModuleBase<NullModuleConfig>
    {
        public override string ModuleName => "path";

        public static Dictionary<string, Mesh> readableMeshes = new();

        public override void OnEnable()
        {
            return;
            LoadReadableMeshes(Path.Combine(ModuleConfigManager.ConfigDir, "readable_meshes.bundle"));

            ServerEvents.WaitingForPlayers += w;
            ServerEvents.MapGenerated += OnMapGenerated;
        }

        public override void OnDisable()
        {
            return;
            ServerEvents.WaitingForPlayers -= w;
            ServerEvents.MapGenerated -= OnMapGenerated;
        }

        private void OnMapGenerated(MapGeneratedEventArgs ev)
        {
            RoomGraph.Invalidate();
            RoomGraph.EnsureBuilt();

            Logger.Info($"[PATH] RoomGraph ready: {RoomGraph.Nodes.Count} rooms / {RoomGraph.EdgeCount} edges");
        }
        public static LayerMask layer = 0;

        public void w()
        {
            List<int> layers = new();

            GameObject s = new();
            NavMeshSurface surf = s.AddComponent<NavMeshSurface>();

            foreach (RoomIdentifier room in RoomIdentifier.AllRoomIdentifiers)
            {
                if (room.gameObject.activeSelf)
                {
                    Collider[] colliders = room.gameObject.GetComponentsInChildren<Collider>();
                    foreach (Collider col in colliders)
                    {
                        if (!layers.Contains(col.gameObject.layer))
                        {
                            layers.Add(col.gameObject.layer);
                            layer |= col.gameObject.layer;
                        }
                    }
                }
            }

            surf.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surf.layerMask = layer;
            surf.overrideVoxelSize = true;
            surf.voxelSize = 0.0625f;
            surf.overrideTileSize = true;
            surf.tileSize = 384;
            surf.collectObjects = CollectObjects.All;
            Dictionary<MeshCollider, Mesh> Meshes = new();
            foreach (Room r in Room.List)
            {
                ReplaceMesh(r, Meshes);
            }

            surf.BuildNavMesh();
            foreach (KeyValuePair<MeshCollider, Mesh> kvp in Meshes)
            {
                kvp.Key.sharedMesh = kvp.Value;
            }
        }

        private static void ReplaceMesh(Room room, Dictionary<MeshCollider, Mesh> originalMeshes)
        {
            MeshCollider[] filters = room.GameObject.GetComponentsInChildren<MeshCollider>(true);
            foreach (MeshCollider filter in filters)
            {
                if (filter.sharedMesh == null)
                {
                    continue;
                }

                if (readableMeshes.TryGetValue(filter.sharedMesh.name.Replace("(Instance)", "").Trim(), out Mesh readableMesh))
                {
                    originalMeshes[filter] = filter.sharedMesh;
                    filter.sharedMesh = readableMesh;
                }
            }
        }

        private void LoadReadableMeshes(string bundlePath)
        {
            Logger.Info($"Load form {bundlePath}");
            if (!File.Exists(bundlePath))
            {
                Logger.Error("[PATH] readable_meshes.bundle not found! Using empty list.");
                return;
            }

            AssetBundle bundle = AssetBundle.LoadFromFile(bundlePath);
            if (bundle == null)
            {
                Logger.Error("[PATH] Failed to load AssetBundle.");
                return;
            }

            Mesh[] allMeshes = bundle.LoadAllAssets<Mesh>();
            int s = 0;
            int a = 0;
            foreach (Mesh mesh in allMeshes)
            {
                a++;
                if (mesh.name != null)
                {
                    string key = mesh.name.Replace("(Instance)", "").Trim();
                    readableMeshes[key] = mesh;
                    s++;
                }
            }

            bundle.Unload(false);
            Logger.Info($"[PATH] Loaded {readableMeshes.Count} readable meshes from AssetBundle. a:{a},s{s}");
        }

        public static bool TryFindPathAtoB(Vector3 a, Vector3 b,
            out List<Vector3> corners, out List<RoomNode> routeRooms)
        {
            RoomGraph.EnsureBuilt();
            return NavPathBuilder.TryBuildFullPath(a, b, out corners, out routeRooms);
        }

        public static bool TryFindPathAtoB(Player player, Vector3 target,
            out List<Vector3> corners, out List<RoomNode> routeRooms)
        {
            return TryFindPathAtoB(player.Position, target, out corners, out routeRooms);
        }

        public static string DescribeRoute(List<RoomNode> rooms, List<Vector3> corners)
        {
            return rooms == null || rooms.Count == 0
                ? "unreachable"
                : $"{rooms.Count} rooms | {corners.Count} waypoints\n" +
                   RoomGraph.FormatPathDetailed(rooms);
        }
    }
}
