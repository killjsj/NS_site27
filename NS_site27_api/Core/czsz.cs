using AutoEvent.API;
using AutoEvent.API.Enums;
using AutoEvent.Interfaces;
using DisplayKit;
using DisplayKit.Elements;
using DisplayKit.Interfaces;
using InventorySystem.Items;
using LabApi.Features.Wrappers;
using MEC;
using NS_site27_api.Core.UI.DisplayKit;
using PlayerRoles;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Logger = LabApi.Features.Console.Logger;

namespace NS_site27_api.Core
{
    public enum pointType
    {
        A,
        B,
        C
    }
    public enum TeamType
    {
        A,
        B,

    }
    internal class czsz : Event<czszConfig, czszTranslation>, IEventMap, IModule
    {
        public static czsz instance;
        public override string Name { get; set; } = "占领";
        public override string Description { get; set; } = "testing";
        public override string Author { get; set; } = "killjsj";
        public override string CommandName { get; set; } = "zhanl";
        public MapInfo MapInfo { get; set; } = new MapInfo()
        {
            MapName = "czsz",
            Position = Vector3.zero
        };
        public static List<Player> BTeam = new();
        public static List<Player> ATeam = new();
        internal GameObject ASpawnPoint { get; set; }
        internal GameObject BSpawnPoint { get; set; }
        internal GameObject ATexts { get; set; }
        internal GameObject BTexts { get; set; }
        internal GameObject CTexts { get; set; }
        public static Dictionary<pointType, HashSet<Player>> InPoint { get; set; } = new() {
            {  pointType.A, new HashSet<Player>()  },
            { pointType.B, new HashSet<Player>()  },
            { pointType.C, new HashSet<Player>() }
        };
        public static Dictionary<pointType, (float A, float B)> TPoint { get; set; } = new() {
            {  pointType.A, (0,0) },
            { pointType.B, (0,0) },
            { pointType.C, (0,0)}
        };

        public string ModuleName => "czsz";

        public bool IsEnabled { get; set; } = true;

        public static int Apoints = 0;
        public static int Bpoints = 0;
        public static int ALives = 0;
        public static int BLives = 0;
        public static bool stop = false;
        public List<CoroutineHandle> coroutines = new();
        public Stopwatch time = new();
        protected override bool IsRoundDone()
        {
            return Apoints >= Config.TargetPoint || Bpoints >= Config.TargetPoint || stop;
        }

