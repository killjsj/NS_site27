using FacilityNavigation;
using FacilityNavigation.Runtime;
using Interactables;
using Interactables.Interobjects.DoorUtils;
using LabApi.Features.Wrappers;
using PlayerRoles.PlayableScps.Scp049.Zombies;
using CheckpointDoor = Interactables.Interobjects.CheckpointDoor;
using Mirror;
using NS_site27_api.Core;
using PlayerRoles;
using PlayerRoles.FirstPersonControl;
using RelativePositioning;
using System;
using System.Linq;
using UnityEngine;

namespace NS_site27_api.Modules.ScpImprovement
{
    public class PlayerFollower : MonoBehaviour
    {
        public static bool DebugDrawPath = true;

        private const float DefaultMaxDistance = 20f;
        private const float DefaultMinDistance = 0.6f;
        private const float DefaultSpeed = 30f;

        private const float DebugDrawInterval = 0.4f;
        private const float StuckCheckInterval = 0.8f;
        private const float StuckMoveThreshold = 0.25f;
        private const int MaxStuckAttempts = 3;
        private const float JumpProbeInterval = 0.08f;
        private const float MaxTakeoffDistance = 0.8f;
        private const float WalkableNormalY = 0.7f;

        private ReferenceHub _hub;
        private ReferenceHub _hubToFollow;

        private float _maxDistance = DefaultMaxDistance;
        private float _minDistance = DefaultMinDistance;
        private float _speed = DefaultSpeed;

        private RuntimeBotNavigator _navigator;
        private int _mapGeneration;
        private float _nextDrawTime;
        private Vector3 _lastStuckSample;
        private float _stuckTimer;
        private int _stuckAttempts;
        private float _attackHoldUntil;
        private DoorVariant _doorLeaf;
        private DoorVariant _door;
        private float _nextDoorAttempt;
        private float _doorWaitUntil;
        private float _nextJumpProbe;
        private bool _jumpedWithoutProgress;
        private static readonly int JumpMask = FpcStateProcessor.Mask & ~LayerMask.GetMask("Player", "Hitbox");
        private static readonly int DoorMask = JumpMask | LayerMask.GetMask("Door", "Glass", "Default");

        internal Func<bool> TryJump { get; set; }

        public Func<ReferenceHub, Vector3> TargetPos = null;
        public ReferenceHub OwnerHub { get; set; }
        public Action OnStuck { get; set; }
        public void Init(ReferenceHub playerToFollow, float maxDistance = 20f, float minDistance = 0.6f, float speed = 30f)
        {
            _hub = GetComponent<ReferenceHub>();
            _hubToFollow = playerToFollow;
            _attackHoldUntil = 0f;
            if (_hub.IsDummy && _hub.roleManager.CurrentRole is ZombieRole role)
                role.FpcModule.MouseLook.CurrentVertical = 0f;
            ResetPath();
            _maxDistance = maxDistance;
            _minDistance = minDistance;
            _speed = speed;
            _lastStuckSample = transform.position;
        }

        internal void HoldForAttack(ReferenceHub target, float interval)
        {
            if (_hubToFollow == target)
                _attackHoldUntil = Time.time + Mathf.Clamp(interval + 0.05f, 0.1f, 0.5f);
        }

