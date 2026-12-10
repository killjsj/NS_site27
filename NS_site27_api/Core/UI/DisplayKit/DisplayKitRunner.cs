using DisplayKit.Elements;
using DisplayKit.Enums;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;
using MEC;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Logger = LabApi.Features.Console.Logger;

namespace NS_site27_api.Core.UI.DisplayKit
{
    public class PlayerDisplayer
    {
        public Player player;
        public DisplayCanvas canvas;
        public DisplayLayer displayLayer;
        public override bool Equals(object obj)
        {
            return obj is PlayerDisplayer other && player == other.player &&
                   displayLayer == other.displayLayer;
        }


        public override int GetHashCode()
        {
            return HashCode.Combine(
                player,
                displayLayer
            );
        }
    }
    public class DisplayKitRunner
    {
        public static DisplayKitRunner Instance;
        private readonly HashSet<DisplayLayer> Layers = new();
        private readonly Dictionary<Player, Dictionary<PlayerDisplayer, CoroutineHandle>> Players = new();

        public void RegisterLayer(DisplayLayer layer)
        {
            if (layer == null)
            {
                return;
            }

            _ = Layers.Add(layer);
        }
        public IEnumerator<DisplayLayer> GetLayers()
        {
            return Layers.GetEnumerator();
        }
        public DisplayLayer? GetLayer(string id)
        {
            return Layers.Where(x => x.Id == id).FirstOrDefault();
        }
        public DisplayLayer? UnregisterLayer(string id)
        {
            DisplayLayer l = GetLayer(id);
            if (l != null)
            {
                _ = Layers.Remove(l);
            }
            return l;
        }
        public DisplayLayer? UnregisterLayer(DisplayLayer l)
        {
            if (l != null)
            {
                _ = Layers.Remove(l);
            }
            return l;
        }

        public void AddLayer(Player player, DisplayLayer layer)
        {
            if (!Layers.Contains(layer))
            {
                RegisterLayer(layer);
            }
            if (!Players.TryGetValue(player, out Dictionary<PlayerDisplayer, CoroutineHandle> l))
            {
                l = new();
                Players[player] = l;
            }
            if (l.Keys.Any(x => x.displayLayer == layer))
            {
                return;
            }
            DisplayCanvas c = DisplayCanvas.Create();
            c.DefaultVisibility = CanvasVisibility.Visible;
            ConfigureCanvasViewport(c);
            Timing.CallDelayed(Timing.WaitForOneFrame, () => {
                layer.InitNodes(player, c);
                c.Spawn(player.ReferenceHub);
                PlayerDisplayer er = new() { canvas = c, displayLayer = layer, player = player };
                CoroutineHandle ch = Timing.RunCoroutine(Updater(er));
                l.Add(er, ch);
            });
        }
        public void AddLayer(Player player, string id)
        {
            DisplayLayer layer = GetLayer(id);
            if (layer == null)
            {
                return;
            }
            if (!Players.TryGetValue(player, out Dictionary<PlayerDisplayer, CoroutineHandle> l))
            {
                l = new();
                Players[player] = l;
            }
            if (l.Keys.Any(x => x.displayLayer == layer))
            {
                return;
            }
            DisplayCanvas c = DisplayCanvas.Create();
            c.DefaultVisibility = CanvasVisibility.Visible;
            ConfigureCanvasViewport(c);
            layer.InitNodes(player, c);
            c.Spawn(player.ReferenceHub);
            PlayerDisplayer er = new() { canvas = c, displayLayer = layer, player = player };
            CoroutineHandle ch = Timing.RunCoroutine(Updater(er));
            l.Add(er, ch);
        }

        private static void ConfigureCanvasViewport(DisplayCanvas canvas)
        {
            canvas.Position.Position = Position.Absolute;
            canvas.Position.Top = 0f;
            canvas.Position.Right = 0f;
            canvas.Position.Bottom = 0f;
            canvas.Position.Left = 0f;
            canvas.Size.Width = Length.Percent(100f);
            canvas.Size.Height = Length.Percent(100f);
        }

