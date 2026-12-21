using LabApi.Features.Wrappers;
using MEC;
using NetworkManagerUtils.Dummies;
using PlayerRoles;
using PlayerRoles.FirstPersonControl;
using PlayerRoles.PlayableScps;
using PlayerRoles.PlayableScps.Scp049.Zombies;
using PlayerRoles.PlayableScps.Subroutines;
using PlayerRoles.Subroutines;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Utils;

namespace NS_site27_api.Modules.ScpImprovement
{
    public class BetterZombie
    {
        public static BetterZombie Create(Player owner)
        {
            ReferenceHub hub = DummyUtils.SpawnDummy("Zombie");
            Player zombie = Player.Get(hub);
            if (zombie == null)
            {
                return null;
            }

            zombie.SetRole(RoleTypeId.Scp0492, RoleChangeReason.Died);
            zombie.Position = owner.Position;
            return new BetterZombie(zombie, owner);
        }

        public Player CurrentTarget { get; set; }
        public Player Zombie { get; set; }
        public Player Owner { get; set; }
        public Dictionary<Player, float> Hatreds = new();
        public float tick = 0.2f;
        public bool tracking = false;
        public float LockIn = 1f;
        public float LockOut = 40f;

        private float _nextJumpTime;
        private Player _currentFollowTarget;
        private PlayerFollower _follower;
        private Vector3? _moveTargetPosition;
        private float _moveStartTime = 0f;
        private const float MoveArrivalRadius = 0.6f;
        private const float MaxMoveDuration = 25f;
        private const float OwnerMaxDistance = 35f;

        public BetterZombie(Player zombie, Player owner)
        {
            Zombie = zombie;
            Owner = owner;
            _ = Timing.CallDelayed(0.05f, () =>
            {
                _ = Timing.RunCoroutine(Update());
            });
        }

        /// <summary>让落地的僵尸按当前角色的跳跃能力起跳。</summary>
        public bool Jump()
        {
            if (!Mirror.NetworkServer.active || Time.time < _nextJumpTime ||
                Zombie == null || Zombie.IsDestroyed || !Zombie.IsDummy ||
                Zombie.RoleBase is not ZombieRole role)
            {
                return false;
            }

            var module = role.FpcModule;
            if (!module.ModuleReady || !module.IsGrounded || module.Motor.MovementLocked ||
                module.JumpSpeed <= 0f || module.Motor.JumpController.JumpMultiplier <= 0f)
            {
                return false;
            }

            _nextJumpTime = Time.time + 0.65f;
            // ForceJump 内部会应用 JumpMultiplier，传入原始速度即可。
            module.Motor.JumpController.ForceJump(module.JumpSpeed);
            return true;
        }

        private PlayerFollower GetFollower()
        {
            if (_follower == null)
            {
                if (!Zombie.GameObject.TryGetComponent(out _follower))
                    _follower = Zombie.GameObject.AddComponent<PlayerFollower>();

                _currentFollowTarget = null;
                _follower.OnStuck = HandleStuck;
                _follower.TryJump = Jump;
                _follower.TargetPos = hub => _moveTargetPosition ?? hub.GetPosition();
            }

            _follower.OwnerHub = Owner.ReferenceHub;
            return _follower;
        }

        public void Follow(Player player)
        {
            if (Zombie?.GameObject == null)
            {
                return;
            }

            PlayerFollower follower = GetFollower();

            if (_currentFollowTarget != player || !follower.enabled)
            {
                follower.Init(player.ReferenceHub);
                _currentFollowTarget = player;
            }
        }

        public void MoveToPosition(Vector3 position)
        {
            if (Zombie?.GameObject == null)
            {
                return;
            }

            tracking = false;
            CurrentTarget = null;
            Hatreds.Clear();
            _moveTargetPosition = position;
            _moveStartTime = Time.time;

            PlayerFollower follower = GetFollower();
            follower.Init(Owner.ReferenceHub, LockOut + 10f, 0.01f, GetZombieSpeed());
            _currentFollowTarget = null;
        }

        private float GetZombieSpeed()
        {
            return Zombie?.RoleBase is IFpcRole fpc ? fpc.FpcModule.VelocityForState(PlayerMovementState.Sprinting, false) : 4f;
        }

        private void HandleStuck()
        {
            tracking = false;
            if (CurrentTarget != null)
            {
                Hatreds[CurrentTarget] = 0f;
                CurrentTarget = null;
            }

            _currentFollowTarget = null;
            _moveTargetPosition = null;
            Follow(Owner);
        }

        public void Follow(Player player, float maxDistance, float minDistance, float speed = 4f)
        {
            if (player?.GameObject == null || Zombie?.GameObject == null)
            {
                return;
            }

            PlayerFollower follower = GetFollower();

            if (_currentFollowTarget != player || !follower.enabled)
            {
                follower.Init(player.ReferenceHub, maxDistance, minDistance, speed);
                _currentFollowTarget = player;
            }
        }

