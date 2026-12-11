using CommandSystem;
using DisplayKit;
using DisplayKit.Elements;
using DisplayKit.Interfaces;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core.UI.DisplayKit;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Utils;
using Utils.NonAllocLINQ;
using Logger = LabApi.Features.Console.Logger;

namespace NS_site27_api.Modules.MessageModule
{
    public class PlayerMessageLayer : DisplayLayer
    {
        public static PlayerMessageLayer Instance;

        public override string Id { get; set; } = "msgLayer";

        private const int MaxVisible = 6;

        private const int TotalSlots = 12;

        private const float SlideInDuration = 0.2f;
        private const float SlideOutDuration = 0.5f;
        private const float SlideDistance = 220f;
        private const int MaxQueued = 256;
        private const int FullSyncEveryTicks = 10;

        private sealed class MsgEntry
        {
            public string Id;
            public Func<Player, MsgUpdateResult> Updater;
            public float StartTime;
            public float Lifetime;
            public MsgUpdateResult Last;
            public MsgSlot Slot;
        }

        private sealed class MsgSlot
        {
            public DisplayElement Root;
            public DisplayElement Notice;
            public DisplayText Title;
            public DisplayText Text;
            public MsgEntry Entry;
            public bool Visible;
            public bool Locked;
            public bool InstantShow;
            public bool NeedsSync;
            public CoroutineHandle Anim;
        }

        private sealed class MsgBoard
        {
            public DisplayElement Container;
            public MsgSlot[] Slots;
            public readonly List<MsgEntry> Entries = new();
            public readonly PriorityQueue<MsgArgs, int> Queue = new();
            public readonly Dictionary<string, MsgArgs> Pending = new();
            public readonly HashSet<string> QueuedIds = new();
            public int Tick;
        }

        private static readonly Dictionary<Player, MsgBoard> Boards = new();

        public override void OnEnable()
        {
            PlayerEvents.Left += OnPlayerLeft;
            PlayerEvents.Joined += OnPlayerJoined;
            base.OnEnable();
            Instance = this;
        }

        public override void OnDisable()
        {
            base.OnDisable();
            PlayerEvents.Left -= OnPlayerLeft;
            PlayerEvents.Joined -= OnPlayerJoined;
            Boards.Clear();
            Instance = null;
        }

        private void OnPlayerLeft(PlayerLeftEventArgs ev)
        {
            try
            {
                Player player = ev.Player;
                _ = Boards.Remove(player);
                ev.Player.RemoveLayer(this);
            }
            catch (Exception e)
            {
                Logger.Error($"When left {e}");
            }
        }

        private void OnPlayerJoined(PlayerJoinedEventArgs ev)
        {
            try
            {
                ev.Player.AddLayer(this);
            }
            catch (Exception e)
            {
                Logger.Error($"When OnPlayerJoined {e}");
            }
        }

        public override void InitNodes(Player target, DisplayCanvas canvas)
        {
            if (target == null || canvas == null)
            {
                return;
            }

            DisplayElement visual = canvas.AddElement();
            visual.Base = new VisualElement();
            visual.BaseElement.name = "VisualElement";
            visual.Position.Position = Position.Absolute;
            visual.Position.Top = 0f;
            visual.Position.Left = 0f;
            visual.Position.Right = 0f;
            visual.Position.Bottom = 0f;
            visual.Size.Width = Length.Percent(100f);
            visual.Size.Height = Length.Percent(100f);

            DisplayElement container = visual.AddElement();
            container.Base = new VisualElement();
            container.BaseElement.name = "Container";
            container.Position.Position = Position.Absolute;
            container.Position.Right = Length.Percent(0f);
            container.Position.Bottom = Length.Percent(11f);
            container.Size.Width = Length.Percent(15f);
            container.Size.Height = Length.Percent(71f);
            container.Flex.Direction = FlexDirection.Column;
            container.Flex.Shrink = 0f;
            container.Align.JustifyContent = Justify.FlexEnd;
            container.Display.Overflow = Overflow.Hidden;

            if (!Boards.TryGetValue(target, out MsgBoard board))
            {
                board = new MsgBoard();
                Boards[target] = board;
            }

            board.Container = container;
            board.Slots = new MsgSlot[TotalSlots];
            for (int i = 0; i < TotalSlots; i++)
            {
                board.Slots[i] = CreateSlot(container, i);
            }
        }

