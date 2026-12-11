using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.PlayerSystem;
using MB13.Aipocalypse.Core.WeaponSystem;
using MB13.Aipocalypse.Input;
using UnityEngine;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.Debugging
{
    // The Creature Lab's autoplay (user, 2026-12-12): a LabBot plays the player against what's in the fight area (the last spawn
    // again when it's empty), with the gun in hand (else the first gun on the hotbar). It ends when the fight does (LabTelemetry
    // prints its line), the player dies, or the player moves, fires or presses E (they take over). Started by the autoplay pad
    // (LabAutopilotPad) or lab.autoplay.
    public sealed class LabAutopilot : IStartable, ITickable
    {
        public const string DefaultMode = "stand+ads+human";
        // Seconds after starting before the player's own input takes over (the E press that started it).
        const float TakeOverGrace = 0.4f;
        // Seconds with no enemy left before it hands back.
        const float EndDelay = 1.5f;

        readonly CreatureLab _lab;
        readonly PlayerRegistry _players;
        readonly EnemyRegistry _enemies;
        readonly InputService _input;
        readonly ScreenLog _log;
        readonly LabAutopilotPad _pad;
        Player _player;
        LabBot _bot;
        float _startedAt, _emptySince;

        public LabAutopilot(CreatureLab lab, PlayerRegistry players, EnemyRegistry enemies, InputService input, ScreenLog log, LabAutopilotPad pad = null)
        {
            _lab = lab;
            _players = players;
            _enemies = enemies;
            _input = input;
            _log = log;
            _pad = pad;
        }

        public bool Running => _bot != null;

        void IStartable.Start() => _pad?.Bind(this);

        public CommandResult Start(string mode = DefaultMode)
        {
            if (Running)
                return Stop("Autoplay restarted");
            if (_players.Current is not Player player || player.IsDead)
                return CommandResult.Fail("No player in this scene");
            if (_lab.Alive == 0)
            {
                CommandResult respawn = _lab.Respawn();
                if (!respawn.Succeeded)
                    return CommandResult.Fail("Spawn something first (a pedestal's E): autoplay fights what's in the fight area");
            }
            (int? slot, bool semi, bool melee) = Weapon(player);
            _player = player;
            _bot = new LabBot(player, _enemies, mode, "chest", 1f, slot, semi, melee, false);
            player.IntentSource = _bot;
            _startedAt = Time.time;
            _emptySince = -1f;
            var result = CommandResult.Ok($"Autoplay ({mode}): move, fire or E to take over");
            _log.Print(result.Message);
            return result;
        }

        public CommandResult Stop(string why = "Autoplay off")
        {
            if (_player != null && ReferenceEquals(_player.IntentSource, _bot))
                _player.IntentSource = null;
            _bot = null;
            _player = null;
            _log.Print(why);
            return CommandResult.Ok(why);
        }

        void ITickable.Tick()
        {
            if (_bot == null)
                return;
            if (_player == null || _player.IsDead)
            {
                Stop("Autoplay off: the player died");
                return;
            }
            float now = Time.time;
            if (now - _startedAt > TakeOverGrace && (_input.Move.sqrMagnitude > 0.04f || _input.AttackPressed || _input.InteractPressed))
            {
                Stop("Autoplay off: you took over");
                return;
            }
            if (_bot.Nearest() != null)
            {
                _emptySince = -1f;
                return;
            }
            if (_emptySince < 0f)
                _emptySince = now;
            else if (now - _emptySince > EndDelay)
                Stop("Autoplay off: fight over (lab.fights for the numbers)");
        }

        // The gun in hand, else the first gun (then melee weapon) on the hotbar: its slot to select, and how to pull its trigger.
        static (int? Slot, bool Semi, bool Melee) Weapon(Player player)
        {
            if (player.HeldItem is HeldGun held && held.Gun != null)
                return (null, held.Gun.Item.Gun.Fire.Mode is FireMode.SemiAuto or FireMode.SingleBurst, false);
            var hotbar = player.Equipment.Inventory.Hotbar;
            int melee = -1;
            for (int i = 0; i < hotbar.Count; i++)
            {
                if (hotbar[i] == null)
                    continue;
                if (hotbar[i].Definition is GunDefinition gun)
                    return (i, gun.Fire.Mode is FireMode.SemiAuto or FireMode.SingleBurst, false);
                if (melee < 0 && hotbar[i].Definition is MeleeDefinition)
                    melee = i;
            }
            return melee >= 0 ? (melee, true, true) : (null, false, false);
        }
    }
}
