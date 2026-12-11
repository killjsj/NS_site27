using DisplayKit;
using DisplayKit.Elements;
using DisplayKit.Interfaces;
using LabApi.Features.Wrappers;
using NS_site27_api.Core.UI.DisplayKit;
using System;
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
            // start define of VisualElement
            DisplayElement VisualElement = canvas.AddElement();
            VisualElement.Base = new VisualElement();
            VisualElement.BaseElement.name = "VisualElement";
            VisualElement.Position.Position = Position.Absolute;
            VisualElement.Size.Width = Length.Percent(100f);
            VisualElement.Size.Height = Length.Percent(100f);
            VisualElement.Position.Top = 0f;
            VisualElement.Position.Left = 0f;
            VisualElement.Position.Right = 0f;

            // start define of PlayerCount
            DisplayElement PlayerCount = VisualElement.AddElement();
            PlayerCount.Base = new VisualElement();
            PlayerCount.BaseElement.name = "PlayerCount";
            PlayerCount.Position.Position = Position.Absolute;
            PlayerCount.Position.Left = Length.Percent(40f);
            PlayerCount.Position.Right = 0f;
            PlayerCount.Position.Top = Length.Percent(22f);
            PlayerCount.Size.Height = Length.Percent(5f);
            PlayerCount.Size.Width = Length.Percent(20f);
            PlayerCount.Text.Align = TextAnchor.UpperCenter;
            PlayerCount.Text.FontSize = 27f;
            PlayerCount.Text.Color = new Color(1f, 0.7529412f, 0f, 1f);

            // start define of PlayerCountText
            DisplayText PlayerCountText = PlayerCount.AddText("");
            PlayerCountText.Base = new Label();
            PlayerCountText.BaseElement.name = "PlayerCountText";
            PlayerCountText.Text.Color = new Color(0.4666667f, 0f, 1f, 1f);

            canvas.SortOrder = 255;
        }
        public bool Update_Node(Player target, IDisplayElement canvas)
        {
            try
            {
                foreach (IDisplayElement item in canvas.Children)
                {
                    if (item.BaseElement.name == "PlayerCountText" && item is DisplayText t)
                    {
                        string res = "";
                        res = !Round.IsRoundStarted ? LobbyModule.ShowingString : "";
                        t.Content = res;
                        return true;
                    }
                    else
                    {
                        if (Update_Node(target, item)) return true;
                    }
                    //Log.Info($"lb item: {item.BaseElement} , {item.BaseElement.name}");
                }

            }
            catch (Exception e)
            {
                Logger.Error(e);
            }
            return false;
        }
        public override void Update(Player target, IDisplayElement canvas)
        {
            Update_Node(target, canvas);
        }
    }
}
