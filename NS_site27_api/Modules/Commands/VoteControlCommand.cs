using CommandSystem;
using LabApi.Features.Wrappers;
using NS_site27_api.Modules.Voting;
using RemoteAdmin;
using System;
using System.Linq;

namespace NS_site27_api.Modules.Commands
{
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public class StartVoteCommand : ICommand
    {
        public string Command => "start_vote";
        public string[] Aliases => new[] { "startv" };
        public string Description => "Start a server vote";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            Player runner = Player.Get(sender);
            if (runner == null || new PlayerCommandSender(runner.ReferenceHub).KickPower < 3)
            {
                response = "No permission.";
                return false;
            }

            if (arguments.Count < 1)
            {
                response = "用法：start_vote <投票问题...> [秒数]；秒数可省略，默认使用 Voting 配置。";
                return false;
            }
            if (VotingModule.IsVoting)
            {
                response = "已有投票正在进行，请等待结束或使用 cancel_vote 取消。";
                return false;
            }
            int questionEnd = arguments.Count;
            long voteTime = VotingModule.DefaultVoteTime;
            if (arguments.Count > 1 && long.TryParse(arguments.At(arguments.Count - 1), out long parsedTime))
            {
                voteTime = parsedTime;
                questionEnd--;
            }

            string voteName = string.Join(" ", arguments.Take(questionEnd)).Trim();
            if (string.IsNullOrWhiteSpace(voteName))
            {
                response = "投票问题不能为空。用法：start_vote <投票问题...> [秒数]";
                return false;
            }

            if (voteTime <= 0)
            {
                response = "投票时长必须大于 0 秒。";
                return false;
            }

            if (!VotingModule.StartVote(voteName, voteTime))
            {
                response = "投票未能启动，请确认没有其他投票正在进行。";
                return false;
            }

            response = $"已发起投票：{voteName}（{voteTime} 秒）。玩家可输入 .vote yes / .vote no，且可以改票。";
            return true;
        }
    }

    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public class CancelVoteCommand : ICommand
    {
        public string Command => "cancel_vote";
        public string[] Aliases => new[] { "stop_vote", "cancelvote" };
        public string Description => "取消当前投票";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            Player runner = Player.Get(sender);
            if (runner == null || new PlayerCommandSender(runner.ReferenceHub).KickPower < 3)
            {
                response = "No permission.";
                return false;
            }

            if (!VotingModule.CancelVote(true))
            {
                response = "当前没有进行中的投票。";
                return false;
            }

            response = "投票已取消，并已通知所有玩家。";
            return true;
        }
    }
}
