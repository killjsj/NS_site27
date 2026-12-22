using Player = LabApi.Features.Wrappers.Player;
using LabApi.Events.Handlers;
using LabApi.Events.Arguments.PlayerEvents;
using AdminToys;
using InventorySystem.Items;
using MEC;
using NS_site27_heavy.Modules.CustomContent;
using NS_site27_heavy.heavy.Module.testing;
using PlayerRoles.PlayableScps.Scp1507;
using ProjectMER.Features.Objects;
using ProjectMER.Features.Serializable.Schematics;
using System.Collections.Generic;
using UnityEngine;

namespace NS_site27_heavy.heavy.Module.TestWaveAndRole
{
    [HeavyItem(ItemType.SCP1509)]
    internal class chixiao : CustomItemPlus
    {
        public static chixiao Ins;
        public static uint ChixiaoId = 49951;
        public override uint Id { get => ChixiaoId; set { } }
        public override string Name { get => "test-Chixiao"; set { } }
        public override string Description { get => "corn"; set { } }
        public override float Weight { get => 3f; set { } }
        public static int cuseId = 0;
        public Dictionary<int, List<Player>> HasDamage = new();
        public override void Init()
        {
            PlayerEvents.ProcessingScp1509Message += TriggeringAttack;
            PlayerEvents.ChangingItem += ChangingItem;
            Type = ItemType.SCP1509;
            Ins = this;
        }
        public override void Destroy()
        {
            PlayerEvents.ProcessingScp1509Message -= TriggeringAttack;
            PlayerEvents.ChangingItem -= ChangingItem;
            Ins = null;
            base.Destroy();
        }
        protected void ChangingItem(PlayerChangingItemEventArgs ev)
        {
            if (Check(ev.OldItem))
            {
                ModelAdd.Clear(ev.Player, "chixiao");
            }
            if (Check(ev.NewItem))
            {
                ModelAdd.start(ev.Player, "chixiao");
            }
        }
        protected void TriggeringAttack(PlayerProcessingScp1509MessageEventArgs ev)
        {
            if (!ev.IsAllowed || !ev.AllowAttack || ev.Message.ToString() != "Attack" || !Check(ev.Scp1509Item))
            {
                return;
            }

            var ss = new SerializableSchematic() { SchematicName = "chixiao-child", Position = ev.Player.Position, Rotation = ev.Player.Rotation.eulerAngles };
            var gb = ss.SpawnOrUpdateObject();
            if (gb.TryGetComponent<SchematicObject>(out var so))
            {
                foreach (var item1 in so.AdminToyBases)
                {
                    if (item1.name == "ren")
                    {
                        HasDamage[cuseId] = new();
                        foreach (var item2 in item1.GetComponentsInChildren<AdminToyBase>())
                        {
                            var t = item2.gameObject.AddComponent<Trigger>();
                            t.Onwer = ev.Player;
                            t.useId = cuseId;
                        }
                        cuseId++;
                    }
                    item1.NetworkMovementSmoothing = 0;
                    item1.syncInterval = 0;
                }
                _ = Timing.CallDelayed(1f, so.Destroy);
            }
        }
    }
    public class Trigger : MonoBehaviour
    {
        private BoxCollider _collider;
        public Player Onwer;
        public int useId;
        private void Start()
        {
            _collider = gameObject.AddComponent<BoxCollider>();
            _collider.isTrigger = true;
        }

        public void OnTriggerEnter(Collider other)
        {
            Player? player = Player.Get(other.gameObject);
            if (player == null || Onwer == player)
            {
                return;
            }
            if (!chixiao.Ins.HasDamage[useId].Contains(player))
            {
                if (HitboxIdentity.IsDamageable(Onwer.ReferenceHub, player.ReferenceHub))
                {
                    player.Damage(new Scp1507DamageHandler(new Footprinting.Footprint(Onwer.ReferenceHub), 33.4f));
                    Onwer.SendHitMarker(1.3f);
                    chixiao.Ins.HasDamage[useId].Add(player);
                }
            }
        }
    }
}
