using FacilityNavigation.Runtime;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MapGeneration;
using MEC;
using NS_site27_api.Core;
using System;
using System.Collections.Generic;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;

namespace FacilityNavigation
{
    public class PathModule : ModuleBase<NavigationConfig>
    {
        public override string ModuleName => "path";

        internal static RuntimeNavMeshService Runtime { get; } = new();
        public static bool IsReady => Runtime.IsBuilt && SeedSynchronizer.MapGenerated;
        public static RoomNavigationIndex RoomIndex => IsReady ? Runtime.Rooms : null;
        public static int MapGeneration { get; private set; }

        private CoroutineHandle _load;
        private bool _enabled;

        public override void OnEnable()
        {
            if (_enabled) return;
            _enabled = true;
            ServerEvents.MapGenerated += OnMapGenerated;
            ServerEvents.RoundRestarted += ClearMap;
            if (SeedSynchronizer.MapGenerated) StartBake();
        }

        public override void OnDisable()
        {
            _enabled = false;
            ServerEvents.MapGenerated -= OnMapGenerated;
            ServerEvents.RoundRestarted -= ClearMap;
            ClearMap();
        }

        public override void OnReloadConfig()
        {
            if (_enabled && SeedSynchronizer.MapGenerated) StartBake();
        }

        private void OnMapGenerated(MapGeneratedEventArgs ev) => StartBake();

        private void ClearMap()
        {
            MapGeneration = unchecked(MapGeneration + 1);
            if (_load.IsRunning) Timing.KillCoroutines(_load);
            _load = default;
            Runtime.Clear();
            RuntimeNavigationTiming.Reset();
            RoomGraph.Clear();
        }

        private void StartBake()
        {
            ClearMap();
            var config = Config;
            var changes = new List<string>();
            config.Normalize(changes);
            if (changes.Count > 0) Logger.Warn($"[PATH] {string.Join(", ", changes)}");
            _load = Timing.RunCoroutine(BakeMap(MapGeneration, config));
        }

        private IEnumerator<float> BakeMap(int generation, NavigationConfig config)
        {
            while (_enabled && generation == MapGeneration && !SeedSynchronizer.MapGenerated)
                yield return Timing.WaitForSeconds(0.25f);
            // Let connector Start() callbacks register rooms and remove blocked clutter.
            yield return Timing.WaitForOneFrame;
            yield return Timing.WaitForOneFrame;

            float retry = 1f;
            while (_enabled && generation == MapGeneration && SeedSynchronizer.MapGenerated)
            {
                // Drive the bake in the same coroutine so restart also cancels a pending bake.
                using var bake = Runtime.BuildAsync(config, generation);
                while (_enabled && generation == MapGeneration)
                {
                    try
                    {
                        if (!bake.MoveNext()) break;
                    }
                    catch (Exception ex)
                    {
                        Logger.Error($"[PATH] NAV_BAKE_FAILED generation={generation} {ex}");
                        Runtime.Clear();
                        break;
                    }
                    yield return bake.Current;
                }

                if (generation != MapGeneration || !_enabled || Runtime.IsBuilt) yield break;
                Runtime.Clear();
                Logger.Warn($"[PATH] NAV_LOAD_RETRY generation={generation} retry_seconds={retry}");
                yield return Timing.WaitForSeconds(retry);
                retry = Mathf.Min(15f, retry * 2f);
            }
        }

        public static RuntimeBotNavigator CreateNavigator(ReferenceHub player)
        {
            return player == null ? throw new ArgumentNullException(nameof(player)) : new RuntimeBotNavigator(player, Runtime);
        }

        public static void RequestReconcile() => Runtime.RequestReconcile();

        public static string DescribeNavigation() => Runtime.Describe();

        public static bool TryFindPathAtoB(Vector3 a, Vector3 b,
            out List<Vector3> corners, out List<RoomNode> routeRooms)
        {
            return NavPathBuilder.TryBuildFullPath(a, b, out corners, out routeRooms);
        }

        public static bool TryFindPathAtoB(Player player, Vector3 target,
            out List<Vector3> corners, out List<RoomNode> routeRooms)
        {
            return NavPathBuilder.TryBuildFullPath(player, target, out corners, out routeRooms);
        }

        public static string DescribeRoute(List<RoomNode> rooms, List<Vector3> corners)
        {
            if (corners == null || corners.Count == 0) return "unreachable";
            if (rooms == null || rooms.Count == 0) return $"{corners.Count} waypoints";
            return $"{rooms.Count} rooms | {corners.Count} waypoints\n" + RoomGraph.FormatPathDetailed(rooms);
        }
    }
}
