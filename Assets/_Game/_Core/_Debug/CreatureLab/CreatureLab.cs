using System;
using System.Collections.Generic;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.EquipmentSystem;
using MB13.Aipocalypse.Core.PlayerSystem;
using MB13.Aipocalypse.Core.SpawnSystem;
using UnityEngine;
using VContainer.Unity;
using Random = UnityEngine.Random;

namespace MB13.Aipocalypse.Core.Debugging
{
    // The Creature Lab's test service (Prototype_Functionalities): a pedestal's E (or lab.spawn) puts LabState.Count of a card at a random spot in the
    // far half of the fight area, away from the player, who stays put. They wander there and hunt the player only while the
    // player is inside the area (SpawnOrders.Territory, the enemies' normal senses), never chasing out. Also the test kit,
    // clearing the area (K), back to the start (L) and a reset.
    public sealed class CreatureLab : IStartable
    {
        // Metres a spawn keeps from the player, and from the area's walls.
        const float MinSpawnDistance = 15f;
        const float WallMargin = 3f;
        const int SpawnTries = 12;

        readonly LabState _state;
        readonly SpawnService _spawns;
        readonly EnemyRegistry _enemies;
        readonly EnemyManager _manager;
        readonly PlayerRegistry _players;
        readonly Transform _area;
        readonly Vector2 _areaSize;
        readonly Transform _playerSpawn;
        readonly IReadOnlyList<CreatureLabInstaller.KitItem> _kit;
        readonly ScreenLog _log;
        readonly INavmeshQuery _navmesh;
        readonly EnemySystemSettings _settings;
        readonly List<SpawnHandle> _handles = new();
        // The last card spawned and its rank (Respawn: the autoplay's next fight).
        EnemySpawnCard _lastCard;
        int _lastRank;

        public CreatureLab(LabState state, SpawnService spawns, EnemyRegistry enemies, EnemyManager manager, PlayerRegistry players, Transform area,
            Vector2 areaSize, Transform playerSpawn, IReadOnlyList<CreatureLabInstaller.KitItem> kit, ScreenLog log, INavmeshQuery navmesh,
            EnemySystemSettings settings)
        {
            _settings = settings;
            _navmesh = navmesh;
            _log = log;
            _state = state;
            _spawns = spawns;
            _enemies = enemies;
            _manager = manager;
            _players = players;
            _area = area;
            _areaSize = areaSize;
            _playerSpawn = playerSpawn;
            _kit = kit;
        }

        public LabState State => _state;

        // The fight area's ground (its open side faces -Z, towards the pedestals).
        public Bounds Area => new(_area.position, new Vector3(_areaSize.x, 50f, _areaSize.y));

        // Short and brief: it shares the top left with the gun stats panel; the pause menu's Dev tools hold the rest.
        void IStartable.Start()
        {
            // One of each kind made while loading: a kind's first spawn otherwise pays its setup mid-fight (~250 ms in the editor).
            foreach (EnemySpawnCard card in _settings.Cards)
                if (card != null)
                    _spawns.Prewarm(card, 1, this);
            _log.Show("creature-lab",
                "Creature Lab: E on a pedestal puts one in the fight area; step over the red line to fight. K clears it, L brings you back. " +
                "Esc > Dev tools: cheats, teleports, spawn count, time of day.", 10f);
        }

        // `rank`: a ranked kind's rank (1-3; a rank pedestal's); 0 = the lab's variant decides (Normal I, Elite II, Champion III).
        public CommandResult Spawn(EnemySpawnCard card, int rank = 0)
        {
            if (card == null)
                return CommandResult.Fail("No card");
            if (_players.Current is not { } player)
                return CommandResult.Fail("No player in this scene");
            _lastCard = card;
            _lastRank = rank;
            _handles.RemoveAll(h => h.IsDone && h.Alive == 0);
            int allowed = _state.Allowed(AliveForCap(_enemies.Count, LabAlive()));
            if (allowed == 0)
                return Report(Label(card), 0, 0, false, _state.AliveCap);
            bool elite = _state.Variant != LabVariant.Normal;
            if (rank <= 0)
                rank = (int)_state.Variant + 1;
            Vector3 point = GroundSpawnPoint(player.Transform.position);
            SpawnHandle handle = _spawns.Spawn(SpawnRequest.At(card, point, allowed).Facing(-_area.forward)
                .WithTag(new SpawnOrders(null, elite, neverElite: !elite, territory: Area, rank: rank)));
            _handles.Add(handle);
            CommandResult result = Report(Label(card), allowed, handle.Count, handle.Cancelled, _state.AliveCap);
            if (result.Succeeded && _state.Variant == LabVariant.Champion)
                result = CommandResult.Ok(result.Message + " (Champion: rank III for ranked kinds, Elite for the others)");
            _log.Print(result.Message, result.Succeeded ? Color.white : Color.yellow);
            return result;
        }

        // Every entry of `recipe` at once (each at its own random spot in the far half), as their pedestals would.
        public CommandResult SpawnEncounter(EncounterRecipe recipe)
        {
            if (recipe == null)
                return CommandResult.Fail("No encounter");
            int count = _state.Count;
            int spawned = 0;
            try
            {
                foreach (EncounterRecipe.Entry entry in recipe.Entries)
                {
                    _state.Count = Mathf.Max(1, entry.Count);
                    if (Spawn(entry.Card).Succeeded)
                        spawned++;
                }
            }
            finally
            {
                _state.Count = count;
            }
            string budget = recipe.Budget > 0f ? $" of {recipe.Budget:0.#}" : "";
            var result = CommandResult.Ok($"{recipe.name}: {spawned} of {recipe.Entries.Count} groups, threat {recipe.Threat:0.#}{budget}");
            _log.Print(result.Message, recipe.WithinBudget ? Color.white : Color.yellow);
            return result;
        }

