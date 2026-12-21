using AudioManagerAPI.Features.Enums;
using AudioManagerAPI.Speakers.State;
using CommandSystem;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Extensions;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core;
using NS_site27_api.Modules.MessageModule;
using NS_site27_api.Modules.SettingManagement;
using PlayerRoles;
using PlayerRoles.FirstPersonControl;
using PlayerRoles.PlayableScps.Scp079;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VoiceChat.Networking;
using YamlDotNet.Serialization;

namespace NS_site27_api.Modules.PlayerManagement
{
    public class ScpToPlayerChat : ModuleBase<ScpToPlayerChatConfig>
    {
        public static ScpToPlayerChat Instance { get; private set; }
        public override string ModuleName => "ScpToPlayerChat";
        private static CoroutineHandle _scp079IntercomCleanup;
        private static readonly Dictionary<ReferenceHub, float> Scp079LastVoiceTime = new();
        private static readonly Dictionary<Player, float> TalkToHumanCooldowns = new();

        public override void OnDisable()
        {
            LabApi.Events.Handlers.PlayerEvents.ChangingRole -= OnChangingRole;
            VoiceSetting = null;
            LabApi.Events.Handlers.PlayerEvents.SendingVoiceMessage -= VoiceChatting;
            if (_scp079IntercomCleanup.IsRunning)
            {
                Timing.KillCoroutines(_scp079IntercomCleanup);
            }
            Scp079LastVoiceTime.Clear();
            Scp079AllowIntercom.Clear();
            TalkToHumanCooldowns.Clear();
            Instance = null;
        }

        public override void OnEnable()
        {
            Instance = this;
            VoiceSetting = new KeybindSetting(Config.SettingId, "SCP对人类语音", UnityEngine.KeyCode.V, false, false, "按下此键可以让SCP的语音对人类可听", 255, null, (p, sb) =>
            {
                if (p != null && p.IsSCP && sb != null && sb.Id == Config.SettingId && sb is KeybindSetting keybind && keybind.IsPressed)
                {
                    _ = ToggleTalkToHuman(p, out _);
                }
            });
            _scp079IntercomCleanup = Timing.RunCoroutine(CleanupScp079Intercom());
            LabApi.Events.Handlers.PlayerEvents.ChangingRole += OnChangingRole;
            LabApi.Events.Handlers.PlayerEvents.SendingVoiceMessage += VoiceChatting;
        }
        public static void OnChangingRole(PlayerChangingRoleEventArgs ev)
        {
            if (!ev.IsAllowed || ev.Player == null || VoiceSetting == null)
            {
                return;
            }

            TalkToHumanCooldowns.Remove(ev.Player);
            if (ev.OldRole.RoleTypeId == RoleTypeId.Scp079 && ev.NewRole != RoleTypeId.Scp079)
            {
                Scp079AllowIntercom.Remove(ev.Player.ReferenceHub);
                Scp079LastVoiceTime.Remove(ev.Player.ReferenceHub);
            }

            SettingManager settingManager = SettingManager.Instance;
            if (settingManager == null)
            {
                Log.Warn("ScpToPlayerChat cannot register its keybind because SettingManager is not enabled.");
                return;
            }

            if (!ev.NewRole.IsScp() && ev.OldRole.Team == Team.SCPs)
            {
                settingManager.UnregisterForPlayer(ev.Player, VoiceSetting);
                _ = TalkTohumanScp.Remove(ev.Player);
                if (ScpToSpeaker.TryGetValue(ev.Player, out SpeakerToy speakerToy))
                {
                    AudioManagerAPI.Controllers.ControllerIdManager.ReleaseController(speakerToy.ControllerId);
                    ScpToSpeaker[ev.Player].Destroy();
                    ScpToSpeaker[ev.Player] = null;
                }
            }
            if (ev.NewRole.IsScp() && ev.OldRole.Team != Team.SCPs && ev.NewRole != RoleTypeId.Scp079)
            {
                _ = TalkTohumanScp.Remove(ev.Player);
                settingManager.RegisterForPlayer(ev.Player, VoiceSetting);
            }
        }
        public static HashSet<Player> TalkTohumanScp = new();
        public static HashSet<ReferenceHub> Scp079AllowIntercom = new();
        public static Dictionary<Player, LabApi.Features.Wrappers.SpeakerToy> ScpToSpeaker = new();
        public static SettingBase VoiceSetting { get; private set; }

