using System.Collections.Generic;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.EquipmentSystem;
using MB13.Aipocalypse.Core.PlayerSystem;
using MB13.Aipocalypse.Core.SpawnSystem;
using UnityEngine;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.Debugging
{
    // The Proto_Enemies scene's test service: spawns a card at the arena gate, already hunting the player, as many as LabState
    // allows; hands out the test kit; resets the round. Pedestals (CreatureShowcase) and the lab commands go through it.
    public sealed class CreatureLab : IStartable, ITickable
    {
        readonly LabState _state;
        readonly SpawnService _spawns;
        readonly EnemyRegistry _enemies;
        readonly EnemyManager _manager;
        readonly PlayerRegistry _players;
        readonly Transform _gate;
        readonly Transform _playerSpawn;
        readonly IReadOnlyList<CreatureLabInstaller.KitItem> _kit;
        readonly ScreenLog _log;
        readonly List<SpawnHandle> _handles = new();
        readonly List<Spawnable> _members = new();
        float _nextReminder;

        public CreatureLab(LabState state, SpawnService spawns, EnemyRegistry enemies, EnemyManager manager, PlayerRegistry players, Transform gate,
            Transform playerSpawn, IReadOnlyList<CreatureLabInstaller.KitItem> kit, ScreenLog log)
        {
            _log = log;
            _state = state;
            _spawns = spawns;
            _enemies = enemies;
            _manager = manager;
            _players = players;
            _gate = gate;
            _playerSpawn = playerSpawn;
            _kit = kit;
        }

        public LabState State => _state;

        void IStartable.Start() => _log.Show("creature-lab",
            "Creature Lab: look at a pedestal and press E to fight it.  ` console: lab.kit, lab.count 3, lab.variant elite, " +
            "lab.reset, lab.debug, enemy.freeze, cheat.god, time.scale 0.3", 20f);

        public CommandResult Spawn(EnemySpawnCard card)
        {
            if (card == null)
                return CommandResult.Fail("No card");
            if (_players.Current is not { } player)
                return CommandResult.Fail("No player in this scene");
            _handles.RemoveAll(h => h.IsDone && h.Alive == 0);
            int allowed = _state.Allowed(AliveForCap(_enemies.Count, LabAlive()));
            if (allowed == 0)
                return Report(card.name, 0, 0, false, _state.AliveCap);
            bool elite = _state.Variant != LabVariant.Normal;
            Vector3 toPlayer = player.Transform.position - _gate.position;
            SpawnHandle handle = _spawns.Spawn(SpawnRequest.At(card, _gate.position, allowed).Facing(toPlayer)
                .WithTag(new SpawnOrders(null, elite, alerted: true)));
            _handles.Add(handle);
            CommandResult result = Report(card.name, allowed, handle.Count, handle.Cancelled, _state.AliveCap);
            if (result.Succeeded && _state.Variant == LabVariant.Champion)
                result = CommandResult.Ok(result.Message + " (Champions don't exist yet: spawned as Elite)");
            if (!result.Succeeded)
                _log.Print(result.Message, Color.yellow);
            return result;
        }

        // How many count against the cap: the registered enemies, or the lab's own spawns when some are still on their way
        // (members arrive over frames and register only once they start).
        public static int AliveForCap(int registered, int labAlive) => Mathf.Max(registered, labAlive);

        int LabAlive()
        {
            int alive = 0;
            foreach (SpawnHandle handle in _handles)
                alive += handle.Alive;
            return alive;
        }

        // Lab spawns keep knowing where the player is, wherever the player stands (the arena is 65 m from the pedestals,
        // beyond what a goblin spots): a reminder every second instead of losing them after LoseSightTime.
        void ITickable.Tick()
        {
            if (Time.time < _nextReminder || _handles.Count == 0)
                return;
            _nextReminder = Time.time + 1f;
            foreach (SpawnHandle handle in _handles)
            {
                _members.Clear();
                handle.GetAlive(_members);
                foreach (Spawnable member in _members)
                    if (member != null && member.TryGetComponent(out EnemyBrain brain) && !brain.IsDead)
                        brain.Notice(false);
            }
        }

        // What a spawn request came to, as a console result.
        public static CommandResult Report(string card, int allowed, int spawned, bool cancelled, int cap)
        {
            if (allowed == 0)
                return CommandResult.Fail($"The lab holds {cap} enemies at once: lab.reset or kill some first");
            if (cancelled)
                return CommandResult.Fail($"No walkable ground at the arena gate for {card}");
            return CommandResult.Ok($"{spawned} {card}");
        }

        public CommandResult GiveKit()
        {
            if (_players.Current is not { } player || player.Equipment == null)
                return CommandResult.Fail("No player in this scene");
            int given = 0;
            foreach (CreatureLabInstaller.KitItem item in _kit)
                if (item.Item != null)
                    given += player.Equipment.Inventory.AddNew(item.Item, Mathf.Max(1, item.Count)) > 0 ? 1 : 0;
            return CommandResult.Ok($"{given} of {_kit.Count} kit items given");
        }

        // Despawns every lab spawn, unfreezes, brings the player back to full health and stamina at the armoury.
        public CommandResult Reset()
        {
            _manager.Frozen = false;
            foreach (SpawnHandle handle in _handles)
                handle.Despawn(DespawnMode.Now);
            _handles.Clear();
            if (_players.Current is not { } player)
                return CommandResult.Ok("Enemies cleared (no player)");
            if (player.Health.IsDead)
                player.Revive();
            player.Health.Heal(float.MaxValue);
            player.Stamina.Restore();
            if (_playerSpawn != null)
                player.Teleport(_playerSpawn.position, _playerSpawn.eulerAngles.y);
            return CommandResult.Ok("Lab reset");
        }
    }
}
