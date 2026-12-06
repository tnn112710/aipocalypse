namespace SunfishCreations.Common.Editor
{
    /// <summary>
    /// Installs the underwater camera effect for one render pipeline. Each pipeline's editor assembly registers its own
    /// installer through <see cref="UnderwaterEffectInstallers"/>, so the shared editor code never depends on a
    /// specific pipeline.
    /// </summary>
    public interface IUnderwaterEffectInstaller
    {
        /// <summary>Whether the project's active pipeline already has the underwater effect everywhere it is needed.</summary>
        /// <returns>True when nothing is left to install.</returns>
        bool IsInstalledEverywhere();

        /// <summary>Adds the underwater effect wherever the active pipeline is still missing it.</summary>
        void Install();
    }

    /// <summary>
    /// Holds the underwater effect installer for the render pipeline the project uses. Empty when no supported pipeline
    /// package is installed, in which case editor tools simply skip the underwater prompt.
    /// </summary>
    public static class UnderwaterEffectInstallers
    {
        /// <summary>The registered installer, or null when no supported pipeline is installed.</summary>
        public static IUnderwaterEffectInstaller Current { get; private set; }

        /// <summary>Registers the installer for the project's render pipeline, replacing any earlier one.</summary>
        /// <param name="installer">The pipeline's installer.</param>
        public static void Register(IUnderwaterEffectInstaller installer)
        {
            Current = installer;
        }
    }
}
