using Player = LabApi.Features.Wrappers.Player;
using LabApi.Events.Handlers;
using LabApi.Events.Arguments.PlayerEvents;
using NS_site27_heavy.Modules.CustomContent;
using PlayerStatsSystem;

namespace NS_site27_heavy.heavy.Module.TestWaveAndRole
{
    [HeavyItem(ItemType.Coin)]
    internal class WhipS : CustomItemPlus
    {
        public static WhipS Ins;
        public static uint WhipId = 411;
        public override uint Id { get => WhipId; set { } }
        public override string Name { get => "test-"; set { } }
        public override string Description { get => "corn"; set { } }
        public override float Weight { get => 3f; set { } }

        public override void Init()
        {
            Type = ItemType.Coin;
            abilities.Add(new TestAbility1());
            Ins = this;
        }
        public override void Destroy()
        {
            Ins = null;
            base.Destroy();
        }
        protected override void SubscribeEvents()
        {
            PlayerEvents.Hurting += OnHurt;
            base.SubscribeEvents();
        }
        protected override void UnsubscribeEvents()
        {
            base.UnsubscribeEvents();
            PlayerEvents.Hurting -= OnHurt;

        }
        public void OnHurt(PlayerHurtingEventArgs ev)
        {
            if (ev.DamageHandler is JailbirdDamageHandler damage)
            {
                if (ev.Player.CurrentItem != null && Check(ev.Player.CurrentItem))
                {
                    damage.Damage = 2;
                }
            }

        }
    }
    [HeavyItem(ItemType.ArmorLight)]
    internal class AM : CustomArmor
    {
        public static AM Ins;
        public static uint AMId = 12333;
        public override uint Id { get => AMId; set { } }
        public override string Name { get => "test-amror"; set { } }
        public override string Description { get => "123"; set { } }
        public override float Weight { get => 3f; set { } }

        public override void Init()
        {
            Type = ItemType.ArmorLight;
            abilities.Add(new TestAbility2());
            base.Init();
            Ins = this;
        }
        public override void Destroy()
        {
            Ins = null;
            base.Destroy();
        }
        protected override void SubscribeEvents()
        {
            PlayerEvents.Hurting += OnHurt;
            base.SubscribeEvents();
        }
        protected override void UnsubscribeEvents()
        {
            base.UnsubscribeEvents();
            PlayerEvents.Hurting -= OnHurt;

        }
        public void OnHurt(PlayerHurtingEventArgs ev)
        {
        }
    }
}
