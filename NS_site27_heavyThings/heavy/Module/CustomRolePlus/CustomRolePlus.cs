using Player = LabApi.Features.Wrappers.Player;
using Item = LabApi.Features.Wrappers.Item;
using Pickup = LabApi.Features.Wrappers.Pickup;
using PlayerRoles;
using Log = LabApi.Features.Console.Logger;
using DisplayKit.Elements;
using InventorySystem.Items.Firearms.Attachments;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using FirearmItem = LabApi.Features.Wrappers.FirearmItem;
using BodyArmorItem = LabApi.Features.Wrappers.BodyArmorItem;
using PlayerStatsSystem;
using MEC;
using NS_site27_api.Core.UI.DisplayKit;
using NS_site27_heavy.Modules.Abilities;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
namespace NS_site27_heavy.Modules.CustomContent
{
    public class abilitiesLayer : DisplayLayer
    {
        public override string Id { get; set; } = "abilitiesShower";

        public override void InitNodes(LabApi.Features.Wrappers.Player target, DisplayCanvas canvas)
        {
            // start define of VisualElement
            DisplayElement VisualElement = canvas.AddElement();
            VisualElement.Base = new VisualElement();
            VisualElement.BaseElement.name = "VisualElement";
            VisualElement.Flex.Grow = 1f;
            VisualElement.Position.Position = Position.Absolute;
            VisualElement.Position.Top = Length.Percent(70f);
            VisualElement.Position.Left = StyleKeyword.Auto;
            VisualElement.Size.MaxWidth = Length.Percent(15f);
            VisualElement.Align.AlignSelf = Align.FlexStart;
            VisualElement.Position.Right = Length.Percent(16.5f);

            // start define of specUiText
            DisplayText specUiText = VisualElement.AddText("");
            specUiText.Base = new Label();
            specUiText.BaseElement.name = "specUiText";
            specUiText.Background.Color = new Color(0.6509804f, 1f, 0.6666667f, 0.471f);
            specUiText.Text.Color = Color.black;
            specUiText.Text.Align = TextAnchor.UpperRight;
            specUiText.Text.Wrap = WhiteSpace.Normal;
            specUiText.Text.Overflow = TextOverflow.Ellipsis;
            specUiText.Spacing.PaddingTop = 0f;
            specUiText.Spacing.PaddingRight = 0f;
            specUiText.Spacing.PaddingBottom = 0f;
            specUiText.Spacing.PaddingLeft = 0f;


        }

        public override void Update(Player target, DisplayKit.Interfaces.IDisplayElement canvas)
        {
            Player p = target;
            foreach (var Eitem in canvas.Children.SelectMany(child => child.Children))
            {
                if (Eitem is DisplayText t && t.BaseElement.name == "specUiText")
                {
                    string showing = "<align=right><size=24><color=white>\n";
                    if (p != null)
                    {
                        if (CustomRolePlus.For(p) is CustomRolePlus role)
                            showing += $"你是: {role.Name}\n{role.Description}\n";
                        if (CustomItemPlus.PlayerItems.ContainsKey(p))
                        {
                            showing += "物品:\n";
                            foreach (var item in CustomItemPlus.PlayerItems[p])
                            {
                                var c = item.Item2;
                                if (c != null)
                                {
                                    if (p.CurrentItem != null && item.Item1 == p.CurrentItem.Serial)
                                    {
                                        showing += $">{c.Name}:{c.GetUIDescription(p)}\n";
                                    }
                                    else
                                    {
                                        showing += $"{c.Name}\n";
                                    }
                                }
                            }
                        }
                        var set = AbilityBase.GetPlayerAbilitySet(p);
                        if (set != null)
                        {
                            foreach (var item in set.AllAbilities())
                            {
                                var N = item.Name;
                                var CustomInfo = item.CustomInfoToShow;
                                bool show = false;
                                string nS = $"{N}: ";
                                if (item is ICounted CDA)
                                {
                                    var Count = CDA.count;
                                    var TotalCount = CDA.TotalCount;
                                    nS += $"<color={(Count == 0 ? "red" : "green")}>{Count}</color>/{TotalCount} ";
                                    show = true;
                                }
                                if (item is ITiming timing)
                                {
                                    var RemainTime = timing.CoolDownRemaining;
                                    var SkillRemainTime = timing.DoneRemaining;
                                    nS += $"{(!timing.Done ? "还剩下:" : "冷却:")}{(!timing.Done ? SkillRemainTime : RemainTime):F0}s ";
                                    show = true;
                                }
                                if (!string.IsNullOrEmpty(CustomInfo))
                                {
                                    show = true;
                                    if (item.AppendCustomInfoAfterNormalInfo)
                                    {
                                        nS += $"{CustomInfo}";

                                    }
                                    else
                                    {
                                        nS = $"{CustomInfo}";
                                    }
                                }
                                nS += "\n";
                                if (show)
                                {
                                    showing += nS;
                                }
                            }
                        }
                    }
                    showing += "</color></size></align>";
                    if (showing != t.Content)
                    {
                        t.Content = showing;
                    }
                }
            }
        }
    }
    public abstract class CustomRolePlus
    {
        internal static readonly Dictionary<Player, CustomRolePlus> Active = new();
        public IEnumerable<Player> TrackedPlayers => Active.Where(x => x.Value == this).Select(x => x.Key);
        public static CustomRolePlus For(Player player) => Active.TryGetValue(player, out var role) ? role : null;
        public bool Check(Player player) => For(player) == this;
        public abstract uint Id { get; set; }
        public abstract string Name { get; set; }
        public abstract string Description { get; set; }
        public abstract string CustomInfo { get; set; }
        public abstract int MaxHealth { get; set; }
        public abstract RoleTypeId Role { get; set; }
        public virtual void Init() { }
        public virtual void Destroy() { }
        protected virtual void ShowMessage(Player player) { }