        private static MsgSlot CreateSlot(DisplayElement container, int index)
        {
            DisplayElement root = container.AddElement();
            root.Base = new VisualElement();
            root.BaseElement.name = "MsgOutSide_" + index;
            root.Position.Position = Position.Relative;
            root.Size.Width = Length.Percent(100f);
            root.Size.MinHeight = Length.Percent(11f);
            root.Flex.Shrink = 0f;
            root.Spacing.MarginBottom = 8f;
            root.Background.Color = new Color(0f, 0f, 0f, 0.671f);
            root.Border.Radius = 8f;
            root.Display.Display = DisplayStyle.None;

            DisplayElement row = root.AddElement();
            row.Base = new VisualElement();
            row.BaseElement.name = "row_" + index;
            row.Position.Position = Position.Relative;
            row.Spacing.MarginTop = 8f;
            row.Spacing.MarginLeft = Length.Percent(6f);
            row.Size.Width = Length.Percent(87f);
            row.Size.Height = 24f;
            row.Flex.Direction = FlexDirection.Row;
            row.Align.AlignItems = Align.Center;

            DisplayElement notice = row.AddElement();
            notice.Base = new VisualElement();
            notice.BaseElement.name = "color_" + index;
            notice.Position.Position = Position.Relative;
            notice.Size.Width = 12f;
            notice.Size.Height = 12f;
            notice.Size.MinWidth = 12f;
            notice.Size.MaxWidth = 12f;
            notice.Size.MinHeight = 12f;
            notice.Size.MaxHeight = 12f;
            notice.Flex.Grow = 0f;
            notice.Flex.Shrink = 0f;
            notice.Align.AlignSelf = Align.Center;
            notice.Background.Color = new Color(0f, 1f, 0.9411765f, 1f);
            notice.Border.Radius = 6f;

            DisplayText title = row.AddText("");
            title.Base = new Label();
            title.BaseElement.name = "title_" + index;
            title.Position.Position = Position.Relative;
            title.Position.Left = Length.Percent(3f);
            title.Size.Width = Length.Percent(78f);
            title.Text.Font = DisplayKit.Enums.FontType.RobotoLight;
            title.Text.Color = new Color(0f, 1f, 0.7960784f, 1f);
            title.Text.FontSize = 12f;
            title.Text.Wrap = WhiteSpace.Normal;

            DisplayText text = root.AddText("");
            text.Base = new Label();
            text.BaseElement.name = "MsgText_" + index;
            text.Position.Position = Position.Relative;
            text.Spacing.MarginTop = 4f;
            text.Spacing.MarginBottom = 8f;
            text.Spacing.MarginLeft = Length.Percent(3f);
            text.Spacing.MarginRight = Length.Percent(3f);
            text.Size.Width = Length.Percent(94f);
            text.Flex.Grow = 0f;
            text.Flex.Shrink = 1f;
            text.Text.Color = new Color(23f / 255f, 1f, 0f, 1f);
            text.Text.FontSize = 16;
            text.Text.Font = DisplayKit.Enums.FontType.RobotoLight;
            text.Text.Wrap = WhiteSpace.Normal;

            return new MsgSlot
            {
                Root = root,
                Notice = notice,
                Title = title,
                Text = text
            };
        }


        public bool AddMsg(Player player, MsgArgs arg)
        {
            if (player == null || arg.Updater == null || arg.id == null)
            {
                return false;
            }

            if (!Boards.TryGetValue(player, out MsgBoard board))
            {
                board = new MsgBoard();
                Boards[player] = board;
            }

            if (board.Slots != null)
            {
                for (int i = 0; i < board.Entries.Count; i++)
                {
                    if (board.Entries[i].Id == arg.id)
                    {
                        board.Entries[i].Updater = arg.Updater;
                        board.Entries[i].StartTime = Time.time;
                        board.Entries[i].Lifetime = arg.lifetime;
                        return true;
                    }
                }
            }

            board.Pending[arg.id] = arg;
            if (board.QueuedIds.Add(arg.id))
            {
                if (board.Queue.Count >= MaxQueued && board.Queue.TryDequeue(out MsgArgs dropped, out _))
                {
                    board.QueuedIds.Remove(dropped.id);
                    board.Pending.Remove(dropped.id);
                }
                board.Queue.Enqueue(arg, arg.Priority);
            }
            return true;
        }

