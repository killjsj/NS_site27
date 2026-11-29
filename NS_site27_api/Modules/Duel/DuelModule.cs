using CommandSystem;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core;
using NS_site27_api.Modules.FFSystem;
using NS_site27_api.Modules.MessageModule;
using PlayerRoles;
using RemoteAdmin;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Utils;
using Logger = LabApi.Features.Console.Logger;

namespace NS_site27_api.Modules.Duel
{
    public class DuelConfig : ModuleConfigBase
    {
        public int RequestTimeoutSeconds { get; set; } = 30;
        public string WinnerBadgeFormat { get; set; } = "{winner}的猫娘喵";
        public string BadgeColor { get; set; } = "yellow";
    }

    public struct BattleReq
    {
        public Player From; public string FromBackup;
        public Player To; public string ToBackup;
        public BattleType Type; public Stopwatch stopwatch;
    }

    public struct CurrentBattle { public Player From; public Player To; public BattleType Type; }

    public enum BattleType { JailBird, Gun }

    public static class DuelManager
    {
        public static CurrentBattle ActiveBattle;
        public static bool IsBattling, TempFlag;
        public static List<BattleReq> BattleReqs = new();
        public static List<BattleReq> WaitingBattleReqs = new();
        public static Dictionary<string, string> PlayerBadges = new();
        public static List<CoroutineHandle> BadgeCoroutines = new();
        public static List<CoroutineHandle> BattleCoroutines = new();

        private const string REQUEST_KEY = "FlightRequest";

        private static void Bc(Player p, string msg, ushort dur)
        {
            p.AddHint("DuelModule", dur, x => new MsgUpdateResult() { Content = msg, Title = "决斗", NoticeCircleColor = Color.green });
            p.SendConsoleMessage(msg);
        }

        public static IEnumerator<float> BattleLoop()
        {
            Log.Info("BattleLoop start");
            while (!Round.IsRoundEnded)
            {
                try
                {
                    for (int i = BattleReqs.Count - 1; i >= 0; i--)
                    {
                        BattleReq req = BattleReqs[i];
                        if (req.stopwatch != null && req.stopwatch.Elapsed.TotalSeconds >= 30)
                        { CancelRequest(req, "超时"); BattleReqs.RemoveAt(i); }
                    }
                    if (!TempFlag && WaitingBattleReqs.Count > 0)
                    {
                        BattleReq next = WaitingBattleReqs[0]; WaitingBattleReqs.RemoveAt(0);
                        TryStartBattle(next);
                    }
                }
                catch (Exception ex) { Logger.Error($"[Duel] {ex}"); }
                yield return Timing.WaitForSeconds(1f);
            }
            Cleanup();
        }

        public static void Cleanup()
        {
            foreach (CoroutineHandle h in BadgeCoroutines)
            {
                _ = Timing.KillCoroutines(h);
            }

            BadgeCoroutines.Clear();
            foreach (CoroutineHandle h in BattleCoroutines)
            {
                _ = Timing.KillCoroutines(h);
            }

            BattleCoroutines.Clear();
            BattleReqs.Clear(); WaitingBattleReqs.Clear();
            ActiveBattle = new CurrentBattle(); PlayerBadges.Clear();
            IsBattling = TempFlag = false;
        }

        private static void CancelRequest(BattleReq req, string reason)
        {
            Player from = req.From ?? (string.IsNullOrEmpty(req.FromBackup) ? null : Player.Get(req.FromBackup));
            Player to = req.To ?? (string.IsNullOrEmpty(req.ToBackup) ? null : Player.Get(req.ToBackup));
            from?.RemoveHint(REQUEST_KEY); to?.RemoveHint(REQUEST_KEY);
            Bc(from, $"<size=20>{reason}</size>", 3);
            Bc(to, $"<size=20>{reason}</size>", 3);
        }

        private static void TryStartBattle(BattleReq req)
        {
            Player from = req.From ?? (string.IsNullOrEmpty(req.FromBackup) ? null : Player.Get(req.FromBackup));
            Player to = req.To ?? (string.IsNullOrEmpty(req.ToBackup) ? null : Player.Get(req.ToBackup));
            if (from == null || to == null) { CancelRequest(req, "玩家已离开"); return; }
            if (from.IsAlive || to.IsAlive) { Bc(from, "<size=20>无法开始:双方中有人还活着</size>", 3); Bc(to, "<size=20>无法开始:双方中有人还活着</size>", 3); return; }

            TempFlag = true;
            ActiveBattle = new CurrentBattle { From = from, To = to, Type = req.Type };
            from.RemoveHint(REQUEST_KEY); to.RemoveHint(REQUEST_KEY);
            Bc(from, $"<size=25>与{to.ReferenceHub.nicknameSync.DisplayName}的决斗开始!类型:{req.Type}</size>", 5);
            Bc(to, $"<size=25>与{from.ReferenceHub.nicknameSync.DisplayName}的决斗开始!类型:{req.Type}</size>", 5);
            SetupBattle(from, to, req.Type);
        }