        public bool AddRole(Player player)
        {
            if (player == null || player.IsDestroyed) return false;
            player.SetRole(Role);
            if (player.Role != Role) return false;
            Remove(player);
            Active[player] = this;
            player.MaxHealth = MaxHealth;
            player.Health = MaxHealth;
            if (!string.IsNullOrEmpty(CustomInfo)) player.CustomInfo = CustomInfo;
            RoleAdded(player);
            ShowMessage(player);
            return true;
        }

        internal static void Remove(Player player)
        {
            if (!Active.TryGetValue(player, out var role)) return;
            Active.Remove(player);
            if (!player.IsDestroyed && !string.IsNullOrEmpty(role.CustomInfo) && player.CustomInfo == role.CustomInfo)
                player.CustomInfo = string.Empty;
            role.RoleRemoved(player);
        }

        public List<AbilityBase> abilities = new();

        public static void AddAbilityMessage(Player player)
        {
            if (player != null && !player.IsDestroyed && DisplayKitRunner.Instance != null) player.AddLayer("abilitiesShower");
        }

        public static void RemoveAbilityMessage(Player player)
        {
            if (player != null && !player.IsDestroyed && DisplayKitRunner.Instance != null) player.RemoveLayer("abilitiesShower");
        }

        private static void ClearStaleRoleAbilities(Player player)
        {
            if (player == null)
            {
                return;
            }

            var set = AbilityBase.GetPlayerAbilitySet(player);
            if (set == null || set.RoleAbilities.Count == 0)
            {
                return;
            }

            foreach (var ability in set.RoleAbilities.ToList())
            {
                if (ability is IRegisiterNeeded<AbilityBase> reg)
                {
                    reg.Uninit(player);
                }
            }

            set.RoleAbilities.Clear();

        }
        protected virtual void RoleAdded(Player player)
        {
            ClearStaleRoleAbilities(player);
            AddAbilityMessage(player);

            if (abilities == null || abilities.Count == 0)
            {
                return;
            }

            var set = new PlayerAbilitySet().GetOrCreate(player);

            foreach (var template in abilities)
            {
                if (set.RoleAbilities.Any(ability => ability.id == template.id))
                {
                    continue;
                }

                AbilityBase instance = template;

                if (template is IRegisiterNeeded<AbilityBase> reg)
                {
                    instance = reg.Register(player);
                }

                if (instance != null && !set.RoleAbilities.Any(ability => ability.id == instance.id))
                {
                    set.RoleAbilities.Add(instance);
                }
            }
        }

        protected virtual void RoleRemoved(Player player)
        {
            ClearStaleRoleAbilities(player);
            if (!CustomItemPlus.PlayerItems.ContainsKey(player)) RemoveAbilityMessage(player);
        }
    }

    public static class CustomItemEx
    {
        public static CustomItemPlus GetItemsCustom(this Item item) =>
            item != null && CustomItemPlus.ItemMappingBySerial.TryGetValue(item.Serial, out var custom) ? custom : null;
    }

