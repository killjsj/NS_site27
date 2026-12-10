using DisplayKit;
using DisplayKit.Elements;
using DisplayKit.Interfaces;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core.UI.DisplayKit;
using NS_site27_api.Modules.LobbyMusic;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Logger = LabApi.Features.Console.Logger;

namespace NS_site27_api.Modules.Lobby
{
    public class lyDisplay : DisplayLayer
    {
        public override string Id { get; set; } = "lyDisplay";

        public override void InitNodes(Player target, DisplayCanvas canvas)
        {
            DisplayElement visualElement = canvas.AddElement();
            visualElement.Position.Position = Position.Absolute;
            visualElement.Size.Width = Length.Percent(100f);
            visualElement.Size.Height = Length.Percent(100f);
            visualElement.Position.Top = 0f;
            visualElement.Position.Left = 0f;
            visualElement.Position.Right = 0f;

            DisplayElement lobbySong = visualElement.AddElement();
            lobbySong.Flex.Grow = 1f;
            lobbySong.Position.Position = Position.Absolute;
            lobbySong.Position.Right = Length.Percent(0f);
            lobbySong.Position.Bottom = Length.Percent(95f);
            lobbySong.Position.Left = Length.Percent(85f);
            lobbySong.Position.Top = Length.Percent(0f);

            DisplayElement spacer = lobbySong.AddElement();
            spacer.Flex.Grow = 1f;
            spacer.Position.Position = Position.Absolute;

            DisplayText lyric = lobbySong.AddText("");
            lyric.Text.Color = new Color(0f, 1f, 0.9843137f, 1f);
            lyric.Position.Position = Position.Relative;
            lyric.Flex.Direction = FlexDirection.Column;
            lyric.Align.AlignItems = Align.FlexEnd;

        }

        public override void Update(Player target, DisplayCanvas canvas)
        {
            try
            {
                DisplayElement visualElement = canvas.Children.OfType<DisplayElement>().FirstOrDefault();
                DisplayElement lobbySong = visualElement?.Children.OfType<DisplayElement>().FirstOrDefault();
                DisplayText lyric = lobbySong?.Children.OfType<DisplayText>().FirstOrDefault();
                if (lyric != null)
                {
                        string res = "";
                        if (!(string.IsNullOrEmpty(LobbyMusicManager.Instance.CurrentSongName) || LobbyMusicManager.Instance.sessionId == 0))
                        {
                            string lrcText = "";
                            if (LobbyMusicManager.Instance._lrcLines != null)
                            {
                                for (int i = LobbyMusicManager.Instance._lrcLines.Count - 1; i >= 0; i--)
                                {
                                    if (LobbyMusicManager.Instance._lrcLines[i].Time <= LobbyMusicManager.Instance.current)
                                    {
                                        lrcText = LobbyMusicManager.Instance._lrcLines[i].Text;
                                        break;
                                    }
                                }
                            }
                            string timeStr = LobbyMusicManager.Instance.TotalTime > 0
                                ? $"{LobbyMusicManager.FormatTime(LobbyMusicManager.Instance.current)}/{LobbyMusicManager.FormatTime((float)LobbyMusicManager.Instance.TotalTime)}"
                                : LobbyMusicManager.FormatTime(LobbyMusicManager.Instance.current);

                            res = $"<align=right><size=14><line-height=45%><color=#00FFFF50>[{timeStr}]:{LobbyMusicManager.Instance.CurrentSongName} ({LobbyMusicManager.Instance.GetSourceName()})\n{lrcText}</color></line-height></size></align>";
                        }
                        else
                        {
                            res = "";
                        }
                        if (lyric.Content != res)
                        {
                            lyric.Content = res;
                        }
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
            }
        }
    }
}
