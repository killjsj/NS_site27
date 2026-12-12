using DrawableLine;
using LabApi.Features.Wrappers;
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
        private static readonly Vector3[] ArrayNonAlloc = new Vector3[17];

        public static void Line(Vector3 start, Vector3 end, Color color, float duration, IEnumerable<Player> players = null)
        {
            ArrayNonAlloc[0] = start;
            ArrayNonAlloc[1] = end;
            Send(players, duration, color, ArrayNonAlloc, 2, 0);
        }

        public static void Path(Vector3[] points, Color color, float duration, IEnumerable<Player> players = null)
        {
            if (points == null || points.Length < 2)
            {
                return;
            }

            Send(players, duration, color, points, points.Length, 0);
        }

        private static void Send(IEnumerable<Player> players, float duration, Color color, Vector3[] points, int count, int offset = 0)
        {
            if (points == null || points.Length - offset < 2 || count - offset < 2)
            {
                return;
            }

            using (NetworkWriterPooled writer = NetworkWriterPool.Get())
            {
                writer.WriteUShort((ushort)typeof(DrawableLineMessage).FullName.GetStableHashCode());
                writer.WriteFloatNullable(duration);
                writer.WriteColorNullable(color);
                writer.WriteInt(count);
                for (int i = offset; i < count + offset; i++)
                {
                    writer.Write(points[i]);
                }

                ArraySegment<byte> segment = writer.ToArraySegment();
                if (players != null)
                {
                    foreach (Player player in players)
                    {
                        player?.Connection?.Send(segment, 0);
                    }

                    return;
                }

                foreach (NetworkConnectionToClient connection in NetworkServer.connections.Values)
                {
                    if (connection.isReady)
                    {
                        connection.Send(segment, 0);
                    }
                }
            }
        }
    }
}
