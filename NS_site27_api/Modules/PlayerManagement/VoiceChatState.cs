using System.Collections.Generic;

namespace NS_site27_api.Modules.PlayerManagement
{
    /// <summary>
    /// Shared voice-chat state between the API harmony patches and the heavy
    /// SCP-to-human voice module, without exposing an Exiled player type.
    /// </summary>
    public static class VoiceChatState
    {
        public static HashSet<ReferenceHub> TalkToHumanScp { get; } = new HashSet<ReferenceHub>();

        public static HashSet<ReferenceHub> Scp079AllowIntercom { get; } = new HashSet<ReferenceHub>();
    }
}