        public void RemoveMsg(Player player, string id, bool noAnim = false)
        {
            if (player == null || id == null || !Boards.TryGetValue(player, out MsgBoard board))
            {
                return;
            }

            for (int i = 0; i < board.Entries.Count; i++)
            {
                MsgEntry entry = board.Entries[i];
                if (entry.Id != id)
                {
                    continue;
                }

                board.Entries.RemoveAt(i);
                if (noAnim)
                {
                    ReleaseSlot(entry.Slot);
                }
                else
                {
                    PlaySlideOutInPlace(entry.Slot);
                }
                return;
            }
        }


        public override void Update(Player player, IDisplayElement canvas)
        {
            if (player == null || !Boards.TryGetValue(player, out MsgBoard board) || board.Slots == null)
            {
                return;
            }

            try
            {
                Expire(board);
                PumpQueue(board);

                if (!HasLockedSlot(board))
                {
                    Reflow(board);
                }

                Render(board, player);
            }
            catch (Exception e)
            {
                Logger.Error($"Failed to update ui at pass_player:{player} in id: {Id} due:{e}");
            }
        }

        private static void Expire(MsgBoard board)
        {
            for (int i = board.Entries.Count - 1; i >= 0; i--)
            {
                MsgEntry entry = board.Entries[i];
                if (Time.time > entry.StartTime + entry.Lifetime)
                {
                    board.Entries.RemoveAt(i);
                    PlaySlideOutInPlace(entry.Slot);
                }
            }
        }

        private static void PumpQueue(MsgBoard board)
        {
            while (board.Queue.TryDequeue(out MsgArgs queued, out _))
            {
                if (queued.id == null)
                {
                    continue;
                }

                board.QueuedIds.Remove(queued.id);
                if (!board.Pending.TryGetValue(queued.id, out MsgArgs args))
                {
                    continue;
                }
                board.Pending.Remove(queued.id);

                MsgEntry existing = null;
                for (int i = 0; i < board.Entries.Count; i++)
                {
                    if (board.Entries[i].Id == args.id)
                    {
                        existing = board.Entries[i];
                        break;
                    }
                }

                if (existing != null)
                {
                    existing.Updater = args.Updater;
                    existing.StartTime = Time.time;
                    existing.Lifetime = args.lifetime;
                    continue;
                }

                while (board.Entries.Count >= MaxVisible)
                {
                    MsgEntry oldest = board.Entries[0];
                    board.Entries.RemoveAt(0);
                    PlaySlideOutInPlace(oldest.Slot);
                }

                MsgSlot slot = FindFreeSlot(board);
                if (slot == null)
                {
                    board.Pending[args.id] = args;
                    if (board.QueuedIds.Add(args.id))
                    {
                        board.Queue.Enqueue(args, args.Priority);
                    }
                    break;
                }

                MsgEntry entry = new()
                {
                    Id = args.id,
                    Updater = args.Updater,
                    StartTime = Time.time,
                    Lifetime = args.lifetime,
                    Slot = slot
                };

                slot.Entry = entry;
                board.Entries.Add(entry);
            }
        }

        private static void Reflow(MsgBoard board)
        {
            bool aligned = true;
            for (int i = 0; i < board.Entries.Count; i++)
            {
                if (board.Entries[i].Slot != board.Slots[i])
                {
                    aligned = false;
                    break;
                }
            }

            if (aligned)
            {
                for (int j = board.Entries.Count; j < TotalSlots; j++)
                {
                    if (board.Slots[j].Entry != null)
                    {
                        aligned = false;
                        break;
                    }
                }
            }

            if (aligned)
            {
                return;
            }

            for (int j = 0; j < TotalSlots; j++)
            {
                board.Slots[j].Entry = null;
            }

            for (int i = 0; i < board.Entries.Count; i++)
            {
                MsgSlot slot = board.Slots[i];
                slot.Entry = board.Entries[i];
                board.Entries[i].Slot = slot;
                if (!slot.Visible)
                {
                    slot.InstantShow = true;
                }
            }
        }

