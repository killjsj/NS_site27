
using LabApi.Features.Wrappers;
using MapGeneration;
using PlayerRoles;
using System.Collections.Generic;
using System.Linq;

namespace NS_site27_api.Extensions
{
    public static class GameExtensions
    {
        public static string ZoneToString(this FacilityZone zone)
        {
            return zone switch
            {
                FacilityZone.LightContainment => "轻收容",
                FacilityZone.HeavyContainment => "重收容",
                FacilityZone.Entrance => "办公",
                FacilityZone.Surface => "地表",
                _ => "未知",
            };
        }

        public static string RoomToString(this Room room)
        {
            if (room == null)
            {
                return "未知房间";
            }

            string zone = room.Zone.ZoneToString() + " ";
            string name = zone;

            name += room.Name switch
            {
                _ => room.Name,
            };
            return name.Replace("(Clone)", "");
        }

        public static List<Player> GetServerPlayers()
        {
            return Player.ReadyList.ToList();
        }
        public static Dictionary<RoleTypeId, string> RoleTrans = new() {
                {RoleTypeId.Scp049, "Scp049" },
                {RoleTypeId.Scp096, "Scp096" },
                {RoleTypeId.Scp3114, "Scp3114" },
                {RoleTypeId.Scp173, "Scp173" },
                {RoleTypeId.Scp953, "Scp953" },
                {RoleTypeId.Scp939, "Scp939" },
                {RoleTypeId.Scp0492, "小僵尸" },
                {RoleTypeId.ZombieFlamingo, "僵尸火焰鸟" },
                {RoleTypeId.Scp079, "Scp079" },
                {RoleTypeId.Scp106, "Scp106" },

                {RoleTypeId.NtfCaptain, "九尾狐队长" },
                {RoleTypeId.NtfPrivate, "九尾狐列兵" },
                {RoleTypeId.NtfSergeant, "九尾狐中士" },
                {RoleTypeId.NtfSpecialist, "九尾狐收容专家" },
                {RoleTypeId.FacilityGuard, "保安" },
                {RoleTypeId.Scientist, "科学家" },

                {RoleTypeId.ChaosRifleman, "混沌步兵" },
                {RoleTypeId.ChaosMarauder, "混沌掠夺" },
                {RoleTypeId.ChaosRepressor, "混沌机枪" },
                {RoleTypeId.ChaosConscript, "混沌招募" },
                {RoleTypeId.ClassD, "D级人员" },

                {RoleTypeId.None, "None" },
                {RoleTypeId.Overwatch, "Overwatch" },
                {RoleTypeId.Spectator, "观察者" },
                {RoleTypeId.DrivableChaosCar, "迈巴赫" },
                {RoleTypeId.Tutorial, "教程角色" },
            };
        public static string RoleToString(this RoleTypeId role)
        {
            return RoleTrans.TryGetValue(role, out string name) ? name : role.ToString();
        }
    }
}