        public IEnumerator<float> Updater(PlayerDisplayer Displayer)
        {
                yield return Timing.WaitForSeconds((float)Displayer.displayLayer.updateTime.TotalSeconds);
            while (true)
            {
                if (Displayer.displayLayer == null ||
                        Displayer.canvas == null)
                {
                    yield break;
                }

                try
                {
                    Displayer.displayLayer.Update(Displayer.player, Displayer.canvas);
                }
                catch (Exception ex)
                {
                    Logger.Error($"Failed to update ui at pass_player:{Displayer.player} in id: {Displayer.displayLayer.Id} due:{ex}");
                }
                yield return Timing.WaitForSeconds((float)Displayer.displayLayer.updateTime.TotalSeconds);
            }
        }
        public void SetVisible(bool vis, Player player, DisplayLayer layer)
        {
            if (!Players.TryGetValue(player, out Dictionary<PlayerDisplayer, CoroutineHandle> l))
            {
                l = new();
                Players[player] = l;
                return;
            }
            KeyValuePair<PlayerDisplayer, CoroutineHandle> r = l.FirstOrDefault(x => x.Key.displayLayer == layer);
            if (r.Key == null)
            {
                return;
            }
            r.Key.displayLayer.SetVisible(vis, player, r.Key.canvas);
        }
        public void SetVisible(bool vis, Player player, string id)
        {
            DisplayLayer layer = GetLayer(id);
            if (layer == null)
            {
                return;
            }
            if (!Players.TryGetValue(player, out Dictionary<PlayerDisplayer, CoroutineHandle> l))
            {
                l = new();
                Players[player] = l;
                return;
            }
            KeyValuePair<PlayerDisplayer, CoroutineHandle> r = l.FirstOrDefault(x => x.Key.displayLayer == layer);
            if (r.Key == null)
            {
                return;
            }
            r.Key.displayLayer.SetVisible(vis, player, r.Key.canvas);
        }
        public void RemoveLayer(Player player, DisplayLayer layer)
        {
            if (!Layers.Contains(layer))
            {
                RegisterLayer(layer);
            }
            if (!Players.TryGetValue(player, out Dictionary<PlayerDisplayer, CoroutineHandle> l))
            {
                l = new();
                Players[player] = l;
                return;
            }
            KeyValuePair<PlayerDisplayer, CoroutineHandle> re = l.FirstOrDefault(x => x.Key.displayLayer == layer);
            if (re.Key == null)
            {
                return;
            }
            if (re.Value.IsRunning)
            {
                _ = Timing.KillCoroutines(re.Value);
            }

            re.Key.displayLayer.DestroyNodes(player, re.Key.canvas);
            re.Key.canvas?.Destroy();
            _ = l.Remove(re.Key);
        }
        public void RemoveLayer(Player player, string id)
        {
            DisplayLayer layer = GetLayer(id);
            if (layer == null)
            {
                return;
            }
            if (!Players.TryGetValue(player, out Dictionary<PlayerDisplayer, CoroutineHandle> l))
            {
                l = new();
                Players[player] = l;
                return;
            }
            KeyValuePair<PlayerDisplayer, CoroutineHandle> re = l.FirstOrDefault(x => x.Key.displayLayer == layer);
            if (re.Key == null)
            {
                return;
            }
            if (re.Value.IsRunning)
            {
                _ = Timing.KillCoroutines(re.Value);
            }

            re.Key.displayLayer.DestroyNodes(player, re.Key.canvas);
            re.Key.canvas?.Destroy();
            _ = l.Remove(re.Key);
        }
        public void Disable()
        {
            Instance = null;
            LabApi.Events.Handlers.PlayerEvents.Left -= Left;
            LabApi.Events.Handlers.ServerEvents.RoundRestarted -= restart;
            Layers.Clear();
            Players.Clear();
        }
        public void Left(LabApi.Events.Arguments.PlayerEvents.PlayerLeftEventArgs ev)
        {
            Player player = ev.Player;
            if (Players.TryGetValue(player, out Dictionary<PlayerDisplayer, CoroutineHandle> v))
            {
                if (v != null)
                {
                    foreach (KeyValuePair<PlayerDisplayer, CoroutineHandle> item in v)
                    {
                        try
                        {
                            if (item.Value.IsRunning)
                            {
                                _ = Timing.KillCoroutines(item.Value);
                            }

                            item.Key.displayLayer.DestroyNodes(player, item.Key.canvas);
                            item.Key.canvas?.Destroy();
                        }
                        catch (Exception e)
                        {
                            Logger.Error($"Failed to destroy! {e}");
                        }
                    }
                }
            }
            _ = Players.Remove(player);
        }
        public void restart()
        {
            foreach (KeyValuePair<Player, Dictionary<PlayerDisplayer, CoroutineHandle>> player in Players)
            {
                foreach (KeyValuePair<PlayerDisplayer, CoroutineHandle> item in player.Value)
                {
                    _ = Timing.KillCoroutines(item.Value);

                    try
                    {
                        item.Key.displayLayer.DestroyNodes(
                            player.Key,
                            item.Key.canvas
                        );

                        item.Key.canvas.Destroy();
                    }
                    catch (Exception e)
                    {
                        Logger.Error(e);
                    }
                }
            }

            Players.Clear();
        }
        public void Enable()
        {
            Instance = this;
            LabApi.Events.Handlers.PlayerEvents.Left += Left;
            LabApi.Events.Handlers.ServerEvents.RoundRestarted += restart;
        }
    }
    public static class DisplayKitExt
    {
        public static void AddLayer(this Player player, DisplayLayer layer)
        {
            DisplayKitRunner.Instance.AddLayer(player, layer);
        }
        public static void AddLayer(this Player player, string id)
        {
            DisplayKitRunner.Instance.AddLayer(player, id);
        }
        public static void SetVisible(this Player player, bool vis, DisplayLayer layer)
        {
            DisplayKitRunner.Instance.SetVisible(vis, player, layer);
        }
        public static void SetVisible(this Player player, bool vis, string id)
        {
            DisplayKitRunner.Instance.SetVisible(vis, player, id);
        }
        public static void RemoveLayer(this Player player, DisplayLayer layer)
        {
            DisplayKitRunner.Instance.RemoveLayer(player, layer);
        }
        public static void RemoveLayer(this Player player, string id)
        {
            DisplayKitRunner.Instance.RemoveLayer(player, id);
        }
    }
}