        protected override void OnFinished()
        {
            if (stop)
            {
                stop = false;
            }

            if (coroutines != null)
            {
                foreach (CoroutineHandle item in coroutines)
                {
                    _ = Timing.KillCoroutines(item);
                }

            }
            bool Awin = false;
            bool Bwin = false;
            if (Apoints >= Config.TargetPoint)
            {
                Awin = true;
            }
            else if (Bpoints >= Config.TargetPoint)
            {
                Bwin = true;
            }
            else if (Apoints > Bpoints)
            {
                Awin = true;
            }
            else if (Bpoints > Apoints)
            {
                Bwin = true;
            }
            else if (ALives > BLives)
            {
                Awin = true;
            }
            else if (BLives > ALives)
            {
                Bwin = true;
            }
            else
            {
            }
            if (Awin)
            {
                AutoEvent.API.Extensions.ServerBroadcast("A队获得胜利!", 3);
            }
            else if (Bwin)
            {
                AutoEvent.API.Extensions.ServerBroadcast("B队获得胜利!", 3);
            }
            else
            {
                AutoEvent.API.Extensions.ServerBroadcast("平局!", 3);

            }
        }
        protected override void OnCleanup()
        {
            p?.Stop();
            p = null;
            foreach (Player item in Player.ReadyList)
            {
                item.RemoveLayer("czszUI");
            }
            base.OnCleanup();
        }
        public TimeSpan RemainTime;
        protected override void ProcessFrame()
        {

            base.ProcessFrame();
        }
        protected override void RegisterEvents()
        {
            base.RegisterEvents();
            LabApi.Events.Handlers.PlayerEvents.Death += Handlers_Player_Died;
        }
        protected override void UnregisterEvents()
        {
            base.UnregisterEvents();
            LabApi.Events.Handlers.PlayerEvents.Death -= Handlers_Player_Died;
        }
        public void Handlers_Player_Died(LabApi.Events.Arguments.PlayerEvents.PlayerDeathEventArgs ev)
        {
                        Player player = ev.Player;
            bool IsAteam = ATeam.Contains(player);
            if (IsAteam)
            {
                Bpoints += 5;
                if (Config.TotalLives - ALives > 0)
                {
                    ev.Player.GiveLoadout(Config.ALoadouts);
                    ALives += 1;
                }
                else
                {
                    stop = true;
                }
                player.Position = ASpawnPoint.transform.position;
            }
            else
            {
                Apoints += 5;
                if (Config.TotalLives - BLives > 0)
                {
                    ev.Player.GiveLoadout(Config.BLoadouts);
                    BLives += 1;
                }
                else
                {
                    stop = true;
                }
                player.Position = BSpawnPoint.transform.position;
            }

        }
        public IEnumerator<float> StayUpdate()
        {
            while (!stop)
            {
                foreach (pointType point in InPoint.Keys.ToList())
                {
                    HashSet<Player> playersInPoint = InPoint[point];
                    var aPlayers = playersInPoint.Intersect(ATeam).Count();
                    var bPlayers = playersInPoint.Intersect(BTeam).Count();

                    (float A, float B) progress = TPoint[point];
                    if (aPlayers == bPlayers && aPlayers > 1)
                    {
                        if (progress.A > 0) { progress.A -= UnityEngine.Random.Range(-1, 2); ; }
                        if (progress.B > 0) { progress.B -= UnityEngine.Random.Range(-1, 2); }
                        TPoint[point] = progress; continue;
                    }

                    int advantage = aPlayers - bPlayers;
                    float speed = Math.Min(5f, Math.Abs(advantage * 1.5f));
                    if (advantage > 0)
                    {
                        if (progress.B > 0)
                        {
                            progress.B -= speed;
                            if (progress.B < 0)
                            {
                                progress.B = 0;
                            }
                        }
                        if (progress.A < 100)
                        {
                            progress.A += speed;
                            if (progress.A > 100)
                            {
                                progress.A = 100;
                            }
                        }
                    }
                    if (advantage < 0)
                    {
                        if (progress.A > 0)
                        {
                            progress.A -= speed;
                            if (progress.A < 0)
                            {
                                progress.A = 0;
                            }
                        }
                        else if (progress.B < 100)
                        {
                            progress.B += speed;
                            if (progress.B > 100)
                            {
                                progress.B = 100;
                            }
                        }
                    }

                    TPoint[point] = progress;
                }
                RemainTime = TimeSpan.FromSeconds(Config.TotalTime - time.Elapsed.TotalSeconds);
                if (RemainTime.TotalSeconds <= 0)
                {
                    stop = true;
                }
                yield return Timing.WaitForSeconds(0.2f);
            }
        }
        public IEnumerator<float> PointUpdate()
        {
            while (true)
            {
                foreach (KeyValuePair<pointType, HashSet<Player>> item in InPoint)
                {
                    pointType point = item.Key;
                    HashSet<Player> players = item.Value;
                    List<Player> Aplayers = players.Intersect(ATeam).ToList();
                    List<Player> Bplayers = players.Intersect(BTeam).ToList();
                    (float A, float B) = TPoint[point];
                    if (A > B && A >= 80)
                    {
                        if (Bplayers.Count > 0)
                        {
                            Apoints += 2;
                        }
                        else
                        {
                            Apoints += 3;
                        }
                    }
                    if (B > A && B >= 80)
                    {
                        if (Aplayers.Count > 0)
                        {
                            Bpoints += 2;
                        }
                        else
                        {
                            Bpoints += 3;
                        }

                    }
                }
                yield return Timing.WaitForSeconds(1f);
            }
        }
        private IAudioHandle p;
        private new czszConfig Config = new();
        protected override void OnStart()
        {
            Config = new czszConfig();
            InPoint = new() {
            {  pointType.A, new HashSet<Player>()  },
            { pointType.B, new HashSet<Player>()  },
            { pointType.C, new HashSet<Player>() }
        };
            TPoint = new() {
            {  pointType.A, (0,0) },
            { pointType.B, (0,0) },
            { pointType.C, (0,0)}
        };
            Apoints = 0;
            Bpoints = 0;
            ALives = 0;
            BLives = 0;
            stop = false;
            foreach (GameObject item in MapInfo.Map.AttachedBlocks)
            {
                switch (item.name)
                {
                    case "ATrigger":
                        {
                            PointTrigger ac = item.AddComponent<PointTrigger>();
                            ac.pointtype = pointType.A;
                            if (!item.TryGetComponent(out BoxCollider boxCollider))
                            {
                                boxCollider = item.AddComponent<BoxCollider>();
                            }

                            boxCollider.isTrigger = true;
                            break;
                        }
                    case "BTrigger":
                        {
                            PointTrigger ac = item.AddComponent<PointTrigger>();
                            ac.pointtype = pointType.B;
                            if (!item.TryGetComponent(out BoxCollider boxCollider))
                            {
                                boxCollider = item.AddComponent<BoxCollider>();
                            }

                            boxCollider.isTrigger = true;
                            break;
                        }
                    case "CTrigger":
                        {
                            PointTrigger ac = item.AddComponent<PointTrigger>();
                            ac.pointtype = pointType.C;
                            if (!item.TryGetComponent(out BoxCollider boxCollider))
                            {
                                boxCollider = item.AddComponent<BoxCollider>();
                            }

                            boxCollider.isTrigger = true;
                            break;
                        }
                    case "killarea":
                        {
                            _ = item.AddComponent<DiedTriggert>();
                            break;
                        }
                    case "Bspawnpoint":
                        {
                            BSpawnPoint = item;
                            break;
                        }
                    case "Aspawnpoint":
                        {
                            ASpawnPoint = item;
                            break;
                        }
                    case "Atexts":
                        {
                            ATexts = item;
                            break;
                        }
                    case "Btexts":
                        {
                            BTexts = item;
                            break;
                        }
                    case "Ctexts":
                        {
                            CTexts = item;
                            break;
                        }
                    case "":
                        {
                            break;
                        }

                }
            }
            time.Restart();
            int i = 0;
            IOrderedEnumerable<Player> list3 = from _ in Player.ReadyList
                                               orderby UnityEngine.Random.value
                                               select _;
            foreach (Player item in list3)
            {
                if (i % 2 == 1)
                {
                    item.GiveLoadout(Config.ALoadouts);
                    ATeam.Add(item);
                    item.Position = ASpawnPoint.transform.position;
                }
                else
                {
                    item.GiveLoadout(Config.BLoadouts);
                    BTeam.Add(item);
                    item.Position = BSpawnPoint.transform.position;
                }
                i++;
                item.AddLayer("czszUI");
            }
            p = AutoEvent.API.Extensions.PlayAudio("czsz1.ogg");
            _ = Timing.CallDelayed(20, () => { p = AutoEvent.API.Extensions.PlayAudio("czsz2.ogg", true); });
            coroutines.Add(Timing.RunCoroutine(StayUpdate()));
            coroutines.Add(Timing.RunCoroutine(PointUpdate()));
        }
        public class czszUI : DisplayLayer
        {
            public override string Id { get; set; } = "czszUI";

