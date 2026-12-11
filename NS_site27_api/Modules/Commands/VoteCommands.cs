using CommandSystem;
using LabApi.Features.Wrappers;
using NS_site27_api.Modules.Voting;
using System;

namespace NS_site27_api.Modules.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public class VoteYesCommand : ICommand
    {
        public string Command => "voteyes";
        public string[] Aliases => new[] { "vyes", "yes", ".vyes" };
        public string Description => "Vote yes";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            return VotingModule.CastVote(Player.Get(sender), true, out response);
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public class VoteNoCommand : ICommand
    {
        public string Command => "voteno";
        public string[] Aliases => new[] { "vno", "no", ".vno" };
        public string Description => "Vote no";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            return VotingModule.CastVote(Player.Get(sender), false, out response);
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public class VoteCommand : ICommand
    {
        public string Command => "vote";
        public string[] Aliases => new[] { "v" };
        public string Description => "投票：vote yes/no/abstain/status";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            Player player = Player.Get(sender);
            if (player == null)
            {
                response = "无法识别玩家。";
                return false;
            }

            if (arguments.Count == 0)
            {
                response = VotingModule.GetVoteStatus(player);
                return true;
            }

            if (arguments.Count != 1)
            {
                response = "用法：.vote <yes|no|abstain|status>";
                return false;
            }

            switch (arguments.At(0).ToLowerInvariant())
            {
                case "yes":
                case "y":
                case "赞成":
                    return VotingModule.CastVote(player, true, out response);
                case "no":
                case "n":
                case "反对":
                    return VotingModule.CastVote(player, false, out response);
                case "abstain":
                case "withdraw":
                case "撤回":
                    return VotingModule.Abstain(player, out response);
                case "status":
                case "状态":
                    response = VotingModule.GetVoteStatus(player);
                    return true;
                default:
                    response = "用法：.vote <yes|no|abstain|status>";
                    return false;
            }
        }
    }
}
