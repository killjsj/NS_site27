using NS_site27_heavy.Modules.CustomContent;
using PlayerRoles;

namespace NS_site27_heavy.heavy.Module.AirDrop
{
    // Scp049ControlModule in NS_site27_api owns the keybinds, bots and their lifetime.
    public class S049Role : CustomRolePlus
    {
        public override uint Id { get; set; } = 37193221;
        public override int MaxHealth { get; set; } = 100;
        public override string Name { get; set; } = "b049";
        public override string Description { get; set; } = "1";
        public override string CustomInfo { get; set; } = "";
        public override RoleTypeId Role { get; set; } = RoleTypeId.Scp049;
        public static S049Role r;
        public override void Init()
        {
            base.Init();
            r = this;
        }

        public override void Destroy()
        {
            base.Destroy();
            r = null;
        }
    }
}