    public abstract class CustomItemPlus
    {
        public abstract uint Id { get; set; }
        public abstract string Name { get; set; }
        public abstract string Description { get; set; }
        public abstract float Weight { get; set; }
        public virtual Vector3 Scale { get; set; } = Vector3.one;
        public virtual ItemType Type { get; set; }
        public virtual void Init() { }
        public virtual void Destroy() { }
        protected virtual void SubscribeEvents() { }
        protected virtual void UnsubscribeEvents() { }
        protected virtual void OnWaitingForPlayers() { }
        protected virtual void ShowPickedUpMessage(Player player) { }
        internal void Register()
        {
            Init();
            SubscribeEvents();
            ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
        }

        internal void Unregister()
        {
            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
            UnsubscribeEvents();
            Destroy();
        }

        public bool Check(Item item) => item.GetItemsCustom() == this;
        public bool Check(Pickup pickup) => pickup != null &&
            CustomItemPlus.ItemMappingBySerial.TryGetValue(pickup.Serial, out var custom) && custom == this;

        public virtual Pickup Spawn(Vector3 position)
        {
            var pickup = Pickup.Create(Type, position, Quaternion.identity, Scale, false);
            if (pickup == null) return null;
            pickup.Weight = Weight;
            CustomItemPlus.ItemMappingBySerial[pickup.Serial] = this;
            pickup.Spawn();
            return pickup;
        }

        public virtual bool Give(Player player, bool displayMessage = true)
        {
            if (player == null || player.IsDestroyed || !player.IsAlive || player.IsInventoryFull) return false;
            var item = player.AddItem(Type);
            if (item == null) return false;
            Acquire(player, item, displayMessage);
            return true;
        }

        internal void Acquire(Player player, Item item, bool displayMessage = true)
        {
            if (CustomItemPlus.PlayerItems.TryGetValue(player, out var items) &&
                items.Any(entry => entry.Item1 == item.Serial)) return;
            OnAcquired(player, item, displayMessage);
            CustomRolePlus.AddAbilityMessage(player);
        }

        public List<ItemAbilityBase> abilities = new();

        internal static IEnumerator<float> AvailabilityChecker()
        {
            while (true)
            {
                foreach (var pair in PlayerItems.ToArray())
                {
                    var player = pair.Key;
                    foreach (var (serial, custom) in pair.Value.ToArray())
                    {
                        var item = Item.Get(serial);
                        if (item == null || item.CurrentOwner != player) continue;
                        foreach (var template in custom.abilities)
                        {
                            try
                            {
                                var active = ItemAbilities.TryGetValue(serial, out var list)
                                    ? list.FirstOrDefault(x => x.id == template.id) : null;
                                bool available = template.IsAvailable(player, item) && custom.IsAvailable(player, item);
                                if (!available && active != null) UnregisterInstance(active, player, serial);
                                if (available && active == null)
                                    RegisterInstance(CreateInstanceFromTemplate(template, player, serial), player, serial);
                            }
                            catch (Exception ex) { Log.Error(ex); }
                        }
                    }
                }
                yield return Timing.WaitForSeconds(0.5f);
            }
        }

        private static ItemAbilityBase CreateInstanceFromTemplate(ItemAbilityBase template, Player player, ushort serial)
        {
            ItemAbilityBase instance = template;
            try
            {
                if (template is IitemRegisiterNeeded<ItemAbilityBase> reg1)
                {
                    instance = reg1.Register(serial);
                }
                else if (template is IRegisiterNeeded<ItemAbilityBase> reg)
                {
                    instance = reg.Register(player);
                }
            }
            catch (Exception ex) { Log.Error(ex); return null; }
            if (instance != null) instance.OwnerId = serial;
            return instance;
        }

        private static void RegisterInstance(ItemAbilityBase instance, Player player, ushort serial)
        {
            if (instance == null)
            {
                return;
            }

            if (!ItemAbilities.TryGetValue(serial, out var list))
            {
                list = new List<ItemAbilityBase>();
                ItemAbilities[serial] = list;
            }
            if (!list.Any(x => x.id == instance.id))
            {
                list.Add(instance);
            }

            var set = new PlayerAbilitySet().GetOrCreate(player);
            if (!set.ItemAbilities.Any(x => x.id == instance.id))
            {
                set.ItemAbilities.Add(instance);
            }

        }

