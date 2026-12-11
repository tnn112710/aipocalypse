using MB13.Aipocalypse.Core.Debugging;

namespace MB13.Aipocalypse.Core.WeaponSystem
{
    // Gun cheats (editor and cheat builds): try rounds that pierce before any piercing ammo can be loaded.
    [CommandGroup("cheat")]
    public sealed class WeaponCheatCommands : ConsoleCommands
    {
        readonly BulletSystem _bullets;

        public WeaponCheatCommands(CommandRegistry registry, BulletSystem bullets) : base(registry) => _bullets = bullets;

        [Command("Enemies every bullet goes on through, on top of its ammo's and parts'")]
        CommandResult Pierce() => CommandResult.Ok(_bullets.CheatPierce.ToString());

        [Command("Make every bullet go on through this many more enemies (0 = off): cheat.pierce 2")]
        CommandResult Pierce(int enemies)
        {
            _bullets.CheatPierce = enemies < 0 ? 0 : enemies;
            return Pierce();
        }
    }
}
