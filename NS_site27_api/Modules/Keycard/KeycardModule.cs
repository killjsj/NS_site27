
using HarmonyLib;
using Interactables.Interobjects.DoorUtils;
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Keycards;
using InventorySystem.Items.Pickups;
using Scp914;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core;
using NS_site27_api.Modules.MySQL;
using System;
using System.Collections.Generic;
using UnityEngine;
using KeycardItem = LabApi.Features.Wrappers.KeycardItem;
namespace NS_site27_api.Modules._Keycard
{
    public class KeycardConfig : ModuleConfigBase
    {
    }

    public class KeycardModule : ModuleBase<KeycardConfig>
    {
        public override string ModuleName => "Keycard";
        public static MySQLConnect SQL => Plugin.Instance?.connect;


        internal Dictionary<string, List<(bool enable, string card, string text, string holder, string color, string permColor, string displayName, int? rank, bool applyToAll)>> _cachedCards
            = new();

        internal Dictionary<ushort, ItemType> _cachedCardTypes = new();

        internal bool TryConsumeCachedCardType(ushort serial, out ItemType originalType)
        {
            if (_cachedCardTypes.TryGetValue(serial, out originalType))
            {
                _cachedCardTypes.Remove(serial);
                return true;
            }

            return false;
        }

        public override void OnEnable()
        {
            UpdateEventSubscriptions();
        }

        public override void OnReloadConfig()
        {
            UpdateEventSubscriptions();
        }

        public override void OnDisable()
        {
            UnregisterEventHandlers();
            _cachedCards.Clear();
            _cachedCardTypes.Clear();
        }

        private void UpdateEventSubscriptions()
        {
                PlayerEvents.Joined += OnVerified;
                PlayerEvents.ChangedItem += OnChangedItem;
                return;
        }

        private void UnregisterEventHandlers()
        {
            PlayerEvents.Joined -= OnVerified;
            PlayerEvents.ChangedItem -= OnChangedItem;
        }
        private async void OnVerified(PlayerJoinedEventArgs ev)
        {
            Player player = ev.Player;
            if (player == null || _cachedCards.ContainsKey(player.UserId))
            {
                return;
            }

            MySQLConnect sql = SQL;
            if (sql == null)
            {
                return;
            }

            try
            {
                List<(string name, string card, string Text, string holder, string color, string permColor, byte? rankLevel, string CardName, bool ApplytoAll, bool enabled)> queriedCards = await sql.QueryCard(player.UserId);
                List<(bool enable, string card, string text, string holder, string color, string permColor, string displayName, int? rank, bool applyToAll)> cards = new(queriedCards.Count);
                foreach (var queriedCard in queriedCards)
                {
                    cards.Add((queriedCard.enabled, queriedCard.card, queriedCard.Text, queriedCard.holder, queriedCard.color, queriedCard.permColor, queriedCard.CardName, queriedCard.rankLevel, queriedCard.ApplytoAll));
                }

                _cachedCards[player.UserId] = cards;
            }
            catch (Exception ex)
            {
                Log.Error($"Failed to load keycards for {player.UserId}: {ex}");
            }
        }

        private void OnChangedItem(PlayerChangedItemEventArgs ev)
        {
                        Player player = ev.Player;
            if (player == null || ev.NewItem == null)
            {
                return;
            }

            Item item = Item.Get(ev.NewItem.Serial);
            if (item == null || _cachedCardTypes.ContainsKey(item.Serial))
            {
                return;
            }

            if (!_cachedCards.TryGetValue(player.UserId, out List<(bool enable, string card, string text, string holder, string color, string permColor, string displayName, int? rank, bool applyToAll)> cards))
            {
                return;
            }

            if (item is not KeycardItem keycard)
            {
                return;
            }

            foreach ((bool enable, string card, string text, string holder, string color, string permColor, string displayName, int? rank, bool applyToAll) card in cards)
            {
                if (!card.enable)
                {
                    continue;
                }

                string targetCard = ResolveTargetCard(card.applyToAll, card.card, keycard);
                if (string.IsNullOrEmpty(targetCard))
                {
                    continue;
                }

                if (card.applyToAll || targetCard == card.card)
                {
                    ApplyCustomKeycard(keycard, player, card, targetCard);
                    break;
                }
            }
        }

        private string ResolveTargetCard(bool applyToAll, string card, KeycardItem keycard)
        {
            return applyToAll
                ? card
                : keycard.Type switch
                {
                    ItemType.KeycardJanitor => "KeycardCustomSite02",
                    ItemType.KeycardContainmentEngineer => "KeycardCustomSite02",
                    ItemType.KeycardScientist => "KeycardCustomSite02",
                    ItemType.KeycardResearchCoordinator => "KeycardCustomSite02",
                    ItemType.KeycardGuard => "KeycardCustomMetalCase",
                    ItemType.KeycardMTFCaptain => "KeycardCustomTaskForce",
                    ItemType.KeycardMTFPrivate => "KeycardCustomTaskForce",
                    ItemType.KeycardMTFOperative => "KeycardCustomTaskForce",
                    ItemType.KeycardFacilityManager => "KeycardCustomManagement",
                    ItemType.KeycardZoneManager => "KeycardCustomManagement",
                    ItemType.KeycardO5 => "KeycardCustomManagement",
                    _ => null,
                };
        }