        private static void UnregisterInstance(ItemAbilityBase ability, Player player, ushort serial)
        {
            if (!ItemAbilities.TryGetValue(serial, out var list))
            {
                return;
            }

            var inst = list.FirstOrDefault(x => x.id == ability.id);
            if (inst == null)
            {
                return;
            }

            try
            {
                if (inst is IitemRegisiterNeeded<ItemAbilityBase> reg1)
                {
                    reg1.Unregister(serial);
                }
                else if (inst is IRegisiterNeeded<ItemAbilityBase> reg)
                {
                    reg.Uninit(player);
                }
            }
            catch (Exception ex) { Log.Warn($"UnregisterInstanceForTemplate error: {ex}"); }

            _ = list.RemoveAll(x => x.id == ability.id);
            if (PlayerAbilities.TryGetValue(player, out var pal))
            {
                _ = pal.ItemAbilities.RemoveAll(x => x.id == ability.id);
            }

            if (list.Count == 0)
            {
                _ = ItemAbilities.Remove(serial);
            }

        }

        public static Dictionary<Player, List<(ushort, CustomItemPlus)>> PlayerItems = new();
        public static Dictionary<ushort, CustomItemPlus> ItemMappingBySerial = new();
        public static Dictionary<Player, PlayerAbilitySet> PlayerAbilities
            => PlayerAbilitySet.PlayerAbilities;
        public static Dictionary<ushort, List<ItemAbilityBase>> ItemAbilities => ItemAbilityBase.ItemABs;


        public virtual bool IsAvailable(Player player, Item item)
        {
            return Check(item);
        }

        internal void Use(Player player, Item item) => OnUsed(player, item);
        protected virtual void OnUsed(Player player, Item item) { }

        private static bool HasVisibleAbilitiesOrItems(Player player)
        {
            if (player == null)
            {
                return false;
            }

            if (CustomRolePlus.For(player) != null || (PlayerItems.TryGetValue(player, out var pItems) && pItems.Any()))
            {
                return true;
            }

            var set = AbilityBase.GetPlayerAbilitySet(player);
            return set != null && set.HasVisible();
        }

        private static void RefreshAbilityMessage(Player player)
        {
            if (player == null)
            {
                return;
            }

            CustomRolePlus.RemoveAbilityMessage(player);
            if (HasVisibleAbilitiesOrItems(player))
            {
                CustomRolePlus.AddAbilityMessage(player);
            }
        }

        internal static void Detach(Player player, ushort serial)
        {
            if (ItemAbilities.TryGetValue(serial, out var list))
                foreach (var ability in list.ToArray()) UnregisterInstance(ability, player, serial);
            if (PlayerItems.TryGetValue(player, out var items))
            {
                items.RemoveAll(x => x.Item1 == serial);
                if (items.Count == 0) PlayerItems.Remove(player);
            }
            RefreshAbilityMessage(player);
        }

        public static void RefreshPlayersItems(Player player)
        {
            if (!PlayerItems.TryGetValue(player, out var list))
            {
                list = new();
                PlayerItems[player] = list;
            }
            else
            {
                list.Clear();
            }
            foreach (var item in player.Items)
            {
                var c = item.GetItemsCustom();
                if (c != null)
                {
                    list.Add((item.Serial, c));
                }
            }
        }


        protected virtual void OnAcquired(Player player, Item item, bool displayMessage)
        {
            if (displayMessage) ShowPickedUpMessage(player);
            ItemMappingBySerial[item.Serial] = this;
            RefreshPlayersItems(player);

            if (abilities == null || abilities.Count == 0)
            {
                return;
            }

            foreach (var template in abilities)
            {
                if (ItemAbilities.TryGetValue(item.Serial, out var registered) && registered.Any(ability => ability.id == template.id))
                {
                    continue;
                }

                bool available;
                try { available = template.IsAvailable(player, item) && IsAvailable(player, item); }
                catch { available = true; }
                if (!available)
                {
                    continue;
                }

                var instance = CreateInstanceFromTemplate(template, player, item.Serial);
                RegisterInstance(instance, player, item.Serial);
            }
        }
        public virtual string GetUIDescription(Player p)
        {
            return Description;
        }
    }

    public abstract class CustomWeapon : CustomItemPlus
    {
        public virtual AttachmentName[] Attachments { get; set; } = new AttachmentName[0];

        public virtual float Damage { get; set; } = -1f;
        public virtual byte ClipSize { get; set; }
        public virtual bool FriendlyFire { get; set; }

        protected override void OnAcquired(Player player, Item item, bool displayMessage)
        {
            if (item is FirearmItem gun)
            {
                if (Attachments.Length > 0) gun.AttachmentsCode = gun.ValidateAttachmentsCode(Attachments);
                if (ClipSize > 0 && !Check(item)) gun.StoredAmmo = ClipSize;
            }
            base.OnAcquired(player, item, displayMessage);
        }

