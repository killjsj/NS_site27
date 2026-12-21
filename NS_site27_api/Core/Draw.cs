using DrawableLine;
using LabApi.Features.Wrappers;
using MEC;
using Mirror;
using NorthwoodLib.Pools;
using System;
using System.Collections.Generic;
using UnityEngine;
using Utils;

namespace NS_site27_api.Core
{
    public static class Draw
    {
        private static readonly Vector3[] ArrayNonAlloc = new Vector3[2];

        public static void Line(Vector3 start, Vector3 end, Color color, float duration, IEnumerable<Player> players = null)
        {
            ArrayNonAlloc[0] = start;
            ArrayNonAlloc[1] = end;
            Send(players, duration, color, ArrayNonAlloc);
        }

        public static void Path(Vector3[] points, Color color, float duration, IEnumerable<Player> players = null)
        {
            if (points == null || points.Length < 2)
            {
                return;
            }

            Send(players, duration, color, points);
        }

        private static void Send(IEnumerable<Player> players, float duration, Color color, Vector3[] points)
        {

            var m  =new DrawableLineMessage(duration, color, points);
            if (players != null)
            {
                foreach (Player player in players)
                {
                    player?.Connection?.Send(m, 0);
                }

                return;
            }

            foreach (NetworkConnectionToClient connection in NetworkServer.connections.Values)
            {
                if (connection.isReady)
                {
                    connection.Send(m, 0);
                }
            }
        }
    }
}
