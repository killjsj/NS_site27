using Player = LabApi.Features.Wrappers.Player;
using Room = LabApi.Features.Wrappers.Room;
using Log = LabApi.Features.Console.Logger;
using NS_site27_heavy.Core;
using CommandSystem;
using MEC;
using Mirror;
using PlayerRoles;
using PlayerRoles.FirstPersonControl;
using PlayerRoles.PlayableScps;
using PlayerRoles.PlayableScps.Scp049.Zombies;
using PlayerRoles.Subroutines;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Utils;
using Utils.NonAllocLINQ;
namespace Next_generationSite_27.UnionP
{
    public class BetterZombie
    {
        public static BetterZombie Create(Player Owner)
        {
            var p = GameServices.SpawnDummy("Zombie", RoleTypeId.Scp0492, true, Owner.Position);
            p.Position = Owner.Position;
            return new BetterZombie(p, Owner);
        }
        public Player CurrentTarget { get; set; }
        public Player Zombie { get; set; }
        public Player Owner { get; set; }
        public Dictionary<Player, float> Hatreds = new();
        public float tick = 0.2f;
        public bool tracking = false;
        public float LockIn = 1f;
        public float DoorOpenRange = 2f;
        public float BiteRange = 1f;
        public float LockOut = 40f;
        public BetterZombie(Player zombie, Player owner)
        {
            Zombie = zombie;
            Owner = owner;
            serverSendRpcMethod = typeof(KeySubroutine<ZombieRole>).GetMethod(
"OnKeyDown",
BindingFlags.NonPublic | BindingFlags.Instance,
null,
new Type[] { },
null
);
            _ = Timing.CallDelayed(0.05f, () =>
            {
                _ = Timing.RunCoroutine(Update());
            }
            );
        }
        private Player _currentFollowTarget;
        public void Follow(Player player)
        {
            if (Zombie.GameObject == null)
            {
                return;
            }

            var follower = Zombie.GameObject.GetComponent<PlayerFollower>();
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
        private bool _movingToPosition = false;
        private Vector3? _moveTargetPosition = null;
        private float _moveStartTime = 0f;
        private const float MaxMoveDuration = 10f;
        private const float OwnerMaxDistance = 20f;
        public void MoveToPosition(Vector3 position)
        {
            if (Zombie == null || Zombie.GameObject == null)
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


            var follower = Zombie.GameObject.GetComponent<PlayerFollower>();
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
            return Zombie.RoleBase is IFpcRole role ? role.FpcModule.VelocityForState(PlayerMovementState.Sprinting, false) : 4f;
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
        public MethodInfo serverSendRpcMethod;
        public void Follow(Player player, float maxDistance, float minDistance, float speed = 4f)
        {
            if (player.GameObject == null || Zombie == null || Zombie.GameObject == null)
            {
                return;
            }

            var follower = Zombie.GameObject.GetComponent<PlayerFollower>();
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
        public AbilityCooldown AttackCooldown = new();
        public IEnumerator<float> Update()
        {
            while (!Zombie.IsDestroyed && Zombie.Role == RoleTypeId.Scp0492)
            {
                if (Zombie.GameObject == null)
                {
                    yield break;
                }

                if (_movingToPosition)
                {
                    try
                    {
                        if (Time.time - _moveStartTime > MaxMoveDuration ||
                            Vector3.Distance(Zombie.Position, Owner.Position) > OwnerMaxDistance)
                        {
                            _movingToPosition = false;
                            _moveTargetPosition = null;
                            Follow(Owner);
                            continue;
                        }

                        foreach (var item in Player.List.Where(x => HitboxIdentity.IsEnemy(Zombie.ReferenceHub, x.ReferenceHub)))
                        {
                            if (Vector3.Distance(item.Position, Zombie.Position) <= 20f ||
                                VisionInformation.GetVisionInformation(Zombie.ReferenceHub, Zombie.Camera, item.Position, 0.02f, 50f, true, true, 0, true).IsLooking ||
                                VisionInformation.GetVisionInformation(Owner.ReferenceHub, Owner.Camera, item.Position, 0.02f, 50f, true, true, 0, true).IsLooking)
                            {
                                if (Hatreds.TryGetValue(item, out var h))
                                {
                                    Hatreds[item] += tick;
                                }
                                else
                                {
                                    Hatreds[item] = tick;
                                }
                            }

                            if (Hatreds.TryGetValue(item, out var n) && n > LockIn)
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

                        if (Zombie.Room != null)
                        {
                            foreach (var door in Zombie.Room.Doors)
                            {
                                if (!door.IsLocked && !door.IsOpened &&
                                    Vector3.Distance(door.Position, Zombie.Position) <= DoorOpenRange)
                                {
                                    if (door.Permissions == 0)
                                    {
                                        door.IsOpened = true;
                                    }
                                }
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        GameServices.DestroyDummy(Zombie);
                        Log.Info(e.ToString());
                        yield break;
                    }

                    yield return Timing.WaitForSeconds(tick);
                    continue;
                }
                try
                {

                    if (!tracking)
                    {
                        Follow(Owner);
                        foreach (var item in Player.List.Where(x => HitboxIdentity.IsEnemy(Zombie.ReferenceHub, x.ReferenceHub)))
                        {
                            if (Vector3.Distance(item.Position, Zombie.Position) <= 20f || VisionInformation.GetVisionInformation(Zombie.ReferenceHub, Zombie.Camera, item.Position, 0.02f, 50f, true, true, 0, true).IsLooking || VisionInformation.GetVisionInformation(Owner.ReferenceHub, Owner.Camera, item.Position, 0.02f, 50f, true, true, 0, true).IsLooking)
                            {
                                if (Hatreds.TryGetValue(item, out var h))
                                {
                                    Hatreds[item] += tick;

                                }
                                else
                                {
                                    Hatreds[item] = tick;
                                }
                            }
                            if (Hatreds.TryGetValue(item, out var n))
                            {
                                if (n > LockIn)
                                {
                                    LockTo(item);
                                }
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
                        if (ReferenceHub.AllHubs.TryGetFirst(x => Vector3.Distance(x.GetPosition(), Zombie.Position) <= BiteRange && HitboxIdentity.IsEnemy(Zombie.ReferenceHub, x), out var t))
                        {
                            var Zr = Zombie.RoleBase as ZombieRole;
                            Zr.LookAtPoint(t.GetPosition());
                            if (serverSendRpcMethod != null && Zr.SubroutineModule.TryGetSubroutine<ZombieAttackAbility>(out var attack))
                            {
                                if (attack.Cooldown.IsReady)
                                {
                                    Owner.SendHitMarker();
                                }
                                _ = serverSendRpcMethod.Invoke(attack, new object[] { });
                            }
                        }
                        if (Zombie.Room != null)
                        {
                            foreach (var item in Zombie.Room.Doors)
                            {
                                if (!item.IsLocked && !item.IsOpened)
                                {
                                    if (Vector3.Distance(item.Position, Zombie.Position) <= DoorOpenRange)
                                    {
                                        if (item.Permissions == 0)
                                        {
                                            item.IsOpened = true;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    GameServices.DestroyDummy(Zombie);
                    Log.Info(ex.ToString());
                    yield break;
                }
                yield return Timing.WaitForSeconds(tick);
            }
            GameServices.DestroyDummy(Zombie);
        }

        public void LockTo(Player item)
        {
            Hatreds[item] = LockIn;
            tracking = true;
            CurrentTarget = item;
            Follow(item, LockOut + 5f, 1f, GetZombieSpeed());
        }
    }
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    internal class BotZombieCommand : ICommand
    {
        string ICommand.Command { get; } = "BotZombie";

        string[] ICommand.Aliases { get; } = new[] { "BZZ" };

        string ICommand.Description { get; } = "!!! 使用后产生一个机器小僵尸 bzz [PlayerId(主人 可选)]";

        bool ICommand.Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            var runner = Player.Get(sender);
            Player Owner;
            if (arguments.Count < 1)
            {
                Owner = runner;
            }
            else
            {
                List<ReferenceHub> list = RAUtils.ProcessPlayerIdOrNamesList(arguments, 0, out _);
                if (list == null)
                {
                    response = "An unexpected problem has occurred during PlayerId/Name array processing.";
                    return false;
                }
                if (list[0] == null)
                {
                    response = "An unexpected problem has occurred during PlayerId/Name array processing.2";
                    return false;
                }
                Owner = Player.Get(list[0]);
            }
            if (runner.ReferenceHub.serverRoles.KickPower < 12)
            {
                response = "你没权 （player.ReferenceHub.serverRoles.KickPower < 12）";
                return false;
            }
            _ = BetterZombie.Create(Owner);
            response = $"done!";
            return true;

        }
    }
}