        private static void Render(MsgBoard board, Player player)
        {
            board.Tick++;
            bool fullSync = (board.Tick % FullSyncEveryTicks) == 0;

            for (int i = 0; i < board.Entries.Count; i++)
            {
                MsgEntry entry = board.Entries[i];
                MsgSlot slot = entry.Slot;
                if (slot == null)
                {
                    continue;
                }

                MsgUpdateResult result = entry.Updater?.Invoke(player) ?? new MsgUpdateResult();
                entry.Last = result;

                if (!slot.Visible)
                {
                    if (slot.InstantShow)
                    {
                        ShowSlotInstant(slot);
                    }
                    else
                    {
                        ShowSlot(slot);
                    }
                }

                bool force = fullSync || slot.NeedsSync;
                if (force)
                {
                    slot.Root.Display.Display = DisplayStyle.Flex;
                }

                ApplyContent(slot, result, entry.StartTime, entry.Lifetime, force);
                slot.NeedsSync = false;
            }

            for (int j = 0; j < TotalSlots; j++)
            {
                MsgSlot slot = board.Slots[j];
                if (slot.Locked)
                {
                    continue;
                }
                if (slot.Entry == null && slot.Visible)
                {
                    HideSlot(slot);
                }
            }
        }

        private static void ApplyContent(MsgSlot slot, MsgUpdateResult result, float startTime, float lifetime, bool force)
        {
            float remaining = Mathf.Max(0f, startTime + lifetime - Time.time);

            string title = string.IsNullOrEmpty(result?.Title) ? " " : result.Title;
            if (force || slot.Title.Content != title)
            {
                slot.Title.Content = title;
            }

            string text = $"[{remaining:F0}]" + (result?.Content ?? string.Empty);
            if (force || slot.Text.Content != text)
            {
                slot.Text.Content = text;
            }

            if (result != null && (force || slot.Notice.Background.Color != result.NoticeCircleColor))
            {
                slot.Notice.Background.Color = result.NoticeCircleColor;
            }
        }


        private static bool HasLockedSlot(MsgBoard board)
        {
            for (int i = 0; i < TotalSlots; i++)
            {
                if (board.Slots[i].Locked)
                {
                    return true;
                }
            }
            return false;
        }

        private static MsgSlot FindFreeSlot(MsgBoard board)
        {
            for (int i = 0; i < TotalSlots; i++)
            {
                MsgSlot slot = board.Slots[i];
                if (!slot.Visible && !slot.Locked)
                {
                    return slot;
                }
            }
            return null;
        }

        private static void ReleaseSlot(MsgSlot slot)
        {
            if (slot == null)
            {
                return;
            }

            slot.Entry = null;
            slot.Locked = false;
            if (slot.Anim.IsRunning)
            {
                _ = Timing.KillCoroutines(slot.Anim);
            }
            HideSlot(slot);
        }


        private static void ShowSlot(MsgSlot slot)
        {
            if (slot.Visible)
            {
                return;
            }

            slot.Visible = true;
            slot.InstantShow = false;
            slot.NeedsSync = true;
            slot.Root.Size.MinHeight = Length.Percent(11f);
            slot.Root.Size.Height = new StyleLength(StyleKeyword.Null);
            slot.Root.Display.Display = DisplayStyle.Flex;
            slot.Root.Transform.Translate = new Translate(SlideDistance, 0, 0);
            slot.Root.Transform.Scale = new StyleScale(new Vector3(1, 1, 1));

            if (slot.Anim.IsRunning)
            {
                _ = Timing.KillCoroutines(slot.Anim);
            }
            slot.Anim = Timing.RunCoroutine(SlideIn(slot));
        }

        private static void ShowSlotInstant(MsgSlot slot)
        {
            slot.Visible = true;
            slot.InstantShow = false;
            slot.NeedsSync = true;
            if (slot.Anim.IsRunning)
            {
                _ = Timing.KillCoroutines(slot.Anim);
            }

            slot.Root.Size.MinHeight = Length.Percent(11f);
            slot.Root.Size.Height = new StyleLength(StyleKeyword.Null);
            slot.Root.Display.Display = DisplayStyle.Flex;
            slot.Root.Transform.Translate = new Translate(0, 0, 0);
            slot.Root.Transform.Scale = new StyleScale(new Vector3(1, 1, 1));
        }