        protected override void SubscribeEvents()
        {
            PlayerEvents.ReloadingWeapon += OnInternalReloading;
            PlayerEvents.ReloadedWeapon += OnInternalReloaded;
            PlayerEvents.ShootingWeapon += OnInternalShooting;
            PlayerEvents.ShotWeapon += OnInternalShot;
            PlayerEvents.Hurting += OnInternalHurting;
            PlayerEvents.ChangingAttachments += OnInternalChangingAttachment;
            base.SubscribeEvents();
        }

        protected override void UnsubscribeEvents()
        {
            PlayerEvents.ReloadingWeapon -= OnInternalReloading;
            PlayerEvents.ReloadedWeapon -= OnInternalReloaded;
            PlayerEvents.ShootingWeapon -= OnInternalShooting;
            PlayerEvents.ShotWeapon -= OnInternalShot;
            PlayerEvents.Hurting -= OnInternalHurting;
            PlayerEvents.ChangingAttachments -= OnInternalChangingAttachment;
            base.UnsubscribeEvents();
        }

        protected virtual void OnReloading(PlayerReloadingWeaponEventArgs ev) { }
        protected virtual void OnReloaded(PlayerReloadedWeaponEventArgs ev) { }
        protected virtual void OnShooting(PlayerShootingWeaponEventArgs ev) { }
        protected virtual void OnShot(PlayerShotWeaponEventArgs ev) { }

        protected virtual void OnHurting(PlayerHurtingEventArgs ev)
        {
            if (ev.IsAllowed && Damage >= 0f && ev.DamageHandler is StandardDamageHandler damageHandler)
            {
                damageHandler.Damage = Damage;
            }
        }

        protected virtual void OnChangingAttachment(PlayerChangingAttachmentsEventArgs ev) { }

        private void OnInternalReloading(PlayerReloadingWeaponEventArgs ev)
        {
            var gun = ev.FirearmItem;
            if (!ev.IsAllowed || !Check(gun)) return;
            OnReloading(ev);
            if (!ev.IsAllowed || ClipSize == 0) return;
            ev.IsAllowed = false;
            int reserve = ev.Player.GetAmmo(gun.AmmoType);
            int amount = Math.Min(ClipSize - gun.StoredAmmo, reserve);
            if (amount <= 0) return;
            int before = gun.StoredAmmo;
            gun.StoredAmmo += amount;
            ev.Player.SetAmmo(gun.AmmoType, (ushort)(reserve - (gun.StoredAmmo - before)));
        }

        private void OnInternalReloaded(PlayerReloadedWeaponEventArgs ev)
        {
            if (Check(ev.FirearmItem)) OnReloaded(ev);
        }

        private void OnInternalShooting(PlayerShootingWeaponEventArgs ev)
        {
            if (Check(ev.FirearmItem))
            {
                OnShooting(ev);
            }
        }

        private void OnInternalShot(PlayerShotWeaponEventArgs ev)
        {
            if (Check(ev.FirearmItem))
            {
                OnShot(ev);
            }
        }

        private void OnInternalHurting(PlayerHurtingEventArgs ev)
        {
            if (ev.Attacker == null || ev.Player == null)
            {
                return;
            }

            if (ev.Attacker == ev.Player)
            {
                return;
            }

            if (ev.DamageHandler == null)
            {
                return;
            }

            if (ev.DamageHandler is not PlayerStatsSystem.FirearmDamageHandler param)
            {
                return;
            }

            if (!Check(Item.Get(param.Firearm)))
            {
                return;
            }

            if (!FriendlyFire && ev.Attacker.RoleBase.Team == ev.Player.RoleBase.Team)
            {
                return;
            }

            OnHurting(ev);
        }

        private void OnInternalChangingAttachment(PlayerChangingAttachmentsEventArgs ev)
        {
            if (Check(ev.FirearmItem))
            {
                OnChangingAttachment(ev);
            }
        }
    }

    public abstract class CustomArmor : CustomItemPlus
    {
        public virtual float StaminaUseMultiplier { get; set; } = 1.15f;
        public virtual int HelmetEfficacy { get; set; } = 80;
        public virtual int VestEfficacy { get; set; } = 80;

        protected override void OnAcquired(Player player, Item item, bool displayMessage)
        {
            if (item is BodyArmorItem armor)
            {
                armor.Base.HelmetEfficacy = HelmetEfficacy;
                armor.Base.VestEfficacy = VestEfficacy;
                HarmonyLib.AccessTools.Field(armor.Base.GetType(), "_staminaUseMultiplier")?.SetValue(armor.Base, StaminaUseMultiplier);
            }
            base.OnAcquired(player, item, displayMessage);
        }
    }
}
