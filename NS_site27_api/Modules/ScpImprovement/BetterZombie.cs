using LabApi.Features.Wrappers;
using MEC;
using NetworkManagerUtils.Dummies;
using PlayerRoles;
using PlayerRoles.FirstPersonControl;
using PlayerRoles.PlayableScps;
using PlayerRoles.PlayableScps.Scp049.Zombies;
using PlayerRoles.Subroutines;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
        public float BiteRange = 1f;
        public float LockOut = 40f;

        private Player _currentFollowTarget;
        private bool _movingToPosition = false;
        private Vector3? _moveTargetPosition = null;
        private float _moveStartTime = 0f;
        private const float MaxMoveDuration = 10f;
        private const float OwnerMaxDistance = 20f;
        public MethodInfo serverSendRpcMethod;

        public BetterZombie(Player zombie, Player owner)
        {
            Zombie = zombie;
            Owner = owner;
            serverSendRpcMethod = typeof(KeySubroutine<ZombieRole>).GetMethod(
                "OnKeyDown",
                BindingFlags.NonPublic | BindingFlags.Instance,
                null,
                new Type[] { },
                null);

            _ = Timing.CallDelayed(0.05f, () =>
            {
                _ = Timing.RunCoroutine(Update());
            });
        }

        public void Follow(Player player)
        {
            if (Zombie?.GameObject == null)
            {
                return;
            }

            PlayerFollower follower = Zombie.GameObject.GetComponent<PlayerFollower>();
            if (follower == null)
            {
                follower = Zombie.GameObject.AddComponent<PlayerFollower>();
            }

            follower.OwnerHub = Owner.ReferenceHub;
            follower.OnStuck = HandleStuck;
            follower.TargetPos = (hub) => { return _moveTargetPosition ?? hub.GetPosition(); };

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

            if (tracking)
            {
                tracking = false;
                if (CurrentTarget != null)
                {
                    Hatreds[CurrentTarget] = 0f;
                    CurrentTarget = null;
                }
            }

            _movingToPosition = true;
            _moveTargetPosition = position;
            _moveStartTime = Time.time;

            PlayerFollower follower = Zombie.GameObject.GetComponent<PlayerFollower>();
            if (follower == null)
            {
                follower = Zombie.GameObject.AddComponent<PlayerFollower>();
            }

            follower.OwnerHub = Owner.ReferenceHub;
            follower.OnStuck = HandleStuck;
            follower.TargetPos = (hub) => { return _moveTargetPosition ?? hub.GetPosition(); };
            follower.Init(Owner.ReferenceHub, LockOut + 10f, BiteRange, GetZombieSpeed());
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

            _currentFollowTarget = Owner;
            _movingToPosition = false;
            _moveTargetPosition = null;
            Follow(Owner);
        }

        public void Follow(Player player, float maxDistance, float minDistance, float speed = 4f)
        {
            if (player?.GameObject == null || Zombie?.GameObject == null)
            {
                return;
            }

            PlayerFollower follower = Zombie.GameObject.GetComponent<PlayerFollower>();
            if (follower == null)
            {
                follower = Zombie.GameObject.AddComponent<PlayerFollower>();
            }

            follower.OwnerHub = Owner.ReferenceHub;
            follower.OnStuck = HandleStuck;
            follower.TargetPos = (hub) => { return _moveTargetPosition ?? hub.GetPosition(); };

            if (_currentFollowTarget != player || !follower.enabled)
            {
                follower.Init(player.ReferenceHub, maxDistance, minDistance, speed);
                _currentFollowTarget = player;
            }
        }

        public IEnumerator<float> Update()
        {
            while (Zombie != null && Zombie.Role == RoleTypeId.Scp0492)
            {
                if (Zombie.GameObject == null)
                {
                    yield break;
                }

                try
                {
                    if (_movingToPosition)
                    {
                        if (Time.time - _moveStartTime > MaxMoveDuration ||
                            Vector3.Distance(Zombie.Position, Owner.Position) > OwnerMaxDistance)
                        {
                            _movingToPosition = false;
                            _moveTargetPosition = null;
                            Follow(Owner);
                            continue;
                        }

                        foreach (Player item in Player.List.Where(x => x != null && HitboxIdentity.IsEnemy(Zombie.ReferenceHub, x.ReferenceHub)))
                        {
                            if (Vector3.Distance(item.Position, Zombie.Position) <= 20f ||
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
                                Hatreds[item] = LockIn;
                                _movingToPosition = false;
                                _moveTargetPosition = null;
                                tracking = true;
                                CurrentTarget = item;
                                Follow(item, LockOut + 10f, 1f, GetZombieSpeed());
                                break;
                            }
                        }

                        if (!_movingToPosition)
                        {
                            continue;
                        }
                    }
                    else if (!tracking)
                    {
                        Follow(Owner);
                        foreach (Player item in Player.List.Where(x => x != null && HitboxIdentity.IsEnemy(Zombie.ReferenceHub, x.ReferenceHub)))
                        {
                            if (Vector3.Distance(item.Position, Zombie.Position) <= 20f ||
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
                        if (CurrentTarget == null)
                        {
                            tracking = false;
                            Follow(Owner);
                            continue;
                        }

                        if (Vector3.Distance(CurrentTarget.Position, Zombie.Position) > LockOut || !CurrentTarget.IsAlive)
                        {
                            tracking = false;
                            _ = Hatreds.Remove(CurrentTarget);
                            CurrentTarget = null;
                            Follow(Owner);
                            continue;
                        }

                        ReferenceHub t = ReferenceHub.AllHubs.FirstOrDefault(x => Vector3.Distance(x.GetPosition(), Zombie.Position) <= BiteRange && HitboxIdentity.IsEnemy(Zombie.ReferenceHub, x));
                        if (t != null)
                        {
                            if (Zombie.RoleBase is ZombieRole zombieRole)
                            {
                                zombieRole.LookAtPoint(t.GetPosition());
                            }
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

        public void LockTo(Player item)
        {
            if (item == null)
            {
                return;
            }

            Hatreds[item] = LockIn;
            tracking = true;
            CurrentTarget = item;
            Follow(item, LockOut + 5f, 1f, GetZombieSpeed());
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
