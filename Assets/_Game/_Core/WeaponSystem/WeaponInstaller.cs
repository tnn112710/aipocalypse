using MB13.Aipocalypse.Core.Debugging;
using VContainer;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.WeaponSystem
{
    // Root-scope services: shared by every gun in every scene, ticked centrally.
    public sealed class WeaponInstaller : IInstaller
    {
        public void Install(IContainerBuilder builder)
        {
            builder.RegisterEntryPoint<BulletSystem>().AsSelf();
            builder.Register<GunJamFactory>(Lifetime.Singleton);
            if (Cheats.Enabled)
                builder.RegisterEntryPoint<WeaponCheatCommands>();
        }
    }
}