            public override void InitNodes(LabApi.Features.Wrappers.Player target, DisplayCanvas canvas)
            {
                /*
                canvas(UXML - id:0, Root) -> VisualElement(VisualElement - id:1, 1th child of canvas) 
                */
                DisplayElement VisualElement = canvas.AddElement();
                VisualElement.BaseElement.name = "VisualElement";
                VisualElement.Flex.Grow = 1f;
                VisualElement.Position.Position = Position.Absolute;
                VisualElement.Position.Top = Length.Percent(54f);
                VisualElement.Position.Left = Length.Percent(62f);
                VisualElement.Size.MaxWidth = Length.Percent(15f);
                VisualElement.Size.MaxHeight = Length.Percent(28f);
                VisualElement.Align.AlignSelf = Align.FlexStart;

                /*
                canvas(UXML - id:0, Root) -> VisualElement(VisualElement - id:1, 1th child of canvas) -> zhanlText(Label - id:2, 1th child of VisualElement) 
                */
                DisplayText zhanlText = VisualElement.AddText("");
                zhanlText.BaseElement.name = "zhanlText";
                zhanlText.Background.Color = new Color(0.6784314f, 0.2f, 0.7372549f, 0.31f);
                zhanlText.Text.Color = new Color(0f, 0.4901961f, 1f, 1f);
                zhanlText.Text.Wrap = WhiteSpace.Normal;
                zhanlText.Text.Overflow = TextOverflow.Ellipsis;
            }