        internal static bool ToggleTalkToHuman(Player player, out string response)
        {
            if (Instance == null)
            {
                response = "SCP 对人类语音功能未启用。";
                return false;
            }

            if (player == null || !player.IsSCP)
            {
                response = "只有 SCP 可以使用此命令。";
                return false;
            }

            if (player.Role == RoleTypeId.Scp079)
            {
                response = "SCP-079 使用独立的语音机制。";
                return false;
            }

            if (TalkToHumanCooldowns.TryGetValue(player, out float cooldownUntil) && cooldownUntil > Time.time)
            {
                response = $"冷却中，还需 {cooldownUntil - Time.time:F1} 秒";
                return false;
            }

            bool enabled = TalkTohumanScp.Add(player);
            TalkToHumanCooldowns[player] = Time.time + 0.5f;
            if (!enabled)
            {
                _ = TalkTohumanScp.Remove(player);
            }

            string hint = enabled
                ? "<color=green>已开启 SCP对人类语音</size></color>"
                : "<color=red>已关闭 SCP对人类语音</size></color>";
            player.RemoveHint("scphumantalk");
            player.AddHint("scphumantalk", 3, x => new MsgUpdateResult() { Content = hint, Title = "scpTalkToHuman" });
            response = enabled ? "已开启 SCP 对人类语音。" : "已关闭 SCP 对人类语音。";
            return true;
        }

        private static IEnumerator<float> CleanupScp079Intercom()
        {
            while (true)
            {
                float now = Time.time;
                foreach (KeyValuePair<ReferenceHub, float> entry in Scp079LastVoiceTime.ToArray())
                {
                    if (entry.Key == null || now - entry.Value >= 1f)
                    {
                        Scp079AllowIntercom.Remove(entry.Key);
                        Scp079LastVoiceTime.Remove(entry.Key);
                    }
                }

                yield return Timing.WaitForSeconds(0.05f);
            }
        }

        public static void VoiceChatting(PlayerSendingVoiceMessageEventArgs ev)
        {
            if (ev.Player.Role.IsScp() && TalkTohumanScp.Contains(ev.Player))
            {
                if (!ScpToSpeaker.TryGetValue(ev.Player, out SpeakerToy sp))
                {
                    SpeakerState AS = new()
                    {
                        Volume = 1,
                    };
                    if (AudioManagerAPI.Controllers.ControllerIdManager.TryAllocate(AudioPriority.High, null, AS, out _, out var id))
                    {
                        SpeakerToy newInstance = SpeakerToy.Create(ev.Player.GameObject.transform, false);
                        newInstance.ControllerId = id;
                        newInstance.Volume = 1f;
                        newInstance.IsSpatial = true;
                        newInstance.MinDistance = 0f;
                        newInstance.MaxDistance = 20f;
                        newInstance.Spawn();
                        ScpToSpeaker.Add(ev.Player, newInstance);
                        sp = newInstance;
                    }
                }
                if (sp != null)
                {
                    sp.Transform.position = ev.Player.Position;
                    sp.MaxDistance = 20f;
                    sp.MinDistance = 0f;

                    AudioMessage vm = new()
                    {
                        ControllerId = sp.ControllerId,
                        Data = ev.Message.Data,
                        DataLength = ev.Message.DataLength,
                    };

                    foreach (var hub in ReferenceHub.AllHubs.Where(x => x != null &&
                        Vector3.Distance(x.GetPosition(), ev.Player.Position) <= 20 && x != ev.Player.ReferenceHub && x.roleManager.CurrentRole.Team != Team.SCPs))
                    {
                        hub.connectionToClient.Send(vm, 0);
                    }
                }

            }
            else if (ev.Player.Role == RoleTypeId.Scp079)
            {
                if (ev.Message.Channel == VoiceChat.VoiceChatChannel.Proximity)
                {
                    if (ev.Player.ReferenceHub.roleManager.CurrentRole is Scp079Role s079)
                    {
                        if (s079.CurrentCameraSync.TryGetCurrentCamera(out var cc))
                        {
                            ReferenceHub hub = ev.Player.ReferenceHub;
                            if (cc.Room.Name == MapGeneration.RoomName.EzIntercom)
                            {
                                Scp079AllowIntercom.Add(hub);
                                Scp079LastVoiceTime[hub] = Time.time;
                            }
                            else
                            {
                                Scp079AllowIntercom.Remove(hub);
                                Scp079LastVoiceTime.Remove(hub);
                            }
                        }
                        
                    }
                }
            }
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public class ScpTalkToHumanCommand : ICommand
    {
        public string Command => "scptalk";

        public string[] Aliases => new[] { "scptohuman" };

        public string Description => "切换 SCP 语音是否可被人类听见";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            return ScpToPlayerChat.ToggleTalkToHuman(Player.Get(sender), out response);
        }
    }

    public class ScpToPlayerChatConfig : ModuleConfigBase
    {
        [YamlMember(Description = "语音设置ID")]
        public int SettingId { get; set; } = 12332;
    }
}
