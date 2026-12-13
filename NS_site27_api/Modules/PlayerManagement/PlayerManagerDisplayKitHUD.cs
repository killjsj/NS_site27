namespace NS_site27_api.Modules.PlayerManagement
{
    using CustomPlayerEffects;
    using DisplayKit;
    using DisplayKit.Elements;
    using DisplayKit.Enums;
    using DisplayKit.Interfaces;
    using Footprinting;
    using HarmonyLib;
    using InventorySystem.Items;
    using LabApi.Features.Wrappers;
    using MEC;
    using Mysqlx.Connection;
    using NS_site27_api.Core;
    using NS_site27_api.Core.UI.DisplayKit;
    using NS_site27_api.Extensions;
    using NS_site27_api.Modules.ExiledThings;
    using NS_site27_api.Modules.ScpImprovement;
    using NS_site27_api.Modules.SpawnProtection;
    using PlayerRoles;
    using PlayerRoles.PlayableScps.Scp049;
    using PlayerRoles.PlayableScps.Scp079;
    using PlayerRoles.PlayableScps.Scp096;
    using PlayerRoles.PlayableScps.Scp106;
    using PlayerRoles.PlayableScps.Scp173;
    using PlayerRoles.PlayableScps.Scp3114;
    using PlayerRoles.PlayableScps.Scp953;
    using PlayerRoles.PlayableScps.Scp953.Disguises;
    using PlayerRoles.Spectating;
    using Respawning;
    using Respawning.Waves;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using System.Text;
    using System.Threading.Tasks;
    using UnityEngine;
    using UnityEngine.UIElements;
    using static NS_site27_api.Modules.PlayerManagement.PlayerHUDManager;
    using static RoundSummary;
    using static System.Net.Mime.MediaTypeNames;
    using Logger = LabApi.Features.Console.Logger;
    public class PlayerManagerDisplayKitHUD : DisplayLayer
    {
        private static readonly Dictionary<DisplayCanvas, Dictionary<int, PlayerManagerUI>> TextNodeIds = new();

        public override string Id { get; set; } = "PlayerManager";

        public override TimeSpan updateTime => TimeSpan.FromSeconds(0.2f);

        public override void InitNodes(LabApi.Features.Wrappers.Player target, DisplayCanvas canvas)
        {
            Logger.Info($"Loading for {target}");
            DisplayElement VisualElement = canvas.AddElement();
            VisualElement.Base = new VisualElement();
            VisualElement.BaseElement.name = "VisualElement";
            VisualElement.Position.Position = Position.Absolute;
            VisualElement.Size.Width = Length.Percent(100f);
            VisualElement.Size.Height = Length.Percent(100f);
            VisualElement.Position.Top = 0f;
            VisualElement.Position.Left = 0f;
            VisualElement.Position.Right = 0f;

            // start define of died
            DisplayElement died = VisualElement.AddElement();
            died.Base = new VisualElement();
            died.BaseElement.name = "died";
            died.Position.Position = Position.Absolute;
            died.Position.Left = 0f;
            died.Position.Right = 0f;
            died.Position.Top = 0f;
            died.Position.Bottom = 0f;
            died.Flex.Direction = FlexDirection.Column;
            died.Transform.TransformOrigin = new TransformOrigin(Length.Percent(0f), Length.Percent(0f), 0f);
            died.Transform.Translate = new Translate(Length.Percent(0f), Length.Percent(0f));

            // start define of ntfDisplay
            DisplayElement ntfDisplay = died.AddElement();
            ntfDisplay.Base = new VisualElement();
            ntfDisplay.BaseElement.name = "ntfDisplay";
            ntfDisplay.Flex.Grow = 0f;
            ntfDisplay.Size.Height = Length.Percent(21f);
            ntfDisplay.Size.Width = Length.Percent(15f);
            ntfDisplay.Position.Position = Position.Absolute;
            ntfDisplay.Position.Top = Length.Percent(7f);
            ntfDisplay.Position.Left = Length.Percent(15.5f);
            ntfDisplay.Text.Color = new Color(0.2470588f, 0.772549f, 0.6705883f, 1f);
            ntfDisplay.Text.FontSize = 26f;

            // start define of ntfText
            DisplayText ntfText = ntfDisplay.AddText("");
            ntfText.Base = new Label();
            ntfText.BaseElement.name = "ntfText";

            // start define of chaosDisplay
            DisplayElement chaosDisplay = died.AddElement();
            chaosDisplay.Base = new VisualElement();
            chaosDisplay.BaseElement.name = "chaosDisplay";
            chaosDisplay.Flex.Grow = 0f;
            chaosDisplay.Size.Height = Length.Percent(21f);
            chaosDisplay.Size.Width = Length.Percent(15f);
            chaosDisplay.Position.Position = Position.Absolute;
            chaosDisplay.Position.Top = Length.Percent(7f);
            chaosDisplay.Position.Left = StyleKeyword.Auto;
            chaosDisplay.Position.Right = Length.Percent(15.5f);
            chaosDisplay.Text.Align = TextAnchor.UpperRight;
            chaosDisplay.Text.Color = new Color(0.1607843f, 1f, 0.8078431f, 1f);
            chaosDisplay.Text.FontSize = 26f;

            // start define of chaosText
            DisplayText chaosText = chaosDisplay.AddText("");
            chaosText.Base = new Label();
            chaosText.BaseElement.name = "chaosText";

            // start define of teamDisplay
            DisplayElement teamDisplay = died.AddElement();
            teamDisplay.Base = new VisualElement();
            teamDisplay.BaseElement.name = "teamDisplay";
            teamDisplay.Flex.Grow = 0f;
            teamDisplay.Size.Height = Length.Percent(18f);
            teamDisplay.Position.Position = Position.Absolute;
            teamDisplay.Position.Top = Length.Percent(62.3f);
            teamDisplay.Size.Width = Length.Percent(18f);
            teamDisplay.Position.Left = Length.Percent(41f);
            teamDisplay.Text.Align = TextAnchor.UpperCenter;
            teamDisplay.Text.FontSize = 21f;
            teamDisplay.Text.Color = new Color(0.4666667f, 0f, 1f, 1f);

            // start define of DiedTeamText
            DisplayText DiedTeamText = teamDisplay.AddText("");
            DiedTeamText.Base = new Label();
            DiedTeamText.BaseElement.name = "DiedTeamText";

            // start define of groupDisplay
            DisplayElement groupDisplay = died.AddElement();
            groupDisplay.Base = new VisualElement();
            groupDisplay.BaseElement.name = "groupDisplay";
            groupDisplay.Flex.Grow = 0f;
            groupDisplay.Size.Height = Length.Percent(9f);
            groupDisplay.Position.Position = Position.Absolute;
            groupDisplay.Size.Width = Length.Percent(18f);
            groupDisplay.Position.Top = Length.Percent(79.6f);
            groupDisplay.Position.Left = StyleKeyword.Auto;
            groupDisplay.Position.Right = Length.Percent(15.5f);
            groupDisplay.Text.Align = TextAnchor.UpperRight;
            groupDisplay.Text.FontSize = 22f;
            groupDisplay.Text.Color = new Color(0.003921569f, 0f, 1f, 1f);

            // start define of GroupText
            DisplayText GroupText = groupDisplay.AddText("");
            GroupText.Base = new Label();
            GroupText.BaseElement.name = "GroupText";

            // start define of ServerEventToPlayerDisplay
            DisplayElement ServerEventToPlayerDisplay = VisualElement.AddElement();
            ServerEventToPlayerDisplay.Base = new VisualElement();
            ServerEventToPlayerDisplay.BaseElement.name = "ServerEventToPlayerDisplay";
            ServerEventToPlayerDisplay.Size.Height = Length.Percent(9f);
            ServerEventToPlayerDisplay.Size.Width = Length.Percent(20f);
            ServerEventToPlayerDisplay.Position.Position = Position.Absolute;
            ServerEventToPlayerDisplay.Position.Top = Length.Percent(18.3f);
            ServerEventToPlayerDisplay.Position.Left = Length.Percent(40f);
            ServerEventToPlayerDisplay.Text.Align = TextAnchor.UpperCenter;
            ServerEventToPlayerDisplay.Text.FontSize = 26f;
            ServerEventToPlayerDisplay.Text.Color = new Color(0f, 1f, 0.9529412f, 1f);

            // start define of ServerEventToPlayerText
            DisplayText ServerEventToPlayerText = ServerEventToPlayerDisplay.AddText("");
            ServerEventToPlayerText.Base = new Label();
            ServerEventToPlayerText.BaseElement.name = "ServerEventToPlayerText";

            // start define of levelDisplay
            DisplayElement levelDisplay = VisualElement.AddElement();
            levelDisplay.Base = new VisualElement();
            levelDisplay.BaseElement.name = "levelDisplay";
            levelDisplay.Position.Position = Position.Absolute;
            levelDisplay.Position.Left = 0f;
            levelDisplay.Position.Right = 0f;
            levelDisplay.Position.Bottom = Length.Percent(0.7f);
            levelDisplay.Size.Height = Length.Percent(6f);
            levelDisplay.Position.Top = StyleKeyword.Auto;
            levelDisplay.Text.Align = TextAnchor.UpperCenter;
            levelDisplay.Text.FontSize = 23f;
            levelDisplay.Text.Color = new Color(0.3529412f, 0.945098f, 0.3529412f, 1f);

            // start define of LevelText
            DisplayText LevelText = levelDisplay.AddText("");
            LevelText.Base = new Label();
            LevelText.BaseElement.name = "LevelText";
            LevelText.Text.Font = FontType.RobotoRegular;

            // start define of alive
            DisplayElement alive = VisualElement.AddElement();
            alive.Base = new VisualElement();
            alive.BaseElement.name = "alive";
            alive.Position.Position = Position.Absolute;
            alive.Size.Width = Length.Percent(100f);
            alive.Size.Height = Length.Percent(100f);

            // start define of TeamShowDisplay
            DisplayElement TeamShowDisplay = alive.AddElement();
            TeamShowDisplay.Base = new VisualElement();
            TeamShowDisplay.BaseElement.name = "TeamShowDisplay";
            TeamShowDisplay.Position.Position = Position.Absolute;
            TeamShowDisplay.Size.Height = Length.Percent(29f);
            TeamShowDisplay.Size.Width = Length.Percent(22f);
            TeamShowDisplay.Position.Right = Length.Percent(19f);
            TeamShowDisplay.Position.Top = Length.Percent(60f);
            TeamShowDisplay.Text.FontSize = 26f;
            TeamShowDisplay.Text.Align = TextAnchor.UpperRight;
            TeamShowDisplay.Text.OutlineColor = Color.white;
            TeamShowDisplay.Text.Color = new Color(0.02745098f, 0.8039216f, 0.7764706f, 1f);

            // start define of TeamText
            DisplayText TeamText = TeamShowDisplay.AddText("");
            TeamText.Base = new Label();
            TeamText.BaseElement.name = "TeamText";
            TeamText.Text.Font = FontType.RobotoLight;
            TeamText.Text.FontSize = 19f;

            // start define of SpawnProtect
            DisplayElement SpawnProtect = alive.AddElement();
            SpawnProtect.Base = new VisualElement();
            SpawnProtect.BaseElement.name = "SpawnProtect";
            SpawnProtect.Size.Width = Length.Percent(16f);
            SpawnProtect.Size.Height = Length.Percent(8f);
            SpawnProtect.Position.Position = Position.Absolute;
            SpawnProtect.Position.Top = Length.Percent(2.5f);
            SpawnProtect.Position.Left = Length.Percent(42f);
            SpawnProtect.Text.Align = TextAnchor.UpperCenter;
            SpawnProtect.Text.FontSize = 27f;
            SpawnProtect.Text.Color = new Color(0.2745098f, 0.9098039f, 0.654902f, 1f);

            // start define of ProtectText
            DisplayText ProtectText = SpawnProtect.AddText("");
            ProtectText.Base = new Label();
            ProtectText.BaseElement.name = "ProtectText";

            // start define of Ammo
            DisplayElement Ammo = alive.AddElement();
            Ammo.Base = new VisualElement();
            Ammo.BaseElement.name = "Ammo";
            Ammo.Flex.Grow = 1f;
            Ammo.Position.Position = Position.Absolute;
            Ammo.Position.Left = Length.Percent(48.5f);
            Ammo.Position.Top = Length.Percent(51.5f);
            Ammo.Position.Right = Length.Percent(48.5f);
            Ammo.Position.Bottom = Length.Percent(46.8f);
            Ammo.Align.AlignItems = Align.Center;
            Ammo.Align.JustifyContent = Justify.Center;

            // start define of AmmoText
            DisplayText AmmoText = Ammo.AddText("");
            AmmoText.Base = new Label();
            AmmoText.BaseElement.name = "AmmoText";
            AmmoText.Position.Position = Position.Absolute;
            AmmoText.Text.Color = new Color(1f, 0.8588235f, 0f, 1f);
        }
        public enum PlayerManagerUI
        {
            VisualElement,
            died,
            ntfDisplay,
            ntfText,
            chaosDisplay,
            chaosText,
            teamDisplay,
            DiedTeamText,
            groupDisplay,
            GroupText,
            ServerEventToPlayerDisplay,
            ServerEventToPlayerText,
            levelDisplay,
            LevelText,
            alive,
            TeamShowDisplay,
            TeamText,
            SpawnProtect,
            ProtectText,
            Ammo,
            AmmoText
        }

        private static readonly Dictionary<string, PlayerManagerUI> UiNameCache =
            Enum.GetNames(typeof(PlayerManagerUI))
                .ToDictionary(n => n, n => (PlayerManagerUI)Enum.Parse(typeof(PlayerManagerUI), n), StringComparer.OrdinalIgnoreCase);

        public override async void Update(LabApi.Features.Wrappers.Player player, IDisplayElement canvas)
        {
            try
            {
                foreach (IDisplayElement item in canvas.Children)
                {
                    string name = item.BaseElement.name;
                    if (name != null && UiNameCache.TryGetValue(name, out PlayerManagerUI uiElement))
                    {
                        UpdateOneNode(player, item, uiElement);
                    }
                    //Log.Info($"pm item: {item.BaseElement} , { item.BaseElement.name}");
                }
            }
            catch (Exception e)
            {
                Logger.Error(e);
            }
        }
        public enum UILocate
        {
            Left,
            Right,
            Middle
        }
        private static readonly Dictionary<Player, Dictionary<PlayerManagerUI, string>> _contentCache = new();
        private static readonly Dictionary<Player, (Scp953RoleDisguise Rf, string Name)> DisguiseNameCache = new();
        public delegate void OnBuildWaitingSpawnUI(UILocate locate, ref StringBuilder AppendString);
        public static event OnBuildWaitingSpawnUI BuildSpawnUIEvent;
        private bool IsNeedRefresh(Player player, PlayerManagerUI ui, string res)
        {
            return !_contentCache.TryGetValue(player, out Dictionary<PlayerManagerUI, string> playerCache) || !playerCache.TryGetValue(ui, out string cached) || cached != res;
        }

        private void SetCached(Player player, PlayerManagerUI ui, string content)
        {
            if (!_contentCache.ContainsKey(player))
            {
                _contentCache[player] = new Dictionary<PlayerManagerUI, string>();
            }

            _contentCache[player][ui] = content;
        }
        public static void ClearCacheForPlayer(Player player)
        {
            _ = _contentCache.Remove(player);
            _ = DisguiseNameCache.Remove(player);
        }
        public override void DestroyNodes(LabApi.Features.Wrappers.Player target, DisplayCanvas canvas)
        {
            _ = TextNodeIds.Remove(canvas);
            _ = DisguiseNameCache.Remove(target);
            base.DestroyNodes(target, canvas);
        }
        public async void UpdateOneNode(Player player, IDisplayElement element, PlayerManagerUI re)
        {
            try
            {
                if (element is DisplayText t)
                {
                    string res = "";
                    switch (re)
                    {
                        case PlayerManagerUI.ntfText:
                            if (!player.IsAlive)
                            {
                                if (player == null || player.IsAlive || player.RoleBase is not SpectatorRole) { }
                                else
                                {
                                    StringBuilder result = new("");
                                    if (WaveManager.Waves.FirstOrDefault(x => x is NtfSpawnWave) is NtfSpawnWave big)
                                    {
                                        double left = Math.Max(0, big.Timer.TimeLeft);
                                        _ = result.AppendLine($"<align=left><size=25><color=#0000FFFF>🚁九尾狐: {TimeSpan.FromSeconds(left):mm\\:ss}</color></size></align>");
                                    }
                                    if (WaveManager.Waves.FirstOrDefault(x => x is NtfMiniWave) is NtfMiniWave small)
                                    {
                                        double left = Math.Max(0, small.Timer.TimeLeft);
                                        _ = result.AppendLine($"<align=left><size=25><color=#0000FFFF>🚁九尾增援:{TimeSpan.FromSeconds(left):mm\\:ss}</color></size></align>");
                                    }
                                    BuildSpawnUIEvent?.Invoke(UILocate.Left, ref result);

                                    res = result.ToString();
                                }
                            }
                            break;
                        case PlayerManagerUI.chaosText:
                            if (!player.IsAlive)
                            {
                                if (player == null || player.IsAlive || player.RoleBase is not SpectatorRole) { }
                                else
                                {
                                    StringBuilder result = new("");
                                    if (WaveManager.Waves.FirstOrDefault(x => x is ChaosSpawnWave) is ChaosSpawnWave big)
                                    {
                                        double left = Math.Max(0, big.Timer.TimeLeft);
                                        _ = result.AppendLine($"<align=right><size=25><color=#008000FF>🚗混沌: {TimeSpan.FromSeconds(left):mm\\:ss}</color></size></align>");
                                    }
                                    if (WaveManager.Waves.FirstOrDefault(x => x is ChaosMiniWave) is ChaosMiniWave small)
                                    {
                                        double left = Math.Max(0, small.Timer.TimeLeft);
                                        _ = result.AppendLine($"<align=right><size=25><color=#008000FF>🚗混沌增援:{TimeSpan.FromSeconds(left):mm\\:ss}</color></size></align>");
                                    }
                                    BuildSpawnUIEvent?.Invoke(UILocate.Right, ref result);
                                    res = result.ToString();
                                }
                            }
                            break;
                        case PlayerManagerUI.DiedTeamText:
                            if (!player.IsAlive)
                            {
                                string v = "";
                                v += $"<color=yellow>{(string.IsNullOrEmpty(PlayerHUDManager.CurrentTip) ? "" : $"Tip:{PlayerHUDManager.CurrentTip}\n")}";
                                v += $"<color=#00FFFF>博士数量:{PlayerHUDManager.doc}</color>\n";
                                v += $"<color=#808080>保安数量:{PlayerHUDManager.gruad}</color>\n";
                                v += $"<color=#0000FF>九尾数量:{PlayerHUDManager.ntf}</color>\n";
                                v += $"<color=yellow>D级人员数量:{PlayerHUDManager.dd}</color>\n";
                                v += $"<color=#009900>混沌数量:{PlayerHUDManager.chaos}</color>\n";
                                v += $"<color=red>scp数量:{PlayerHUDManager.Scp.Count}</color></indent>";
                                res = v;
                            }
                            break;
                        case PlayerManagerUI.GroupText:
                            if (!player.IsAlive)
                            {
                                string str = "<align=right>";
                                str += BuildFactionTimeTipText();
                                str += PlayerManagementModule.Get().Config.SpecUI;
                                str += "</size></align></line-height></color>";
                                res = str;
                            }
                            else
                            {
                                res = "";
                            }
                            break;
                        case PlayerManagerUI.ServerEventToPlayerText:
                            {
                                res = ServerEventToPlayerTextUpdater(player);
                            }
                            break;
                        case PlayerManagerUI.LevelText:
                            {
                                res = await PlayerHudLVShow(player);
                            }
                            break;
                        case PlayerManagerUI.TeamText:
                            {
                                res = GetTeamRoleString(player);
                            }
                            break;
                        case PlayerManagerUI.ProtectText:
                            res = ProtectTextUpdater(player);
                            break;
                        case PlayerManagerUI.AmmoText:
                            {
                                if (player == null)
                                {
                                    break;
                                }

                                if (player.CurrentItem == null)
                                {
                                    break;
                                }
                                res = AmmoTextUpdater(player);
                                break;
                            }
                        default:
                            Update(player, element);
                            break;
                    }

                    if (IsNeedRefresh(player, re, res))
                    {
                        t.Content = res;
                        SetCached(player, re, res);
                    }
                }
                else
                {
                    Update(player, element);
                }
            }
            catch (Exception e)
            {
                Logger.Error($"Failed to update!{e}");
            }
        }


        public static string ScpText = "<align=right><color=red>SCP{scp}:<color=green>♥ {hp} <color=purple>🔰 {sh} <color=yellow>位于 {pos}</color>";
        public static string Scp079Text = "<align=right><color=red>SCP079:<color=green>LV {lv} <color=yellow>Exp {exp}</color>";
        public static string ZombieText = "<align=right><color=red>SCP049-2:<color=green>{count}个</color>";
        private static async Task<string> PlayerHudLVShow(Player player)
        {
            if (player == null)
            {
                return "";
            }

            Player target = player;
            int specCount = 0;

            if (player.RoleBase is SpectatorRole specRole && Player.TryGet(specRole.SyncedSpectatedNetId, out Player spectatedPlayer))
            {
                target = spectatedPlayer;
            }

            if (PlayerStateManager.SpecList.ContainsKey(target))
            {
                specCount = PlayerStateManager.SpecList[target].Count;
            }

            PlayerManagementModule.RoundStatistics stats = await PlayerManagementModule.GetOrCreateStats(target);
            bool isSpec = player.RoleBase is SpectatorRole;
            string re = "<align=center><size=20>";
            string upLine = await BuildFirstLine(target, isSpec);
            string downLine = BuildSecondLine(target, stats, specCount, isSpec);
            re += upLine + "\n" + downLine;
            re += "</size></align>";


            return re;
        }
        private static async Task<string> BuildFirstLine(Player player, bool isSpec)
        {
            if (player == null)
            {
                return "";
            }

            string teamName = player.RoleBase.Team switch
            {
                Team.FoundationForces => "基金会",
                Team.ChaosInsurgency => "混沌",
                Team.Scientists => "科学家",
                Team.ClassD => "D级人员",
                Team.OtherAlive => "教程",
                Team.SCPs => "SCP",
                _ => "死人"
            };
            string teamColor = player.RoleBase.Team switch
            {
                Team.FoundationForces => "#0000FF",
                Team.ChaosInsurgency => "#00AA00",
                Team.Scientists => "#00FFFF",
                Team.ClassD => "#FFFF00",
                Team.SCPs => "#FF0000",
                _ => "#FFFFFF"
            };

            ConductManager.ConductTier conduct = await ConductManager.GetConduct(player);
            PhaseManager.GamePhase phase = await PhaseManager.GetPhase(player);

            return $"" +
                   $"<color=#FFFF00>{(isSpec ? "玩家:" : "欢迎回来:")} {player.Nickname}</color> " +
                   $"<color={ConductManager.ConductToColor(conduct)}>品行:{ConductManager.ConductToName(conduct)}</color> " +
                   $"<color={PhaseManager.PhaseToColor(phase)}>阶段:{await PhaseManager.GetPhaseProgressString(player, phase)}</color> " +
                   $"<color={teamColor}>阵营:{teamName}</color>" +
                   $"";
        }
        private static string BuildSecondLine(Player player, PlayerManagementModule.RoundStatistics stats, int specCount, bool isSpec)
        {
            if (player == null | stats == null)
            {
                return "";
            }

            TimeSpan dur = PlayerDataManager.GetAllTime(player);
            var sb = new StringBuilder();
            AppendStats(sb, player);
            return $"" +
                   $"<color=#FFD700>总得分:{stats.Points}</color> " +
                   $"<color=#00FF00>击杀:{stats.Kills}</color> " +
                   $"<color=#FF0000>死亡:{stats.Deaths}</color> " +
                   (player.RoleBase.Team.GetFaction() == Faction.FoundationEnemy | player.RoleBase.Team.GetFaction() == Faction.FoundationStaff ? $"<color=yellow>增援:{PlayerHUDManager.GetWaveCount(player)}</color> " : "") +
                   (isSpec ? "" : $"<color=#FF00FF>总时长:{dur.TotalDays:F0}天{dur.Hours:D2}时{dur.Minutes:D2}分</color> ") +
                   $"<color=#87CEEB>观众:{specCount}</color>" +
                   $"{sb.ToString()}";
        }
        private static string GetScpNumber(RoleTypeId role)
        {
            return role switch
            {
                RoleTypeId.Scp049 => "049",
                RoleTypeId.Scp079 => "079",
                RoleTypeId.Scp096 => "096",
                RoleTypeId.Scp106 => "106",
                RoleTypeId.Scp173 => "173",
                RoleTypeId.Scp3114 => "3114",
                RoleTypeId.Scp939 => "939",
                RoleTypeId.Scp953 => "953",
                _ => "???"
            };
        }
        private static readonly FieldInfo IdentityOverrideField =
    typeof(Scp953DisguiseController).GetField(
        "_identityOverride",
        BindingFlags.Instance | BindingFlags.NonPublic);
        public static Footprint? GetFootprint(Scp953DisguiseController controller, Scp953DisguiseBase value)
        {
            Footprint? footprint = (Footprint?)IdentityOverrideField?.GetValue(controller);
            if (footprint.HasValue)
            {
                return footprint;
            }

            if (value is not Scp953RoleDisguise disguise || value is Scp953RevealForm)
            {
                return null;
            }

            if (Scp953RoleDisguise.TryGetDisguiseMatch(disguise.TargetRole, out ReferenceHub hub))
            {
                return hub.IsAlive()
                    ? new Footprint(hub)
                    : hub.roleManager.PreviousRoleFootprint;
            }

            return new Footprint(controller.Owner);
        }
        private static string BuildFactionTimeTipText()
        {
            ScpRespawnConfig respawn = ScpRespawnModule.Instance?.Config;
            if (respawn == null || !respawn.Enable || string.IsNullOrEmpty(respawn.SpecHint))
            {
                return "";
            }

            return $"<color=#FFB86B>{respawn.SpecHint}</color>\n";
        }

        private static void AppendStats(StringBuilder v, Player item)
        {
            float regen = ScpRegenConditions.GetMultiplier(item);
            if (Mathf.Abs(regen - 1f) >= 0.05f)
            {
                _ = v.Append($" <color=#07CDC6>回血加速{regen:F1}倍</color>");
            }

            float speed = 1f;
            MovementBoost boost = item.GetEffect<MovementBoost>();
            if (boost != null && boost.IsEnabled && boost.Intensity > 0)
            {
                speed = (100f + boost.Intensity) / 100f;
            }
            if (Mathf.Abs(speed - 1f) >= 0.05f)
            {
                _ = v.Append($" <color=#F5B041>移速{speed:F1}倍</color>");
            }

            if (item.Role == RoleTypeId.Scp939)
            {
                float damage = Scp939Module.GetDamageMultiplier();
                if (Mathf.Abs(damage - 1f) >= 0.05f)
                {
                    _ = v.Append($" <color=#FF7A45>伤害{damage:F1}倍</color>");
                }
            }

            if (item.Role == RoleTypeId.Scp079)
            {
                var rg = Scp079Module.GetRegenMultiplier();
                if (rg >= 1.1f) {
                    _ = v.Append($" <color=#7DF9FF>回电{rg:F1}倍</color>"); 
                }
                int left = Scp079Module.GetResetChancesLeft(item);
                _ = v.Append($" <color=#FFB86B>重置剩下{left}次</color>");
            }
        }

        private static string GetTeamRoleString(Player player)
        {
            StringBuilder v = new("<b>");
            if (player != null && !player.IsSCP)
            {
                _ = v.Append("<size=19>");
                _ = v.Append("<align=right>");
                if (player.RoleBase.Team == Team.FoundationForces)
                {
                    _ = v.Append($"<color=#808080>保安数量:{PlayerHUDManager.gruad}</color>\n<color=#0000FF>九尾数量:{PlayerHUDManager.ntf}</color>");
                }
                else if (player.RoleBase.Team == Team.Scientists)
                {
                    _ = v.Append($"<color=#00FFFF>博士数量:{PlayerHUDManager.doc}</color>");
                }
                else if (player.RoleBase.Team == Team.ChaosInsurgency)
                {
                    _ = v.Append($"<color=#009900>混沌数量:{PlayerHUDManager.chaos}</color>");
                }
                else if (player.RoleBase.Team == Team.ClassD)
                {
                    _ = v.Append($"<color=yellow>D级人员数量:{PlayerHUDManager.dd}</color>");
                }
            }
            else if (player != null && player.IsSCP 
                //&& !RoundEnd.IsIgnored(player.ReferenceHub)
                )
            {
                _ = v.Append("<size=16><align=right>");
                int ZombieCount = 0;
                foreach (Player item in PlayerHUDManager.Scp)
                {
                    float hp = item.Health;
                    float sh = item.HumeShield;
                    var cn = item.Nickname;
                    if (item.Role == RoleTypeId.Scp0492)
                    {
                        ZombieCount += 1;
                        continue;
                    }

                    string displayName = cn.Length > 7 ? $"{cn.Substring(0,7)}..." : cn;
                    if (item == player)
                    {
                        displayName = "-> " + displayName;
                    }
                    float healthRatio = item.MaxHealth > 0f ? item.Health / item.MaxHealth : 1f;
                    string nameColor = healthRatio >= 0.66f ? "#07CDC6" : healthRatio >= 0.33f ? "#F5B041" : "#EA5F55";
                    _ = v.Append($"<color={nameColor}>{displayName}</color>: ");
                    if (item.RoleBase is Scp079Role scp079)
                    {

                        if (scp079.SubroutineModule.TryGetSubroutine(out Scp079AuxManager scp079AuxManager) && scp079.SubroutineModule.TryGetSubroutine(out Scp079TierManager scp079TierManager))
                        {

                            _ = v.Append($"<color=red>SCP079:<color=green>LV {scp079TierManager.AccessTierLevel} <color=yellow>🔋 {scp079AuxManager.CurrentAux:F0}/{scp079AuxManager.MaxAux}</color>");
                        }
                    }
                    else if (item.RoleBase is Scp096Role scp096)
                    {
                        string RageStatuts = "";
                        switch (scp096.StateController.RageState)
                        {
                            case PlayerRoles.PlayableScps.Scp096.Scp096RageState.Docile:
                                RageStatuts = "<color=#00FFFF>哭泣</color>";
                                break;
                            case PlayerRoles.PlayableScps.Scp096.Scp096RageState.Distressed:
                                RageStatuts = "<color=green>启动愤怒中</color>";
                                break;
                            case PlayerRoles.PlayableScps.Scp096.Scp096RageState.Enraged:
                                RageStatuts = "<color=yellow>正在愤怒</color>";
                                break;
                            case PlayerRoles.PlayableScps.Scp096.Scp096RageState.Calming:
                                RageStatuts = "<color=red>!!! 无法愤怒 !!!</color>";
                                break;
                        }
                        _ = v.Append($"<color=red>SCP096:<color=green>♥ {hp:F0} <color=purple>🔰 {sh:F0} {RageStatuts}");
                    }
                    else if (item.RoleBase is Scp3114Role scp3114)
                    {
                        var r = scp3114.CurIdentity.StolenRole;
                        if (r == RoleTypeId.None || scp3114.CurIdentity.Status != PlayerRoles.PlayableScps.Scp3114.Scp3114Identity.DisguiseStatus.Active)
                        {
                            r = RoleTypeId.Scp3114;
                        }

                        _ = v.Append($"<color=red>SCP3114:<color=green>♥ {hp:F0} <color=purple>🔰 {sh:F0} <color=yellow>目前角色:{r.RoleToString()}");
                    }
                    else if (item.RoleBase is Scp106Role scp106)
                    {
                        var SubroutineModule = scp106.SubroutineModule;
                        if (SubroutineModule.TryGetSubroutine(out Scp106VigorAbilityBase scp106VigorAbilityBase)) {
                            var vm = AccessTools.PropertyGetter(typeof(Scp106VigorAbilityBase), "VigorAmount").Invoke(scp106VigorAbilityBase, null) as float?;
                            _ = v.Append($"<color=red>SCP{GetScpNumber(item.Role)}:<color=green>♥ {hp:F0} <color=purple>🔰 {sh:F0} <color=yellow>目前体力:{(vm ?? 1) * 100:F0}%");
                        }

                    }
                    else if (item.RoleBase is Scp173Role scp173)
                    {
                        if (scp173.SubroutineModule.TryGetSubroutine(out Scp173ObserversTracker ob) && scp173.SubroutineModule.TryGetSubroutine(out Scp173BreakneckSpeedsAbility bs))
                        {
                            _ = v.Append($"<color=red>SCP{GetScpNumber(item.Role)}:<color=green>♥ {hp:F0} <color=purple>🔰 {sh:F0} <color=yellow>{(bs.IsActive ? "超速移动中" : "")}{(ob.IsObserved ? " <color=red>! 被观察 !" : "")}");
                        }
                    }
                    else if (item.RoleBase is Scp953Role scp953)
                    {

                        if (scp953.SubroutineModule.TryGetSubroutine(out Scp953EssenceController ec) && scp953.SubroutineModule.TryGetSubroutine(out Scp953DisguiseController dc))
                        {
                            _ = v.Append($"<color=red>SCP{GetScpNumber(item.Role)}:<color=green>♥ {hp:F0} <color=purple>🔰 {sh:F0} <color=yellow>精华:{(ec.Essence.NormalizedValue * 100):F0}% ");
                            if(scp953.CurDisguiseProcess.Target is Scp953RoleDisguise rf && rf.TargetRole != RoleTypeId.Scp953)
                            {
                                bool confirmed = rf.DisguiseMenuOverride != null || IdentityOverrideField?.GetValue(dc) != null;
                                if (confirmed)
                                {
                                    if (!DisguiseNameCache.TryGetValue(item, out (Scp953RoleDisguise Rf, string Name) cached) || !ReferenceEquals(cached.Rf, rf))
                                    {
                                        var f = GetFootprint(dc, rf);
                                        string name =
                                            rf.DisguiseMenuOverride?.nicknameSync.MyNick
                                            ?? f?.Hub?.nicknameSync.MyNick
                                            ?? item.Nickname;
                                        cached = (rf, name);
                                        DisguiseNameCache[item] = cached;
                                    }

                                    string nickname = cached.Name.Length > 7
                                        ? $"{cached.Name.Substring(0, 7)}..."
                                        : cached.Name;
                                    _ = v.Append($"<color=#00FFFF>伪装 {rf.TargetRole.RoleToString()}({nickname}) 中</color> ");
                                }
                                else
                                {
                                    _ = v.Append($"<color=#00FFFF>伪装 {rf.TargetRole.RoleToString()} 中</color> ");
                                    _ = DisguiseNameCache.Remove(item);
                                }
                            }
                            if (scp953.CurDisguiseProcess.InProgress)
                            {
                                _ = v.Append($"<color=red>! 变形中 !</color>");
                            }
                        }
                    }
                    else if (item.RoleBase is Scp049Role scp049)
                    {
                        var SubroutineModule = scp049.SubroutineModule;

                        if (SubroutineModule.TryGetSubroutine(out Scp049ResurrectAbility scp049ResurrectAbility) && SubroutineModule.TryGetSubroutine(out Scp049CallAbility scp049CallAbility))
                        {
                            _ = v.Append($"<color=red>SCP{GetScpNumber(item.Role)}:<color=green>♥ {hp:F0} <color=purple>🔰 {sh:F0} <color=yellow>{(scp049CallAbility.IsMarkerShown ? "散发护盾中" : "")}{(scp049ResurrectAbility.IsInProgress ? " <color=red>!! 复活他人中 !!" : "")}");
                        }

                    }
                    else
                    {
                        _ = v.Append($"<color=red>SCP{GetScpNumber(item.Role)}:<color=green>♥ {hp:F0} <color=purple>🔰 {sh:F0}");
                        if (item.Role == RoleTypeId.Scp939)
                        {
                            _ = v.Append($" <color=yellow>目前体力:{player.StaminaRemaining * 100:F0}%");
                        }
                    }
                    AppendStats(v, item);
                    _ = v.Append("\n");
                }
                if (ZombieCount > 0)
                {
                    _ = v.Append($"<color=red>SCP049-2:<color=green>{ZombieCount}个\n");
                }
            }
            _ = v.Append("</color></b></size></align>");
            return v.ToString();
        }
        private static string ProtectTextUpdater(Player player)
        {
            string res = "";
            var spawnProtectedEffect = player.GetEffect<SpawnProtected>();
            if (!(spawnProtectedEffect == null || spawnProtectedEffect.TimeLeft <= 0 || !spawnProtectedEffect.IsEnabled))
            {
                SpawnProtectionConfig Config = ModuleConfigManager.Get<SpawnProtectionConfig>("SpawnProtection");
                var remainingTime = spawnProtectedEffect.TimeLeft;
                string text = "";
                if (remainingTime > 0 && spawnProtectedEffect.IsEnabled)
                {
                    text = Config.InProtect.Replace("{remainingTime}", $"{remainingTime:F0}");
                }
                else
                {
                    if (SpawnProtectionModule.LoseProtectAt.TryGetValue(player, out (bool lost, float time) time) && time.lost)
                    {
                        if (Time.time - time.time >= 5f)
                        {
                            text = Config.OutProtect;
                        }
                    }
                }
                res = text;
            }

            return res;
        }

        private static string AmmoTextUpdater(Player player)
        {
            string res = "";
            Item i = player.CurrentItem;
            if (i.Type != ItemType.MicroHID && i is FirearmItem f)
            {
                f = player.CurrentItem as FirearmItem;
                if (f == null)
                    return res;
                float RemainPercent = (float)f.StoredAmmo / f.MaxAmmo;
                string str = "<size=15><b>";

                if (f.IsReloading)
                {
                    str += "<color=#00FFFF>换弹中</color>";
                }
                else if (i.Type != ItemType.ParticleDisruptor && RemainPercent < 0.22 && RemainPercent > 0)
                {
                    str += "<color=yellow>低弹药</color>";
                }
                else if (i.Type == ItemType.ParticleDisruptor && f.StoredAmmo <= 2)
                {
                    str += "<color=yellow>低弹药</color>";

                }
                else if (f.StoredAmmo <= 0)
                {
                    str += "<color=red>无弹药</color>";
                }
                str += "</b></size>";
                res = str;
            }
            if (i.Type == ItemType.MicroHID && i is MicroHIDItem hid)
            {
                float RemainPercent = hid.Energy;
                string str = "<size=15><b>";
                if (RemainPercent is < (float)0.20 and > 0)
                {
                    str += "<color=yellow>低电量</color>";
                }
                else if (RemainPercent <= 0)
                {
                    str += "<color=red>请充电</color>";
                }
                else if (hid.IsBroken)
                {
                    str += "<color=red>已损坏</color>";

                }
                str += "</b></size>";
                res = str;
            }

            return res;
        }
        private static string ServerEventToPlayerTextUpdater(Player player)
        {
            string r = "";
            {
                if (player != null && player.Room?.Name == MapGeneration.RoomName.Lcz914)
                {
                    r += Scp914Str.str;
                }
            }
            {
                bool hasContent = false;

                foreach (ElevatorInteractInfo item in PlayerHUDManager.ElevatorInteractions.ToArray().Where(x => Vector3.Distance(x.InteractAt, player.ReferenceHub.transform.position) <= 9f))
                {
                    if (Time.time - item.InteractTime <= 2f)
                    {
                        if (!hasContent) { r = "<size=22><color=#FFFF00>"; hasContent = true; }
                        r += $"{item.Interactor.Nickname}激活电梯\n";
                    }
                    else { _ = PlayerHUDManager.ElevatorInteractions.Remove(item); }
                }
                if (hasContent)
                {
                    r += "</color></size>";
                }
            }
            {
                bool hasContent = false;
                List<NukeInteractInfo> toRemove = new();
                foreach (NukeInteractInfo item in PlayerHUDManager.NukeInteractions)
                {
                    if (Time.time - item.InteractTime <= 2f)
                    {
                        if (!hasContent) { r = $"<size=22><color={(item.acted ? "red" : "green")}>"; hasContent = true; }
                        r += $"{item.Interactor.Nickname}{(item.acted ? " 已启动核弹" : "已关闭核弹")}\n";
                    }
                    else
                    {
                        toRemove.Add(item);
                    }
                }
                foreach (NukeInteractInfo item in toRemove)
                {
                    _ = PlayerHUDManager.NukeInteractions.Remove(item);
                }
                if (hasContent)
                {
                    r += "</color></size>";
                }
            }

            return r;
        }

    }
}
