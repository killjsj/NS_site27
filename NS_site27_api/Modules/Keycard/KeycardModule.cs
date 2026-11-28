
using Interactables.Interobjects.DoorUtils;
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Keycards;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp914Events;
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
        public bool EnableCustomKeycards { get; set; } = true;
    }

    public class KeycardModule : ModuleBase<KeycardConfig>
    {
        public override string ModuleName => "Keycard";
        public static MySQLConnect SQL => Plugin.Instance?.connect;


        internal Dictionary<string, List<(bool enable, string card, string text, string holder, string color, string permColor, string displayName, int? rank, bool applyToAll)>> _cachedCards
            = new();

        internal Dictionary<ushort, ItemType> _cachedCardTypes = new();

        public override void OnEnable()
        {


            PlayerEvents.Joined += OnVerified;
            PlayerEvents.ChangedItem += OnChangedItem;
            Scp914Events.ProcessingPickup += OnUpgradingPickup;
            Scp914Events.ProcessingInventoryItem += OnUpgradingInventoryItem;
        }

        public override void OnDisable()
        {
            PlayerEvents.Joined -= OnVerified;
            PlayerEvents.ChangedItem -= OnChangedItem;
            Scp914Events.ProcessingPickup -= OnUpgradingPickup;
            Scp914Events.ProcessingInventoryItem -= OnUpgradingInventoryItem;
            _cachedCards.Clear();
            _cachedCardTypes.Clear();
        }
        private void OnVerified(PlayerJoinedEventArgs ev)
        {
            Player player = Player.Get(ev.Player.ReferenceHub);
            if (player == null)
            {
                return;
            }

            if (SQL != null && !_cachedCards.ContainsKey(player.UserId))
            {
                List<(bool, string, string, string, string, string, string, int?, bool)> cards = QueryPlayerCards(player.UserId);
                _cachedCards[player.UserId] = cards;
            }
        }

        private void OnChangedItem(PlayerChangedItemEventArgs ev)
        {
            Player player = Player.Get(ev.Player.ReferenceHub);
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
            if (!Enum.TryParse<ItemType>(targetCard, out ItemType targetType))
            {
                return;
            }

            if (!targetType.TryGetTemplate(out ItemBase template) || (template is InventorySystem.Items.Keycards.KeycardItem keycardItem && !keycardItem.Customizable))
            {
                return;
            }
            keycardItem = template as InventorySystem.Items.Keycards.KeycardItem;
            _ = ColorUtility.TryParseHtmlString(card.color, out Color color);
            if (color == default)
            {
                color = Color.cyan;
            }

            string displayText = card.text?.Replace(" ", "_") ?? "Default_Text";
            string holderName = card.holder?.Replace(" ", "_") ?? "Unknown_Holder";
            string permColor = string.IsNullOrEmpty(card.permColor) ? "cyan" : card.permColor;

            foreach (DetailBase detail in keycardItem.Details)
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
                var origType = keycard.Type;
                player.RemoveItem(keycard);
                player.AddItem(targetType);
                Item current = player.CurrentItem;
                if (current != null)
                {
                    _cachedCardTypes[current.Serial] = origType;
                }

            });
        }

        private void OnUpgradingPickup(Scp914ProcessingPickupEventArgs ev)
        {
            if (_cachedCardTypes.ContainsKey(ev.Pickup.Serial))
            {
                ev.IsAllowed = false;
            }
        }

        private void OnUpgradingInventoryItem(Scp914ProcessingInventoryItemEventArgs ev)
        {
            if (ev.Item != null && _cachedCardTypes.ContainsKey(ev.Item.Serial))
            {
                ev.IsAllowed = false;
            }
        }

        private List<(bool, string, string, string, string, string, string, int?, bool)> QueryPlayerCards(string userId)
        {
            return new List<(bool, string, string, string, string, string, string, int?, bool)>();
        }
    }
}
