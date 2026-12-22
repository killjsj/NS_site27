using Player = LabApi.Features.Wrappers.Player;
using Round = LabApi.Features.Wrappers.Round;
using Log = LabApi.Features.Console.Logger;
using LabApi.Events.Arguments.PlayerEvents;
using CommandSystem;
using MEC;
using NS_site27_heavy.Core;
using NS_site27_api.Modules.MessageModule;
using PlayerRoles;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using LabApi.Events.Handlers;
using HarmonyLib;
using UnityEngine;
using Utils;
using ICommand = CommandSystem.ICommand;
using PlayerHandlers = LabApi.Events.Handlers.PlayerEvents;

namespace NS_site27_heavy.Modules.Duel
{
    public class DuelConfig : NS_site27_api.Core.ModuleConfigBase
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
            if (p == null || p.IsDestroyed) return;
            p.AddHint("DuelModule", dur, x => new MsgUpdateResult() { Content = msg, Title = "决斗", NoticeCircleColor = Color.green });
        }

        public static IEnumerator<float> BattleLoop()
        {
            while (Round.IsRoundStarted)
            {
                try
                {
                    for (int i = BattleReqs.Count - 1; i >= 0; i--)
                    {
                        var req = BattleReqs[i];
                        if (req.stopwatch != null && req.stopwatch.Elapsed.TotalSeconds >= 30)
                        { CancelRequest(req, "超时"); BattleReqs.RemoveAt(i); }
                    }
                    if (!TempFlag && WaitingBattleReqs.Count > 0)
                    {
                        var next = WaitingBattleReqs[0]; WaitingBattleReqs.RemoveAt(0);
                        TryStartBattle(next);
                    }
                }
                catch (Exception ex) { Log.Error($"[Duel] {ex}"); }
                yield return Timing.WaitForSeconds(1f);
            }
            Cleanup();
        }

        public static void Cleanup()
        {
            foreach (var h in BadgeCoroutines)
            {
                _ = Timing.KillCoroutines(h);
            }

            BadgeCoroutines.Clear();
            foreach (var h in BattleCoroutines)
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
            var from = req.From ?? (string.IsNullOrEmpty(req.FromBackup) ? null : Player.Get(req.FromBackup));
            var to = req.To ?? (string.IsNullOrEmpty(req.ToBackup) ? null : Player.Get(req.ToBackup));
            from?.RemoveHint(REQUEST_KEY);
            to?.RemoveHint(REQUEST_KEY);
            Bc(from, $"<size=20>{reason}</size>", 3);
            Bc(to, $"<size=20>{reason}</size>", 3);
        }

        private static void TryStartBattle(BattleReq req)
        {
            var from = req.From ?? (string.IsNullOrEmpty(req.FromBackup) ? null : Player.Get(req.FromBackup));
            var to = req.To ?? (string.IsNullOrEmpty(req.ToBackup) ? null : Player.Get(req.ToBackup));
            if (from == null || to == null) { CancelRequest(req, "玩家已离开"); return; }
            if (from.IsAlive || to.IsAlive) { Bc(from, "<size=20>无法开始:双方中有人还活着</size>", 3); Bc(to, "<size=20>无法开始:双方中有人还活着</size>", 3); return; }

            TempFlag = true;
            ActiveBattle = new CurrentBattle { From = from, To = to, Type = req.Type };
            from?.RemoveHint(REQUEST_KEY);
            to?.RemoveHint(REQUEST_KEY);
            Bc(from, $"<size=25>与{to.DisplayName}的决斗开始!类型:{req.Type}</size>", 5);
            Bc(to, $"<size=25>与{from.DisplayName}的决斗开始!类型:{req.Type}</size>", 5);
            SetupBattle(from, to, req.Type);
        }

        private static void SetupBattle(Player from, Player to, BattleType type)
        {
            from.SetRole(RoleTypeId.Tutorial);
            to.SetRole(RoleTypeId.Tutorial);
            _ = Timing.CallDelayed(0.1f, () =>
            {
                if (ActiveBattle.From != from || ActiveBattle.To != to || from.IsDestroyed || to.IsDestroyed) return;
                IsBattling = true;
                int hp = type == BattleType.Gun ? 500 : 300;
                from.MaxHealth = to.MaxHealth = hp;
                from.Health = hp; to.Health = hp;
                switch (type)
                {
                    case BattleType.JailBird: for (int i = 0; i < 3; i++) { _ = from.AddItem(ItemType.Jailbird); _ = to.AddItem(ItemType.Jailbird); } break;
                    case BattleType.Gun:
                        from.AddItem(ItemType.GunE11SR);
                        to.AddItem(ItemType.GunE11SR);
                        from.AddAmmo(ItemType.Ammo556x45, 90);
                        to.AddAmmo(ItemType.Ammo556x45, 90);
                        break;
                }
                _ = from.AddItem(ItemType.Medkit); _ = to.AddItem(ItemType.Medkit);
            });
        }

        public static void EndBattle(Player winner, Player loser)
        {
            if (winner == null || loser == null) { ActiveBattle = new CurrentBattle(); IsBattling = TempFlag = false; return; }
            var badge = DuelBadgeGen(winner);
            Bc(winner, $"<size=27>赢了{loser.DisplayName}!对方将获得称号{badge}</size>", 10);
            Bc(loser, $"<size=27>输了{winner.DisplayName}!获得称号{badge}</size>", 10);
            LabApi.Features.Wrappers.Announcer.Message("pitch_0.2 " + winner.DisplayName + " 击败了 " + loser.DisplayName, "");
            PlayerBadges[loser.UserId] = DuelBadgeGen(winner, false);
            ActiveBattle = new CurrentBattle(); IsBattling = TempFlag = false;
            try { winner.ClearItems(); loser.ClearItems(); } catch { }
            try { winner.SetRole(RoleTypeId.Spectator); loser.SetRole(RoleTypeId.Spectator); } catch { }
            BadgeCoroutines.Add(HeavyCorePlugin.RunCoroutine(BadgeShowLoop(loser)));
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
            NS_site27_api.Modules.PlayerManagement.PlayerStateManager.IgnoredUpdatePlayers.Add(player.UserId);

            if (PlayerBadges.TryGetValue(player.UserId, out string badgeText))
            {
                try { player.ReferenceHub.serverRoles.SetText(badgeText); player.ReferenceHub.serverRoles.Network_myText = badgeText; player.ReferenceHub.serverRoles.SetColor("yellow"); player.ReferenceHub.serverRoles.Network_myColor = "yellow"; } catch { }
            }
            while (player != null && player.IsOnline && Round.IsRoundStarted)
            {
                if (PlayerBadges.TryGetValue(player.UserId, out badgeText))
                {
                    if (!(player.ReferenceHub?.serverRoles?.Network_myText ?? "").Contains(badgeText))
                    {
                        try { player.ReferenceHub.serverRoles.SetText(badgeText); player.ReferenceHub.serverRoles.Network_myText = badgeText; } catch { }
                    }
                }
                else
                {
                    try { player.ReferenceHub.serverRoles.Network_myText = null; } catch { }
                    yield break;
                }
                yield return Timing.WaitForSeconds(2f);
            }
            NS_site27_api.Modules.PlayerManagement.PlayerStateManager.IgnoredUpdatePlayers.Remove(player.UserId);
        }

        public static void OnDied(PlayerDyingEventArgs ev)
        {
            if (!IsBattling || ev.Player == null || ev.Attacker == null)
            {
                return;
            }

            if (ev.Player == ActiveBattle.From || ev.Player == ActiveBattle.To)
            {
                Player winner = ev.Attacker, loser = ev.Player;
                ev.IsAllowed = false;
                EndBattle(winner, loser);
            }
        }

        public static void OnLeft(PlayerLeftEventArgs ev)
        {
            if (!IsBattling || ev.Player == null)
            {
                return;
            }

            if (ev.Player == ActiveBattle.From || ev.Player == ActiveBattle.To)
            {
                Player loser = ev.Player, winner = loser == ActiveBattle.From ? ActiveBattle.To : ActiveBattle.From;
                var badge = DuelBadgeGen(winner);
                LabApi.Features.Wrappers.Announcer.Message("pitch_0.2 " + loser.DisplayName + " 逃跑了", "");
                Bc(winner, $"<size=27>赢了{loser.DisplayName}!对方将获得称号{badge}</size>", 10);
                PlayerBadges[loser.UserId] = DuelBadgeGen(winner, false);
                ActiveBattle = new CurrentBattle(); IsBattling = TempFlag = false;
                try { winner.SetRole(RoleTypeId.Spectator); } catch { }
            }
        }

        public static void OnChangingRole(PlayerChangingRoleEventArgs ev)
        {
            if (!IsBattling || ev.Player == null)
            {
                return;
            }

            if (ev.Player == ActiveBattle.From || ev.Player == ActiveBattle.To)
            {
                Player loser = ev.Player, winner = loser == ActiveBattle.From ? ActiveBattle.To : ActiveBattle.From;
                Bc(winner, $"<size=27>{loser.DisplayName}切换角色,决斗取消</size>", 5);
                Bc(loser, "<size=27>你切换了角色,决斗取消</size>", 5);
                ActiveBattle = new CurrentBattle(); IsBattling = TempFlag = false;
                try { winner.SetRole(RoleTypeId.Spectator); loser.SetRole(RoleTypeId.Spectator); } catch { }
            }
        }

        public static void OnVerify(PlayerJoinedEventArgs ev)
        {
            if (ev.Player != null && PlayerBadges.ContainsKey(ev.Player.UserId))
            {
                BadgeCoroutines.Add(Timing.RunCoroutine(BadgeShowLoop(ev.Player)));
            }
        }
    }

    [HarmonyPatch(typeof(HitboxIdentity), nameof(HitboxIdentity.IsDamageable), typeof(ReferenceHub), typeof(ReferenceHub))]
    internal static class DuelDamage
    {
        private static void Postfix(ReferenceHub __0, ReferenceHub __1, ref bool __result)
        {
            if (__result || !DuelManager.IsBattling || __0 == null || __1 == null) return;
            var battle = DuelManager.ActiveBattle;
            __result = (__0 == battle.From?.ReferenceHub && __1 == battle.To?.ReferenceHub) ||
                       (__1 == battle.From?.ReferenceHub && __0 == battle.To?.ReferenceHub);
        }
    }

    public class DuelModule : HeavyModule<DuelConfig>
    {
        public override string ModuleName => "Duel";
        public override void OnEnable()
        {

            PlayerHandlers.Dying += DuelManager.OnDied;
            PlayerHandlers.Left += DuelManager.OnLeft;
            PlayerHandlers.ChangingRole += DuelManager.OnChangingRole;
            PlayerHandlers.Joined += DuelManager.OnVerify;
            ServerEvents.RoundStarted += StartLoop;
            ServerEvents.RoundRestarted += DuelManager.Cleanup;
            if (Round.IsRoundInProgress) StartLoop();
        }

        private static void StartLoop()
        {
            if (!DuelManager.BattleCoroutines.Any(h => h.IsRunning))
                DuelManager.BattleCoroutines.Add(HeavyCorePlugin.RunCoroutine(DuelManager.BattleLoop()));
        }

        public override void OnDisable()
        {
            ServerEvents.RoundStarted -= StartLoop;
            ServerEvents.RoundRestarted -= DuelManager.Cleanup;
            PlayerHandlers.Dying -= DuelManager.OnDied;
            PlayerHandlers.Left -= DuelManager.OnLeft;
            PlayerHandlers.ChangingRole -= DuelManager.OnChangingRole;
            PlayerHandlers.Joined -= DuelManager.OnVerify;
            DuelManager.Cleanup();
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

            var list = RAUtils.ProcessPlayerIdOrNamesList(arguments, 0, out string[] na);
            if (list == null || list.Count == 0) { response = "目标无效"; return false; }
            var target = Player.Get(list[0]);
            if (target == null || target.IsAlive || target == player || DuelManager.PlayerBadges.ContainsKey(target.UserId)) { response = "目标无效/活着/自己"; return false; }

            var bt = BattleType.JailBird;
            if (arguments.Count > 1 && (arguments.At(1) == "1" || arguments.At(1).ToLower() == "gun"))
            {
                bt = BattleType.Gun;
            }

            DuelManager.BattleReqs.Add(new BattleReq { From = player, FromBackup = player.UserId, To = target, ToBackup = target.UserId, Type = bt, stopwatch = Stopwatch.StartNew() });
            target?.AddHint("FlightRequest", 10f, x => new MsgUpdateResult() { Content = $"<size=27>{player.Nickname}发起决斗!类型:{bt}\n.acceptBattle .refuseBattle</size>", Title = "决斗", NoticeCircleColor = Color.green });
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
                    var from = DuelManager.BattleReqs[i].From;
                    from?.RemoveHint("FlightRequest");
                    from?.AddHint("FlightRequest", 3f, x => new MsgUpdateResult() { Content = $"<size=27>{player.DisplayName}拒绝了你的决斗</size>", Title = "决斗", NoticeCircleColor = Color.green });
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
            if (player == null || new RemoteAdmin.PlayerCommandSender(player.ReferenceHub).KickPower < 4) { response = "权限不足"; return false; }

            var list = RAUtils.ProcessPlayerIdOrNamesList(arguments, 0, out _);
            if (list == null || list.Count == 0) { response = "目标无效"; return false; }
            var target = Player.Get(list[0]);
            if (target == null || target.IsAlive || target == player) { response = "目标无效"; return false; }

            var bt = BattleType.JailBird;
            if (arguments.Count > 1 && arguments.At(1) == "1")
            {
                bt = BattleType.Gun;
            }

            DuelManager.WaitingBattleReqs.Add(new BattleReq { From = player, To = target, ToBackup = target.UserId, Type = bt, stopwatch = Stopwatch.StartNew() });
            response = "成功"; return true;
        }
    }
}