        public void Update()
        {
            if (!NetworkServer.active ||
                _hubToFollow == null ||
                _hub == null ||
                _hub.roleManager.CurrentRole is not IFpcRole CurrentFpc)
            {
                Destroy(this);
                return;
            }

            if (_hubToFollow.roleManager.CurrentRole is not IFpcRole)
            {
                _hubToFollow = OwnerHub;
                _attackHoldUntil = 0f;
                ResetPath();
                if (_hubToFollow == null || _hubToFollow.roleManager.CurrentRole is not IFpcRole) return;
            }

            Vector3 goal = TargetPos?.Invoke(_hubToFollow) ?? _hubToFollow.transform.position;
            Vector3 pos = transform.position;
            float dist = Vector3.Distance(pos, goal);
            if (dist > _maxDistance && OwnerHub != null)
            {
                _hubToFollow = OwnerHub;

                CurrentFpc.FpcModule.ServerOverridePosition(OwnerHub.transform.position);

                ResetPath();
                _lastStuckSample = OwnerHub.transform.position;

                OnStuck?.Invoke();
                return;
            }

            if (dist < _minDistance || Time.time < _attackHoldUntil)
            {
                ResetPath();
                CurrentFpc.FpcModule.Motor.ReceivedPosition = new RelativePosition(pos);
                FaceTarget(CurrentFpc, goal);
                return;
            }

            float speed = CurrentFpc.FpcModule.VelocityForState(PlayerMovementState.Sprinting, false);

            if (!PathModule.IsReady)
            {
                ResetPath();
                FaceTarget(CurrentFpc, goal);
                return;
            }

            if (_navigator == null || _mapGeneration != PathModule.MapGeneration)
            {
                _navigator = PathModule.CreateNavigator(_hub);
                _mapGeneration = PathModule.MapGeneration;
            }

            Vector3 moveTarget = _navigator.GetPositionTowards(goal);
            if (DebugDrawPath && Time.time >= _nextDrawTime && _navigator.PointsPath.Count > 1)
            {
                _nextDrawTime = Time.time + DebugDrawInterval;
                Draw.Path(_navigator.PointsPath.ToArray(), Color.red, DebugDrawInterval + 0.001f,
                    Player.List.Where(x => x != null && !HitboxIdentity.IsEnemy(x.ReferenceHub, _hub)));
            }

            if (_hub.IsDummy && CurrentFpc is ZombieRole && WaitForDoor(pos, moveTarget, goal))
            {
                CurrentFpc.FpcModule.Motor.ReceivedPosition = new RelativePosition(pos);
                FaceTarget(CurrentFpc, goal);
                _lastStuckSample = pos;
                _stuckTimer = 0f;
                _stuckAttempts = 0;
                return;
            }

            Step(CurrentFpc, pos, moveTarget, speed, goal);
            // 起跳和落地的高度变化不代表已经越过障碍。
            if (CurrentFpc.FpcModule.IsGrounded) DetectStuck(pos);
        }

        private bool WaitForDoor(Vector3 pos, Vector3 moveTarget, Vector3 goal)
        {
            var dir = moveTarget - pos;
            dir.y = 0f;
            // 路径在门前中断时，仅向同层的近处目标探测。
            if (dir.sqrMagnitude < 0.05f * 0.05f)
            {
                dir = goal - pos;
                if (Mathf.Abs(dir.y) > 1f || dir.sqrMagnitude > 3f * 3f) return false;
                dir.y = 0f;
            }

            // 只检查前方第一个障碍，避免隔墙开门。
            float distance = dir.magnitude;
            if (distance < 0.05f || !Physics.Raycast(pos, dir / distance, out var hit,
                    Mathf.Min(distance + 0.1f, 2f), DoorMask, QueryTriggerInteraction.Ignore) || hit.collider == null)
                return false;

            var leaf = hit.collider.GetComponentInParent<DoorVariant>();
            if (leaf == null) return false;
            if (_doorLeaf != leaf || _door == null)
            {
                _doorLeaf = leaf;
                _door = ResolveDoor(leaf);
                _nextDoorAttempt = 0f;
                _doorWaitUntil = 0f;
            }

            if (_door is INonInteractableDoor || _door is IDamageableDoor { IsDestroyed: true } ||
                _door.IsConsideredOpen() || _door.GetExactState() >= 0.95f)
                return false;

            if (!_door.TargetState && Time.time >= _nextDoorAttempt)
            {
                _nextDoorAttempt = Time.time + 0.5f;
                _doorWaitUntil = 0f;
                if (_door.ActiveLocks != 0 && !_hub.serverRoles.BypassMode &&
                    (DoorLockUtils.GetMode(_door) & (DoorLockMode.CanOpen | DoorLockMode.ScpOverride)) == 0)
                    return false;

                if (!_door.RequiredPermissions.CheckPermissions(_hub, _door, out _)) return false;
                byte id = NearestButton(_door);
                // ServerInteract 会切换状态，其他僵尸已经开门时不能再次触发。
                if (_door.AllowInteracting(_hub, id) && !_door.TargetState)
                    _door.ServerInteract(_hub, id);
            }

            // 只在门前等待开启动画。门卡死时恢复原有的路径重算和脱困逻辑。
            if (!_door.TargetState || hit.distance > 1f) return false;
            if (_doorWaitUntil == 0f) _doorWaitUntil = Time.time + 3f;
            return Time.time < _doorWaitUntil;
        }

