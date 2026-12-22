using Player = LabApi.Features.Wrappers.Player;
using Item = LabApi.Features.Wrappers.Item;
using MEC;
using NS_site27_heavy.Core;
using NS_site27_api.Modules.SettingManagement;
using PlayerRoles.Subroutines;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace NS_site27_heavy.Modules.Abilities
{
    public abstract class ItemAbilityBase : AbilityBase
    {
        public ushort OwnerId { get; set; }
        public static Dictionary<ushort, List<ItemAbilityBase>> ItemABs = new();

        public ItemAbilityBase() { }
        public ItemAbilityBase(ushort ownerId)
        {
            OwnerId = ownerId;
        }

        public virtual bool IsAvailable(Player player, Item item)
        {
            return true;
        }
    }

    public abstract class ItemCoolDownAbility : ItemAbilityBase, ICounted, ITiming
    {
        public virtual double Time { get; } = 30;
        public virtual float WaitForDoneTime { get; } = 0;
        public virtual int TotalCount { get; set; } = 1;
        public int count { get; set; } = 1;

        public AbilityCooldown cooldown = new();
        public AbilityCooldown DoneCooldown = new();
        public virtual float CoolDownRemaining { get => cooldown.Remaining; set => cooldown.Remaining = value; }
        public virtual float DoneRemaining { get => DoneCooldown.Remaining; set => DoneCooldown.Remaining = value; }
        public virtual bool Done => DoneCooldown.IsReady;

        public ItemCoolDownAbility() { }
        public ItemCoolDownAbility(ushort serial) : base(serial) { }

        public void OnTriggerInternal(Player player)
        {
            if (count <= 0 || !DoneCooldown.IsReady)
            {
                return;
            }

            if (!OnTrigger())
            {
                return;
            }

            count--;
            if (cooldown.IsReady)
            {
                cooldown.Trigger(WaitForDoneTime);
            }

            DoneCooldown.Trigger(WaitForDoneTime);
            _ = HeavyCorePlugin.RunCoroutine(CooldownStart());
        }

        public IEnumerator<float> CooldownStart()
        {
            while (true)
            {
                if (DoneCooldown.IsReady)
                {
                    break;
                }

                yield return Timing.WaitForSeconds(0.2f);
            }
            if (cooldown.IsReady)
            {
                cooldown.Trigger(Time);
            }
        }

        protected CoroutineHandle resetHandle;
        public IEnumerator<float> CooldownReset()
        {
            while (true)
            {
                if (cooldown.IsReady && count < TotalCount)
                {
                    count++;
                    if (count < TotalCount)
                    {
                        cooldown.Trigger(Time);
                    }
                }
                yield return Timing.WaitForSeconds(0.3f);
            }
        }

        public abstract bool OnTrigger();
    }

    public abstract class ItemKeyAbility : ItemCoolDownAbility, IRegisiterNeeded<ItemAbilityBase>
    {
        public NS_site27_api.Modules.SettingManagement.SettingBase setting = null;
        public Player player;
        public abstract KeyCode KeyCode { get; }
        public static Dictionary<Player, List<ItemKeyAbility>> activeAbilities = new();

        public ItemKeyAbility() : base()
        {
        }

        public ItemKeyAbility(ushort serial) : base(serial)
        {

        }

        private void InitSetting()
        {
            if (HeavyCorePlugin.Instance == null)
            {
                return;
            }

            int keyId = id + ((int)KeyCode * 7919);
            setting = SettingManager.Instance?.GetOrCreateKeybindSetting(
                keyId, Name, KeyCode, Des,
                (pressedPlayer, isPressed) =>
                {
                    if (isPressed && activeAbilities.TryGetValue(pressedPlayer, out List<ItemKeyAbility> abilities))
                    {
                        foreach (ItemKeyAbility a in abilities.Where(x => x.KeyCode == KeyCode).ToList())
                        {
                            a.OnTriggerInternal(pressedPlayer);
                        }
                    }
                });
        }

        public ItemAbilityBase Register(Player player)
        {
            ItemKeyAbility a = null;
            try
            {
                a = Activator.CreateInstance(GetType(), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, null, new object[] { (ushort)0 }, null) as ItemKeyAbility;
            }
            catch { }
            a ??= (ItemKeyAbility)Activator.CreateInstance(GetType());
            a.player = player;
            a.InternalRegister(player);
            return a;
        }

        public void InternalRegister(Player panel)
        {
            player = panel;
            if (setting == null)
            {
                InitSetting();
            }

            SettingManager.Instance?.RegisterForPlayer(player, setting);

            if (!activeAbilities.ContainsKey(player))
            {
                activeAbilities.Add(player, new List<ItemKeyAbility> { this });
            }
            else
            {
                activeAbilities[player].Add(this);
            }

            resetHandle = HeavyCorePlugin.RunCoroutine(CooldownReset());
        }

        public virtual void Uninit(Player player)
        {
            if (resetHandle.IsRunning) Timing.KillCoroutines(resetHandle);
            SettingManager.Instance?.UnregisterForPlayer(player, setting);
            if (activeAbilities.TryGetValue(player, out List<ItemKeyAbility> list))
            {
                _ = list.Remove(this);
                if (list.Count == 0) activeAbilities.Remove(player);
            }
        }
    }
}

