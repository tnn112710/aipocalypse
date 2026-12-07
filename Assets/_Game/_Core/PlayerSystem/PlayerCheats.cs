using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Input;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.PlayerSystem
{
    // Dev builds only: K kills the active player (through DamageService, like a real hit), L revives it (Debug action map),
    // unless a scene's test tool has taken both keys (the Creature Lab: KeysTakenBy).
    public sealed class PlayerCheats : ITickable
    {
        readonly PlayerRegistry _registry;
        readonly DamageService _damage;
        readonly InputService _input;

        public PlayerCheats(PlayerRegistry registry, DamageService damage, InputService input)
        {
            _registry = registry;
            _damage = damage;
            _input = input;
        }

        // Whoever uses K and L instead (null = these cheats).
        public object KeysTakenBy { get; set; }

        public void Tick()
        {
            if (KeysTakenBy != null)
                return;
            IPlayer player = _registry.Current;
            if (player == null || player.Health == null)
                return;
            if (_input.DebugKillPlayerPressed && !player.IsDead)
                PlayerCheatCommands.Kill(player, _damage);
            if (_input.DebugRevivePlayerPressed)
                player.Revive();
        }
    }
}
