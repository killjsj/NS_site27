using InventorySystem.Items;
using LabApi.Events.Arguments.PlayerEvents;
using NS_site27_api.Core;
using PlayerRoles;
using System.Linq;

namespace NS_site27_api.Modules.EventHandle.Handlers
{
    public static class PlayerEventHandler
    {
        public static void OnVerified(PlayerJoinedEventArgs ev)
        {
        }

        public static void OnSpawned(PlayerSpawnedEventArgs ev)
        {
            if (ev.Player.Role == RoleTypeId.ClassD)
            {
                _ = ev.Player.AddItem(ItemType.KeycardJanitor);
            }
        }

        public static void OnEscaping(PlayerEscapingEventArgs ev)
        {
            if (ev.Player.Role == RoleTypeId.FacilityGuard)
            {
                ev.EscapeScenario = Escape.EscapeScenarioType.Custom;
                ev.NewRole = RoleTypeId.NtfSergeant;
                ev.IsAllowed = true;
            }
        }

        public static void OnEscaped(PlayerEscapedEventArgs ev)
        {
        }

        public static void OnPlayerLeave(PlayerLeftEventArgs ev)
        {
            ItemCleanerModule module = CorePlugin.Modules.OfType<ItemCleanerModule>().FirstOrDefault();
            _ = (module?.NotTodayScp.Remove(ev.Player.UserId));
        }
    }
}