        private static void SetupBattle(Player from, Player to, BattleType type)
        {
            from.SetRole(RoleTypeId.Tutorial);
            to.SetRole(RoleTypeId.Tutorial);
            _ = Timing.CallDelayed(0.1f, () =>
            {
                IsBattling = true;
                int hp = type == BattleType.Gun ? 500 : 300;
                from.Health = hp; to.Health = hp;
                from.SetFriendlyFire(RoleTypeId.Tutorial, 1);
                to.SetFriendlyFire(RoleTypeId.Tutorial, 1);
                switch (type)
                {
                    case BattleType.JailBird: for (int i = 0; i < 3; i++) { _ = from.AddItem(ItemType.Jailbird); _ = to.AddItem(ItemType.Jailbird); } break;
                    case BattleType.Gun: _ = from.AddItem(ItemType.GunE11SR); _ = from.AddItem(ItemType.Ammo556x45); _ = from.AddItem(ItemType.Ammo556x45); _ = from.AddItem(ItemType.Ammo556x45); _ = to.AddItem(ItemType.GunE11SR); _ = to.AddItem(ItemType.Ammo556x45); _ = to.AddItem(ItemType.Ammo556x45); _ = to.AddItem(ItemType.Ammo556x45); break;
                }
                _ = from.AddItem(ItemType.Medkit); _ = to.AddItem(ItemType.Medkit);
            });
        }

        public static void EndBattle(Player winner, Player loser)
        {
            if (winner == null || loser == null) { ActiveBattle = new CurrentBattle(); IsBattling = TempFlag = false; return; }
            string badge = DuelBadgeGen(winner);
            Bc(winner, $"<size=27>赢了{loser.ReferenceHub.nicknameSync.DisplayName}!对方将获得称号{badge}</size>", 10);
            Bc(loser, $"<size=27>输了{winner.ReferenceHub.nicknameSync.DisplayName}!获得称号{badge}</size>", 10);
            LabApi.Features.Wrappers.Announcer.Message("pitch_0.2 " + winner.ReferenceHub.nicknameSync.DisplayName + " 击败了 " + loser.ReferenceHub.nicknameSync.DisplayName, "", true, 0f, 1f);
            PlayerBadges[loser.UserId] = DuelBadgeGen(winner, false);
            ActiveBattle = new CurrentBattle(); IsBattling = TempFlag = false;
            try { winner.ClearItems(); loser.ClearItems(); } catch { }
            try { winner.SetRole(RoleTypeId.Spectator); loser.SetRole(RoleTypeId.Spectator); } catch { }
            try { _ = winner.TryRemoveFriendlyFire(RoleTypeId.Tutorial); _ = loser.TryRemoveFriendlyFire(RoleTypeId.Tutorial); } catch { }
            BadgeCoroutines.Add(Timing.RunCoroutine(BadgeShowLoop(loser)));
        }

        public static string DuelBadgeGen(Player winner, bool html = true)
        {
            return winner == null ? "猫娘喵" : html ? $"<color=yellow>我是{winner.Nickname}的猫娘喵</color>" : $"我是{winner.Nickname}的猫娘喵";
        }

        public static IEnumerator<float> BadgeShowLoop(Player player)
        {
            if (player == null)
            {
                yield break;
            }

            if (PlayerBadges.TryGetValue(player.UserId, out string badgeText))
            {
                try { player.ReferenceHub.serverRoles.SetText(badgeText); player.ReferenceHub.serverRoles.Network_myText = badgeText; player.ReferenceHub.serverRoles.SetColor("yellow"); player.ReferenceHub.serverRoles.Network_myColor = "yellow"; } catch { }
            }
            while (player != null && player.IsReady && Round.IsRoundStarted)
            {
                if (PlayerBadges.TryGetValue(player.UserId, out badgeText))
                {
                    if (!(player.ReferenceHub?.serverRoles?.Network_myText ?? "").Contains(badgeText))
                    {
                        try { player.ReferenceHub.serverRoles.SetText(badgeText); player.ReferenceHub.serverRoles.Network_myText = badgeText; player.ReferenceHub.serverRoles.SetColor("yellow"); player.ReferenceHub.serverRoles.Network_myColor = "yellow"; } catch { }
                    }
                }
                else
                {
                    try { player.ReferenceHub.serverRoles.Group.BadgeText = null; player.ReferenceHub.serverRoles.Network_myText = null; } catch { }
                    yield break;
                }
                yield return Timing.WaitForSeconds(2f);
            }
        }

