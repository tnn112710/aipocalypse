using System.Collections.Generic;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.EquipmentSystem;
using MB13.Aipocalypse.Core.PlayerSystem;
using MB13.Aipocalypse.Core.SpawnSystem;
using UnityEngine;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.Debugging
{
    // The Proto_Enemies scene's test service: a fight (a pedestal's E, lab.fight, lab.again) clears the arena, puts the player
    // on the fight spot facing the gate and spawns the creature there, already hunting the player, as many as LabState
    // allows, then reports how it went; lab.spawn adds more; hands out the test kit; resets the round.
    public sealed class CreatureLab : IStartable, ITickable
    {
        readonly LabState _state;
        readonly SpawnService _spawns;
        readonly EnemyRegistry _enemies;
        readonly EnemyManager _manager;
        readonly PlayerRegistry _players;
        readonly Transform _gate;
        readonly Transform _playerSpawn;
        readonly Transform _fightSpot;
        readonly IReadOnlyList<CreatureLabInstaller.KitItem> _kit;
        readonly ScreenLog _log;
        readonly List<SpawnHandle> _handles = new();
        readonly List<Spawnable> _members = new();
        float _nextReminder;
        // The fight in progress: what was picked, when it began (0 = none).
        string _fightName;
        float _fightStart;

        public CreatureLab(LabState state, SpawnService spawns, EnemyRegistry enemies, EnemyManager manager, PlayerRegistry players, Transform gate,
            Transform playerSpawn, Transform fightSpot, IReadOnlyList<CreatureLabInstaller.KitItem> kit, ScreenLog log)
        {
            _log = log;
            _state = state;
            _spawns = spawns;
            _enemies = enemies;
            _manager = manager;
            _players = players;
            _gate = gate;
            _playerSpawn = playerSpawn;
            _fightSpot = fightSpot;
            _kit = kit;
        }

        public LabState State => _state;

        void IStartable.Start() => _log.Show("creature-lab",
            "Creature Lab: look at a pedestal and press E to fight it in the arena.  ` console: lab.kit, lab.again, lab.fight boar, " +
            "lab.spawn (adds more), lab.count 3, lab.variant elite, lab.reset, lab.debug, enemy.freeze, cheat.god, time.scale 0.3", 25f);

        // A fresh fight with this card: the arena cleared, the player healed on the fight spot facing the gate, the creature
        // (LabState.Count of it) coming from the gate.
        public CommandResult Fight(EnemySpawnCard card)
        {
            if (card == null)
                return CommandResult.Fail("No card");
            if (_players.Current is not { } player)
                return CommandResult.Fail("No player in this scene");
            ClearArena();
            Restore(player);
            Transform spot = _fightSpot != null ? _fightSpot : _playerSpawn;
            if (spot != null)
                player.Teleport(spot.position, YawTowards(spot.position, _gate.position));
            _state.Last = card;
            CommandResult result = Spawn(card);
            if (result.Succeeded)
            {
                _fightName = Label(card);
                _fightStart = Time.time;
            }
            return result;
        }

        // The last fight again (lab.again).
        public CommandResult Again() => _state.Last != null ? Fight(_state.Last) : CommandResult.Fail("No fight yet: press E at a pedestal");

        public CommandResult Spawn(EnemySpawnCard card)
        {
            if (card == null)
                return CommandResult.Fail("No card");
            if (_players.Current is not { } player)
                return CommandResult.Fail("No player in this scene");
            _handles.RemoveAll(h => h.IsDone && h.Alive == 0);
            int allowed = _state.Allowed(AliveForCap(_enemies.Count, LabAlive()));
            if (allowed == 0)
                return Report(Label(card), 0, 0, false, _state.AliveCap);
            bool elite = _state.Variant != LabVariant.Normal;
            Vector3 toPlayer = player.Transform.position - _gate.position;
            SpawnHandle handle = _spawns.Spawn(SpawnRequest.At(card, _gate.position, allowed).Facing(toPlayer)
                .WithTag(new SpawnOrders(null, elite, alerted: true, neverElite: !elite)));
            _handles.Add(handle);
            CommandResult result = Report(Label(card), allowed, handle.Count, handle.Cancelled, _state.AliveCap);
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
        // beyond what a goblin spots): a reminder every second instead of losing them after LoseSightTime. Also ends the
        // fight when one side is down.
        void ITickable.Tick()
        {
            if (Time.time < _nextReminder || _handles.Count == 0)
                return;
            _nextReminder = Time.time + 1f;
            CheckFight();
            foreach (SpawnHandle handle in _handles)
            {
                _members.Clear();
                handle.GetAlive(_members);
                foreach (Spawnable member in _members)
                    if (member != null && member.TryGetComponent(out EnemyBrain brain) && !brain.IsDead)
                        brain.Notice(false);
            }
        }

        void CheckFight()
        {
            if (_fightStart <= 0f || _players.Current is not { } player)
                return;
            bool lost = player.Health.IsDead;
            if (!lost && (LabAlive() > 0 || !AllArrived()))
                return;
            _log.Print(Summary(_fightName, !lost, Time.time - _fightStart, player.Health.Current, player.Health.Max), lost ? Color.red : Color.green, 10f);
            _fightStart = 0f;
        }

        bool AllArrived()
        {
            foreach (SpawnHandle handle in _handles)
                if (!handle.IsDone)
                    return false;
            return true;
        }

        // The fight's end, for the screen log.
        public static string Summary(string name, bool won, float seconds, float health, float maxHealth) => won
            ? $"{name} down in {seconds:0} s, you have {health:0}/{maxHealth:0} health. lab.again or E at a pedestal for another fight"
            : $"{name} won after {seconds:0} s. lab.again for a rematch (it revives you), lab.reset to leave the arena";

        // Degrees round Y (0 = +Z) to look from `from` at `to`.
        public static float YawTowards(Vector3 from, Vector3 to)
        {
            Vector3 flat = to - from;
            return Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
        }

        static string Label(EnemySpawnCard card) => card.name.EndsWith("_Card") ? card.name.Substring(0, card.name.Length - 5) : card.name;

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
            ClearArena();
            if (_players.Current is not { } player)
                return CommandResult.Ok("Enemies cleared (no player)");
            Restore(player);
            if (_playerSpawn != null)
                player.Teleport(_playerSpawn.position, _playerSpawn.eulerAngles.y);
            return CommandResult.Ok("Lab reset");
        }

        void ClearArena()
        {
            _manager.Frozen = false;
            foreach (SpawnHandle handle in _handles)
                handle.Despawn(DespawnMode.Now);
            _handles.Clear();
            _fightStart = 0f;
        }

        static void Restore(IPlayer player)
        {
            if (player.Health.IsDead)
                player.Revive();
            player.Health.Heal(float.MaxValue);
            player.Stamina.Restore();
        }
    }
}