            public override void Update(LabApi.Features.Wrappers.Player target, DisplayCanvas canvas)
            {
                Player targetPlayer = Player.Get(target.ReferenceHub);
                foreach (IDisplayElement item in canvas.Children)
                {
                    var pointMess = "";
                    foreach (KeyValuePair<pointType, HashSet<Player>> pair in InPoint)
                    {
                        pointType point = pair.Key;
                        HashSet<Player> players = pair.Value;
                        List<Player> Aplayers = players.Intersect(ATeam).ToList();
                        List<Player> Bplayers = players.Intersect(BTeam).ToList();
                        (float A, float B) = TPoint[point];
                        Player pl = targetPlayer;
                        var color = "white";
                        if (pl != null)
                        {
                            color = ATeam.Contains(pl)
                                ? A > B ? "green" : B > A ? "red" : "yellow"
                                : BTeam.Contains(pl) ? B > A ? "green" : A > B ? "red" : "yellow" : "yellow";
                        }
                        pointMess += $"<size=18><color={color}>{point}点 A队占领:{A:F1}% B队占领:{B:F1}% A队人数:{Aplayers.Count} B队人数:{Bplayers.Count}</color></size=18>\n";
                    }
                    string re = $"<size=22>{pointMess}A队积分:{Apoints} 剩余命数:{Math.Max(0, instance.Config.TotalLives - ALives)}\nB队积分:{Bpoints} 剩余命数:{Math.Max(0, instance.Config.TotalLives - BLives)}\n目标:{instance.Config.TargetPoint} 时间:{instance.RemainTime.TotalSeconds:F0}</size=22>";

                    if (item is DisplayText t && item.BaseElement.name == "zhanlText")
                    {
                        if (re != t.Content)
                        {
                            t.Content = re;
                        }
                    }
                }
            }
        }
        public void OnEnable()
        {
            EventRegistrationResult result = EventManager.RegisterEvent(this);
            instance = this;
            if (result != EventRegistrationResult.Success)
            {
                Logger.Warn($"Failed to register event: {result}");
            }
        }

        public void OnDisable()
        {
            _ = EventManager.UnregisterEvent(this);
            instance = null;
        }

        public void OnReloadConfig()
        {
        }
    }

    public class PointTrigger : MonoBehaviour
    {
        private BoxCollider _collider;

        private void Start()
        {
            _collider = gameObject.AddComponent<BoxCollider>();
            _collider.isTrigger = true;
            gameObject.layer = LayerMask.NameToLayer("InvisibleCollider");
        }