        public static void OnDied(PlayerDyingEventArgs ev)
        {
            Player player = Player.Get(ev.Player.ReferenceHub);
            Player attacker = ev.Attacker == null ? null : Player.Get(ev.Attacker.ReferenceHub);
            if (!IsBattling || player == null || attacker == null)
            {
                return;
            }

            if (player == ActiveBattle.From || player == ActiveBattle.To)
            {
                Player winner = attacker, loser = player;
                ev.IsAllowed = false;
                EndBattle(winner, loser);
            }
        }

        public static void OnLeft(PlayerLeftEventArgs ev)
        {
            Player player = Player.Get(ev.Player.ReferenceHub);
            if (!IsBattling || player == null)
            {
                return;
            }

            if (player == ActiveBattle.From || player == ActiveBattle.To)
            {
                Player loser = player, winner = loser == ActiveBattle.From ? ActiveBattle.To : ActiveBattle.From;
                string badge = DuelBadgeGen(winner);
                LabApi.Features.Wrappers.Announcer.Message("pitch_0.2 " + loser.ReferenceHub.nicknameSync.DisplayName + " 逃跑了", "", true, 0f, 1f);
                Bc(winner, $"<size=27>赢了{loser.ReferenceHub.nicknameSync.DisplayName}!对方将获得称号{badge}</size>", 10);
                PlayerBadges[loser.UserId] = DuelBadgeGen(winner, false);
                ActiveBattle = new CurrentBattle(); IsBattling = TempFlag = false;
                try { _ = winner.TryRemoveFriendlyFire(RoleTypeId.Tutorial); winner.SetRole(RoleTypeId.Spectator); } catch { }
            }
        }

        public static void OnChangingRole(PlayerChangingRoleEventArgs ev)
        {
            Player player = Player.Get(ev.Player.ReferenceHub);
            if (!IsBattling || player == null)
            {
                return;
            }

            if (player == ActiveBattle.From || player == ActiveBattle.To)
            {
                Player loser = player, winner = loser == ActiveBattle.From ? ActiveBattle.To : ActiveBattle.From;
                Bc(winner, $"<size=27>{loser.ReferenceHub.nicknameSync.DisplayName}切换角色,决斗取消</size>", 5);
                Bc(loser, "<size=27>你切换了角色,决斗取消</size>", 5);
                ActiveBattle = new CurrentBattle(); IsBattling = TempFlag = false;
                try { _ = winner.TryRemoveFriendlyFire(RoleTypeId.Tutorial); _ = loser.TryRemoveFriendlyFire(RoleTypeId.Tutorial); } catch { }
                try { winner.SetRole(RoleTypeId.Spectator); loser.SetRole(RoleTypeId.Spectator); } catch { }
            }
        }

        public static void OnVerify(PlayerJoinedEventArgs ev)
        {
            Player player = Player.Get(ev.Player.ReferenceHub);
            if (player != null && PlayerBadges.ContainsKey(player.UserId))
            {
                BadgeCoroutines.Add(Timing.RunCoroutine(BadgeShowLoop(player)));
            }
        }
        public static void OnRoundRestarted()
        {
            Cleanup();
        }
        public static void WaitingForPlayers()
        {
            DuelManager.BattleCoroutines.Add(CorePlugin.RunCoroutine(DuelManager.BattleLoop()));
        }
    }

    public class DuelModule : ModuleBase<DuelConfig>
    {
        public override string ModuleName => "Duel";
        public override void OnEnable()
        {

            PlayerEvents.Dying += DuelManager.OnDied;
            PlayerEvents.Left += DuelManager.OnLeft;
            PlayerEvents.ChangingRole += DuelManager.OnChangingRole;
            PlayerEvents.Joined += DuelManager.OnVerify;
            ServerEvents.WaitingForPlayers += DuelManager.WaitingForPlayers;
            ServerEvents.RoundRestarted += DuelManager.OnRoundRestarted;
        }

