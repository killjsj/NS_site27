using LabApi.Features.Wrappers;
using MEC;
using System;
using System.Collections.Generic;

namespace NS_site27_api.Modules.EventHandle.Handlers
{
    public static class BroadcastHandler
    {
        private static CoroutineHandle _handle;
        private static bool _stop;

        public static void Start()
        {
            _stop = false;
            _handle = Timing.RunCoroutine(Broadcaster());
        }

        public static void Stop()
        {
            _stop = true;
            _ = Timing.KillCoroutines(_handle);
        }

        private static IEnumerator<float> Broadcaster()
        {
            ItemCleanerModule module = ItemCleanerModule.Ins;
            if (module == null)
            {
                yield break;
            }

            int counter = 0;
            int index = 0;
            EventHandleConfig cfg = module.Config;

            while (!_stop)
            {
                counter++;
                if (counter <= cfg.BroadcastWaitTime)
                {
                    yield return Timing.WaitForSeconds(1);
                }
                else
                {
                    counter = 0;
                    if (cfg.BroadcastContext.Count > index)
                    {
                        foreach (Player player in Player.ReadyList)
                        {
                            player.SendBroadcast(
                                $"<size={cfg.BroadcastSize}><color={cfg.BroadcastColor}>{cfg.BroadcastContext[index]}</color></size>",
                                (ushort)cfg.BroadcastShowTime);
                        }
                    }
                    index = (index + 1) % Math.Max(1, cfg.BroadcastContext.Count);
                }
            }
        }
    }
}
