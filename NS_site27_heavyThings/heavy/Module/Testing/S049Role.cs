using Player = LabApi.Features.Wrappers.Player;
using Door = LabApi.Features.Wrappers.Door;
using NS_site27_heavy.Core;
using MEC;
using Next_generationSite_27.UnionP;
using NS_site27_api.Modules.CustomRolePlus;
using NS_site27_heavy.Modules.Abilities;
using PlayerRoles;
using System.Collections.Generic;
using UnityEngine;

namespace NS_site27_heavy.heavy.Module.AirDrop
{
    public class S049Role : CustomRolePlus
    {
        public override uint Id { get; set; } = 37193221;
        public override int MaxHealth { get; set; } = 100;
        public override string Name { get; set; } = "b049";
        public override string Description { get; set; } = "1";
        public override string CustomInfo { get; set; } = "";
        public override RoleTypeId Role { get; set; } = RoleTypeId.Scp049;
        public static S049Role r;
        public override void Init()
        {
            base.Init();
            r = this;
            abilities.Add(new ReleaseZombie());
            abilities.Add(new TargetToPosZombie());
        }
        protected override void RoleAdded(Player player)
        {
            base.RoleAdded(player);
        }
        public static Dictionary<Player, List<BetterZombie>> pbz = new();
        protected override void RoleRemoved(Player player)
        {
            base.RoleRemoved(player);
            if (!pbz.TryGetValue(player, out var zombies)) return;
            pbz.Remove(player);
            foreach (var zombie in zombies) GameServices.DestroyDummy(zombie.Zombie);
        }

        public override void Destroy()
        {
            base.Destroy();
            r = null;
        }
    }
    public class ReleaseZombie : KeyAbility
    {
        public override KeyCode KeyCode => KeyCode.Mouse3;

        public override string Name => "撕咬";

        public override string Des => "3比特 存在60s";

        public override int id => 1012316;
        public override double time => 100;
        public override float WaitForDoneTime => 0;
        public override bool OnTrigger()
        {
            if (!S049Role.pbz.TryGetValue(player, out var zombies))
            {
                zombies = new();
                S049Role.pbz[player] = zombies;
            }
            var bz = BetterZombie.Create(player);
            zombies.Add(bz);
            _ = Timing.CallDelayed(60f, () =>
            {
                if (S049Role.pbz.TryGetValue(player, out var zombies))
                {
                    _ = zombies.Remove(bz);
                    GameServices.DestroyDummy(bz.Zombie);
                }
            });
            return true;
        }
        public override int TotalCount { get; set; } = 3;
    }
    public class TargetToPosZombie : KeyAbility
    {
        public override KeyCode KeyCode => KeyCode.Mouse1;

        public override string Name => "指挥";

        public override string Des => "前往目标10s";

        public override int id => 1012317;
        public override double time => 0;
        public override float WaitForDoneTime => 1;
        public static readonly CachedLayerMask HitregMask = new(new string[]
{
            "Default",
            "Hitbox",
            "Glass",
            "CCTV",
            "Door"
});
        public override bool OnTrigger()
        {
            if (!S049Role.pbz.TryGetValue(player, out var zombies))
            {
                zombies = new();
                S049Role.pbz[player] = zombies;
            }
            var r = new Ray(player.Camera.position + (player.Camera.forward * 0.8f), player.Camera.forward);
            if (Physics.Raycast(r, out var raycast, 45, HitregMask.Mask))
            {
                if (raycast.collider.TryGetComponent<IDestructible>(out var destructible))
                {
                    if (destructible is HitboxIdentity HI)
                    {
                        var p = Player.Get(HI.TargetHub);
                        if (p == player)
                        {
                            return false;
                        }
                        foreach (var item in zombies)
                        {
                            item?.LockTo(p);
                        }
                        return true;
                    }
                }
                else
                {
                    foreach (var item in zombies)
                    {
                        item?.MoveToPosition(raycast.point);
                    }
                }
            }
            return true;
        }
        public override int TotalCount { get; set; } = 1;
    }
}
