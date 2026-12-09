using InventorySystem.Items;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using NS_site27_api.Core;
using NS_site27_api.Modules.EventHandle.Handlers;
using System.Collections.Generic;

namespace NS_site27_api.Modules.EventHandle
{
    public class EventHandleConfig : ModuleConfigBase
    {
        public int BroadcastWaitTime { get; set; } = 180;
        public int BroadcastShowTime { get; set; } = 5;
        public int BroadcastSize { get; set; } = 27;
        public string BroadcastColor { get; set; } = "yellow";
        public List<string> BroadcastContext { get; set; } = new List<string> { "示范用1", "示范用2" };
        public bool RoundEndFF { get; set; } = true;
        public string RoundEndFFText { get; set; } = "<size=22><color=red>友伤已开启 快去被刺你的队友吧!</color></size>";
    }

    public class ItemCleanerModule : ModuleBase<EventHandleConfig>
    {
        public override string ModuleName => "BroadcastAndRoundFF";

        public Dictionary<string, List<(bool enable, string card, string text, string holder, string color, string permColor, string displayName, int? rank, bool applyToAll)>> CachedCards
            = new();

        public Dictionary<ushort, ItemType> CachedCardTypes = new();
        public List<string> NotTodayScp = new();
        public IFFManager CurrentFFManager;
        public static ItemCleanerModule Ins { get; private set; }
        public override void OnEnable()
        {

            ServerEvents.WaitingForPlayers += RoundEventHandler.OnWaitingForPlayers;
            ServerEvents.RoundStarted += RoundEventHandler.OnRoundStarted;
            ServerEvents.WaveRespawning += RoundEventHandler.OnRespawningTeam;
            ServerEvents.RoundEnded += RoundEventHandler.OnRoundEnded;
            ServerEvents.RoundRestarted += RoundEventHandler.OnRestartingRound;

            PlayerEvents.Joined += PlayerEventHandler.OnVerified;
            PlayerEvents.Spawned += PlayerEventHandler.OnSpawned;
            PlayerEvents.Escaping += PlayerEventHandler.OnEscaping;
            PlayerEvents.Escaped += PlayerEventHandler.OnEscaped;
            PlayerEvents.Left += PlayerEventHandler.OnPlayerLeave;
            Ins = this;
        }

        public override void OnDisable()
        {
            ServerEvents.WaitingForPlayers -= RoundEventHandler.OnWaitingForPlayers;
            ServerEvents.RoundStarted -= RoundEventHandler.OnRoundStarted;
            ServerEvents.WaveRespawning -= RoundEventHandler.OnRespawningTeam;
            ServerEvents.RoundEnded -= RoundEventHandler.OnRoundEnded;
            ServerEvents.RoundRestarted -= RoundEventHandler.OnRestartingRound;
            PlayerEvents.Joined -= PlayerEventHandler.OnVerified;
            PlayerEvents.Spawned -= PlayerEventHandler.OnSpawned;
            PlayerEvents.Escaping -= PlayerEventHandler.OnEscaping;
            PlayerEvents.Escaped -= PlayerEventHandler.OnEscaped;
            PlayerEvents.Left -= PlayerEventHandler.OnPlayerLeave;

            BroadcastHandler.Stop();
            CachedCards.Clear();
            CachedCardTypes.Clear();
        }
    }

    public interface IFFManager
    {
        bool IsDamaging(Player attacker, Player victim);
        float GetFF(Player attacker, Player victim);
    }
}
