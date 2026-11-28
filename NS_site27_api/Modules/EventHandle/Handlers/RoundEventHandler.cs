using LabApi.Events.Arguments.ServerEvents;
using LabApi.Features.Wrappers;
using NS_site27_api.Core;
using NS_site27_api.Modules.MessageModule;
using PlayerRoles;
using Respawning.Waves;
using System.Linq;

namespace NS_site27_api.Modules.EventHandle.Handlers
{
    public static class RoundEventHandler
    {
        public static void OnWaitingForPlayers()
        {
            BroadcastHandler.Start();
        }
        public static void OnRoundTryEnding(RoundEndingConditionsCheckEventArgs ev)
        {





        }
        public static void OnRoundStarted()
        {
        }

        public static void OnRespawningTeam(WaveRespawningEventArgs ev)
        {
            if (ev.Wave is not LabApi.Features.Wrappers.MiniRespawnWave)
            {
                return;
            }

            ev.IsAllowed = false;
            switch (ev.Wave.Faction)
            {
                case Faction.FoundationStaff:
                    _ = WaveSpawner.SpawnWave(new NtfSpawnWave());
                    break;
                case Faction.FoundationEnemy:
                    _ = WaveSpawner.SpawnWave(new ChaosSpawnWave());
                    break;
            }
            ev.Wave.TimeLeft = 0;
        }

        public static void OnRoundEnded(RoundEndedEventArgs ev)
        {
            ItemCleanerModule module = CorePlugin.Modules.OfType<ItemCleanerModule>().FirstOrDefault();
            if (module == null)
            {
                return;
            }

            EventHandleConfig cfg = module.GetConfig();
            if (!cfg.RoundEndFF)
            {
                return;
            }

            ServerConsole.FriendlyFire = true;
            ServerConfigSynchronizer.RefreshAllConfigs();
            foreach (Player player in Player.ReadyList)
            {
                player.AddHint("RoundEndff", 2, x => new MsgUpdateResult() { Content = cfg.RoundEndFFText });
            }
        }

        public static void OnRestartingRound()
        {
            BroadcastHandler.Stop();

            ItemCleanerModule module = CorePlugin.Modules.OfType<ItemCleanerModule>().FirstOrDefault();
            if (module != null)
            {
                module.NotTodayScp.Clear();
                module.CurrentFFManager = null;
            }
        }
    }
}