        private static DoorVariant ResolveDoor(DoorVariant leaf)
        {
            // 检查点的门扇和总控可能不在同一个父节点，权限由总控决定。
            foreach (var door in DoorVariant.AllDoors)
            {
                if (door is CheckpointDoor checkpoint && checkpoint.SubDoors != null &&
                    Array.IndexOf(checkpoint.SubDoors, leaf) >= 0)
                    return checkpoint;
            }

            return leaf;
        }

        private byte NearestButton(DoorVariant door)
        {
            byte id = 0;
            if (!InteractableCollider.AllInstances.TryGetValue(door, out var panels)) return id;
            float best = float.PositiveInfinity;
            var camera = _hub.PlayerCameraReference.position;
            foreach (var panel in panels.Values)
            {
                if (panel == null) continue;
                float distance = (panel.transform.position - camera).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                id = panel.ColliderId;
            }

            return id;
        }

        private void Step(IFpcRole fpc, Vector3 pos, Vector3 targetPos, float speed, Vector3 faceTarget)
        {
            if (DebugDrawPath)
            {
                Draw.Line(pos, targetPos, Color.green, 0.05f, Player.List.Where(x => x != null && !HitboxIdentity.IsEnemy(x.ReferenceHub, _hub)));
            }

            Vector3 dir = targetPos - pos;
            dir.y = 0f;

            float magnitude = dir.magnitude;
            if (magnitude > 0.05f)
            {
                dir /= magnitude;
                Vector3 next = pos + (dir * (speed * Time.deltaTime));
                fpc.FpcModule.Motor.ReceivedPosition = new RelativePosition(next);
                TryJumpObstacle(fpc.FpcModule, pos, dir, magnitude);
            }

            FaceTarget(fpc, faceTarget);
        }