        private static void HideSlot(MsgSlot slot)
        {
            if (!slot.Visible)
            {
                return;
            }

            slot.Visible = false;
            if (slot.Anim.IsRunning)
            {
                _ = Timing.KillCoroutines(slot.Anim);
            }

            slot.Root.Display.Display = DisplayStyle.None;
            slot.Root.Transform.Translate = new Translate(0, 0, 0);
            slot.Root.Transform.Scale = new StyleScale(new Vector3(1, 1, 1));
        }

        private static void PlaySlideOutInPlace(MsgSlot slot)
        {
            if (slot == null || slot.Locked)
            {
                return;
            }

            slot.Entry = null;

            if (!slot.Visible)
            {
                return;
            }

            slot.Locked = true;
            if (slot.Anim.IsRunning)
            {
                _ = Timing.KillCoroutines(slot.Anim);
            }
            slot.Anim = Timing.RunCoroutine(SlideOut(slot));
        }

        private static IEnumerator<float> SlideIn(MsgSlot slot)
        {
            float elapsed = 0f;
            while (elapsed < SlideInDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / SlideInDuration);
                t = 1f - Mathf.Pow(1f - t, 3f);
                slot.Root.Transform.Translate = new Translate(Mathf.Lerp(SlideDistance, 0f, t), 0, 0);
                yield return Timing.WaitForSeconds(0.05f);
            }

            slot.Root.Transform.Translate = new Translate(0, 0, 0);
        }

        private static IEnumerator<float> SlideOut(MsgSlot slot)
        {
            float elapsed = 0f;
            while (elapsed < SlideOutDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / SlideOutDuration);
                t = 1f - Mathf.Pow(1f - t, 3f);
                float shrink = 1f - t;
                slot.Root.Size.Height = Length.Percent(11f * shrink);
                slot.Root.Size.MinHeight = Length.Percent(11f * shrink);
                slot.Root.Transform.Translate = new Translate(Mathf.Lerp(0f, SlideDistance, t), 0, 0);
                slot.Root.Transform.Scale = new StyleScale(new Vector3(1, shrink, 1));
                yield return Timing.WaitForSeconds(0.05f);
            }

