using InventorySystem.Items;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core;
using NS_site27_api.Modules.MessageModule;
using NS_site27_api.Modules.PlayerManagement;
using PlayerRoles;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using YamlDotNet.Serialization;
using Logger = LabApi.Features.Console.Logger;

namespace NS_site27_api.Modules.ItemCleaner
{
    public class ItemCleanerConfig : ModuleConfigBase
    {
        public string StartingClean { get; set; } = "<color=yellow><size=23.5>Site27扫地机将在{second}s后开始清理</size></color>";
        public string DoneClean { get; set; } = "<color=green><size=23.5>Site27扫地机清理完成 共{body}个尸体和{item}个物品</size></color>";
        public int startCountDownTime { get; set; } = 10;
        public int CleanTime { get; set; } = 300;
        [YamlMember(Description = "决定扫地机提示y轴 范围: 0-1000 值越高 位置越高")]
        public int yPos { get; set; } = 865;
        public float DoneCleanShowTime { get; set; } = 5;
        public ItemType[] WhiteList = (ItemType[])Enum.GetValues(typeof(ItemType));
    }

    public class ItemCleanerModule : ModuleBase<ItemCleanerConfig>
    {
        public override string ModuleName => "ItemCleaner";
        public static ItemCleanerModule Ins { get; private set; }
        public override void OnEnable()
        {

            ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
            PlayerEvents.Joined += OnVerified;
            ServerEvents.RoundEnded += OnRoundEnded;
            ServerEvents.RoundStarted += RoundStarted;
            Ins = this;
        }

        public override void OnDisable()
        {
            PlayerEvents.Joined -= OnVerified;
            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
            ServerEvents.RoundEnded -= OnRoundEnded;
            ServerEvents.RoundStarted -= RoundStarted;
        }
        private static CoroutineHandle _handle;
        private static bool _stop;
        private void OnVerified(PlayerJoinedEventArgs ev)
        {
        }
        public static void RoundStarted()
        {
            _stop = false;
            _handle = Timing.RunCoroutine(Cleaner());
        }
        public static void OnWaitingForPlayers()
        {

        }

        public static void OnRoundEnded(RoundEndedEventArgs ev)
        {
            _stop = true;
            if (_handle.IsRunning)
            {
                _ = Timing.KillCoroutines(_handle);
            }
        }
        public static string ShowingStr = "";
        public static bool countdownstart = false;
        private static IEnumerator<float> Cleaner()
        {
            ItemCleanerModule module = ItemCleanerModule.Ins;
            if (module == null)
            {
                yield break;
            }

            ItemCleanerConfig cfg = module.Config;
            float counter = -cfg.DoneCleanShowTime;

            while (!_stop)
            {
                yield return Timing.WaitForSeconds(0.4f);
                counter += 0.4f;
                if (counter <= cfg.CleanTime - cfg.startCountDownTime)
                {
                }
                else if (counter <= cfg.CleanTime)
                {
                    if (!countdownstart)
                    {
                        foreach (Player item in Player.ReadyList)
                        {
                            item.AddHint("clean_startcountdown", cfg.CleanTime - counter, x => new MsgUpdateResult() { Content = ShowingStr, Title = "Clean!", NoticeCircleColor = Color.red }, PriorityLevel.High);
                        }
                        countdownstart = true;
                    }
                    ShowingStr = cfg.StartingClean.Replace("{second}", (cfg.CleanTime - counter).ToString("F0"));
                }
                else
                {
                    countdownstart = false;
                    foreach (Player item in Player.ReadyList)
                    {
                        item.RemoveHint("clean_startcountdown");
                    }
                    ShowingStr = "";
                    counter = -cfg.DoneCleanShowTime;
                    _ = CleanItem();
                }
            }
        }
        public static bool showstart = false;
        public static async Awaitable CleanItem()
        {
            await Awaitable.MainThreadAsync();
            try
            {
                ItemCleanerModule module = ItemCleanerModule.Ins;
                ItemCleanerConfig cfg = module.Config;
                int cleanedItemCount = 0;
                int cleanedBodyCount = 0;
                foreach (Ragdoll item in Ragdoll.List.ToArray())
                {
                    bool clean = true;
                    foreach (var s049 in PlayerHUDManager.Scp.Where(x => x.Role == RoleTypeId.Scp049))
                    {
                        if (Vector3.Distance(s049.Position, item.Position) < 20)
                        {
                            clean = false;
                            break;
                        }
                    }
                    if (clean)
                    {
                        item.Destroy();
                        cleanedBodyCount++;
                    }
                    if (cleanedBodyCount % 10 == 9)
                    {
                        await Awaitable.NextFrameAsync();
                    }
                }
                foreach (Pickup item in Pickup.List.ToArray())
                {
                    bool clean = true;
                    foreach (Player player in Player.ReadyList.Where(x => x.IsAlive))
                    {
                        if (Vector3.Distance(player.Position, item.Position) < 20)
                        {
                            clean = false;
                            break;
                        }
                    }
                    if (cfg.WhiteList.Contains(item.Type))
                    {
                        clean = false;
                        continue;
                    }
                    if (clean)
                    {
                        item.Destroy();
                        cleanedItemCount++;
                    }
                    if (cleanedItemCount % 20 == 19)
                    {
                        await Awaitable.NextFrameAsync();
                    }
                }
                foreach (Player item in Player.ReadyList)
                {

                    item.AddHint("DoneCleanShow", cfg.DoneCleanShowTime, x => new MsgUpdateResult() { Content = ShowingStr, Title = "Cleaned", NoticeCircleColor = Color.green });
                }

                ShowingStr = cfg.DoneClean.Replace("{body}", cleanedBodyCount.ToString()).Replace("{item}", cleanedItemCount.ToString());
                await Awaitable.WaitForSecondsAsync(cfg.DoneCleanShowTime);
                foreach (Player item in Player.ReadyList)
                {
                    item.RemoveHint("DoneCleanShow");
                }
                ShowingStr = "";
            }
            catch (Exception e)
            {
                Logger.Error(e);
            }
        }
    }
}