        private void TryJumpObstacle(FirstPersonMovementModule module, Vector3 pos, Vector3 direction, float distance)
        {
            if (TryJump == null || _jumpedWithoutProgress || !module.IsGrounded || Time.time < _nextJumpProbe)
                return;

            _nextJumpProbe = Time.time + JumpProbeInterval;
            var settings = module.CharacterControllerSettings;
            float step = settings.StepOffset;
            float radius = settings.Radius;
            float gravity = -module.Motor.GravityController.Gravity.y;
            float speed = module.MaxMovementSpeed;
            if (gravity <= 0.01f || speed <= 0f || module.JumpSpeed <= 0f) return;

            // 沿当前路径段探测。正常台阶和斜坡交给角色控制器。
            var feet = pos + settings.Center - Vector3.up * (settings.Height * 0.5f);
            float probeHeight = _stuckAttempts > 0 ? 0.08f : step + 0.04f;
            float reach = Mathf.Min(distance, radius + MaxTakeoffDistance);
            if (!Physics.Raycast(feet + Vector3.up * probeHeight, direction, out var face,
                    reach, JumpMask, QueryTriggerInteraction.Ignore) || face.normal.y >= WalkableNormalY)
                return;

            float lift = module.JumpSpeed * module.Motor.JumpController.JumpMultiplier;
            if (lift <= 0f) return;
            float peak = lift * lift / (2f * gravity);
            float takeoff = Mathf.Min(MaxTakeoffDistance, speed * lift / gravity * 0.75f);
            if (face.distance > radius + takeoff) return;

            // 射线可能命中第二级楼梯。前一级能垫脚时先让控制器走，卡住后再试。
            if (_stuckAttempts == 0 && Physics.Raycast(face.point - direction * 0.06f, Vector3.down,
                    out var tread, step, JumpMask, QueryTriggerInteraction.Ignore) && tread.normal.y >= WalkableNormalY)
                return;

            // 在障碍上方检测净空，排除高墙、关闭的门和低天花板。
            float clearance = peak + step;
            float probeRadius = Mathf.Max(0.1f, radius - settings.SkinWidth * 0.5f);
            var bottom = feet + Vector3.up * (clearance + radius);
            var top = feet + Vector3.up * (peak + settings.Height - radius);
            float landingDistance = Mathf.Min(distance, 2f * speed * lift / gravity);
            if (landingDistance <= face.distance) return;
            if (Physics.CheckCapsule(bottom, top, probeRadius, JumpMask, QueryTriggerInteraction.Ignore) ||
                Physics.CapsuleCast(bottom, top, probeRadius, direction, landingDistance,
                    JumpMask, QueryTriggerInteraction.Ignore))
                return;

            // 不向落点悬空的方向起跳。
            var landing = feet + direction * landingDistance + Vector3.up * (clearance + 0.05f);
            if (!Physics.Raycast(landing, Vector3.down, out var floor, clearance + step + 0.05f,
                    JumpMask, QueryTriggerInteraction.Ignore) || floor.normal.y < WalkableNormalY)
                return;

            if (TryJump())
            {
                _jumpedWithoutProgress = true;
                _lastStuckSample = pos;
                _stuckTimer = 0f;
            }
        }

        private void FaceTarget(IFpcRole fpc, Vector3 targetPos)
        {
            Vector3 dirToTarget = targetPos - transform.position;
            dirToTarget.y = 0f;
            if (dirToTarget.sqrMagnitude < 0.01f)
            {
                return;
            }

            float yaw = Mathf.Atan2(dirToTarget.x, dirToTarget.z) * Mathf.Rad2Deg;
            if (yaw < 0f)
            {
                yaw += 360f;
            }

            fpc.FpcModule.MouseLook.CurrentHorizontal = yaw;
        }

        private void DetectStuck(Vector3 pos)
        {
            var movement = pos - _lastStuckSample;
            movement.y = 0f;
            if (movement.sqrMagnitude >= StuckMoveThreshold * StuckMoveThreshold)
            {
                _jumpedWithoutProgress = false;
                _lastStuckSample = pos;
                _stuckTimer = 0f;
                _stuckAttempts = 0;
                return;
            }

            _stuckTimer += Time.deltaTime;
            if (_stuckTimer < StuckCheckInterval)
            {
                return;
            }

            _stuckTimer = 0f;
            _lastStuckSample = pos;
            _stuckAttempts++;

            if (_stuckAttempts >= MaxStuckAttempts)
            {
                if (OwnerHub != null)
                {
                    _hubToFollow = OwnerHub;

                    if (_hub.roleManager.CurrentRole is IFpcRole fpcr)
                    {
                        fpcr.FpcModule.ServerOverridePosition(OwnerHub.transform.position);
                    }

                    ResetPath();
                    _lastStuckSample = OwnerHub.transform.position;

                    OnStuck?.Invoke();
                    return;
                }

                NetworkServer.Destroy(_hub.gameObject);
                return;
            }

            if (_stuckAttempts == 1) _navigator.ForceReplan();
            else _navigator.ReportBlockedCrossing();
        }

        private void ResetPath()
        {
            _navigator = null;
            _jumpedWithoutProgress = false;
            _stuckTimer = 0f;
            _stuckAttempts = 0;
        }
    }
}