            slot.Locked = false;
            slot.Visible = false;
            slot.Entry = null;
            slot.Root.Size.Height = Length.Percent(0f);
            slot.Root.Size.MinHeight = Length.Percent(0f);
            slot.Root.Display.Display = DisplayStyle.None;
            slot.Root.Transform.Translate = new Translate(0, 0, 0);
            slot.Root.Transform.Scale = new StyleScale(new Vector3(1, 1, 1));
        }

        public override void DestroyNodes(Player target, DisplayCanvas canvas)
        {
            if (target != null)
            {
                _ = Boards.Remove(target);
            }
            base.DestroyNodes(target, canvas);
        }
    }

    public class PriorityQueue<TElement, TPriority> where TPriority : IComparable<TPriority>
    {
        private readonly List<(TElement Element, TPriority Priority)> heap = new();

        public int Count => heap.Count;

        public void Enqueue(TElement element, TPriority priority)
        {
            heap.Add((element, priority));
            int i = heap.Count - 1;
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (heap[parent].Priority.CompareTo(heap[i].Priority) <= 0)
                {
                    break;
                }

                (heap[parent], heap[i]) = (heap[i], heap[parent]);
                i = parent;
            }
        }

        public bool TryDequeue(out TElement element, out TPriority priority)
        {
            if (heap.Count == 0)
            {
                element = default;
                priority = default;
                return false;
            }

            (element, priority) = heap[0];
            int last = heap.Count - 1;
            heap[0] = heap[last];
            heap.RemoveAt(last);

            int i = 0;
            while (true)
            {
                int left = (2 * i) + 1;
                int right = (2 * i) + 2;
                int smallest = i;

                if (left < heap.Count && heap[left].Priority.CompareTo(heap[smallest].Priority) < 0)
                {
                    smallest = left;
                }

                if (right < heap.Count && heap[right].Priority.CompareTo(heap[smallest].Priority) < 0)
                {
                    smallest = right;
                }

                if (smallest == i)
                {
                    break;
                }

                (heap[i], heap[smallest]) = (heap[smallest], heap[i]);
                i = smallest;
            }

            return true;
        }
    }

    public static class PlayerMessageHelper
    {
        private static void AddHint(Player player, string id, float time, Func<Player, MsgUpdateResult> updater, int priority = 0)
        {
            if (player == null || PlayerMessageLayer.Instance == null)
            {
                return;
            }

            MsgArgs args = new()
            {
                Updater = updater,
                lifetime = time,
                id = id,
                Priority = priority
            };

            _ = PlayerMessageLayer.Instance.AddMsg(player, args);
        }

        public static void AddHint(this Player player, string id, float time, string str, PriorityLevel Priority = 0)
        {
            AddHint(player, id, time, x => new MsgUpdateResult { Content = str }, (int)Priority);
        }
        public static void AddHint(this Player player, string id, float time, string str, string Title = "New Message!", Color? NoticeCircleColor = null, PriorityLevel Priority = 0)
        {
            AddHint(player, id, time, x => new MsgUpdateResult { Content = str, NoticeCircleColor = NoticeCircleColor ?? Color.green, Title = Title }, (int)Priority);
        }

        public static void AddHint(this Player player, string id, float time, Func<Player, string> getter, string Title = "New Message!", Color? NoticeCircleColor = null, PriorityLevel Priority = 0)
        {
            AddHint(player, id, time, x => new MsgUpdateResult { Content = getter(x), NoticeCircleColor = NoticeCircleColor ?? Color.green, Title = Title }, (int)Priority);
        }

        public static void AddHint(this Player player, string id, float time, Func<Player, MsgUpdateResult> updater, PriorityLevel Priority = 0)
        {
            AddHint(player, id, time, updater, (int)Priority);
        }

        public static void RemoveHint(this Player player, string id)
        {
            if (player == null || PlayerMessageLayer.Instance == null)
            {
                return;
            }

            PlayerMessageLayer.Instance.RemoveMsg(player, id);
        }
    }

    public class MsgUpdateResult
    {
        public Color NoticeCircleColor = Color.green;
        public string Title = "";
        public string Content = "";
    }

    public struct MsgArgs
    {
        public string id;
        public Func<Player, MsgUpdateResult> Updater;
        public float lifetime;
        public int Priority;
        public override bool Equals(object obj)
        {
            return obj is MsgArgs other && id == other.id;
        }
        public override int GetHashCode()
        {
            return id.GetHashCode();
        }
    }

    public enum PriorityLevel : int
    {
        Lowest = 0,
        Low = 20,
        Medium = 30,
        High = 45,
        Highest = 100,
    }

    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public class SendPrivateTip : ICommand
    {
        public string Command => "SendPrivateTip";
        public string[] Aliases => new[] { "SPT" };
        public string Description => "SPT playerid time message";
        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            Player player = Player.Get(sender);
            if (player == null) { response = "pass_player == null"; return false; }
            if (PlayerMessageLayer.Instance == null) { response = "PlayerMessageLayer.Instance == null"; return false; }
            if (arguments.Count < 3) { response = $"用法: {Description}"; return false; }
            List<ReferenceHub> list = RAUtils.ProcessPlayerIdOrNamesList(arguments, 0, out string[] na);
            if (list == null || list.Count == 0) { response = "目标无效"; return false; }
            var time = float.Parse(na.First());
            string message = string.Join(" ", na.Skip(1).Take(na.Length - 1));
            var er = 0;
            var su = 0;
            foreach (ReferenceHub target in list)
            {
                try
                {
                    Player.Get(target).AddHint($"SendPrivateTip_{player.PlayerId}_{target.PlayerId}_{Time.time:F1}", time, x =>
                    {
                        return new MsgUpdateResult() { Content = $"{player.Nickname}发送消息:{message}", NoticeCircleColor = Color.green, Title = "AdminMessage" };
                    }, PriorityLevel.Highest);
                    su++;
                }
                catch (Exception e)
                {
                    er++;
                    Logger.Error(e);
                }
            }
            response = $"已发送 成功:{su} 失败:{er}"; return true;
        }
    }
}
