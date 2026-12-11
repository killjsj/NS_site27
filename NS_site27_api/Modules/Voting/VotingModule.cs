using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core;
using NS_site27_api.Modules.MessageModule;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace NS_site27_api.Modules.Voting
{
    public class VotingConfig : ModuleConfigBase
    {
        public int DefaultVoteTime { get; set; } = 30;
    }

    public class VotingModule : ModuleBase<VotingConfig>
    {
        public override string ModuleName => "Voting";
        public static List<List<Player>> VoteControl = new();
        public static bool IsVoting = false;
        private static CoroutineHandle _voteCoroutine;
        public static int DefaultVoteTime
        {
            get
            {
                int configured = CorePlugin.GetModule<VotingModule>()?.Config.DefaultVoteTime ?? 30;
                return configured > 0 ? configured : 30;
            }
        }

        public override void OnEnable()
        {
            PlayerEvents.Left += OnPlayerLeft;
            PlayerEvents.Joined += OnPlayerJoined;
            ServerEvents.RoundRestarted += OnRoundRestarted;
        }

        public override void OnDisable()
        {
            PlayerEvents.Left -= OnPlayerLeft;
            PlayerEvents.Joined -= OnPlayerJoined;
            ServerEvents.RoundRestarted -= OnRoundRestarted;
            CancelVote();
        }

        private static void OnPlayerJoined(PlayerJoinedEventArgs ev)
        {
            if (IsVoting && ev.Player != null)
            {
                ev.Player.AddHint("votestart", remainingTime, VoteHint, Priority: PriorityLevel.High);
            }
        }

        private static void OnPlayerLeft(PlayerLeftEventArgs ev)
        {
            if (VoteControl.Count >= 2)
            {
                VoteControl[0].Remove(ev.Player);
                VoteControl[1].Remove(ev.Player);
            }
        }

        private static void OnRoundRestarted()
        {
            CancelVote();
        }

        public static bool StartVote(string voteName, long voteTime)
        {
            if (IsVoting || string.IsNullOrWhiteSpace(voteName) || voteTime <= 0)
            {
                return false;
            }

            VoteControl = new List<List<Player>> { new(), new() };
            IsVoting = true;
            CurrentVoteName = voteName.Trim();
            remainingTime = voteTime;
            _voteCoroutine = CorePlugin.RunCoroutine(VoteCoroutine(CurrentVoteName, voteTime));
            return true;
        }

        public static bool CancelVote(bool announce = false)
        {
            bool hadActiveVote = IsVoting;
            if (_voteCoroutine.IsRunning)
            {
                Timing.KillCoroutines(_voteCoroutine);
            }

            if (IsVoting)
            {
                foreach (Player player in Player.ReadyList)
                {
                    player.RemoveHint("votestart");
                    if (announce)
                    {
                        player.AddHint("voteend", 5f, _ => new MsgUpdateResult() { Title = "vote", Content = "本次投票已由管理员取消。" }, Priority: PriorityLevel.High);
                    }
                }
            }

            IsVoting = false;
            remainingTime = 0;
            VoteControl = new List<List<Player>>();
            _voteCoroutine = default;
            return hadActiveVote;
        }

        public static bool CastVote(Player player, bool voteYes, out string response)
        {
            if (player == null)
            {
                response = "无法识别玩家。";
                return false;
            }

            if (!IsVoting || VoteControl.Count < 2)
            {
                response = "当前没有进行中的投票。";
                return false;
            }

            List<Player> selected = VoteControl[voteYes ? 0 : 1];
            List<Player> opposite = VoteControl[voteYes ? 1 : 0];
            bool hadOppositeVote = opposite.Remove(player);

            if (selected.Contains(player))
            {
                response = $"你已经投了{(voteYes ? "赞成" : "反对")}票。";
                return false;
            }

            selected.Add(player);
            response = hadOppositeVote
                ? $"已改为投{(voteYes ? "赞成" : "反对")}。"
                : $"投票成功：{(voteYes ? "赞成" : "反对")}。";
            return true;
        }

        public static bool Abstain(Player player, out string response)
        {
            if (player == null)
            {
                response = "无法识别玩家。";
                return false;
            }

            if (!IsVoting || VoteControl.Count < 2)
            {
                response = "当前没有进行中的投票。";
                return false;
            }

            bool removed = VoteControl[0].Remove(player) | VoteControl[1].Remove(player);
            response = removed ? "已撤回本次投票。" : "你尚未投票。";
            return removed;
        }

        public static string GetPlayerChoice(Player player)
        {
            if (!IsVoting || player == null || VoteControl.Count < 2)
            {
                return "未投票";
            }

            if (VoteControl[0].Contains(player))
            {
                return "赞成";
            }

            return VoteControl[1].Contains(player) ? "反对" : "未投票";
        }

        public static string GetVoteStatus(Player player)
        {
            if (!IsVoting || VoteControl.Count < 2)
            {
                return "当前没有进行中的投票。";
            }

            return $"投票：{CurrentVoteName}\n剩余 {remainingTime} 秒 | 赞成 {VoteControl[0].Count} : 反对 {VoteControl[1].Count}\n你的选择：{GetPlayerChoice(player)}\n用法：.vote yes / .vote no / .vote abstain";
        }

        public static MsgUpdateResult VoteHint(Player p)
        {
            int yes = VoteControl.Count > 0 ? VoteControl[0].Count : 0;
            int no = VoteControl.Count > 1 ? VoteControl[1].Count : 0;
            return new MsgUpdateResult()
            {
                Content = $"投票：{CurrentVoteName}\n剩余 {remainingTime} 秒 | 赞成 {yes} : 反对 {no}\n当前选择：{GetPlayerChoice(p)}\n输入 .vote yes / .vote no 投票，可改票；.vote abstain 撤回",
                Title = "vote"
            };
        }
        public static long remainingTime = 0;
        public static string CurrentVoteName = "";
        private static IEnumerator<float> VoteCoroutine(string voteName, long voteTime)
        {
            foreach (Player player in Player.ReadyList)
            {
                player.AddHint("votestart", voteTime, VoteHint, Priority: PriorityLevel.High);
            }
            while (remainingTime > 0 && IsVoting)
            {
                yield return Timing.WaitForSeconds(1);
                remainingTime--;
            }

            if (!IsVoting)
            {
                yield break;
            }

            int yes = VoteControl[0].Count;
            int no = VoteControl[1].Count;

            double percentage = yes / (double)Mathf.Max(1, yes + no) * 100;
            string outcome = yes == no ? "平票" : yes > no ? "赞成票领先" : "反对票领先";
            IsVoting = false;
            foreach (Player player in Player.ReadyList)
            {
                player.RemoveHint("votestart");
                player.AddHint("voteend", 7f, x => new MsgUpdateResult() { Title = "vote", Content = $"投票：{voteName}\n结果：{outcome}\n赞成率 {percentage:F2}% | 赞成 {yes} : 反对 {no}", }, Priority: PriorityLevel.High);
            }
            VoteControl = new List<List<Player>>();
            remainingTime = 0;
            _voteCoroutine = default;
        }
    }
}
