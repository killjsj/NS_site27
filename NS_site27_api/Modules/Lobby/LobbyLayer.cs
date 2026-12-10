using DisplayKit;
using DisplayKit.Elements;
using DisplayKit.Interfaces;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core.UI.DisplayKit;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Logger = LabApi.Features.Console.Logger;

namespace NS_site27_api.Modules.Lobby
{
    internal class LobbyLayer : DisplayLayer
    {
        public override string Id { get; set; } = "PlayerCountLayer";

        public override void InitNodes(Player target, DisplayCanvas canvas)
        {
            DisplayElement visualElement = canvas.AddElement();
            visualElement.Position.Position = Position.Absolute;
            visualElement.Size.Width = Length.Percent(100f);
            visualElement.Size.Height = Length.Percent(100f);
            visualElement.Position.Top = 0f;
            visualElement.Position.Left = 0f;
            visualElement.Position.Right = 0f;

            DisplayElement playerCount = visualElement.AddElement();
            playerCount.Position.Position = Position.Absolute;
            playerCount.Position.Left = Length.Percent(40f);
            playerCount.Position.Right = 0f;
            playerCount.Position.Top = Length.Percent(22f);
            playerCount.Size.Height = Length.Percent(5f);
            playerCount.Size.Width = Length.Percent(20f);
            playerCount.Text.FontSize = 27f;
            playerCount.Text.Color = new Color(1f, 0.7529412f, 0f, 1f);

            DisplayText playerCountText = playerCount.AddText("");
            playerCountText.Text.Color = new Color(0.4666667f, 0f, 1f, 1f);

            canvas.SortOrder = 255;
        }

        public override void Update(Player target, DisplayCanvas canvas)
        {
            try
            {
                DisplayElement visualElement = canvas.Children.OfType<DisplayElement>().FirstOrDefault();
                DisplayElement playerCount = visualElement?.Children.OfType<DisplayElement>().FirstOrDefault();
                DisplayText playerCountText = playerCount?.Children.OfType<DisplayText>().FirstOrDefault();
                if (playerCountText != null)
                {
                    string res = !Round.IsRoundStarted ? LobbyModule.ShowingString : string.Empty;
                    if (playerCountText.Content != res)
                    {
                        playerCountText.Content = res;
                    }
                }
            }
            catch (Exception e)
            {
                Logger.Error(e);
            }
        }
    }
}