        public pointType pointtype = pointType.A;
        public void OnCollisionEnter(Collision collision)
        {

            Player? player = Player.Get(collision.gameObject);
            if (player is null)
            {
                return;
            }
            _ = czsz.InPoint[pointtype].Add(player);
        }
        public void OnTriggerEnter(Collider collision)
        {
            Player? player = Player.Get(collision.gameObject);
            if (player is null)
            {
                return;
            }
            _ = czsz.InPoint[pointtype].Add(player);
        }
        public void OnCollisionExit(Collision collision)
        {
            Player? player = Player.Get(collision.gameObject);
            if (player is null)
            {
                return;
            }

            _ = czsz.InPoint[pointtype].Remove(player);
        }
        public void OnTriggerExit(Collider collision)
        {
            Player? player = Player.Get(collision.gameObject);
            if (player is null)
            {
                return;
            }

            _ = czsz.InPoint[pointtype].Remove(player);
        }
    }
    public class DiedTriggert : MonoBehaviour
    {
        private BoxCollider _collider;

        private void Start()
        {
            _collider = gameObject.AddComponent<BoxCollider>();
            _collider.isTrigger = true;
        }

        public void OnTriggerEnter(Collider other)
        {
            Player? player = Player.Get(other.gameObject);
            if (player is null)
            {
                return;
            }

            player.Kill();
        }
    }
    public class czszTranslation : EventTranslation
    {
    }

    public class czszConfig : EventConfig
    {
        public int TotalTime { get; set; } = 450;
        public int TotalLives { get; set; } = 65;
        public int TargetPoint { get; set; } = 1000;

        public List<Loadout> ALoadouts { get; set; }
        public List<Loadout> BLoadouts { get; set; }

        public czszConfig()
        {
            ALoadouts = new List<Loadout>
        {
            new() {
                //Roles = new Dictionary<RoleTypeId, int>
                //{
                //    { RoleTypeId.NtfCaptain, 300 }
                //},
                //Items = new List<ItemType>
                //{
                //    ItemType.Jailbird,
                //    ItemType.ParticleDisruptor,
                //    ItemType.GunFRMG0,
                //    ItemType.GrenadeHE,
                //    ItemType.GrenadeHE,
                //    ItemType.GrenadeFlash,
                //    ItemType.ArmorCombat,
                //    ItemType.Medkit
                //},
                Effects = new List<EffectData>
                {
                    new() { Type = "FogControl", Intensity = 1 },                       new() { Type = "Scp207", Intensity = 1 },
                    new() { Type = "Scp1853", Intensity = 1 }
                },
                InfiniteAmmo = AmmoMode.InfiniteAmmo,
                ArtificialHealth = new ArtificialHealth
                {
                    InitialAmount = 300f,
                    MaxAmount = 300f,
                    RegenerationAmount = 5,
                    Permanent = false,
                    Duration = 10f
                }
            }
        };

            BLoadouts = new List<Loadout>
        {
            new() {
                //Roles = new Dictionary<RoleTypeId, int>
                //{
                //    { RoleTypeId.ClassD, 300 }
                //},
                //Items = new List<ItemType>
                //{
                //    ItemType.Jailbird,
                //    ItemType.ParticleDisruptor,
                //    ItemType.GunFRMG0,
                //    ItemType.GrenadeHE,
                //    ItemType.GrenadeHE,
                //    ItemType.GrenadeFlash,
                //    ItemType.ArmorCombat,
                //    ItemType.Medkit

                //},
                Effects = new List<EffectData>
                {
                    new() { Type = "FogControl", Intensity = 1 },                       new() { Type = "Scp207", Intensity = 1 },
                    new() { Type = "Scp1853", Intensity = 1 }
                },
                InfiniteAmmo = AmmoMode.InfiniteAmmo,
                ArtificialHealth = new ArtificialHealth
                {
                    InitialAmount = 300f,
                    MaxAmount = 300f,
                    RegenerationAmount = 5,
                    Permanent = false,
                    Duration = 10f
                }
            }
        };
        }
    }
}