        // A spawn spot on the area's floor or what it connects to (the ledge, by its ramp): never on a rock or a pillar top,
        // where a walker would be stranded. Falls back to the last pick when none of the tries is.
        Vector3 GroundSpawnPoint(Vector3 player)
        {
            Vector3 entrance = _area.position - _area.forward * (_areaSize.y * 0.5f - 1f);
            Vector3 point = _area.position;
            for (int i = 0; i < SpawnTries; i++)
            {
                point = SpawnPoint(_area.position, _areaSize, player, MinSpawnDistance, WallMargin, () => Random.value);
                if (_navmesh.TrySnap(point, 2f, out Vector3 snapped) && _navmesh.IsReachable(entrance, snapped))
                    return snapped;
            }
            return point;
        }

        // A spot in the area's far half (away from its open -Z side), at least `minDistance` from the player when a try finds
        // one, else the farthest try. `roll` gives 0..1.
        public static Vector3 SpawnPoint(Vector3 centre, Vector2 size, Vector3 player, float minDistance, float margin, Func<float> roll)
        {
            Vector3 best = centre;
            float bestDistance = -1f;
            for (int i = 0; i < SpawnTries; i++)
            {
                float x = Mathf.Lerp(centre.x - size.x * 0.5f + margin, centre.x + size.x * 0.5f - margin, roll());
                float z = Mathf.Lerp(centre.z, centre.z + size.y * 0.5f - margin, roll());
                var point = new Vector3(x, centre.y, z);
                float distance = Vector3.Distance(point, player);
                if (distance >= minDistance)
                    return point;
                if (distance > bestDistance)
                {
                    best = point;
                    bestDistance = distance;
                }
            }
            return best;
        }

        // How many count against the cap: the registered enemies, or the lab's own spawns when some are still on their way
        // (members arrive over frames and register only once they start).
        public static int AliveForCap(int registered, int labAlive) => Mathf.Max(registered, labAlive);

        // Lab spawns still alive.
        public int Alive => LabAlive();

        // The last card spawned again, at its rank; fails when nothing was spawned yet.
        public CommandResult Respawn() => _lastCard != null ? Spawn(_lastCard, _lastRank) : CommandResult.Fail("Nothing spawned yet");

        int LabAlive()
        {
            int alive = 0;
            foreach (SpawnHandle handle in _handles)
                alive += handle.Alive;
            return alive;
        }

        static string Label(EnemySpawnCard card) => card.name.EndsWith("_Card") ? card.name.Substring(0, card.name.Length - 5) : card.name;

        // What a spawn request came to, as a console result.
        public static CommandResult Report(string card, int allowed, int spawned, bool cancelled, int cap)
        {
            if (allowed == 0)
                return CommandResult.Fail($"The lab holds {cap} enemies at once: lab.reset or kill some first");
            if (cancelled)
                return CommandResult.Fail($"No walkable ground in the fight area for {card}");
            return CommandResult.Ok($"{spawned} {card}");
        }

        public CommandResult GiveKit()
        {
            if (_players.Current is not { } player || player.Equipment == null)
                return CommandResult.Fail("No player in this scene");
            // Tops each item up to its kit count (worn gear counts too), so taking the kit again never stacks a second load.
            Inventory inventory = player.Equipment.Inventory;
            int given = 0;
            foreach (CreatureLabInstaller.KitItem item in _kit)
            {
                if (item.Item == null)
                    continue;
                int missing = Mathf.Max(1, item.Count) - inventory.CountOf(item.Item) - inventory.Gear.CountOf(item.Item);
                if (missing > 0)
                    given += inventory.AddNew(item.Item, missing) > 0 ? 1 : 0;
            }
            return CommandResult.Ok($"{given} of {_kit.Count} kit items topped up; carrying {inventory.Weight:0} of {inventory.MaxWeight:0} kg");
        }

        // K: every lab spawn gone, enemies unfrozen; the player stays where they are.
        public CommandResult Clear()
        {
            _manager.Frozen = false;
            int cleared = LabAlive();
            foreach (SpawnHandle handle in _handles)
                handle.Despawn(DespawnMode.Now);
            _handles.Clear();
            return CommandResult.Ok($"Fight area cleared ({cleared})");
        }

        // L: back to the start (by the armoury and the pedestals), as the player is.
        public CommandResult Home()
        {
            if (_players.Current is not { } player || _playerSpawn == null)
                return CommandResult.Fail("No player in this scene");
            player.Teleport(_playerSpawn.position, _playerSpawn.eulerAngles.y);
            return CommandResult.Ok("Back at the start");
        }

        // lab.reset: cleared, the player revived to full health and stamina, back at the start.
        public CommandResult Reset()
        {
            Clear();
            if (_players.Current is not { } player)
                return CommandResult.Ok("Enemies cleared (no player)");
            if (player.Health.IsDead)
                player.Revive();
            player.Health.Heal(float.MaxValue);
            player.Stamina.Restore();
            Home();
            return CommandResult.Ok("Lab reset");
        }
    }
}