        private void ApplyCustomKeycard(KeycardItem keycard, Player player, (bool enable, string card, string text, string holder, string color, string permColor, string displayName, int? rank, bool applyToAll) card, string targetCard)
        {
            if (!Enum.TryParse<ItemType>(targetCard, out ItemType targetType) ||
                !targetType.TryGetTemplate(out ItemBase template) ||
                template is not InventorySystem.Items.Keycards.KeycardItem keycardTemplate ||
                !keycardTemplate.Customizable)
            {
                return;
            }

            _ = ColorUtility.TryParseHtmlString(card.color, out Color color);
            if (color == default)
            {
                color = Color.cyan;
            }

            string displayText = card.text?.Replace(" ", "_") ?? "Default_Text";
            string holderName = card.holder?.Replace(" ", "_") ?? "Unknown_Holder";
            string permColor = string.IsNullOrEmpty(card.permColor) ? "cyan" : card.permColor;

            foreach (DetailBase detail in keycardTemplate.Details)
            {
                if (detail is ICustomizableDetail cd)
                {
                    switch (cd)
                    {
                        case CustomItemNameDetail nameDetail:
                            nameDetail.SetArguments(new ArraySegment<object>(new object[] { displayText }));
                            break;
                        case CustomLabelDetail labelDetail:
                            labelDetail.SetArguments(new ArraySegment<object>(new object[] { displayText, color }));
                            break;
                        case NametagDetail nametag:
                            nametag.SetArguments(new ArraySegment<object>(new object[] { targetCard == "KeycardCustomTaskForce" ? displayText : holderName }));
                            break;
                        case CustomSerialNumberDetail serialDetail:
                            serialDetail.SetArguments(new ArraySegment<object>(new object[] { holderName }));
                            break;
                        case CustomWearDetail wearDetail:
                            wearDetail.SetArguments(new ArraySegment<object>(new object[] { (byte)card.rank.GetValueOrDefault(2) }));
                            break;
                        case CustomTintDetail tintDetail:
                            tintDetail.SetArguments(new ArraySegment<object>(new object[] { color }));
                            break;
                        case CustomRankDetail rankDetail:
                            rankDetail.SetArguments(new ArraySegment<object>(new object[] { card.rank.GetValueOrDefault(2) }));
                            break;
                        case CustomPermsDetail perms:
                            KeycardLevels levels = new(keycard.Base.GetPermissions(null));
                            perms.ParseArguments(new ArraySegment<string>(new string[] {
                                levels.Containment.ToString(), levels.Armory.ToString(), levels.Admin.ToString(), permColor }));
                            break;
                    }
                }
            }

            _ = Timing.CallDelayed(0.1f, () =>
            {
                ItemType originalType = keycard.Type;
                player.RemoveItem(keycard);
                Item addedItem = player.AddItem(targetType);
                if (addedItem != null)
                {
                    _cachedCardTypes[addedItem.Serial] = originalType;
                }
            });
        }

    }

    [HarmonyPatch(typeof(Scp914Upgrader), "ProcessPlayer")]
    internal static class KeycardScp914InventoryPatch
    {
        [HarmonyPrefix]
        private static void Prefix(ReferenceHub ply, bool upgradeInventory, bool heldOnly)
        {
            if (!upgradeInventory || ply == null)
            {
                return;
            }

            KeycardModule module = CorePlugin.GetModule<KeycardModule>();
            if (module == null)
            {
                return;
            }

            foreach (KeyValuePair<ushort, ItemBase> entry in ply.inventory.UserInventory.Items)
            {
                if (heldOnly && entry.Key != ply.inventory.CurItem.SerialNumber)
                {
                    continue;
                }

                if (module.TryConsumeCachedCardType(entry.Key, out ItemType originalType))
                {
                    entry.Value.ItemTypeId = originalType;
                }
            }
        }
    }

    [HarmonyPatch(typeof(Scp914Upgrader), "ProcessPickup")]
    internal static class KeycardScp914PickupPatch
    {
        [HarmonyPrefix]
        private static void Prefix(ItemPickupBase pickup, bool upgradeDropped)
        {
            if (!upgradeDropped || pickup == null)
            {
                return;
            }

            KeycardModule module = CorePlugin.GetModule<KeycardModule>();
            if (module == null || !module.TryConsumeCachedCardType(pickup.Info.Serial, out ItemType originalType))
            {
                return;
            }

            PickupSyncInfo info = pickup.Info;
            info.ItemId = originalType;
            pickup.NetworkInfo = info;
        }
    }
}