        public override void OnDisable()
        {
            PlayerEvents.Dying -= DuelManager.OnDied;
            PlayerEvents.Left -= DuelManager.OnLeft;
            PlayerEvents.ChangingRole -= DuelManager.OnChangingRole;
            PlayerEvents.Joined -= DuelManager.OnVerify;
            ServerEvents.WaitingForPlayers -= DuelManager.WaitingForPlayers;
            ServerEvents.RoundRestarted -= DuelManager.OnRoundRestarted;
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public class StartBattleCommand : ICommand
    {
        public string Command => "startBattle";
        public string[] Aliases => new[] { "startB" };
        public string Description => "发起决斗";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            var player = Player.Get(sender);
            if (player == null || player.IsAlive) { response = "不能发起决斗"; return false; }
            if (!Round.IsRoundStarted) { response = "未开始"; return false; }
            if (DuelManager.PlayerBadges.ContainsKey(player.UserId)) { response = "你已经是猫娘了喵"; return false; }
            if (arguments.Count < 1) { response = "用法: startBattle <目标> [0|1]"; return false; }

            List<ReferenceHub> list = RAUtils.ProcessPlayerIdOrNamesList(arguments, 0, out string[] na);
            if (list == null || list.Count == 0) { response = "目标无效"; return false; }
            var target = Player.Get(list[0]);
            if (target == null || target.IsAlive || target == player || DuelManager.PlayerBadges.ContainsKey(target.UserId)) { response = "目标无效/活着/自己"; return false; }

            BattleType bt = BattleType.JailBird;
            if (arguments.Count > 1 && (arguments.At(1) == "1" || arguments.At(1).ToLower() == "gun"))
            {
                bt = BattleType.Gun;
            }

            DuelManager.BattleReqs.Add(new BattleReq { From = player, FromBackup = player.UserId, To = target, ToBackup = target.UserId, Type = bt, stopwatch = Stopwatch.StartNew() });
            target.AddHint("FlightRequest", 10f, x => new MsgUpdateResult() { Content = $"<size=27>{player.Nickname}发起决斗!类型:{bt}\n.acceptBattle .refuseBattle</size>", Title = "决斗", NoticeCircleColor = Color.green });
            response = $"已发送,类型:{bt}"; return true;
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public class AcceptBattleCommand : ICommand
    {
        public string Command => "acceptBattle"; public string[] Aliases => new[] { "AB" }; public string Description => "同意决斗";
        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            var player = Player.Get(sender);
            if (player == null || !Round.IsRoundStarted) { response = "failed"; return false; }

            BattleReq found = default; bool ok = false;
            for (int i = 0; i < DuelManager.BattleReqs.Count; i++)
            {
                if (DuelManager.BattleReqs[i].To == player || DuelManager.BattleReqs[i].ToBackup == player.UserId) { found = DuelManager.BattleReqs[i]; ok = true; break; }
            }

            if (!ok) { response = "无人找你决斗"; return false; }
            if (player.IsAlive) { response = "你还活着"; _ = DuelManager.BattleReqs.Remove(found); return false; }
            _ = DuelManager.BattleReqs.Remove(found); DuelManager.WaitingBattleReqs.Add(found);
            response = "成功"; return true;
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public class RefuseBattleCommand : ICommand
    {
        public string Command => "refuseBattle"; public string[] Aliases => new[] { "RB" }; public string Description => "拒绝决斗";
        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            var player = Player.Get(sender);
            if (player == null) { response = "failed"; return false; }
            for (int i = DuelManager.BattleReqs.Count - 1; i >= 0; i--)
            {
                if (DuelManager.BattleReqs[i].To == player || DuelManager.BattleReqs[i].ToBackup == player.UserId)
                {
                    Player from = DuelManager.BattleReqs[i].From;
                    from?.RemoveHint("FlightRequest");
                    from?.AddHint("FlightRequest", 3f, x => new MsgUpdateResult() { Content = $"<size=27>{player.ReferenceHub.nicknameSync.DisplayName}拒绝了你的决斗</size>", Title = "决斗", NoticeCircleColor = Color.green });
                }
            }
            _ = DuelManager.BattleReqs.RemoveAll(x => x.To == player || x.ToBackup == player.UserId);
            response = "成功"; return true;
        }
    }

    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public class ForceBattleCommand : ICommand
    {
        public string Command => "ForceBattle"; public string[] Aliases => new[] { "fB" }; public string Description => "强制度斗(RA)";
        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            var player = Player.Get(sender);
            if (player == null || new PlayerCommandSender(player.ReferenceHub).KickPower < 4) { response = "权限不足"; return false; }

            List<ReferenceHub> list = RAUtils.ProcessPlayerIdOrNamesList(arguments, 0, out _);
            if (list == null || list.Count == 0) { response = "目标无效"; return false; }
            var target = Player.Get(list[0]);
            if (target == null || target.IsAlive || target == player) { response = "目标无效"; return false; }

            BattleType bt = BattleType.JailBird;
            if (arguments.Count > 1 && arguments.At(1) == "1")
            {
                bt = BattleType.Gun;
            }

            DuelManager.WaitingBattleReqs.Add(new BattleReq { From = player, To = target, ToBackup = target.UserId, Type = bt, stopwatch = Stopwatch.StartNew() });
            response = "成功"; return true;
        }
    }
}
