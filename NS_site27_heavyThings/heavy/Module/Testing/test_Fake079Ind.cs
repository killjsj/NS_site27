using Player = LabApi.Features.Wrappers.Player;
using NS_site27_heavy.Core;
using CommandSystem;
using MEC;
using Mirror;
using NetworkManagerUtils.Dummies;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp079;
using PlayerRoles.PlayableScps.Scp079.Pinging;
using PlayerRoles.Subroutines;
using RelativePositioning;
using System;
using UnityEngine;
using Utils.Networking;

namespace NS_site27_heavy.heavy.Module.Testing
{
    internal class test_Fake079Ind
    {
        public static void Send(Vector3 pos, Player player)
        {
            if (RoleTypeId.Scp079.TryGetRoleTemplate<Scp079Role>(out var r))
            {
                if (r is ISubroutinedRole isr)
                {
                    SubroutineBase[] allSubroutines = isr.SubroutineModule.AllSubroutines;
                    for (int i = 0; i < allSubroutines.Length; i++)
                    {
                        if (allSubroutines[i].GetType() == typeof(Scp079PingAbility))
                        {
                            byte index = (byte)(i + 1);
                            var writer = NetworkWriterPool.Get();
                            writer.WriteUShort(NetworkMessageId<SubroutineMessage>.Id);
                            writer.WriteByte(index);
                            {
                                bool f = false;
                                ReferenceHub h = null;
                                foreach (var item in ReferenceHub.AllHubs)
                                {
                                    if (item.roleManager.CurrentRole.RoleTypeId == RoleTypeId.Scp079)
                                    {
                                        f = true;
                                        h = item;
                                        break;
                                    }
                                }
                                if (!f)
                                {
                                    h = GameServices.SpawnDummy("", RoleTypeId.Scp079, true, Vector3.zero).ReferenceHub;
                                    _ = Timing.CallDelayed(0.3f, () =>
                                    {
                                        writer.WriteReferenceHub(h);
                                        writer.WriteRoleType(RoleTypeId.Scp079);
                                        NetworkWriterPooled networkWriterPooled = NetworkWriterPool.Get();
                                        networkWriterPooled.WriteByte(1);
                                        networkWriterPooled.WriteRelativePosition(new RelativePositioning.RelativePosition(pos));
                                        networkWriterPooled.WriteVector3(pos);
                                        int num = networkWriterPooled.Position;
                                        if (num > 65790)
                                        {
                                            num = 0;
                                        }
                                        writer.WriteByte((byte)Math.Min(num, 255));
                                        if (num >= 255)
                                        {
                                            writer.WriteUShort((ushort)(num - 255));
                                        }
                                        writer.WriteBytes(networkWriterPooled.buffer, 0, num);
                                        player.Connection.Send(writer.ToArraySegment());
                                        NetworkWriterPool.Return(writer);
                                        GameServices.DestroyDummy(Player.Get(h));
                                    });
                                    break;
                                }
                                writer.WriteReferenceHub(h);
                                writer.WriteRoleType(RoleTypeId.Scp079);
                                NetworkWriterPooled networkWriterPooled = NetworkWriterPool.Get();
                                networkWriterPooled.WriteByte(1);
                                networkWriterPooled.WriteRelativePosition(new RelativePositioning.RelativePosition(pos));
                                networkWriterPooled.WriteVector3(pos);
                                int num = networkWriterPooled.Position;
                                if (num > 65790)
                                {
                                    num = 0;
                                }
                                writer.WriteByte((byte)Math.Min(num, 255));
                                if (num >= 255)
                                {
                                    writer.WriteUShort((ushort)(num - 255));
                                }
                                writer.WriteBytes(networkWriterPooled.buffer, 0, num);
                                player.Connection.Send(writer.ToArraySegment());
                                NetworkWriterPool.Return(writer);
                                break;
                            }
                        }
                    }
                }
            }
        }
        [CommandHandler(typeof(RemoteAdminCommandHandler))]
        public class Spawn079IndCommand : ICommand
        {
            public string Command => "S79ID";

            public string[] Aliases => new[] { "" };

            public string Description => "";

            public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
            {
                response = "done!\n";
                var p = Player.Get(sender);
                Send(p.Position, p);
                return true;
            }
        }
    }
}