        public IEnumerator<float> Update()
        {
            if (Zombie == null || Zombie.IsDestroyed || Zombie.RoleBase is not ZombieRole zombieRole ||
                !zombieRole.SubroutineModule.TryGetSubroutine<ZombieAttackAbility>(out zombieAttackAbility))
            {
                yield break;
            }
            while (Zombie != null && !Zombie.IsDestroyed && Zombie.RoleBase == zombieRole)
            {
                if (Zombie.GameObject == null)
                {
                    yield break;
                }

                try
                {
                    // 定点指令执行期间不自动索敌，新的手动指令仍可替换目标。
                    if (_moveTargetPosition is Vector3 destination)
                    {
                        // 标记点通常落在地面，按水平距离判断到达，同时排除其他楼层。
                        var delta = destination - Zombie.Position;
                        bool arrived = Mathf.Abs(delta.y) <= 1.25f &&
                            delta.x * delta.x + delta.z * delta.z <= MoveArrivalRadius * MoveArrivalRadius;
                        if (arrived || Time.time - _moveStartTime > MaxMoveDuration ||
                            Vector3.Distance(Zombie.Position, Owner.Position) > OwnerMaxDistance)
                        {
                            _moveTargetPosition = null;
                            Follow(Owner);
                        }
                    }
                    else if (!tracking)
                    {
                        Follow(Owner);
                        foreach (Player item in Player.List.Where(x => x != null && HitboxIdentity.IsEnemy(Zombie.ReferenceHub, x.ReferenceHub)))
                        {
                            if (Vector3.Distance(item.Position, Zombie.Position) <= 5f ||
                                VisionInformation.GetVisionInformation(Zombie.ReferenceHub, Zombie.Camera, item.Position, 0.02f, 50f, true, true, 0, true).IsLooking ||
                                VisionInformation.GetVisionInformation(Owner.ReferenceHub, Owner.Camera, item.Position, 0.02f, 50f, true, true, 0, true).IsLooking)
                            {
                                if (Hatreds.TryGetValue(item, out float h))
                                {
                                    Hatreds[item] = h + tick;
                                }
                                else
                                {
                                    Hatreds[item] = tick;
                                }
                            }

                            if (Hatreds.TryGetValue(item, out float n) && n > LockIn)
                            {
                                LockTo(item);
                            }
                        }
                    }
                    else
                    {
                        if (!IsEnemyTarget(CurrentTarget) ||
                            (CurrentTarget.Position - Zombie.Position).sqrMagnitude > LockOut * LockOut)
                        {
                            tracking = false;
                            if (CurrentTarget != null) Hatreds.Remove(CurrentTarget);
                            CurrentTarget = null;
                            Follow(Owner);
                        }
                        else
                        {
                            TryAttack(zombieRole);
                        }
                    }
                }
                catch (Exception ex)
                {
                    LabApi.Features.Console.Logger.Error($"[BotZombie] {ex}");
                    DestroyZombie();
                    yield break;
                }

                yield return Timing.WaitForSeconds(tick);
            }

            DestroyZombie();
        }
        public ZombieAttackAbility zombieAttackAbility;

        private bool IsEnemyTarget(Player target)
        {
            return Zombie != null && !Zombie.IsDestroyed && target != null && !target.IsDestroyed &&
                   target.IsAlive && target.RoleBase is IFpcRole &&
                   HitboxIdentity.IsEnemy(Zombie.ReferenceHub, target.ReferenceHub);
        }

        private void TryAttack(ZombieRole role)
        {
            var attack = zombieAttackAbility;
            if (!Mirror.NetworkServer.active || !Zombie.IsDummy || attack == null || !role.FpcModule.ModuleReady)
                return;

            var target = CurrentTarget.ReferenceHub;
            var aim = CurrentTarget.Position;
            // 留出碰撞箱半径，最终距离和遮挡由游戏的攻击检测决定。
            float reach = attack.DetectionOffset + attack.DetectionRadius + 0.6f;
            if ((aim - Zombie.Camera.position).sqrMagnitude > reach * reach) return;

            role.LookAtPoint(aim);
            var hits = ScpAttackAbilityBase<ZombieRole>.DetectDestructibles(
                Zombie.ReferenceHub, attack.DetectionOffset, attack.DetectionRadius, true);
            foreach (var hit in hits)
            {
                if (hit is not HitboxIdentity hitbox || hitbox.TargetHub != target) continue;

                // 贴身攻击时暂停导航和卡住计时，目标移开后自动恢复。
                _follower?.HoldForAttack(target, tick);
                if (attack.AttackTriggered || attack.IsKeyHeld || !attack.Cooldown.IsReady) return;

                // 模拟一次原生按键，交给技能处理攻击动画、冷却和伤害。
                try { attack.IsKeyHeld = true; }
                finally { attack.IsKeyHeld = false; }
                return;
            }
        }

        public void LockTo(Player item)
        {
            if (!IsEnemyTarget(item)) return;

            _moveTargetPosition = null;
            Hatreds[item] = LockIn;
            tracking = true;
            CurrentTarget = item;
            Follow(item, LockOut + 5f, 0.3f, GetZombieSpeed());
        }

        public void DestroyZombie()
        {
            if (Zombie?.GameObject == null)
            {
                return;
            }

            Mirror.NetworkServer.Destroy(Zombie.GameObject);
            Zombie = null;
        }
    }
}
